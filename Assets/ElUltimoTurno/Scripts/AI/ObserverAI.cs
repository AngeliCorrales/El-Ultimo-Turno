using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    public enum ObsState { Inactivo, Aparicion, Patrullaje, Investigacion, Persecucion, Busqueda, Retirada }

    /// <summary>
    /// Inteligencia artificial de El Observador.
    /// Estados: Inactivo, Aparición, Patrullaje, Investigación, Persecución, Búsqueda y Retirada.
    /// - Se queda inmóvil mientras el jugador lo mira y avanza cuando deja de mirarlo.
    /// - Percibe por visión (cono + línea de visión) y oído (ruidos del jugador y del entorno).
    /// - No tiene collider: nunca empuja ni atrapa físicamente al jugador; la captura se resuelve por distancia.
    /// </summary>
    public class ObserverAI : MonoBehaviour
    {
        [Header("Detección (configurable)")]
        public float detectionDistance = 13f;
        public float chaseDistance = 22f;
        public float fieldOfView = 110f;
        public float hearingMultiplier = 1f;
        public float closeDetectRadius = 3.2f;

        [Header("Velocidades (m/s)")]
        public float patrolSpeed = 1.5f;
        public float stalkSpeed = 2.9f;
        public float searchSpeed = 2.1f;
        public float chaseSpeed = 4.15f;

        [Header("Persecución")]
        public float catchDistance = 1.3f;
        public float loseSightTime = 4f;
        public float maxChaseTime = 25f;
        public float searchDuration = 14f;
        public float graceAfterLose = 4f;

        [Header("Rondas tras el encuentro")]
        public float roamMinCooldown = 60f;
        public float roamMaxCooldown = 110f;
        public float roamWindow = 40f;

        public enum Mode { Dormant, Hunt, Roam }
        public Mode mode = Mode.Dormant;
        public bool roamingEnabled;
        public ObsState State { get; private set; }
        public float Awareness { get { return awareness; } }
        public bool IsVisible { get { return body != null && body.Visible; } }
        public ObserverBody Body { get { return body; } }

        LevelRefs L;
        ObserverBody body;
        NavGrid grid;
        List<Vector3> path;
        int pathIdx;
        float repath, curSpeed, stateTime, awareness, lostTimer, chaseTime, waitTimer, graceUntil;
        bool waiting, stare, lunge;
        Vector3 lastKnown;

        float appearDuration, seenTime, lookThreshold;
        bool vanishOnLook, stingerPlayed;
        System.Action appearDone;

        readonly List<Vector3> searchPts = new List<Vector3>();
        readonly List<float> searchWaits = new List<float>();
        int searchIdx;
        HidingSpot pullSpot;

        float roamCooldown = 70f, roamLeft;
        float lastSeenPlayer = -99f, lastWatched = -99f, stalkUntil;
        AudioSource growl;
        float stepAcc;

        // control por cinemática
        public bool scripted;
        public float scriptSpeed;
        public bool scriptStare, scriptLunge;
        public Vector3 scriptLook;

        public void Setup(LevelRefs refs, ObserverBody b)
        {
            L = refs; body = b; grid = refs.grid;
            if (Game.I != null && Game.I.audioMgr != null) growl = Game.I.audioMgr.AttachLoop(gameObject, "growl", 0f, 20f, false);
            State = ObsState.Inactivo;
            body.SetVisible(false);
        }

        PlayerController P { get { return Game.I != null ? Game.I.player : null; } }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        float DistToPlayer()
        {
            var p = P;
            return p == null ? 999f : Flat(transform.position, p.transform.position);
        }

        // ================================================================ ciclo
        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            float dt = Time.deltaTime;
            if (scripted)
            {
                body.Animate(scriptSpeed, scriptStare, scriptLook, scriptLunge, dt);
                UpdateAudio();
                return;
            }
            var p = P;
            if (g.state != GState.Playing || p == null || g.cutscene)
            {
                if (body.Visible) body.Animate(0f, false, transform.position + transform.forward, false, dt);
                return;
            }
            stateTime += dt;
            stare = false; lunge = false; curSpeed = 0f;
            switch (State)
            {
                case ObsState.Aparicion: UpdateAppear(dt); break;
                case ObsState.Patrullaje: UpdatePatrol(dt); break;
                case ObsState.Investigacion: UpdateInvestigate(dt); break;
                case ObsState.Persecucion: UpdateChase(dt); break;
                case ObsState.Busqueda: UpdateSearch(dt); break;
                case ObsState.Retirada: UpdateRetreat(dt); break;
            }
            RoamDirector(dt);
            UpdateAudio();
            if (body.Visible && P != null) body.Animate(curSpeed, stare, P.head.position, lunge, dt);
        }

        // ================================================================ percepción
        public bool PlayerLooksAtMe()
        {
            var g = Game.I;
            if (!body.Visible || g == null || g.cam == null) return false;
            Vector3 chest = body.ChestPos;
            Vector3 vp = g.cam.WorldToViewportPoint(chest);
            if (vp.z <= 0.2f || vp.z > 40f || vp.x < 0.04f || vp.x > 0.96f || vp.y < 0.04f || vp.y > 0.96f) return false;
            return !Physics.Linecast(g.cam.transform.position, chest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool PointVisibleToPlayer(Vector3 pos)
        {
            var g = Game.I;
            if (g == null || g.cam == null) return false;
            Vector3 c = pos + Vector3.up * 1.6f;
            Vector3 vp = g.cam.WorldToViewportPoint(c);
            if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) return false;
            return !Physics.Linecast(g.cam.transform.position, c, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool CanSeePlayer(float range)
        {
            var p = P;
            if (p == null || p.hidden || !body.Visible) return false;
            Vector3 eye = body.HeadPos;
            Vector3 target = p.head.position;
            Vector3 to = target - eye;
            float dist = to.magnitude;
            float r = range * (p.FlashOn ? 1.35f : 1f) * (p.crouching ? 0.65f : 1f);
            if (dist > r) return false;
            if (dist > 2.5f)
            {
                Vector3 f = transform.forward; f.y = 0f;
                Vector3 tf = to; tf.y = 0f;
                if (Vector3.Angle(f, tf) > fieldOfView * 0.5f) return false;
            }
            RaycastHit hit;
            if (Physics.Linecast(eye, target, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider == p.cc;
            return true;
        }

        void Perceive(float dt, float range, float mult)
        {
            var p = P;
            float d = DistToPlayer();
            bool sees = Time.time >= graceUntil && CanSeePlayer(range);
            if (sees)
            {
                lastSeenPlayer = Time.time;
                lastKnown = p.transform.position;
                if (d < closeDetectRadius) awareness = 1f;
                else awareness += dt * mult * Mathf.Lerp(2.2f, 0.45f, Mathf.Clamp01(d / range));
            }
            else awareness = Mathf.Max(0f, awareness - dt * 0.25f);

            if (p.FlashOn && !p.hidden && d < 11f && Time.time >= graceUntil && PlayerLooksAtMe())
                awareness += dt * 0.6f * mult;   // la luz de la linterna lo atrae
        }

        public void HearNoise(Vector3 pos, float radius)
        {
            if (scripted || body == null || !body.Visible) return;
            if (State != ObsState.Patrullaje && State != ObsState.Busqueda && State != ObsState.Investigacion) return;
            if (State == ObsState.Busqueda && pullSpot != null) return;
            if (Flat(transform.position, pos) > radius * hearingMultiplier) return;
            StartInvestigate(pos);
        }

        // ================================================================ movimiento
        bool SetDest(Vector3 target)
        {
            if (grid == null) return false;
            var pth = grid.FindPath(transform.position, target);
            if (pth == null || pth.Count == 0) { path = null; return false; }
            path = pth; pathIdx = 0;
            return true;
        }

        bool PathDone() { return path == null || pathIdx >= path.Count; }

        void Move(float speed, float dt)
        {
            if (PathDone()) return;
            Vector3 pos = transform.position;
            Vector3 tgt = path[pathIdx]; tgt.y = 0f;
            Vector3 d = tgt - pos; d.y = 0f;
            float dist = d.magnitude;
            float step = speed * dt;
            curSpeed = speed;
            if (dist <= step || dist < 0.05f)
            {
                transform.position = tgt;
                pathIdx++;
            }
            else
            {
                transform.position = pos + d / dist * step;
                Quaternion look = Quaternion.LookRotation(d / dist);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 300f * dt);
            }
            OpenDoorsNear();
            stepAcc += step;
            if (stepAcc > 0.95f)
            {
                stepAcc = 0f;
                Game.I.audioMgr.Play3D("step_obs", transform.position, State == ObsState.Persecucion ? 1f : 0.65f, Random.Range(0.85f, 1.05f), 22f);
            }
        }

        void OpenDoorsNear()
        {
            foreach (var d in L.doorList)
            {
                if (d == null || d.IsOpen || d.locked || d.isExit) continue;
                if (Flat(d.doorwayCenter, transform.position) < 1.8f) d.Open(transform.position, false);
            }
        }

        void Face(Vector3 target, float dt, float speed = 220f)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), speed * dt);
        }

        void LookAround(float dt)
        {
            transform.Rotate(0f, Mathf.Sin(stateTime * 1.4f) * 70f * dt, 0f);
        }

        void Place(Vector3 pos)
        {
            transform.position = new Vector3(pos.x, 0f, pos.z);
            path = null; waiting = false;
            var p = P;
            if (p != null) { Vector3 d = p.transform.position - transform.position; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); }
            body.SetVisible(true);
        }

        bool SpawnFar(float min, float max)
        {
            var p = P;
            if (p == null) return false;
            var pts = new List<Vector3>(L.patrolPoints);
            for (int i = 0; i < pts.Count; i++) { int j = Random.Range(i, pts.Count); var t = pts[i]; pts[i] = pts[j]; pts[j] = t; }
            Vector3 best = Vector3.zero; float bestD = -1f;
            Vector3 hub = new Vector3(0f, 0f, 12f);
            foreach (var c in pts)
            {
                if (!grid.IsWalkable(c)) continue;
                if (grid.FindPath(c, hub) == null) continue;   // nunca dentro de una sala cerrada con llave
                float d = Flat(c, p.transform.position);
                bool vis = PointVisibleToPlayer(c);
                if (!vis && d > bestD) { bestD = d; best = c; }
                if (d < min || d > max || vis) continue;
                Place(c);
                return true;
            }
            if (bestD > 6f) { Place(best); return true; }
            return false;
        }

        Vector3 PickPatrolTarget()
        {
            var p = P;
            if (mode == Mode.Hunt && p != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    Vector3 c = grid.RandomNear(p.transform.position, 8f);
                    if (Flat(c, p.transform.position) > 3.5f) return c;
                }
            }
            if (p != null && Random.value < 0.5f)
            {
                Vector3 best = L.patrolPoints[0]; float bd = float.MaxValue;
                foreach (var c in L.patrolPoints)
                {
                    float d = Flat(c, p.transform.position) + Random.Range(0f, 6f);
                    if (d < bd && Flat(c, transform.position) > 2f) { bd = d; best = c; }
                }
                return best;
            }
            return L.patrolPoints[Random.Range(0, L.patrolPoints.Count)];
        }

        // ================================================================ estados
        void Enter(ObsState s)
        {
            State = s; stateTime = 0f; waiting = false;
            var a = Game.I != null ? Game.I.audioMgr : null;
            if (a == null) return;
            switch (s)
            {
                case ObsState.Persecucion: a.SetMusic("music_chase"); break;
                case ObsState.Busqueda:
                case ObsState.Investigacion:
                case ObsState.Patrullaje: a.SetMusic("music_tension"); break;
                default: Game.I.RestoreAmbientMusic(); break;
            }
        }

        public void StartPatrol()
        {
            body.SetVisible(true);
            path = null;
            Enter(ObsState.Patrullaje);
        }

        void UpdatePatrol(float dt)
        {
            Perceive(dt, detectionDistance, 1f);
            if (awareness >= 1f) { StartChase(); return; }
            float d = DistToPlayer();
            if (PlayerLooksAtMe() && d > 5f)
            {
                // se queda quieto mientras lo miran
                lastWatched = Time.time;
                stare = true;
                Face(P.transform.position, dt, 90f);
                return;
            }
            if (Time.time - lastWatched < 0.4f && Time.time > stalkUntil)
            {
                // el jugador acaba de apartar la mirada: avanza rápido hacia él
                stalkUntil = Time.time + 3f;
                SetDest(grid.RandomNear(P.transform.position, 2.5f));
                waiting = false;
            }
            bool stalking = Time.time < stalkUntil;
            if (PathDone())
            {
                if (!waiting) { waiting = true; waitTimer = Random.Range(0.8f, 2.4f); }
                waitTimer -= dt;
                LookAround(dt);
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    if (!SetDest(PickPatrolTarget())) SetDest(L.patrolPoints[Random.Range(0, L.patrolPoints.Count)]);
                }
            }
            else Move(stalking ? stalkSpeed : patrolSpeed, dt);

            if (mode == Mode.Roam)
            {
                roamLeft -= dt;
                if (roamLeft <= 0f) StartRetreat();
            }
        }

        void StartChase()
        {
            awareness = 1f; chaseTime = 0f; lostTimer = 0f; repath = 0f;
            Enter(ObsState.Persecucion);
            Game.I.OnDetected();
            Game.I.audioMgr.Play3D("scream", body.HeadPos, 1f, Random.Range(0.92f, 1.05f), 40f);
        }

        void UpdateChase(float dt)
        {
            var p = P;
            chaseTime += dt;
            float d = DistToPlayer();
            bool sees = CanSeePlayer(chaseDistance) || (!p.hidden && d < 3f && CanSeePlayer(4f));
            if (sees) { lastKnown = p.transform.position; lostTimer = 0f; lastSeenPlayer = Time.time; }
            else lostTimer += dt;

            if (p.hidden)
            {
                if (Time.time - lastSeenPlayer < 1.0f && d < 9f && p.hideSpot != null) { pullSpot = p.hideSpot; StartSearch(true); return; }
                graceUntil = Time.time + 1.5f;
                StartSearch(false);
                return;
            }
            if (d < catchDistance && sees) { Catch(); return; }

            repath -= dt;
            if (repath <= 0f) { repath = 0.3f; SetDest(sees ? p.transform.position : lastKnown); }
            if (d > 1.0f) Move(chaseSpeed, dt);
            else Face(p.transform.position, dt);
            stare = sees;
            lunge = d < 3.5f;

            if (lostTimer > loseSightTime || chaseTime > maxChaseTime)
            {
                graceUntil = Time.time + graceAfterLose;
                awareness = 0f;
                StartSearch(false);
            }
        }

        void StartSearch(bool pull)
        {
            searchPts.Clear(); searchWaits.Clear(); searchIdx = 0;
            if (pull && pullSpot != null)
            {
                searchPts.Add(pullSpot.frontPos); searchWaits.Add(0f);
            }
            else
            {
                pullSpot = null;
                searchPts.Add(grid.NearestWalkable(lastKnown)); searchWaits.Add(Random.Range(1.5f, 2.5f));
                HidingSpot near = null; float nd = 7f;
                foreach (var h in L.hidingSpots)
                {
                    float hd = Flat(h.frontPos, lastKnown);
                    if (hd < nd) { nd = hd; near = h; }
                }
                if (near != null) { searchPts.Add(near.frontPos); searchWaits.Add(2.8f); }
                for (int i = 0; i < 3; i++) { searchPts.Add(grid.RandomNear(lastKnown, 6f)); searchWaits.Add(Random.Range(1.2f, 2.2f)); }
            }
            SetDest(searchPts[0]);
            Enter(ObsState.Busqueda);
        }

        void UpdateSearch(float dt)
        {
            var p = P;
            if (pullSpot != null)
            {
                if (!p.hidden || p.hideSpot != pullSpot) pullSpot = null;
                else
                {
                    Move(searchSpeed * 1.6f, dt);
                    stare = true; lunge = true;
                    if (PathDone() || Flat(transform.position, pullSpot.frontPos) < 1.0f) { Catch(); return; }
                    return;
                }
            }
            Perceive(dt, detectionDistance, 1.6f);
            if (awareness >= 1f) { StartChase(); return; }
            if (p.hidden && p.FlashOn && DistToPlayer() < 5f && p.hideSpot != null)
            {
                // ve la luz de la linterna a través de la rejilla
                pullSpot = p.hideSpot;
                SetDest(pullSpot.frontPos);
                return;
            }
            if (!PathDone()) Move(searchSpeed, dt);
            else
            {
                if (!waiting) { waiting = true; waitTimer = searchIdx < searchWaits.Count ? searchWaits[searchIdx] : 1.5f; }
                waitTimer -= dt;
                LookAround(dt);
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    searchIdx++;
                    if (searchIdx >= searchPts.Count) { EndSearch(); return; }
                    SetDest(searchPts[searchIdx]);
                }
            }
            if (stateTime > searchDuration) EndSearch();
        }

        void EndSearch()
        {
            pullSpot = null;
            if (mode == Mode.Hunt) StartPatrol();
            else StartRetreat();
        }

        void StartInvestigate(Vector3 pos)
        {
            lastKnown = pos;
            SetDest(grid.NearestWalkable(pos));
            Enter(ObsState.Investigacion);
        }

        void UpdateInvestigate(float dt)
        {
            Perceive(dt, detectionDistance, 1.3f);
            if (awareness >= 1f) { StartChase(); return; }
            if (!PathDone()) Move(searchSpeed + 0.3f, dt);
            else
            {
                if (!waiting) { waiting = true; waitTimer = 3f; }
                waitTimer -= dt;
                LookAround(dt);
                if (waitTimer <= 0f) { waiting = false; StartSearch(false); return; }
            }
            if (stateTime > 20f) StartSearch(false);
        }

        public void StartRetreat()
        {
            if (!body.Visible) { Vanish(); return; }
            var p = P;
            Vector3 best = transform.position; float bd = -1f;
            for (int i = 0; i < 8; i++)
            {
                var c = L.patrolPoints[Random.Range(0, L.patrolPoints.Count)];
                float d = p != null ? Flat(c, p.transform.position) : 0f;
                if (d > bd) { bd = d; best = c; }
            }
            SetDest(best);
            awareness = 0f;
            Enter(ObsState.Retirada);
        }

        void UpdateRetreat(float dt)
        {
            Move(patrolSpeed * 1.4f, dt);
            bool watched = PlayerLooksAtMe();
            if (!watched && (PathDone() || stateTime > 9f || DistToPlayer() > 16f)) Vanish();
            else if (stateTime > 15f) VanishWithFlicker();
        }

        // ================================================================ apariciones
        /// <summary>Aparición guionizada: se queda inmóvil mirando al jugador y desaparece.</summary>
        public bool Appear(Vector3 pos, float duration, bool vanishWhenLooked, float lookSeconds, System.Action done)
        {
            if (mode == Mode.Hunt || (State != ObsState.Inactivo && State != ObsState.Aparicion)) return false;
            Place(pos);
            appearDuration = duration; vanishOnLook = vanishWhenLooked; lookThreshold = lookSeconds;
            seenTime = 0f; stingerPlayed = false; appearDone = done;
            Enter(ObsState.Aparicion);
            return true;
        }

        void UpdateAppear(float dt)
        {
            var p = P;
            stare = true;
            Face(p.transform.position, dt, 120f);
            bool watched = PlayerLooksAtMe();
            if (watched)
            {
                seenTime += dt;
                if (!stingerPlayed && seenTime > 0.12f)
                {
                    stingerPlayed = true;
                    Game.I.audioMgr.Play2D("stinger", 0.75f);
                    Game.I.ui.Shock(0.6f);
                }
            }
            if (DistToPlayer() < 4.5f) { VanishWithFlicker(); return; }
            if (vanishOnLook && seenTime > lookThreshold) { VanishWithFlicker(); return; }
            if (stateTime > appearDuration) { if (watched) VanishWithFlicker(); else Vanish(); }
        }

        public void VanishWithFlicker()
        {
            if (Game.I != null && Game.I.scares != null)
            {
                Game.I.scares.BlackoutAround(transform.position, 0.6f);
                if (P != null) Game.I.scares.BlackoutAround(P.transform.position, 0.45f);
            }
            Vanish();
        }

        public void Vanish()
        {
            body.SetVisible(false);
            path = null;
            awareness = 0f;
            pullSpot = null;
            var cb = appearDone; appearDone = null;
            Enter(ObsState.Inactivo);
            transform.position = new Vector3(0f, 0f, 40f);
            if (mode == Mode.Roam) mode = Mode.Dormant;
            if (roamingEnabled) roamCooldown = Random.Range(roamMinCooldown, roamMaxCooldown);
            if (cb != null) cb();
        }

        // ================================================================ modos
        public void StartHunt()
        {
            mode = Mode.Hunt;
            awareness = 0f;
            if (!SpawnFar(10f, 26f)) Place(L.points["corr_w_end"]);
            StartPatrol();
        }

        public void EndHunt()
        {
            mode = Mode.Dormant;
            if (State == ObsState.Inactivo) return;
            StartRetreat();
        }

        public void EnableRoaming(bool on)
        {
            roamingEnabled = on;
            roamCooldown = Random.Range(roamMinCooldown * 0.6f, roamMaxCooldown * 0.6f);
        }

        void RoamDirector(float dt)
        {
            if (!roamingEnabled || mode == Mode.Hunt || State != ObsState.Inactivo) return;
            var g = Game.I;
            if (g.player == null || g.player.locked || g.CurrentZone == "exterior" || g.CurrentZone == "recepcion_umbral") return;
            roamCooldown -= dt;
            if (roamCooldown > 0f) return;
            mode = Mode.Roam;
            if (SpawnFar(12f, 30f)) { roamLeft = roamWindow; StartPatrol(); }
            else { mode = Mode.Dormant; roamCooldown = 10f; }
        }

        public bool IsHuntingOrChasing
        {
            get { return State == ObsState.Persecucion || State == ObsState.Busqueda || State == ObsState.Investigacion; }
        }

        public float Danger
        {
            get
            {
                if (body == null || !body.Visible) return 0f;
                float d = DistToPlayer();
                switch (State)
                {
                    case ObsState.Persecucion: return 1f;
                    case ObsState.Busqueda: return d < 14f ? 0.65f : 0.4f;
                    case ObsState.Investigacion: return 0.5f;
                    case ObsState.Patrullaje: return Mathf.Clamp01(Mathf.Max(awareness, d < 18f ? 0.25f + (18f - d) / 40f : 0.12f));
                    case ObsState.Aparicion: return 0.3f;
                    case ObsState.Retirada: return 0.15f;
                }
                return 0f;
            }
        }

        void Catch()
        {
            var g = Game.I;
            if (g == null || g.state != GState.Playing || g.cutscene) return;
            scripted = true;
            g.OnCaught();
        }

        void UpdateAudio()
        {
            if (growl == null) return;
            float v = 0f;
            if (body.Visible)
            {
                switch (State)
                {
                    case ObsState.Persecucion: v = 0.9f; break;
                    case ObsState.Busqueda: case ObsState.Investigacion: v = 0.5f; break;
                    case ObsState.Patrullaje: v = 0.35f; break;
                    case ObsState.Aparicion: v = 0.22f; break;
                    case ObsState.Retirada: v = 0.2f; break;
                }
                if (scripted) v = 0.9f;
            }
            Game.I.audioMgr.SetBase(growl, v);
            if (v > 0f && !growl.isPlaying) growl.Play();
            if (v <= 0f && growl.isPlaying) growl.Stop();
        }

        /// <summary>Desactiva por completo (cinemáticas, reinicio).</summary>
        public void ResetAll()
        {
            scripted = false;
            mode = Mode.Dormant;
            body.SetVisible(false);
            State = ObsState.Inactivo;
            path = null;
            transform.position = new Vector3(0f, 0f, 40f);
        }
    }
}

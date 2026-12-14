using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    public enum NurseState { Inactiva, Patrullaje, Observacion, Investigacion, Persecucion, Busqueda, Retirada }

    /// <summary>Tipo de aparición guionizada.</summary>
    public enum NurseAppear
    {
        /// <summary>Se queda inmóvil mirando y desaparece si la miras un rato.</summary>
        Mirada,
        /// <summary>Solo desaparece si la iluminas con la linterna (eventos concretos).</summary>
        Luz,
        /// <summary>Detrás de un cristal: desaparece al poco de ser vista.</summary>
        Cristal
    }

    /// <summary>
    /// Inteligencia artificial de LA ENFERMERA.
    /// Estados: Inactiva · Patrullaje · Observación · Investigación · Persecución · Búsqueda · Retirada.
    /// - Patrulla los pasillos tarareando una nana; imita voces de pacientes y llama al jugador por su nombre.
    /// - Al ver al jugador se queda inmóvil observándolo; si sigue viéndolo, lo persigue.
    /// - Oye pasos a la carrera, puertas, objetos que caen, sobrecargas y alarmas.
    /// - Si el jugador se esconde, registra los escondites cercanos (taquillas y bajo las camas).
    /// - Golpea las puertas con el cerrojo echado hasta que ceden.
    /// - No tiene collider: nunca empuja ni se queda pegada a la cámara; la captura se resuelve por distancia.
    /// - Se desplaza por la rejilla de navegación (A*), así que no atraviesa paredes.
    /// </summary>
    public class NurseAI : MonoBehaviour
    {
        [Header("Percepción (configurable)")]
        public float sightRange = 14f;
        public float chaseRange = 22f;
        public float fieldOfView = 120f;
        public float closeDetect = 2.6f;
        public float hearingMultiplier = 1f;

        [Header("Velocidades (m/s)")]
        public float patrolSpeed = 1.3f;
        public float investigateSpeed = 2.1f;
        public float searchSpeed = 1.8f;
        public float chaseSpeed = 4.0f;

        [Header("Persecución y búsqueda")]
        public float catchDistance = 1.25f;
        public float loseSightTime = 4.5f;
        public float maxChaseTime = 26f;
        public float searchDuration = 20f;
        public float graceAfterLose = 4f;
        public float observeTime = 2.2f;

        [Header("Rondas")]
        public float roundMinCooldown = 40f;
        public float roundMaxCooldown = 75f;
        public float roundWindow = 55f;

        public enum Mode { Dormida, Rondas, Caza, Final }
        public Mode mode = Mode.Dormida;
        public bool roundsEnabled;
        public NurseState State { get; private set; }
        public NurseBody Body { get { return body; } }
        public bool IsVisible { get { return body != null && body.Visible; } }
        public bool Appearing { get { return appearing; } }
        public float Awareness { get { return awareness; } }

        // control por cinemática
        public bool scripted;
        public float scriptSpeed;
        public bool scriptStare, scriptLunge, scriptCrouch;
        public Vector3 scriptLook;

        LevelRefs L;
        NurseBody body;
        NavGrid grid;
        List<Vector3> path;
        int pathIdx;
        float repath, curSpeed, stateTime, awareness, lostTimer, chaseTime, waitTimer, graceUntil, observeLeft;
        bool waiting, stare, lunge, crouch;
        Vector3 lastKnown;
        float lastSeenPlayer = -99f;

        // apariciones
        bool appearing;
        NurseAppear appearKind;
        float appearDuration, seenTime, lookThreshold, litTime;
        bool stingerPlayed;
        System.Action appearDone;

        // búsqueda
        readonly List<Vector3> searchPts = new List<Vector3>();
        readonly List<float> searchWaits = new List<float>();
        readonly List<HidingSpot> searchSpots = new List<HidingSpot>();
        int searchIdx;
        HidingSpot pullSpot;
        bool inspecting;

        // puertas con cerrojo
        DoorBolt banging;
        float bangTimer;

        // rondas
        float roundCooldown = 50f, roundLeft;
        float voiceCooldown = 20f;
        AudioSource hum, breath;
        float stepAcc;

        public void Setup(LevelRefs refs, NurseBody b)
        {
            L = refs; body = b; grid = refs.grid;
            var a = Game.I != null ? Game.I.audioMgr : null;
            if (a != null)
            {
                hum = a.AttachLoop(gameObject, "nurse_hum", 0f, 16f, false);
                breath = a.AttachLoop(gameObject, "nurse_breath", 0f, 7f, false);
            }
            State = NurseState.Inactiva;
            body.SetVisible(false);
        }

        PlayerController P { get { return Game.I != null ? Game.I.player : null; } }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        float DistToPlayer() { var p = P; return p == null ? 999f : Flat(transform.position, p.transform.position); }

        // ================================================================ ciclo
        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            float dt = Time.deltaTime;
            if (scripted)
            {
                body.Animate(scriptSpeed, scriptStare, scriptLook, scriptLunge, scriptCrouch, dt);
                UpdateAudio(dt);
                return;
            }
            var p = P;
            if (g.state != GState.Playing || p == null || g.cutscene)
            {
                if (body.Visible) body.Animate(0f, false, transform.position + transform.forward, false, false, dt);
                UpdateAudio(dt);
                return;
            }
            stateTime += dt;
            stare = false; lunge = false; crouch = false; curSpeed = 0f;
            switch (State)
            {
                case NurseState.Patrullaje: UpdatePatrol(dt); break;
                case NurseState.Observacion: if (appearing) UpdateAppear(dt); else UpdateObserve(dt); break;
                case NurseState.Investigacion: UpdateInvestigate(dt); break;
                case NurseState.Persecucion: UpdateChase(dt); break;
                case NurseState.Busqueda: UpdateSearch(dt); break;
                case NurseState.Retirada: UpdateRetreat(dt); break;
            }
            RoundDirector(dt);
            UpdateAudio(dt);
            if (body.Visible && P != null) body.Animate(curSpeed, stare, P.head.position, lunge, crouch, dt);
        }

        // ================================================================ percepción
        public bool PlayerLooksAtMe()
        {
            var g = Game.I;
            if (!body.Visible || g == null || g.cam == null) return false;
            Vector3 chest = body.ChestPos;
            Vector3 vp = g.cam.WorldToViewportPoint(chest);
            if (vp.z <= 0.2f || vp.z > 40f || vp.x < 0.06f || vp.x > 0.94f || vp.y < 0.04f || vp.y > 0.96f) return false;
            return !Physics.Linecast(g.cam.transform.position, chest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>El jugador la está iluminando con la linterna (centro del haz).</summary>
        public bool PlayerLightsMe()
        {
            var p = P;
            var g = Game.I;
            if (p == null || g == null || !p.FlashOn || p.hidden || !body.Visible) return false;
            Vector3 chest = body.ChestPos;
            Vector3 to = chest - g.cam.transform.position;
            if (to.magnitude > 13f) return false;
            if (Vector3.Angle(g.cam.transform.forward, to) > 20f) return false;
            return !Physics.Linecast(g.cam.transform.position, chest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool PointVisibleToPlayer(Vector3 pos)
        {
            var g = Game.I;
            if (g == null || g.cam == null) return false;
            Vector3 c = pos + Vector3.up * 1.4f;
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
            if (dist > 2.2f)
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

        bool Perceive(float dt, float range, float mult)
        {
            var p = P;
            float d = DistToPlayer();
            bool sees = Time.time >= graceUntil && CanSeePlayer(range);
            if (sees)
            {
                lastSeenPlayer = Time.time;
                lastKnown = p.transform.position;
                if (d < closeDetect) awareness = 1f;
                else awareness += dt * mult * Mathf.Lerp(2.0f, 0.4f, Mathf.Clamp01(d / range)) * (p.IsRunning ? 1.6f : 1f);
            }
            else awareness = Mathf.Max(0f, awareness - dt * 0.22f);
            if (Time.time >= graceUntil && PlayerLightsMe()) awareness += dt * 0.7f * mult;   // la luz la llama
            return sees;
        }

        public void HearNoise(Vector3 pos, float radius)
        {
            if (scripted || body == null || !body.Visible || appearing) return;
            if (State == NurseState.Persecucion || State == NurseState.Retirada || State == NurseState.Inactiva) return;
            if (State == NurseState.Busqueda && pullSpot != null) return;
            if (Flat(transform.position, pos) > radius * hearingMultiplier) return;
            if (State == NurseState.Observacion && radius >= 10f && Flat(pos, lastKnown) < 3f) { StartChase(); return; }
            StartInvestigate(pos);
        }

        /// <summary>Un ruido fuerte provocado por otra cosa (el paciente 017) la distrae aunque esté persiguiendo.</summary>
        public void Distract(Vector3 pos)
        {
            if (scripted || !body.Visible || appearing) return;
            graceUntil = Time.time + 2.5f;
            awareness = 0f;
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
            if (dist <= step || dist < 0.05f) { transform.position = tgt; pathIdx++; }
            else
            {
                transform.position = pos + d / dist * step;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d / dist), 320f * dt);
            }
            OpenDoorsNear();
            stepAcc += step;
            if (stepAcc > 0.78f)
            {
                stepAcc = 0f;
                Game.I.audioMgr.Play3D("nurse_step", transform.position + Vector3.up * 0.05f, State == NurseState.Persecucion ? 0.95f : 0.6f, Random.Range(0.9f, 1.08f), 20f);
            }
        }

        void OpenDoorsNear()
        {
            foreach (var d in L.doorList)
            {
                if (d == null || d.IsOpen || d.locked || d.isExit) continue;
                if (Flat(d.doorwayCenter, transform.position) < 1.7f) d.Open(transform.position, false);
            }
        }

        void Face(Vector3 target, float dt, float speed = 220f)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), speed * dt);
        }

        void LookAround(float dt) { transform.Rotate(0f, Mathf.Sin(stateTime * 1.2f) * 65f * dt, 0f); }

        void Place(Vector3 pos)
        {
            transform.position = new Vector3(pos.x, 0f, pos.z);
            path = null; waiting = false; banging = null; inspecting = false;
            var p = P;
            if (p != null) { Vector3 d = p.transform.position - transform.position; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); }
            body.SetVisible(true);
        }

        Vector3 Hub { get { Vector3 h; return L.points.TryGetValue("nurse_hub", out h) ? h : Vector3.zero; } }

        bool SpawnFar(float min, float max)
        {
            var p = P;
            if (p == null) return false;
            var pts = new List<Vector3>(L.patrolPoints);
            for (int i = 0; i < pts.Count; i++) { int j = Random.Range(i, pts.Count); var t = pts[i]; pts[i] = pts[j]; pts[j] = t; }
            Vector3 best = Vector3.zero; float bestD = -1f;
            foreach (var c in pts)
            {
                if (!grid.IsWalkable(c)) continue;
                if (grid.FindPath(c, p.transform.position) == null) continue;   // debe poder llegar hasta el jugador
                float d = Flat(c, p.transform.position);
                bool vis = PointVisibleToPlayer(c);
                if (!vis && d > bestD && d <= max + 8f) { bestD = d; best = c; }
                if (d < min || d > max || vis) continue;
                Place(c);
                return true;
            }
            if (bestD > 7f) { Place(best); return true; }
            return false;
        }

        Vector3 PickPatrolTarget()
        {
            var p = P;
            if ((mode == Mode.Caza || mode == Mode.Final) && p != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    Vector3 c = grid.RandomNear(p.transform.position, 7f);
                    if (Flat(c, p.transform.position) > 3f) return c;
                }
            }
            if (p != null && Random.value < 0.55f)
            {
                Vector3 best = L.patrolPoints[0]; float bd = float.MaxValue;
                foreach (var c in L.patrolPoints)
                {
                    float d = Flat(c, p.transform.position) + Random.Range(0f, 7f);
                    if (d < bd && Flat(c, transform.position) > 2.5f) { bd = d; best = c; }
                }
                return best;
            }
            return L.patrolPoints[Random.Range(0, L.patrolPoints.Count)];
        }

        /// <summary>Si el objetivo está detrás de una puerta con cerrojo, devuelve ese cerrojo.</summary>
        DoorBolt BoltProtecting(Vector3 target)
        {
            var r = L as LevelRefsCh2;
            if (r == null) return null;
            foreach (var b in r.bolts)
                if (b != null && b.bolted && b.room.Contains(new Vector3(target.x, b.room.center.y, target.z))) return b;
            return null;
        }

        /// <summary>Intenta ir hacia el objetivo; si un cerrojo lo impide, va a golpear esa puerta.</summary>
        bool GoTowards(Vector3 target)
        {
            if (SetDest(target)) { if (banging != null && !banging.bolted) banging = null; return true; }
            var b = BoltProtecting(target);
            if (b != null)
            {
                banging = b;
                SetDest(b.outsidePoint);
                return true;
            }
            return false;
        }

        bool UpdateBanging(float dt)
        {
            if (banging == null) return false;
            if (!banging.bolted) { banging = null; repath = 0f; return false; }
            if (!PathDone() && Flat(transform.position, banging.outsidePoint) > 0.5f) { Move(State == NurseState.Persecucion ? chaseSpeed * 0.9f : investigateSpeed, dt); return true; }
            Face(banging.door.doorwayCenter, dt);
            lunge = true;
            bangTimer -= dt;
            if (bangTimer <= 0f)
            {
                bangTimer = 0.95f;
                Game.I.audioMgr.Play3D("door_bang", banging.door.doorwayCenter + Vector3.up * 1.2f, 1f, Random.Range(0.92f, 1.05f), 26f);
                if (banging.PlayerInside) Game.I.ui.Shock(0.25f);
            }
            banging.Damage(dt, transform.position);
            return true;
        }

        // ================================================================ estados
        void Enter(NurseState s)
        {
            State = s; stateTime = 0f; waiting = false; inspecting = false;
            var g = Game.I;
            if (g == null || g.audioMgr == null) return;
            switch (s)
            {
                case NurseState.Persecucion: g.audioMgr.SetMusic("music_chase2"); break;
                case NurseState.Busqueda:
                case NurseState.Investigacion:
                case NurseState.Patrullaje: g.audioMgr.SetMusic("music_tension2"); break;
                case NurseState.Observacion: if (!appearing) g.audioMgr.SetMusic("music_tension2"); break;
                default: g.RestoreAmbientMusic(); break;
            }
        }

        public void StartPatrol()
        {
            body.SetVisible(true);
            appearing = false;
            path = null;
            Enter(NurseState.Patrullaje);
        }

        void UpdatePatrol(float dt)
        {
            bool sees = Perceive(dt, sightRange, 1f);
            if (awareness >= 1f) { StartChase(); return; }
            if (sees && awareness >= 0.3f) { StartObserve(); return; }
            if (PathDone())
            {
                if (!waiting) { waiting = true; waitTimer = Random.Range(0.8f, 2.6f); }
                waitTimer -= dt;
                LookAround(dt);
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    if (!SetDest(PickPatrolTarget())) SetDest(L.patrolPoints[Random.Range(0, L.patrolPoints.Count)]);
                }
            }
            else Move(mode == Mode.Caza ? patrolSpeed * 1.35f : patrolSpeed, dt);

            voiceCooldown -= dt;
            if (voiceCooldown <= 0f) { voiceCooldown = Random.Range(22f, 40f); MimicVoice(); }

            if (mode == Mode.Rondas)
            {
                roundLeft -= dt;
                if (roundLeft <= 0f) StartRetreat();
            }
        }

        /// <summary>Imita la voz de un paciente o llama al jugador por su nombre.</summary>
        public void MimicVoice()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            int k = Random.Range(0, 3);
            g.audioMgr.Play3D("nurse_voice" + k, body.HeadPos, 0.9f, Random.Range(0.95f, 1.05f), 30f);
            if (DistToPlayer() < 26f)
            {
                string[] lines = { "Una voz de mujer: «¿Hola...? ¿Hay alguien despierto?»", "Una niña llora: «...ayúdame... no me deja dormir...»", "Alguien pronuncia tu nombre. Es una voz que conoces." };
                g.ui.Subtitle("", lines[k], 3.2f);
            }
            var s = g.story as StoryFlowCh2;
            if (s != null) s.OnNurseVoice(k);
        }

        void StartObserve()
        {
            appearing = false;
            observeLeft = observeTime + Random.Range(-0.4f, 0.8f);
            lostTimer = 0f;
            path = null;
            Enter(NurseState.Observacion);
            Game.I.OnNurseDetected();
            if (Random.value < 0.45f) MimicVoice();
        }

        void UpdateObserve(float dt)
        {
            var p = P;
            stare = true;
            Face(p.transform.position, dt, 140f);
            bool sees = Perceive(dt, chaseRange, 1.3f);
            float d = DistToPlayer();
            if (sees) { lostTimer = 0f; observeLeft -= dt; }
            else lostTimer += dt;
            if (awareness >= 1f || d < closeDetect || (sees && p.IsRunning && d < 9f) || (sees && observeLeft <= 0f)) { StartChase(); return; }
            if (lostTimer > 1.4f) { StartInvestigate(lastKnown); return; }
            if (stateTime > 9f) StartInvestigate(lastKnown);
        }

        void StartChase()
        {
            appearing = false;
            awareness = 1f; chaseTime = 0f; lostTimer = 0f; repath = 0f; banging = null;
            if (State != NurseState.Observacion) Game.I.OnNurseDetected();
            Enter(NurseState.Persecucion);
            Game.I.OnNurseChase();
            Game.I.audioMgr.Play3D("nurse_scream", body.HeadPos, 1f, Random.Range(0.93f, 1.05f), 40f);
        }

        void UpdateChase(float dt)
        {
            var p = P;
            chaseTime += dt;
            float d = DistToPlayer();
            bool sees = CanSeePlayer(chaseRange) || (!p.hidden && d < 3f && CanSeePlayer(4f));
            if (sees) { lastKnown = p.transform.position; lostTimer = 0f; lastSeenPlayer = Time.time; }
            else lostTimer += dt;

            if (p.hidden)
            {
                if (Time.time - lastSeenPlayer < 1.0f && d < 8f && p.hideSpot != null) { pullSpot = p.hideSpot; StartSearch(true); return; }
                graceUntil = Time.time + 1.5f;
                StartSearch(false);
                return;
            }
            if (d < catchDistance && sees) { Catch(); return; }

            if (UpdateBanging(dt))
            {
                if (lostTimer > loseSightTime * 2f) { banging = null; StartSearch(false); }
                return;
            }

            repath -= dt;
            if (repath <= 0f) { repath = 0.3f; if (!GoTowards(sees ? p.transform.position : lastKnown)) path = null; }
            if (d > 1.0f) Move(chaseSpeed, dt);
            else Face(p.transform.position, dt);
            stare = sees;
            lunge = d < 4f;

            if (mode != Mode.Final && (lostTimer > loseSightTime || chaseTime > maxChaseTime))
            {
                graceUntil = Time.time + graceAfterLose;
                awareness = 0f;
                StartSearch(false);
            }
        }

        void StartSearch(bool pull)
        {
            searchPts.Clear(); searchWaits.Clear(); searchSpots.Clear(); searchIdx = 0;
            banging = null;
            if (pull && pullSpot != null)
            {
                searchPts.Add(pullSpot.frontPos); searchWaits.Add(0f); searchSpots.Add(pullSpot);
            }
            else
            {
                pullSpot = null;
                searchPts.Add(grid.NearestWalkable(lastKnown)); searchWaits.Add(Random.Range(1.5f, 2.5f)); searchSpots.Add(null);
                // registra los escondites más cercanos al último punto conocido
                var near = new List<HidingSpot>();
                foreach (var h in L.hidingSpots) if (h != null && Flat(h.frontPos, lastKnown) < 9f) near.Add(h);
                near.Sort((a, b) => Flat(a.frontPos, lastKnown).CompareTo(Flat(b.frontPos, lastKnown)));
                for (int i = 0; i < near.Count && i < 3; i++) { searchPts.Add(near[i].frontPos); searchWaits.Add(2.6f); searchSpots.Add(near[i]); }
                for (int i = 0; i < 2; i++) { searchPts.Add(grid.RandomNear(lastKnown, 6f)); searchWaits.Add(Random.Range(1.2f, 2.2f)); searchSpots.Add(null); }
            }
            if (!GoTowards(searchPts[0])) path = null;
            Enter(NurseState.Busqueda);
        }

        void UpdateSearch(float dt)
        {
            var p = P;
            if (pullSpot != null)
            {
                if (!p.hidden || p.hideSpot != pullSpot) pullSpot = null;
                else
                {
                    if (UpdateBanging(dt)) return;
                    if (Flat(transform.position, pullSpot.frontPos) < 1.05f) { Catch(); return; }
                    if (PathDone() && (!GoTowards(pullSpot.frontPos) || PathDone()))
                    {
                        pullSpot = null;   // no puede llegar hasta el escondite: sigue buscando
                    }
                    else
                    {
                        Move(searchSpeed * 1.7f, dt);
                        stare = true; lunge = true;
                        return;
                    }
                }
            }
            if (Perceive(dt, sightRange, 1.6f) && awareness >= 0.6f) { StartChase(); return; }
            if (awareness >= 1f) { StartChase(); return; }
            if (p.hidden && p.FlashOn && DistToPlayer() < 5f && p.hideSpot != null)
            {
                // ve la luz de la linterna a través de la rejilla o bajo la cama
                pullSpot = p.hideSpot;
                GoTowards(pullSpot.frontPos);
                return;
            }
            if (UpdateBanging(dt)) return;
            if (!PathDone()) Move(searchSpeed, dt);
            else
            {
                var spot = searchIdx < searchSpots.Count ? searchSpots[searchIdx] : null;
                if (!waiting)
                {
                    waiting = true;
                    waitTimer = searchIdx < searchWaits.Count ? searchWaits[searchIdx] : 1.5f;
                    inspecting = spot != null;
                    if (spot != null)
                    {
                        Game.I.audioMgr.Play3D(spot.underBed ? "bed_screech" : "door_open", spot.transform.position + Vector3.up, spot.underBed ? 0.35f : 0.6f, spot.underBed ? 1.4f : 1.3f, 14f);
                        if (p.hidden && p.hideSpot == spot) Game.I.ui.Warn("ESTÁ REGISTRANDO TU ESCONDITE · NO TE MUEVAS");
                    }
                }
                waitTimer -= dt;
                if (spot != null)
                {
                    Face(spot.transform.position, dt, 160f);
                    crouch = spot.underBed;
                    stare = true;
                    if (p.hidden && p.hideSpot == spot && waitTimer <= 0.6f && inspecting)
                    {
                        inspecting = false;
                        // probabilidad de descubrirlo: linterna, respiración agitada, si acaba de verlo esconderse
                        float chance = 0.18f + (p.FlashOn ? 0.55f : 0f) + (p.stamina < 40f ? 0.22f : 0f) + (Time.time - lastSeenPlayer < 4f ? 0.25f : 0f);
                        if (Random.value < chance) { pullSpot = spot; Catch(); return; }
                    }
                }
                else LookAround(dt);
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    searchIdx++;
                    if (searchIdx >= searchPts.Count) { EndSearch(); return; }
                    if (!GoTowards(searchPts[searchIdx])) path = null;
                }
            }
            if (stateTime > searchDuration) EndSearch();
        }

        void EndSearch()
        {
            pullSpot = null; banging = null;
            if (mode == Mode.Caza || mode == Mode.Final) StartPatrol();
            else if (mode == Mode.Rondas && roundLeft > 10f) StartPatrol();
            else StartRetreat();
        }

        void StartInvestigate(Vector3 pos)
        {
            appearing = false;
            lastKnown = pos;
            if (!GoTowards(grid.NearestWalkable(pos))) path = null;
            Enter(NurseState.Investigacion);
        }

        void UpdateInvestigate(float dt)
        {
            bool sees = Perceive(dt, sightRange, 1.3f);
            if (awareness >= 1f) { StartChase(); return; }
            if (sees && awareness >= 0.3f) { StartObserve(); return; }
            if (UpdateBanging(dt)) return;
            if (!PathDone()) Move(investigateSpeed, dt);
            else
            {
                if (!waiting) { waiting = true; waitTimer = 3f; }
                waitTimer -= dt;
                LookAround(dt);
                if (waitTimer <= 0f) { waiting = false; StartSearch(false); return; }
            }
            if (stateTime > 22f) StartSearch(false);
        }

        public void StartRetreat()
        {
            appearing = false;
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
            Enter(NurseState.Retirada);
        }

        void UpdateRetreat(float dt)
        {
            Move(patrolSpeed * 1.3f, dt);
            bool watched = PlayerLooksAtMe();
            if (!watched && (PathDone() || stateTime > 9f || DistToPlayer() > 16f)) Vanish();
            else if (stateTime > 15f) VanishWithFlicker();
        }

        // ================================================================ apariciones guionizadas
        public bool Appear(Vector3 pos, float yaw, float duration, NurseAppear kind, float lookSeconds, System.Action done)
        {
            if (scripted || mode == Mode.Caza || mode == Mode.Final) return false;
            if (State != NurseState.Inactiva && !appearing) return false;
            Place(pos);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            appearing = true;
            appearKind = kind; appearDuration = duration; lookThreshold = lookSeconds;
            seenTime = 0f; litTime = 0f; stingerPlayed = false; appearDone = done;
            Enter(NurseState.Observacion);
            return true;
        }

        void UpdateAppear(float dt)
        {
            var p = P;
            stare = true;
            Face(p.transform.position, dt, 90f);
            bool watched = PlayerLooksAtMe();
            if (watched)
            {
                seenTime += dt;
                if (!stingerPlayed && seenTime > 0.12f)
                {
                    stingerPlayed = true;
                    Game.I.audioMgr.Play2D("stinger2", 0.75f);
                    Game.I.ui.Shock(0.55f);
                }
            }
            if (PlayerLightsMe()) litTime += dt;
            float d = DistToPlayer();
            switch (appearKind)
            {
                case NurseAppear.Luz:
                    if (litTime > 1.1f) { Game.I.audioMgr.Play3D("nurse_scream", body.HeadPos, 0.7f, 1.25f, 25f); VanishWithFlicker(); return; }
                    if (d < 3.2f) { VanishWithFlicker(); return; }
                    break;
                case NurseAppear.Cristal:
                    if (seenTime > lookThreshold) { VanishWithFlicker(); return; }
                    break;
                default:
                    if (d < 4.5f || seenTime > lookThreshold) { VanishWithFlicker(); return; }
                    break;
            }
            if (stateTime > appearDuration) { if (watched) VanishWithFlicker(); else Vanish(); }
        }

        public void VanishWithFlicker()
        {
            var s = Game.I != null ? Game.I.story as StoryFlowCh2 : null;
            if (s != null)
            {
                s.BlackoutAround(transform.position, 0.6f);
                if (P != null) s.BlackoutAround(P.transform.position, 0.45f);
            }
            Vanish();
        }

        public void Vanish()
        {
            body.SetVisible(false);
            path = null;
            awareness = 0f;
            pullSpot = null; banging = null;
            appearing = false;
            var cb = appearDone; appearDone = null;
            Enter(NurseState.Inactiva);
            transform.position = new Vector3(0f, 0f, -100f);
            if (mode == Mode.Rondas) mode = Mode.Dormida;
            if (roundsEnabled) roundCooldown = Random.Range(roundMinCooldown, roundMaxCooldown);
            if (cb != null) cb();
        }

        // ================================================================ modos
        public void EnableRounds(bool on, float firstDelay = -1f)
        {
            roundsEnabled = on;
            roundCooldown = firstDelay >= 0f ? firstDelay : Random.Range(roundMinCooldown * 0.6f, roundMaxCooldown * 0.6f);
        }

        void RoundDirector(float dt)
        {
            if (!roundsEnabled || mode != Mode.Dormida || State != NurseState.Inactiva) return;
            var g = Game.I;
            if (g.player == null || g.player.locked || g.CurrentZone == "exterior") return;
            roundCooldown -= dt;
            if (roundCooldown > 0f) return;
            mode = Mode.Rondas;
            if (SpawnFar(12f, 28f)) { roundLeft = roundWindow + Random.Range(-10f, 10f); StartPatrol(); voiceCooldown = Random.Range(4f, 10f); }
            else { mode = Mode.Dormida; roundCooldown = 8f; }
        }

        /// <summary>Caza: busca activamente al jugador durante el encuentro.</summary>
        public void StartHunt()
        {
            if (appearing) Vanish();
            mode = Mode.Caza;
            awareness = 0f;
            Vector3 fb;
            if (!SpawnFar(9f, 22f) && L.points.TryGetValue("nurse_fallback", out fb)) Place(fb);
            StartPatrol();
            voiceCooldown = 3f;
        }

        public void EndHunt()
        {
            mode = Mode.Dormida;
            if (State == NurseState.Inactiva) return;
            if (State == NurseState.Persecucion) return;   // termina su persecución y luego se retira
            StartRetreat();
        }

        /// <summary>Persecución final: aparece en un punto y persigue sin rendirse.</summary>
        public void FinalChase(Vector3 from)
        {
            scripted = false;
            appearing = false;
            mode = Mode.Final;
            Place(from);
            graceUntil = 0f;
            lastKnown = P != null ? P.transform.position : from;
            StartChase();
        }

        public bool IsBusy
        {
            get { return State == NurseState.Persecucion || State == NurseState.Busqueda || State == NurseState.Investigacion || (State == NurseState.Observacion && !appearing); }
        }

        public bool BlocksSave { get { return IsBusy || mode == Mode.Caza || mode == Mode.Final; } }

        public float Danger
        {
            get
            {
                if (body == null || !body.Visible) return 0f;
                float d = DistToPlayer();
                switch (State)
                {
                    case NurseState.Persecucion: return 1f;
                    case NurseState.Busqueda: return d < 14f ? 0.7f : 0.4f;
                    case NurseState.Investigacion: return 0.5f;
                    case NurseState.Observacion: return appearing ? 0.3f : 0.75f;
                    case NurseState.Patrullaje: return Mathf.Clamp01(Mathf.Max(awareness, d < 18f ? 0.25f + (18f - d) / 40f : 0.12f));
                    case NurseState.Retirada: return 0.15f;
                }
                return 0f;
            }
        }

        public string StatusLabel
        {
            get
            {
                if (body == null || !body.Visible) return null;
                switch (State)
                {
                    case NurseState.Persecucion: return banging != null ? "GOLPEA LA PUERTA" : "TE PERSIGUE";
                    case NurseState.Busqueda: return DistToPlayer() < 14f ? "TE ESTÁ BUSCANDO" : null;
                    case NurseState.Investigacion: return "HA OÍDO ALGO";
                    case NurseState.Observacion: return appearing ? null : "TE ESTÁ OBSERVANDO";
                }
                return null;
            }
        }

        void Catch()
        {
            var g = Game.I;
            if (g == null || g.state != GState.Playing || g.cutscene) return;
            scripted = true;
            g.OnCaught();
        }

        void UpdateAudio(float dt)
        {
            var a = Game.I.audioMgr;
            float hv = 0f, bv = 0f;
            if (body.Visible)
            {
                if (State == NurseState.Patrullaje || (State == NurseState.Busqueda && Mathf.Repeat(stateTime, 12f) < 6f)) hv = 0.45f;
                if (State == NurseState.Observacion && appearing) hv = 0.25f;
                bv = State == NurseState.Persecucion || scripted ? 0.9f : 0.55f;
            }
            if (hum != null)
            {
                a.SetBase(hum, hv);
                if (hv > 0f && !hum.isPlaying) hum.Play();
                if (hv <= 0f && hum.isPlaying) hum.Stop();
            }
            if (breath != null)
            {
                a.SetBase(breath, bv);
                if (bv > 0f && !breath.isPlaying) breath.Play();
                if (bv <= 0f && breath.isPlaying) breath.Stop();
            }
        }

        public void ResetAll()
        {
            scripted = false;
            appearing = false;
            mode = Mode.Dormida;
            body.SetVisible(false);
            State = NurseState.Inactiva;
            path = null; banging = null; pullSpot = null;
            transform.position = new Vector3(0f, 0f, -100f);
        }
    }
}

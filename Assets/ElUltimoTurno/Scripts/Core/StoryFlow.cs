using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Progresión del Capítulo 1: objetivos, evidencias, encuentro con El Observador y eventos guionizados.
    /// Índices de objetivos: 0 Ingresar · 1 Recepción · 2 Registro · 3 Cajón · 4 Llave archivo · 5 Grabación ·
    /// 6 Expediente · 7 Sobrevivir · 8 Código · 9 Escapar.
    /// </summary>
    public class StoryFlow : IStory
    {
        readonly Game g;
        LevelRefs L { get { return g.level; } }

        public bool EncounterActive { get; set; }
        public string EncounterLabel { get { return "SOBREVIVE"; } }
        float encounterTime;
        bool encounterQueued;
        float queuedDelay;
        bool nurseFallQueued;
        float nurseFallDelay;
        float phoneTimer = -1f;
        readonly List<LightFlicker> brokenByEncounter = new List<LightFlicker>();

        public const float EncounterDuration = 60f;
        public float EncounterRemaining { get { return EncounterActive ? Mathf.Max(0f, EncounterDuration - encounterTime) : 0f; } }

        public StoryFlow(Game game) { g = game; }

        public void Reset()
        {
            EncounterActive = false; encounterTime = 0f; encounterQueued = false; nurseFallQueued = false;
            phoneTimer = -1f; brokenByEncounter.Clear();
        }

        public void NewGame()
        {
            g.inv.Clear();
            g.inv.Add("linterna");
            g.mission.Reset();
            Reset();
        }

        /// <summary>Reconstruye los acontecimientos de una partida cargada.</summary>
        public void ApplyLoaded()
        {
            if (g.HasFlag("evt:entered")) { L.entrance.SetOpenInstant(0f); L.entrance.locked = true; L.entrance.jammed = true; }
            if (g.HasFlag("evt:nurse_fall") && L.nurseTray != null) L.nurseTray.SetFallenInstant();
            if (g.HasFlag("evt:archive_fall") && L.archiveBox != null) L.archiveBox.SetFallenInstant();
            if (g.HasFlag("evt:phone_done") && L.phone != null) L.phone.answered = true;
            if (g.HasFlag("evt:tape") && !g.HasFlag("evt:nurse_fall")) { nurseFallQueued = true; nurseFallDelay = 6f; }
            if (g.HasFlag("evt:encounter_done")) g.observer.EnableRoaming(true);
            else if (g.HasFlag("evt:encounter_pending")) { encounterQueued = true; queuedDelay = 3f; }
            else if (g.mission.done[1] && !g.HasFlag("evt:phone_started")) phoneTimer = 25f;
        }

        public void Tick(float dt)
        {
            if (encounterQueued && g.overlay == Overlay.None && !g.cutscene)
            {
                queuedDelay -= dt;
                if (queuedDelay <= 0f) { encounterQueued = false; StartEncounter(); }
            }
            if (nurseFallQueued && g.overlay == Overlay.None && !g.cutscene)
            {
                nurseFallDelay -= dt;
                if (nurseFallDelay <= 0f)
                {
                    nurseFallQueued = false;
                    g.SetFlag("evt:nurse_fall");
                    L.nurseTray.Fall();
                    if (g.CurrentZone == "enfermeria") g.ui.Shock(0.35f);
                }
            }
            if (EncounterActive)
            {
                encounterTime += dt;
                var o = g.observer;
                bool busy = o.State == ObsState.Persecucion || o.State == ObsState.Busqueda;
                if (encounterTime >= EncounterDuration && (!busy || encounterTime > EncounterDuration + 35f)) EndEncounter();
            }
            if (phoneTimer > 0f)
            {
                phoneTimer -= dt;
                if (phoneTimer <= 0f) TriggerPhone();
            }
        }

        // ================================================================ zonas
        public void OnZoneEnter(string zone)
        {
            switch (zone)
            {
                case "recepcion":
                    if (!g.HasFlag("evt:entered"))
                    {
                        g.SetFlag("evt:entered");
                        g.mission.Complete(0);
                        g.StartCoroutine(EntranceSlam());
                    }
                    break;
                case "sala_espera":
                    if (!g.HasFlag("evt:waiting") && !EncounterActive && g.observer.mode == ObserverAI.Mode.Dormant)
                    {
                        g.SetFlag("evt:waiting");
                        L.tv.SetOn(true);
                        g.observer.Appear(L.points["appear_waiting"], 9f, true, 1.1f, () => g.ui.Toast("¿Había alguien junto al televisor?"));
                    }
                    break;
                case "pasillo":
                    if (g.mission.done[1] && !g.HasFlag("evt:phone_started")) TriggerPhone();
                    if (g.mission.done[4] && !g.HasFlag("evt:corridor_app") && !g.HasFlag("evt:encounter_started") && g.observer.State == ObsState.Inactivo)
                    {
                        g.SetFlag("evt:corridor_app");
                        Vector3 a = L.points["corr_w_end"], b = L.points["corr_e_end"];
                        Vector3 p = g.player.transform.position;
                        Vector3 far = Vector3.Distance(a, p) > Vector3.Distance(b, p) ? a : b;
                        g.observer.Appear(far, 7f, true, 0.9f, null);
                    }
                    break;
                case "archivo":
                    if (!g.HasFlag("evt:archive_fall"))
                    {
                        g.SetFlag("evt:archive_fall");
                        g.StartCoroutine(ArchiveScare());
                    }
                    break;
                case "hab017":
                    if (!g.HasFlag("evt:room017"))
                    {
                        g.SetFlag("evt:room017");
                        g.audioMgr.Play3D("whisper1", g.player.transform.position + g.player.transform.forward * 3f + Vector3.up, 0.8f, 0.9f, 10f);
                        g.ui.Subtitle("", "«...ya viene...»", 3f);
                        g.ui.Toast("Las paredes están cubiertas de mensajes.");
                    }
                    break;
                case "salida":
                    if (!g.HasFlag("evt:exit_seen"))
                    {
                        g.SetFlag("evt:exit_seen");
                        g.ui.Toast("La puerta principal del pabellón. Un panel de código controla el bloqueo.");
                    }
                    break;
            }
        }

        IEnumerator EntranceSlam()
        {
            yield return new WaitForSeconds(0.6f);
            var d = L.entrance;
            if (d.IsOpen) d.Slam();
            else g.audioMgr.Play3D("door_slam", d.transform.position, 1f, 1f, 30f);
            d.locked = true; d.jammed = true;
            if (L.zoneLights.ContainsKey("recepcion")) foreach (var l in L.zoneLights["recepcion"]) l.Burst(1.6f);
            g.ui.Shock(0.45f);
            g.ui.Toast("La puerta se ha cerrado a tu espalda.");
            phoneTimer = 45f;
            g.RequestSave();
        }

        IEnumerator ArchiveScare()
        {
            yield return new WaitForSeconds(1.2f);
            L.archiveBox.Fall();
            yield return new WaitForSeconds(1.5f);
            var p = g.player;
            if (p != null) g.audioMgr.Play3D("knock", p.transform.position - p.transform.forward * 2.5f + Vector3.up * 1.2f, 0.9f, 1f, 12f);
        }

        void TriggerPhone()
        {
            if (g.HasFlag("evt:phone_started") || L.phone == null) return;
            g.SetFlag("evt:phone_started");
            phoneTimer = -1f;
            L.phone.StartRinging(40f);
            g.ui.Toast("El teléfono de recepción está sonando.");
        }

        // ================================================================ objetos
        public void OnPicked(string itemId)
        {
            var m = g.mission;
            switch (itemId)
            {
                case "ev_foto":
                    m.AddDoc("ev_foto");
                    CheckReception();
                    break;
                case "llave_recepcion":
                    g.ui.Toast("La etiqueta dice: «HAB. 017 – PABELLÓN B».");
                    CheckReception();
                    break;
                case "ev_registro":
                    m.AddDoc("ev_registro");
                    m.Complete(2);
                    CheckReception();
                    g.RequestSave();
                    break;
                case "ev_nota":
                    m.AddDoc("ev_nota");
                    g.RequestSave();
                    break;
                case "llave_archivo":
                    m.Complete(3);
                    m.Complete(4);
                    g.RequestSave();
                    break;
                case "grabadora":
                    m.AddDoc("ev_grabacion");
                    m.Complete(5);
                    g.SetFlag("evt:tape");
                    nurseFallQueued = true; nurseFallDelay = 2.5f;
                    g.RequestSave();
                    break;
                case "ev_expediente":
                    m.AddDoc("ev_expediente");
                    m.Complete(6);
                    g.SetFlag("evt:encounter_pending");
                    g.RequestSave();
                    encounterQueued = true; queuedDelay = 1.4f;
                    break;
                case "doc_clasificado":
                    m.AddDoc("doc_clasificado");
                    m.Complete(8);
                    g.RequestSave();
                    break;
                case "pilas":
                    g.ui.Toast("Pilas: úsalas desde el inventario (I). Si la batería se agota, se cambian solas.");
                    break;
            }
        }

        void CheckReception()
        {
            if (g.mission.done[1]) return;
            bool key = g.inv.Has("llave_recepcion") || g.HasFlag("unlocked:door_017");
            if (g.mission.HasDoc("ev_foto") && key)
            {
                g.mission.Complete(1);
                g.RequestSave();
                if (!g.HasFlag("evt:phone_started")) phoneTimer = 12f;
            }
        }

        public void OnDocRead(string docId)
        {
            g.mission.AddDoc(docId);
        }

        public void OnPuzzleSolved(string id)
        {
            if (id == "drw_doctor")
            {
                g.mission.Complete(3);
                g.ui.Toast("El candado se abre. Dentro hay una llave de latón.");
                g.RequestSave();
            }
        }

        public void OnPuzzleFailed(string id) { }

        public void OnDoorUnlocked(string id)
        {
            if (id == "door_017") g.ui.Toast("La cerradura de la habitación 017 cede con un chasquido.");
            if (id == "door_archive") g.ui.Toast("El archivo está abierto.");
            g.RequestSave();
        }

        public void OnPhoneAnswered()
        {
            g.SetFlag("evt:phone_done");
            g.StartCoroutine(AfterPhone());
        }

        IEnumerator AfterPhone()
        {
            yield return new WaitForSeconds(12f);
            g.ui.Toast("Has colgado. El cable del teléfono está cortado... no debería haber sonado.");
        }

        public void OnExitUnlocked()
        {
            g.mission.Complete(8);
            g.ui.Toast("ACCESO CONCEDIDO. El bloqueo de la puerta principal se ha desactivado.");
            g.RequestSave();
        }

        // ================================================================ encuentro con El Observador
        void StartEncounter()
        {
            if (EncounterActive || g.HasFlag("evt:encounter_done")) return;
            EncounterActive = true;
            encounterTime = 0f;
            g.SetFlag("evt:encounter_started");
            brokenByEncounter.Clear();
            string[] zones = { "pasillo", "hab017", "enfermeria", "limpieza", "salida" };
            foreach (var z in zones)
            {
                List<LightFlicker> list;
                if (!L.zoneLights.TryGetValue(z, out list)) continue;
                foreach (var l in list)
                {
                    l.Blackout(4.5f);
                    if (!l.broken) { l.broken = true; brokenByEncounter.Add(l); }
                }
            }
            g.audioMgr.Play3D("name_call", L.points["encounter_call"], 1f, 1f, 45f);
            g.ui.Subtitle("", "Una voz pronuncia tu nombre desde el pasillo...", 4f);
            g.ui.Warn("NO RESPONDAS · ESCÓNDETE O HUYE");
            g.observer.StartHunt();
        }

        void EndEncounter()
        {
            EncounterActive = false;
            g.observer.EndHunt();
            g.mission.Complete(7);
            g.SetFlag("evt:encounter_done");
            foreach (var l in brokenByEncounter) if (l != null) l.broken = false;
            brokenByEncounter.Clear();
            g.ui.Toast("La presencia se aleja... por ahora.");
            g.observer.EnableRoaming(true);
            g.RequestSave();
        }
    }

    /// <summary>
    /// Eventos de terror programados y aleatorios, con tiempos de espera y condiciones para que no se repitan.
    /// </summary>
    public class ScareDirector
    {
        readonly Game g;
        readonly LevelRefs L;
        float nextRandom;
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly HashSet<string> once = new HashSet<string>();

        public ScareDirector(Game game, LevelRefs refs)
        {
            g = game; L = refs;
            nextRandom = Time.time + 50f;
        }

        public void Tick()
        {
            if (g.state != GState.Playing || g.cutscene || g.player == null || g.player.locked) return;
            string z = g.CurrentZone;
            if (z == "exterior" || z == "recepcion_umbral") return;
            var o = g.observer;
            if (o != null && o.State != ObsState.Inactivo) { nextRandom = Mathf.Max(nextRandom, Time.time + 12f); return; }
            if (g.story.EncounterActive) return;
            if (Time.time < nextRandom) return;
            nextRandom = Time.time + Random.Range(38f, 70f);
            TryRandom(z);
        }

        bool Ready(string k, float cd)
        {
            float t;
            return !last.TryGetValue(k, out t) || Time.time - t > cd;
        }

        void Mark(string k) { last[k] = Time.time; }

        void TryRandom(string z)
        {
            var options = new List<System.Action>();
            if (Ready("flicker", 30f)) options.Add(() => { Mark("flicker"); FlickerZone(z, 2.2f); });
            if (Ready("voice", 55f)) options.Add(() => { Mark("voice"); DistantVoice(); });
            if (Ready("bang", 90f)) options.Add(() => { Mark("bang"); BangBehind(); });
            if (Ready("door", 70f) && FarOpenDoor() != null) options.Add(() => { Mark("door"); FarOpenDoor().Slam(); });
            if (Ready("shadow", 120f) && z == "pasillo" && g.mission.done[4] && g.observer.mode == ObserverAI.Mode.Dormant)
                options.Add(() => { Mark("shadow"); ShadowAtCorridorEnd(); });
            if (!once.Contains("wheelchair") && z == "pasillo" && L.wheelchair != null)
                options.Add(() => { once.Add("wheelchair"); g.StartCoroutine(WheelchairRoll()); });
            if (!once.Contains("radio") && L.radio != null && !L.radio.played && z != "oficina")
                options.Add(() => { once.Add("radio"); L.radio.TurnOn(); });
            if (!once.Contains("tv") && L.tv != null && !L.tv.on && (z == "recepcion" || z == "pasillo"))
                options.Add(() => { once.Add("tv"); L.tv.SetOn(true); });
            if (options.Count == 0) return;
            options[Random.Range(0, options.Count)]();
        }

        public void FlickerZone(string zone, float seconds)
        {
            List<LightFlicker> list;
            if (!L.zoneLights.TryGetValue(zone, out list)) return;
            foreach (var l in list) l.Burst(seconds);
            if (g.player != null) g.audioMgr.Play3D("hum", g.player.transform.position + Vector3.up * 2.5f, 0.6f, 0.7f, 8f);
        }

        public void BlackoutAround(Vector3 pos, float seconds)
        {
            foreach (var kv in L.zoneLights)
            {
                if (kv.Key == "exterior") continue;
                foreach (var l in kv.Value)
                    if (l != null && Vector3.Distance(l.transform.position, pos) < 10f) l.Blackout(seconds);
            }
        }

        void DistantVoice()
        {
            var p = g.player.transform.position;
            Vector3 best = p; float bd = -1f;
            foreach (var c in L.patrolPoints)
            {
                float d = Vector3.Distance(c, p);
                if (d > 8f && d < 22f && Random.value > 0.4f) { best = c; bd = d; break; }
                if (d > bd) { bd = d; best = c; }
            }
            g.audioMgr.Play3D("whisper" + Random.Range(0, 3), best + Vector3.up * 1.5f, 0.9f, Random.Range(0.85f, 1.05f), 28f);
            if (Random.value < 0.5f)
            {
                string[] lines = { "«...ayúdame...»", "«...¿dónde estás?...»", "«...contesta...»", "«...te estoy viendo...»" };
                g.ui.Subtitle("", lines[Random.Range(0, lines.Length)], 3f);
            }
        }

        void BangBehind()
        {
            var p = g.player;
            g.audioMgr.Play3D("bang", p.transform.position - p.transform.forward * 2.2f + Vector3.up * 1.2f, 1f, Random.Range(0.85f, 1f), 15f);
            g.ui.Shock(0.3f);
        }

        Door FarOpenDoor()
        {
            var p = g.player.transform.position;
            foreach (var d in L.doorList)
            {
                if (d == null || !d.IsOpen || d.isExit || d.locked) continue;
                float dist = Vector3.Distance(d.doorwayCenter, p);
                if (dist > 4f && dist < 18f) return d;
            }
            return null;
        }

        void ShadowAtCorridorEnd()
        {
            var p = g.player;
            Vector3 end = p.transform.forward.x >= 0f ? L.points["corr_e_end"] : L.points["corr_w_end"];
            if (Vector3.Distance(end, p.transform.position) < 12f) return;
            g.observer.Appear(end, 2.5f, true, 0.35f, null);
        }

        IEnumerator WheelchairRoll()
        {
            var w = L.wheelchair;
            Vector3 a = w.position, b = a + w.forward * 1.8f;
            g.audioMgr.Play3D("squeak", a + Vector3.up * 0.4f, 0.8f, 1f, 16f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 2.2f;
                w.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
        }
    }
}

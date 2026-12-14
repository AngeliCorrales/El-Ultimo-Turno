using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Progresión del Capítulo 2: objetivos, evidencias, acertijos, apariciones de La Enfermera y del paciente 017,
    /// el suceso paranormal del aislamiento, la huida y el final.
    /// Índices de objetivos: 0 Entrar · 1 Lista · 2 Habitaciones · 3 Dibujo · 4 Grabación · 5 Observación · 6 Energía ·
    /// 7 Secreto del 017 · 8 Escapar · 9 Contraseña · 10 Zona restringida · 11 Informe · 12 Sobrevivir.
    /// </summary>
    public class StoryFlowCh2 : IStory
    {
        public const int O_ENTER = 0, O_LIST = 1, O_ROOMS = 2, O_DRAWING = 3, O_TAPE = 4, O_OBS = 5, O_POWER = 6,
                         O_017 = 7, O_ESCAPE = 8, O_PASS = 9, O_RESTR = 10, O_REPORT = 11, O_SURVIVE = 12;
        public const float EncounterDuration = 60f;
        public const int RoomsToInvestigate = 3;

        readonly Game g;
        LevelRefsCh2 R { get { return g.level as LevelRefsCh2; } }
        NurseAI N { get { return R != null ? R.nurse : null; } }
        Patient017 P17 { get { return R != null ? R.p017 : null; } }
        public ScareDirectorCh2 scares;

        class Timed { public float t; public System.Action a; public bool free; }
        readonly List<Timed> timers = new List<Timed>();
        readonly HashSet<string> visited = new HashSet<string>();

        public bool EncounterActive { get; private set; }
        float encounterTime;
        public float EncounterRemaining { get { return EncounterActive ? Mathf.Max(0f, EncounterDuration - encounterTime) : 0f; } }
        public string EncounterLabel { get { return "ESCAPA DE LA ENFERMERA"; } }

        public bool FinalActive { get; private set; }
        public bool EventRunning { get; private set; }
        float chaseTimer, helpReady;
        int helps;
        float room04LeftAt = -1f;

        public StoryFlowCh2(Game game) { g = game; }

        // ================================================================ ciclo de vida
        public void Reset()
        {
            timers.Clear(); visited.Clear();
            EncounterActive = false; encounterTime = 0f;
            FinalActive = false; EventRunning = false;
            chaseTimer = 0f; helpReady = 0f; helps = 0; room04LeftAt = -1f;
            scares = null;
        }

        public void OnWorldBuilt()
        {
            scares = new ScareDirectorCh2(g, this);
            if (R != null) foreach (var s in R.ambience) if (s != null) s.Play();
        }

        public void NewGame()
        {
            g.inv.Clear();
            g.inv.Add("linterna");
            g.inv.Add("pilas", 1);
            g.mission.Reset();
            Reset();
            scares = new ScareDirectorCh2(g, this);
        }

        public void OnIntroFinished()
        {
            g.ui.Toast("WASD moverse · Shift correr · Ctrl agacharse · E interactuar · F linterna · I inventario · J diario");
            int n = 0;
            foreach (var id in Campaign.Chapter1Evidence()) { var d = StoryText.Get(id); if (d != null && d.evidence > 0) n++; }
            if (n > 0) After(4f, () => g.ui.Toast("Evidencias del Capítulo 1 conservadas: " + n + "/5 (Diario › Capítulo 1).", true));
        }

        /// <summary>Reconstruye los acontecimientos de una partida cargada.</summary>
        public void ApplyLoaded()
        {
            foreach (var f in new[] { "hab01", "hab02", "hab03", "hab04", "hab05" }) if (g.HasFlag("visited:" + f)) visited.Add(f);
            if (g.HasFlag("evt:entered")) { R.doorEntrance.SetOpenInstant(0f); R.doorEntrance.locked = true; R.doorEntrance.jammed = true; }
            else R.doorEntrance.SetOpenInstant(-95f);
            if (g.HasFlag("solved:panel")) PowerOn(true);
            if (g.HasFlag("evt:tape")) { N.EnableRounds(true, 25f); ShowMessage("msg_corr"); }
            if (g.HasFlag("evt:017_done"))
            {
                if (!g.HasFlag("taken:pk_c2_clave2")) R.frag2.SetActive(true);
                if (!g.HasFlag("taken:pk_c2_cinta017b")) R.tape017b.SetActive(true);
                ShowMessage("msg_cell");
                if (!g.mission.done[O_ESCAPE]) { g.mission.Complete(O_ESCAPE); }
                FasterRounds();
            }
            else if (g.HasFlag("evt:exp017")) After(2.5f, StartIsolationEvent);
            if (g.HasFlag("evt:escape_done")) { ShowMessage("msg_gallery"); FasterRounds(); }
            if (g.HasFlag("evt:room04_changed")) { R.room04Before.SetActive(false); R.room04After.SetActive(true); }
            if (g.HasFlag("evt:bed02") && R.bed02 != null) R.bed02.SetMovedInstant();
            foreach (var kv in R.messages) if (g.HasFlag("msg:" + kv.Key)) kv.Value.SetActive(true);
            if (g.HasFlag("evt:report") && !g.HasFlag("evt:final")) After(2f, StartFinal);
            if (scares != null) scares.ApplyLoaded();
        }

        // ================================================================ temporizadores
        public void After(float delay, System.Action a, bool waitFree = true)
        {
            timers.Add(new Timed { t = delay, a = a, free = waitFree });
        }

        bool Free { get { return g.overlay == Overlay.None && !g.cutscene && g.state == GState.Playing; } }

        public void Tick(float dt)
        {
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                if (i >= timers.Count) continue;
                var t = timers[i];
                if (t.free && !Free) continue;
                t.t -= dt;
                if (t.t <= 0f) { timers.RemoveAt(i); t.a(); }
            }
            if (EncounterActive)
            {
                encounterTime += dt;
                bool busy = N.State == NurseState.Persecucion || N.State == NurseState.Busqueda;
                if (encounterTime >= EncounterDuration && (!busy || encounterTime > EncounterDuration + 35f)) EndEncounter();
            }
            // el paciente 017 ayuda de forma indirecta durante las persecuciones
            if (N != null && N.State == NurseState.Persecucion && !FinalActive)
            {
                chaseTimer += dt;
                var p = g.player;
                if (chaseTimer > 7f && p != null && (p.stamina < 35f || p.exhausted) && helps < 2 && Time.time > helpReady) Help017();
            }
            else chaseTimer = 0f;
            // la habitación 04 cambia mientras no estás
            if (room04LeftAt > 0f && !g.HasFlag("evt:room04_changed") && g.CurrentZone != "hab04" && Time.time - room04LeftAt > 18f)
            {
                var p = g.player;
                if (p != null && Vector3.Distance(p.transform.position, new Vector3(8f, 0f, 18f)) > 9f)
                {
                    g.SetFlag("evt:room04_changed");
                    R.room04Before.SetActive(false);
                    R.room04After.SetActive(true);
                    room04LeftAt = -1f;
                }
            }
            if (scares != null) scares.Tick();
        }

        // ================================================================ zonas
        public void OnZoneEnter(string zone)
        {
            var m = g.mission;
            if (zone.StartsWith("hab0"))
            {
                if (visited.Add(zone)) g.SetFlag("visited:" + zone);
                if (visited.Count >= RoomsToInvestigate && !m.done[O_ROOMS]) { m.Complete(O_ROOMS); g.RequestSave(); }
                else if (!m.done[O_ROOMS]) g.ui.Toast("Habitaciones investigadas: " + visited.Count + "/" + RoomsToInvestigate);
                if (zone == "hab04")
                {
                    if (g.HasFlag("evt:room04_changed") && !g.HasFlag("evt:room04_noticed"))
                    {
                        g.SetFlag("evt:room04_noticed");
                        g.audioMgr.Play2D("stinger2", 0.5f);
                        g.ui.Toast("La habitación no estaba así. La silla mira a la pared... y alguien ha escrito en la puerta.");
                    }
                    g.SetFlag("evt:room04_seen");
                }
            }
            if (g.HasFlag("evt:room04_seen") && zone != "hab04" && room04LeftAt < 0f && !g.HasFlag("evt:room04_changed")) room04LeftAt = Time.time;

            switch (zone)
            {
                case "ingreso":
                    if (!g.HasFlag("evt:entered"))
                    {
                        g.SetFlag("evt:entered");
                        m.Complete(O_ENTER);
                        g.StartCoroutine(EntranceSlam());
                    }
                    break;
                case "pasillo":
                    if (!g.HasFlag("evt:corridor") && N.State == NurseState.Inactiva && !N.roundsEnabled)
                    {
                        g.SetFlag("evt:corridor");
                        After(1.2f, () =>
                        {
                            if (g.CurrentZone != "pasillo") return;
                            N.Appear(g.level.points["ap_corr_w"], 90f, 9f, NurseAppear.Luz, 99f, () =>
                                g.ui.Toast("La figura del fondo del pasillo ya no está. ¿Qué era eso?"));
                            g.ui.Subtitle("", "Al fondo del pasillo, una mujer vestida de blanco te observa sin moverse.", 3.5f);
                        });
                    }
                    break;
                case "galeria":
                    if (!g.HasFlag("evt:gallery")) { g.SetFlag("evt:gallery"); g.ui.Toast("La galería de observación: desde aquí se vigilaba a los pacientes a través de los cristales."); }
                    break;
                case "observacion":
                    if (!g.HasFlag("evt:obs")) { g.SetFlag("evt:obs"); g.ui.Toast("Monitores, grabaciones y un informe sobre la mesa. Las pantallas siguen encendidas con la batería de emergencia."); }
                    break;
                case "control":
                    if (!g.HasFlag("evt:ctrl") && !g.HasFlag("solved:panel")) { g.SetFlag("evt:ctrl"); g.ui.Toast("La sala de control está sin energía. El panel eléctrico está en la pared este."); }
                    break;
                case "aislamiento":
                    if (!g.HasFlag("evt:iso"))
                    {
                        g.SetFlag("evt:iso");
                        g.audioMgr.Play3D("whisper_017", new Vector3(20f, 1.5f, 3f), 0.8f, 1f, 14f);
                        g.ui.Subtitle("", "Un susurro sale de la celda 017: «...por fin...»", 3f);
                    }
                    break;
                case "archivo":
                    if (!g.HasFlag("evt:archive_017") && g.HasFlag("evt:escape_done") && !g.HasFlag("taken:c2_caja"))
                    {
                        g.SetFlag("evt:archive_017");
                        // el 017 señala la caja del archivo
                        P17.Show(g.level.points["p017_archive"], 90f, 6f, true, 1.0f, false, () => g.ui.Toast("Estaba de pie mirando hacia la caja cerrada de la mesa."), 3f);
                    }
                    break;
                case "restringida":
                    if (g.HasFlag("solved:terminal") && !m.done[O_RESTR])
                    {
                        m.Complete(O_RESTR);
                        g.ui.Toast("La zona restringida. El aire es frío y huele a hierro.");
                        g.RequestSave();
                    }
                    break;
                case "secreta":
                    if (!g.HasFlag("evt:secret")) { g.SetFlag("evt:secret"); g.ui.Toast("Fotografías de los pacientes, hilos rojos... y un informe sobre el escritorio."); }
                    break;
                case "escalera":
                    if (FinalActive) g.FinishChapter2();
                    break;
            }
        }

        IEnumerator EntranceSlam()
        {
            yield return new WaitForSeconds(0.9f);
            var d = R.doorEntrance;
            if (d.IsOpen) d.Slam();
            else g.audioMgr.Play3D("door_slam", d.transform.position, 1f, 1f, 30f);
            g.audioMgr.Play3D("metal_slam", d.transform.position, 0.8f, 1f, 30f);
            d.locked = true; d.jammed = true;
            List<LightFlicker> list;
            if (g.level.zoneLights.TryGetValue("ingreso", out list)) foreach (var l in list) l.Burst(1.8f);
            g.ui.Shock(0.45f);
            g.ui.Toast("La puerta metálica se ha cerrado sola a tu espalda.");
            g.RequestSave();
        }

        // ================================================================ objetos
        public void OnPicked(string itemId)
        {
            var m = g.mission;
            var def = ItemDB.Get(itemId);
            if (def != null && !string.IsNullOrEmpty(def.docId)) m.AddDoc(def.docId);
            switch (itemId)
            {
                case "c2_ev_lista":
                    m.Complete(O_LIST);
                    g.RequestSave();
                    After(1.5f, NurseBehindWindow);
                    break;
                case "llave_pabellon":
                    g.ui.Toast("La chapa dice: «REJA — PABELLÓN C».");
                    break;
                case "c2_ev_dibujo":
                    m.Complete(O_DRAWING);
                    g.RequestSave();
                    After(2f, () =>
                    {
                        g.audioMgr.Play3D("child_cry", new Vector3(0f, 1.4f, 12.5f), 0.8f, 1f, 16f);
                        g.ui.Subtitle("", "Una niña llora en el pasillo, justo al otro lado de la puerta.", 3.5f);
                    });
                    After(9f, () =>
                    {
                        if (g.CurrentZone != "pasillo" || N.State != NurseState.Inactiva) return;
                        P17.Show(g.level.points["p017_corr_end"], -90f, 6f, true, 1.1f, false, null);
                    });
                    break;
                case "grabadora_enf":
                    m.Complete(O_TAPE);
                    g.SetFlag("evt:tape");
                    g.RequestSave();
                    After(1.2f, RoundsBegin);
                    break;
                case "tarjeta_acceso":
                    g.ui.Toast("Tarjeta de la supervisora R. Valcárcel. Abre la sala de observación y la de control (al norte, tras la galería).");
                    break;
                case "c2_ev_observacion":
                    m.Complete(O_OBS);
                    g.RequestSave();
                    break;
                case "fusible":
                    {
                        int placed = R.panel != null ? R.panel.fuses : 0;
                        g.ui.Toast("Fusibles: " + (g.inv.Count("fusible") + placed) + "/2. Van en el panel eléctrico de la sala de control.");
                        g.RequestSave();
                    }
                    break;
                case "c2_ev_exp017":
                    m.Complete(O_017);
                    g.SetFlag("evt:exp017");
                    g.RequestSave();
                    After(0.8f, StartIsolationEvent);
                    break;
                case "c2_clave1":
                case "c2_clave3":
                    g.ui.OpenDoc(itemId);
                    CheckFragments();
                    g.RequestSave();
                    break;
                case "c2_clave2":
                    CheckFragments();
                    g.RequestSave();
                    break;
                case "c2_ev_experimento":
                    m.Complete(O_REPORT);
                    g.SetFlag("evt:report");
                    After(0.6f, StartFinal);
                    break;
                case "pilas":
                    g.ui.Toast("Pilas: úsalas desde el inventario (I). Si la batería se agota, se cambian solas.");
                    break;
                default:
                    if (def != null && def.kind == ItemKind.Document) g.RequestSave();
                    break;
            }
        }

        void CheckFragments()
        {
            var m = g.mission;
            int n = (m.HasDoc("c2_clave1") ? 1 : 0) + (m.HasDoc("c2_clave2") ? 1 : 0) + (m.HasDoc("c2_clave3") ? 1 : 0);
            if (n >= 3 && !m.done[O_PASS])
            {
                m.Complete(O_PASS);
                After(1f, () => g.ui.Toast("Tienes los tres fragmentos de la contraseña. Únelos en orden (I, II, III) y úsala en el terminal de la sala de control.", true));
            }
            else if (n < 3) g.ui.Toast("Fragmentos de la contraseña: " + n + "/3.");
        }

        public void OnDocRead(string docId) { g.mission.AddDoc(docId); }

        public void OnPuzzleSolved(string id)
        {
            switch (id)
            {
                case "c2_armario":
                    g.ui.Toast("El cierre cede con un chasquido: la ronda era 05 · 02 · 01 · 04. Dentro hay una grabadora y una tarjeta.");
                    g.RequestSave();
                    break;
                case "panel":
                    PowerOn(false);
                    break;
                case "c2_caja":
                    g.ui.Toast("La caja se abre. Dentro hay una hoja de claves.");
                    g.RequestSave();
                    break;
                case "terminal":
                    g.ui.Toast("ACCESO CONCEDIDO. La puerta de la zona restringida se desbloquea con un golpe seco.", true);
                    g.audioMgr.Play3D("metal_door", R.doorRestricted.transform.position, 0.9f, 1f, 25f);
                    g.RequestSave();
                    break;
            }
        }

        public void OnPuzzleFailed(string id)
        {
            switch (id)
            {
                case "c2_armario":
                    {
                        var pos = R.cabinet.transform.position;
                        g.Noise(pos, 14f);
                        FlickerZone("enfermeria", 1.2f);
                        if (R.cabinet.fails >= 2) g.ui.Toast("El cierre zumba y se bloquea. El ruido ha resonado por el pasillo...");
                        if (N.roundsEnabled && N.State == NurseState.Inactiva && R.cabinet.fails >= 3) N.EnableRounds(true, 5f);
                    }
                    break;
                case "panel":
                    {
                        var pos = R.panel.transform.position;
                        g.audioMgr.Play3D("power_fail", pos, 1f, 1f, 40f);
                        g.ui.Shock(0.6f);
                        BlackoutAround(pos, 3.5f);
                        FlickerZone("galeria", 2f);
                        g.Noise(pos, 30f);
                        g.ui.PanelMessage(R.panel.Diagnose() + " Los interruptores han vuelto a su posición.", false);
                        if (N.roundsEnabled && N.State == NurseState.Inactiva) N.EnableRounds(true, 6f);
                    }
                    break;
                case "terminal":
                    {
                        var pos = R.terminal.transform.position;
                        g.audioMgr.Play3D("alarm", pos, 0.7f, 1.2f, 30f);
                        g.Noise(pos, 25f);
                        FlickerZone("control", 1f);
                        if (N.roundsEnabled && N.State == NurseState.Inactiva && R.terminal.fails >= 2) N.EnableRounds(true, 8f);
                    }
                    break;
                case "c2_caja":
                    g.audioMgr.Play3D("door_locked", new Vector3(-9.5f, 1f, 34.8f), 0.9f, 0.8f, 15f);
                    g.Noise(new Vector3(-9.5f, 0f, 34.8f), 9f);
                    break;
            }
        }

        public void OnDoorUnlocked(string id)
        {
            switch (id)
            {
                case "c2_gate":
                    g.audioMgr.Play3D("squeak", R.doorGate.transform.position, 0.9f, 0.7f, 20f);
                    g.ui.Toast("La reja chirría al abrirse. Al otro lado: el pasillo de las habitaciones.");
                    break;
                case "c2_door_obs":
                case "c2_door_ctrl":
                    g.audioMgr.Play3D("card_ok", g.level.doors[id].transform.position, 0.9f);
                    g.ui.Toast("El lector parpadea en verde: ACCESO PERMITIDO.");
                    break;
            }
            g.RequestSave();
        }

        public void OnPhoneAnswered() { }
        public void OnExitUnlocked() { }

        // ================================================================ ganchos de las interacciones nuevas
        public void OnMonitorOpened(SurveillanceSystem s)
        {
            if (!g.HasFlag("evt:monitor_help"))
            {
                g.SetFlag("evt:monitor_help");
                g.ui.Toast("Monitores de vigilancia: cambia de cámara con 1-4 o los botones. El mundo no se detiene mientras miras.");
            }
        }

        public void OnMonitorCam(SurveillanceSystem s, int cam)
        {
            if (cam == 2 && !g.HasFlag("evt:monitor_figure"))
            {
                g.SetFlag("evt:monitor_figure");
                Vector3 p = g.level.points["p017_room03"];
                Vector3 to = s.positions[2] - p; to.y = 0f;
                P17.Show(p, Quaternion.LookRotation(to).eulerAngles.y, 3.4f, false, 99f, false, null, 0.8f);
                g.audioMgr.Play2D("stinger2", 0.6f);
                g.StartCoroutine(MonitorGlitch(s));
            }
        }

        IEnumerator MonitorGlitch(SurveillanceSystem s)
        {
            float t = 0f;
            while (t < 2.6f) { t += Time.unscaledDeltaTime; yield return null; }
            s.glitchUntil = Time.unscaledTime + 0.8f;
            yield return null;
            P17.Hide();
            g.ui.Toast("En la cámara 3 había alguien de pie mirando al objetivo. Ahora la habitación está vacía.");
        }

        public void OnExamined(string id)
        {
            if (id == "ex_c2_cajamusica" && !g.HasFlag("evt:musicbox"))
            {
                g.SetFlag("evt:musicbox");
                After(2.5f, () =>
                {
                    if (N.IsVisible) return;
                    g.audioMgr.Play3D("nurse_hum", new Vector3(0f, 1.5f, 12.4f), 0.75f, 1f, 18f);
                    g.ui.Subtitle("", "Alguien tararea la misma nana al otro lado de la puerta...", 4f);
                });
            }
            if (id == "ex_c2_uniforme" && !g.HasFlag("evt:uniform"))
            {
                g.SetFlag("evt:uniform");
                After(1.5f, () => { g.audioMgr.Play3D("drip", new Vector3(-14.6f, 0.2f, 4.2f), 0.8f, 1f, 8f); FlickerZone("lavanderia", 1.5f); });
            }
        }

        public void OnLightSwitch(LightSwitch s)
        {
            if (s.id == "sw_c2_hab05" && !s.on && !g.HasFlag("evt:sw05"))
            {
                g.SetFlag("evt:sw05");
                After(1.2f, () =>
                {
                    g.audioMgr.Play3D("nurse_voice1", g.level.points["room05_voice"], 0.6f, 1.1f, 10f);
                    g.ui.Subtitle("", "En la oscuridad, muy cerca: «...no me llames...»", 3f);
                });
            }
        }

        public void OnNurseVoice(int k) { }

        // ================================================================ sucesos
        void NurseBehindWindow()
        {
            if (g.CurrentZone != "ingreso" || N.State != NurseState.Inactiva) return;
            N.Appear(g.level.points["ap_enf_window"], 90f, 7f, NurseAppear.Cristal, 0.9f, () =>
                g.ui.Toast("¿Había alguien al otro lado del cristal de la enfermería?"));
            g.audioMgr.Play3D("glass_knock", new Vector3(-2f, 1.5f, 3.5f), 0.9f, 1f, 14f);
        }

        void RoundsBegin()
        {
            FlickerZone("enfermeria", 2.5f);
            g.audioMgr.Play3D("nurse_voice0", new Vector3(-8f, 1.5f, 12.5f), 0.9f, 1f, 25f);
            g.ui.Subtitle("", "Una voz de mujer en el pasillo: «¿Quién está ahí...?»", 3.5f);
            ShowMessage("msg_corr");
            N.EnableRounds(true, 22f);
            After(5f, () => g.ui.Toast("La Enfermera hace la ronda. Si la ves, rompe su línea de visión, escóndete o echa un cerrojo.", true));
        }

        void FasterRounds()
        {
            N.roundMinCooldown = 30f;
            N.roundMaxCooldown = 55f;
            N.roundWindow = 60f;
        }

        public void PowerOn(bool instant)
        {
            R.cams.powered = true;
            foreach (var l in R.powerLights) if (l != null) { l.dead = false; if (!instant) l.Burst(1.2f); }
            foreach (var d in new[] { R.doorIso, R.doorCellA, R.doorCellB, R.doorCell017 }) { d.locked = false; d.jammed = false; }
            g.level.grid.RefreshDoors();
            if (R.terminal != null) R.terminal.Refresh();
            if (instant) return;
            g.audioMgr.Play2D("power_on", 0.9f);
            g.audioMgr.Play3D("pa_power", new Vector3(0f, 2.8f, 12f), 1f, 1f, 60f);
            g.ui.PlayLines(StoryText2.PowerPA);
            g.ui.PanelMessage("SUMINISTRO RESTABLECIDO", true);
            g.mission.Complete(O_POWER);
            g.ui.Toast("Las luces vuelven al pabellón. Los cierres del aislamiento (al este del pasillo principal) se han liberado.", true);
            g.RequestSave();
            After(10f, () =>
            {
                if (N.State != NurseState.Inactiva) return;
                g.audioMgr.Play3D("nurse_voice2", new Vector3(13f, 1.5f, 11f), 0.9f, 0.95f, 40f);
                g.ui.Subtitle("", "Alguien pronuncia tu nombre desde el aislamiento.", 3.5f);
            });
        }

        // ---- suceso paranormal del aislamiento (celda 017)
        void StartIsolationEvent()
        {
            if (g.HasFlag("evt:017_done") || EventRunning) return;
            g.StartCoroutine(IsolationEvent());
        }

        IEnumerator IsolationEvent()
        {
            EventRunning = true;
            g.SetFlag("evt:017_started");
            if (N.IsVisible) N.Vanish();
            N.EnableRounds(false);
            var door = R.doorCell017;
            bool inside = g.CurrentZone == "celda_017";
            if (inside)
            {
                if (door.IsOpen) door.Slam(); else g.audioMgr.Play3D("metal_slam", door.transform.position, 1f, 1f, 30f);
                door.locked = true;
                g.level.grid.RefreshDoors();
            }
            string[] zones = { "celda_017", "aislamiento", "celda_a", "celda_b" };
            foreach (var z in zones)
            {
                List<LightFlicker> list;
                if (g.level.zoneLights.TryGetValue(z, out list)) foreach (var l in list) l.Blackout(10.5f);
            }
            g.ui.Shock(0.6f);
            g.ui.Warn("NO TE MUEVAS");
            yield return Wait(1.5f);
            g.audioMgr.Play3D("whisper_017", new Vector3(22.5f, 1.4f, 1.2f), 1f, 0.9f, 12f);
            g.ui.Subtitle("Sujeto 017 (susurro)", "No grites. Ella escucha.", 3f);
            yield return Wait(1.5f);
            P17.Show(g.level.points["p017_cell"], 135f, 9f, false, 99f, true, null, 1.1f);
            yield return Wait(2f);
            if (R.cellBed017 != null) g.StartCoroutine(ShakeBed(R.cellBed017, 1.6f));
            g.audioMgr.Play3D("bed_screech", R.cellBed017.position, 1f, 0.8f, 16f);
            yield return Wait(2f);
            ShowMessage("msg_cell");
            g.audioMgr.Play2D("stinger", 0.7f);
            g.ui.Shock(0.5f);
            g.ui.Subtitle("Sujeto 017 (susurro)", "Te ha oído. Te he dejado lo que guardaba. Corre cuando cante.", 4f);
            yield return Wait(2.5f);
            BlackoutAround(new Vector3(20f, 0f, 3f), 1.2f);
            P17.Hide();
            R.frag2.SetActive(true);
            R.tape017b.SetActive(true);
            g.SetFlag("evt:017_done");
            g.ui.Toast("El 017 ha desaparecido. Sobre la cama hay una hoja y una cinta que antes no estaban.", true);
            yield return Wait(1.0f);
            door.locked = false;
            g.level.grid.RefreshDoors();
            g.audioMgr.Play3D("unlock", door.transform.position, 1f);
            EventRunning = false;
            StartEncounter();
        }

        IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s) { if (g.state == GState.Playing && !g.cutscene) t += Time.deltaTime; yield return null; }
        }

        IEnumerator ShakeBed(Transform bed, float dur)
        {
            Vector3 p0 = bed.localPosition;
            float t = 0f;
            while (t < dur) { t += Time.deltaTime; bed.localPosition = p0 + new Vector3(Random.Range(-0.03f, 0.03f), 0f, Random.Range(-0.03f, 0.03f)); yield return null; }
            bed.localPosition = p0;
        }

        void StartEncounter()
        {
            EncounterActive = true;
            encounterTime = 0f;
            g.audioMgr.Play3D("nurse_voice2", new Vector3(13f, 1.5f, 12f), 1f, 0.9f, 45f);
            g.ui.Subtitle("", "La nana empieza a sonar en el pasillo. Se acerca.", 3.5f);
            g.ui.Warn("ESCAPA · ESCÓNDETE O ECHA UN CERROJO");
            N.StartHunt();
        }

        void EndEncounter()
        {
            EncounterActive = false;
            N.EndHunt();
            N.EnableRounds(true, 35f);
            FasterRounds();
            g.SetFlag("evt:escape_done");
            g.mission.Complete(O_ESCAPE);
            g.ui.Toast("La nana se aleja por los pasillos... por ahora.", true);
            After(6f, () => ShowMessage("msg_gallery"));
            g.RequestSave();
        }

        /// <summary>El 017 distrae a La Enfermera con un golpe lejano.</summary>
        void Help017()
        {
            var p = g.player;
            Vector3 best = Vector3.zero; float bd = -1f;
            foreach (var c in g.level.patrolPoints)
            {
                float d = Vector3.Distance(c, p.transform.position);
                if (d > 12f && d < 26f && g.level.grid.FindPath(c, N.transform.position) != null && (bd < 0f || Mathf.Abs(d - 16f) < Mathf.Abs(bd - 16f))) { bd = d; best = c; }
            }
            if (bd < 0f) { helpReady = Time.time + 10f; return; }
            helps++;
            helpReady = Time.time + 120f;
            g.audioMgr.Play3D("metal_slam", best + Vector3.up * 1.2f, 1f, 0.9f, 45f);
            N.Distract(best);
            g.ui.Subtitle("", "Un golpe metálico resuena al otro lado del pabellón. Ella gira la cabeza hacia el ruido.", 3.5f);
            g.ui.Toast("Alguien la ha distraído. ¿El 017?");
        }

        // ---- final del capítulo
        void StartFinal()
        {
            if (FinalActive || g.HasFlag("evt:final")) return;
            g.StartCoroutine(FinalSequence());
        }

        IEnumerator FinalSequence()
        {
            FinalActive = true;
            g.SetFlag("evt:final");
            if (N.IsVisible) N.Vanish();
            N.EnableRounds(false);
            yield return Wait(0.6f);
            // alarma
            var al = new GameObject("Alarma");
            al.transform.SetParent(g.level.root, false);
            al.transform.localPosition = new Vector3(16f, 2.6f, 50f);
            R.alarm = g.audioMgr.AttachLoop(al, "alarm", 0.9f, 60f, true);
            foreach (var l in R.alarmLights) if (l != null) { l.dead = false; l.broken = true; }
            foreach (var l in R.emergencyLights) if (l != null) l.Burst(1f);
            ShowMessage("msg_final");
            g.ui.Warn("ALARMA DE EVACUACIÓN");
            g.ui.Shock(0.5f);
            R.doorFinal.Unlock(true);
            R.doorFinal.Open(R.doorFinal.doorwayCenter + Vector3.forward * 2f, false);   // se abre hacia el pasillo: al cerrarse no golpea al jugador
            g.audioMgr.Play3D("metal_door", R.doorFinal.transform.position, 1f, 1.1f, 40f);
            g.ui.Toast("La puerta de seguridad «NIVEL INFERIOR», al fondo del pasillo, se ha abierto con la alarma.", true);
            yield return Wait(1.6f);
            // La Enfermera aparece al final del pasillo
            Vector3 np = g.level.points["final_nurse"];
            N.FinalChase(np);
            g.audioMgr.Play3D("nurse_scream", np + Vector3.up * 1.6f, 1f, 0.9f, 60f);
            g.ui.Warn("¡CORRE HASTA LA PUERTA DE SEGURIDAD!");
        }

        // ================================================================ luces
        public void FlickerZone(string zone, float seconds)
        {
            List<LightFlicker> list;
            if (!g.level.zoneLights.TryGetValue(zone, out list)) return;
            foreach (var l in list) l.Burst(seconds);
            if (g.player != null) g.audioMgr.Play3D("hum", g.player.transform.position + Vector3.up * 2.5f, 0.5f, 0.7f, 8f);
        }

        public void BlackoutAround(Vector3 pos, float seconds)
        {
            if (g.level == null) return;
            foreach (var kv in g.level.zoneLights)
            {
                if (kv.Key == "exterior") continue;
                foreach (var l in kv.Value)
                    if (l != null && Vector3.Distance(l.transform.position, pos) < 10f) l.Blackout(seconds);
            }
        }

        public void ShowMessage(string key)
        {
            GameObject go;
            if (R == null || !R.messages.TryGetValue(key, out go) || go == null) return;
            if (!go.activeSelf)
            {
                go.SetActive(true);
                g.SetFlag("msg:" + key);
            }
        }

        // ================================================================ pistas dinámicas para el HUD
        public string DynamicHint(int i)
        {
            var m = g.mission;
            switch (i)
            {
                case O_ROOMS:
                    if (!g.inv.Has("llave_pabellon") && !g.HasFlag("unlocked:c2_gate")) return "Necesitas la llave del pabellón: está en el cajón del mostrador de admisión.";
                    return "Habitaciones investigadas: " + visited.Count + "/" + RoomsToInvestigate + ". Están al otro lado de la reja.";
                case O_TAPE:
                    if (!m.HasDoc("c2_ev_dibujo")) return "El armario de la enfermería pide el orden de la ronda. Quizá alguien lo dibujó (habitación 03).";
                    if (!m.HasDoc("c2_ev_lista")) return "El dibujo usa números de PACIENTE. Busca la lista de pacientes para saber sus habitaciones.";
                    return "Convierte los pacientes del dibujo (016, 008, 011, 013) en sus habitaciones y ábrelo en la enfermería.";
                case O_OBS:
                    if (!g.inv.Has("tarjeta_acceso")) return "La sala de observación necesita una tarjeta de acceso (armario de la enfermería).";
                    return "La sala de observación está al norte de la galería. Lee el informe de la mesa.";
                case O_POWER:
                    {
                        int placed = R != null && R.panel != null ? R.panel.fuses : 0;
                        int have = g.inv.Count("fusible");
                        return "Fusibles: " + (placed + have) + "/2 (" + placed + " colocados). Panel en la sala de control; sigue el protocolo pegado al lado.";
                    }
                case O_PASS:
                    {
                        int n = (m.HasDoc("c2_clave1") ? 1 : 0) + (m.HasDoc("c2_clave2") ? 1 : 0) + (m.HasDoc("c2_clave3") ? 1 : 0);
                        return "Fragmentos: " + n + "/3 · I: caja del archivo (código = horas de vigilia del 017) · II: celda 017 · III: escritorio de la sala de control.";
                    }
            }
            return null;
        }
    }

    /// <summary>
    /// Eventos de terror del Capítulo 2: con condiciones, tiempos de espera y sin repetir el mismo susto seguido.
    /// </summary>
    public class ScareDirectorCh2
    {
        readonly Game g;
        readonly StoryFlowCh2 s;
        LevelRefsCh2 R { get { return g.level as LevelRefsCh2; } }
        float nextRandom;
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly HashSet<string> once = new HashSet<string>();
        float inRoom02;
        readonly Dictionary<Door, float> passed = new Dictionary<Door, float>();

        public ScareDirectorCh2(Game game, StoryFlowCh2 story)
        {
            g = game; s = story;
            nextRandom = Time.time + 45f;
        }

        public void ApplyLoaded()
        {
            if (g.HasFlag("evt:bed02")) once.Add("bed02");
            if (g.HasFlag("evt:room05voice")) once.Add("room05");
            if (g.HasFlag("evt:glass017")) once.Add("glass017");
        }

        bool Ready(string k, float cd) { float t; return !last.TryGetValue(k, out t) || Time.time - t > cd; }
        void Mark(string k) { last[k] = Time.time; }

        public void Tick()
        {
            var p = g.player;
            if (g.state != GState.Playing || g.cutscene || p == null || p.locked || R == null) return;
            string z = g.CurrentZone;
            if (z == "exterior") return;
            var n = R.nurse;
            float dt = Time.deltaTime;

            // --- una luz se apaga durante una persecución
            if (n.State == NurseState.Persecucion && Ready("chase_light", 25f) && !s.FinalActive)
            {
                Mark("chase_light");
                s.BlackoutAround(p.transform.position, 2.2f);
            }

            // --- una cama se mueve (habitación 02, cuando no la miras)
            if (!once.Contains("bed02") && z == "hab02" && R.bed02 != null && n.State == NurseState.Inactiva)
            {
                inRoom02 += dt;
                Vector3 to = R.bed02.transform.position - g.cam.transform.position; to.y = 0f;
                Vector3 f = g.cam.transform.forward; f.y = 0f;
                if (inRoom02 > 2.5f && Vector3.Angle(f, to) > 75f)
                {
                    once.Add("bed02");
                    g.SetFlag("evt:bed02");
                    R.bed02.Move();
                    g.ui.Shock(0.35f);
                    s.After(1.6f, () => g.ui.Toast("La cama se ha movido. Nadie la ha tocado."));
                }
            }
            else if (z != "hab02") inRoom02 = 0f;

            // --- una voz desde una habitación vacía (05)
            if (!once.Contains("room05") && z == "pasillo" && Vector3.Distance(p.transform.position, new Vector3(16f, 0f, 13f)) < 6f && g.HasFlag("unlocked:c2_gate"))
            {
                once.Add("room05");
                g.SetFlag("evt:room05voice");
                g.audioMgr.Play3D("nurse_voice1", g.level.points["room05_voice"], 0.8f, 1.05f, 14f);
                g.ui.Subtitle("", "Desde la habitación 05, vacía: «...¿mamá? ...¿eres tú?...»", 3.5f);
            }

            // --- un paciente aparece detrás de un cristal (galería → habitación 04)
            if (!once.Contains("glass017") && z == "galeria" && g.HasFlag("evt:tape") && n.State == NurseState.Inactiva)
            {
                float x = p.transform.position.x;
                if (x > 1.5f && x < 14f)
                {
                    once.Add("glass017");
                    g.SetFlag("evt:glass017");
                    R.p017.Show(g.level.points["p017_room04"], 0f, 6f, true, 0.9f, false, () => g.ui.Toast("Había alguien en la habitación 04, pegado al cristal."), 1.5f);
                    g.audioMgr.Play3D("glass_knock", new Vector3(8f, 1.6f, 22f), 1f, 1f, 16f);
                }
            }

            // --- una puerta se cierra cuando el jugador pasa
            foreach (var d in g.level.doorList)
            {
                if (d == null || !d.IsOpen || d.locked || d.isExit) continue;
                float dist = Vector3.Distance(new Vector3(d.doorwayCenter.x, 0f, d.doorwayCenter.z), new Vector3(p.transform.position.x, 0f, p.transform.position.z));
                if (dist < 1.0f) passed[d] = Time.time;
            }
            if (Ready("pass_slam", 80f) && n.State == NurseState.Inactiva)
            {
                foreach (var kv in passed)
                {
                    var d = kv.Key;
                    if (d == null || !d.IsOpen || d.locked) continue;
                    float since = Time.time - kv.Value;
                    float dist = Vector3.Distance(d.doorwayCenter, p.transform.position);
                    Vector3 to = d.doorwayCenter - g.cam.transform.position; to.y = 0f;
                    Vector3 f = g.cam.transform.forward; f.y = 0f;
                    if (since > 1.5f && since < 8f && dist > 2.5f && dist < 7f && Vector3.Angle(f, to) > 100f)
                    {
                        Mark("pass_slam");
                        d.Slam();
                        g.ui.Shock(0.3f);
                        break;
                    }
                }
            }

            // --- eventos aleatorios (solo si La Enfermera no está cerca y no hay encuentro)
            if (n.State != NurseState.Inactiva) { nextRandom = Mathf.Max(nextRandom, Time.time + 12f); return; }
            if (s.EncounterActive || s.FinalActive || s.EventRunning) return;
            if (Time.time < nextRandom) return;
            nextRandom = Time.time + Random.Range(35f, 65f);
            TryRandom(z);
        }

        void TryRandom(string z)
        {
            var p = g.player;
            var options = new List<System.Action>();
            if (Ready("flicker", 30f)) options.Add(() => { Mark("flicker"); s.FlickerZone(z, 2.2f); });
            if (Ready("voices", 50f)) options.Add(() =>
            {
                Mark("voices");
                string[] lines = { "«...¿ya es la ronda?...»", "«...no puedo dormir...»", "«...apaga la luz... no, no la apagues...»", "«...está en el pasillo...»" };
                Vector3 pos = FarPoint(8f, 20f);
                g.audioMgr.Play3D("whisper" + Random.Range(0, 3), pos + Vector3.up * 1.5f, 0.9f, Random.Range(0.85f, 1.05f), 26f);
                if (Random.value < 0.6f) g.ui.Subtitle("", lines[Random.Range(0, lines.Length)], 3f);
            });
            if (Ready("steps", 60f)) options.Add(() =>
            {
                Mark("steps");
                g.StartCoroutine(Footsteps(FarPoint(7f, 14f)));
            });
            if (Ready("bang", 90f)) options.Add(() =>
            {
                Mark("bang");
                g.audioMgr.Play3D("bang", p.transform.position - p.transform.forward * 2.2f + Vector3.up * 1.2f, 1f, Random.Range(0.85f, 1f), 15f);
                g.ui.Shock(0.3f);
            });
            if (Ready("drip", 40f)) options.Add(() => { Mark("drip"); g.audioMgr.Play3D("drip", p.transform.position + Random.insideUnitSphere * 3f + Vector3.up, 0.7f, 1f, 8f); });
            if (Ready("hum", 120f) && R.nurse.roundsEnabled) options.Add(() =>
            {
                Mark("hum");
                g.audioMgr.Play3D("nurse_hum", FarPoint(9f, 18f) + Vector3.up * 1.5f, 0.6f, 1f, 22f);
                g.ui.Subtitle("", "Una nana tarareada, lejos. Muy despacio.", 3f);
            });
            if (Ready("knock", 100f) && z == "galeria") options.Add(() => { Mark("knock"); g.audioMgr.Play3D("glass_knock", p.transform.position + Vector3.back * 2.5f + Vector3.up * 1.5f, 0.9f, 1f, 12f); });
            if (options.Count == 0) return;
            options[Random.Range(0, options.Count)]();
        }

        Vector3 FarPoint(float min, float max)
        {
            var p = g.player.transform.position;
            Vector3 best = p + Vector3.forward * min; float bd = -1f;
            foreach (var c in g.level.patrolPoints)
            {
                float d = Vector3.Distance(c, p);
                if (d > min && d < max && Random.value > 0.4f) return c;
                if (d > bd && d < max * 1.5f) { bd = d; best = c; }
            }
            return best;
        }

        IEnumerator Footsteps(Vector3 at)
        {
            Vector3 dir = Random.insideUnitSphere; dir.y = 0f; dir.Normalize();
            for (int i = 0; i < 6; i++)
            {
                g.audioMgr.Play3D("nurse_step", at + dir * i * 0.75f, 0.7f, Random.Range(0.92f, 1.05f), 18f);
                yield return new WaitForSeconds(0.62f);
            }
        }
    }
}

using System.Collections;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Parte del director del juego dedicada al Capítulo 2: construcción del Pabellón C, introducción cinematográfica,
    /// inicio/continuación/reintento, captura por La Enfermera y final del capítulo.
    /// </summary>
    public partial class Game
    {
        /// <summary>Capítulo en curso (1 o 2). El menú principal siempre usa el escenario del Capítulo 1.</summary>
        public int chapter = 1;
        public int timesChased;
        public NurseAI nurse;
        public Patient017 p017;
        public float nurseDetection = 14f;
        public float nurseChase = 22f;
        /// <summary>0 = menú principal; 2 = empezar directamente en el Capítulo 2 (escena de pruebas).</summary>
        public int startChapter;

        StoryFlowCh2 story2;
        AudioSource introSrc, introSpeaker;

        public LevelRefsCh2 Level2 { get { return level as LevelRefsCh2; } }
        public StoryFlowCh2 Story2 { get { return story2; } }

        void InitChapterSupport()
        {
            story2 = new StoryFlowCh2(this);
        }

        void Start()
        {
            if (startChapter != 2) return;
            if (SaveSystem.HasSave(2)) ContinueChapter2();
            else StartChapter2(true);
        }

        // ================================================================ amenaza actual (HUD, miedo, guardado)
        public float ThreatDanger
        {
            get
            {
                if (nurse != null) return nurse.Danger;
                return observer != null ? observer.Danger : 0f;
            }
        }

        public string ThreatLabel
        {
            get
            {
                if (nurse != null) return nurse.StatusLabel;
                if (observer == null) return null;
                if (observer.State == ObsState.Persecucion) return "TE PERSIGUE";
                if (observer.State == ObsState.Busqueda && observer.Danger > 0.5f) return "TE ESTÁ BUSCANDO";
                return null;
            }
        }

        bool Ch2SafeToSave(out string why)
        {
            why = "";
            if (story2 != null && (story2.FinalActive || story2.EventRunning || story2.EncounterActive))
            {
                why = "Ahora no se puede guardar.";
                return false;
            }
            return true;
        }

        public void OnNurseDetected()
        {
            timesDetected++;
            ui.Warn("TE HA VISTO · ¡HUYE O ESCÓNDETE!");
        }

        public void OnNurseChase() { timesChased++; }

        // ================================================================ mundo
        void BuildWorldCh2(Transform wr)
        {
            story = story2;
            story.Reset();
            scares = null;
            observer = null;
            CurrentZone = "exterior";
            foreach (var n in ProcAudio.Ch2All) audioMgr.Clip(n);   // se sintetiza ahora (durante el fundido) y no a mitad de partida
            level = LevelBuilderCh2.BuildCh2(wr);
            nurse = Level2.nurse;
            nurse.sightRange = nurseDetection;
            nurse.chaseRange = Mathf.Max(nurseChase, nurseDetection + 2f);
            p017 = Level2.p017;
            story2.OnWorldBuilt();
        }

        void DestroyWorldCh2()
        {
            if (introSrc != null) introSrc.Stop();
            nurse = null;
            p017 = null;
        }

        // ================================================================ inicio, continuación y reintento
        /// <summary>Empieza el Capítulo 2 (desde el menú o desde el final del Capítulo 1).</summary>
        public void StartChapter2(bool fresh)
        {
            if (transitioning) return;
            if (fresh) SaveSystem.Delete(2);
            StartCoroutine(Transition(() =>
            {
                DestroyWorld();
                chapter = 2;
                BuildWorld();
                story.NewGame();
                flow = StartCoroutine(IntroCh2());
            }, false));
        }

        public void ContinueChapter2()
        {
            if (transitioning) return;
            var d = SaveSystem.Read(2, Chapters.ObjectiveCount(2));
            if (d == null) { StartChapter2(true); return; }
            StartCoroutine(Transition(() =>
            {
                DestroyWorld();
                chapter = 2;
                BuildWorld();
                ApplySave(d);
                SpawnPlayer(new Vector3(d.px, d.py, d.pz), d.yaw);
                player.battery = d.battery;
                player.SetFlash(d.flashOn, false);
                state = GState.Playing;
                cutscene = false;
                RestoreAmbientMusic();
                ui.Toast("Partida cargada (Capítulo 2 · " + d.savedAt + ").");
            }, true));
        }

        void RetryChapter2()
        {
            if (SaveSystem.HasSave(2)) ContinueChapter2();
            else StartChapter2(true);
        }

        // ================================================================ introducción (≈ 1 minuto, se puede omitir)
        void PlayIntroClip(string clip, float vol)
        {
            if (introSrc == null)
            {
                introSrc = gameObject.AddComponent<AudioSource>();
                introSrc.playOnAwake = false; introSrc.spatialBlend = 0f;
            }
            introSrc.Stop();
            introSrc.clip = audioMgr.Clip(clip);
            introSrc.volume = vol * Settings.Sfx;
            introSrc.Play();
        }

        IEnumerator IntroCh2()
        {
            state = GState.Intro;
            cutscene = true;
            skipIntro = false;
            audioMgr.SetMusic("");
            nurse.ResetAll();
            fadeTarget = 1f; fade = 1f;
            var R2 = Level2;
            var P = level.points;
            var av = level.avatar;
            float dt;

            // 1. Lo que ocurrió al final del capítulo anterior
            SetCam(new Vector3(2.6f, 1.7f, -14.5f), new Vector3(8f, 1.6f, -24f));
            yield return Wait(0.8f);
            if (skipIntro) yield break;
            ui.Caption("Anteriormente · Capítulo 1: El último ingreso", 3.2f);
            yield return Wait(3.6f);
            if (skipIntro) yield break;

            fadeTarget = 0f;
            ui.Location("SANATORIO SANTA AMALIA · PATIO TRASERO", "Madrugada del 14 de noviembre · minutos después de escapar del Pabellón B", 6.5f);
            lightningTimer = 1.4f;
            av.gameObject.SetActive(true);
            var pb = R2.doorPB;
            pb.locked = false;
            Vector3 a = P["intro_pb_inside"], b = P["intro_pb_out"];
            av.transform.position = a;
            av.transform.rotation = Quaternion.LookRotation(b - a);
            av.speed = 1.6f;
            pb.Open(a, false);
            audioMgr.Play3D("door_slam", pb.transform.position, 0.8f, 1.1f, 30f);
            float t = 0f;
            while (t < 1f && !skipIntro)
            {
                dt = Time.deltaTime;
                t += dt / 3.0f;
                av.transform.position = Vector3.Lerp(a, b, t);
                Vector3 head = av.transform.position + Vector3.up * 1.5f;
                cam.transform.position = Vector3.Lerp(new Vector3(2.6f, 1.7f, -14.5f), new Vector3(3.4f, 1.6f, -15.5f), t);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(head - cam.transform.position), dt * 4f);
                yield return null;
            }
            if (skipIntro) yield break;
            pb.Slam();
            pb.locked = true;
            ui.Shock(0.3f);

            // 2. La grabación que encontró antes de salir
            a = b; b = P["intro_listen"];
            av.speed = 0.7f;
            t = 0f;
            while (t < 1f && !skipIntro) { t += Time.deltaTime / 2.0f; av.transform.position = Vector3.Lerp(a, b, t); yield return null; }
            av.speed = 0f;
            if (skipIntro) yield break;
            SetCam(b + new Vector3(1.2f, 1.6f, 1.7f), b + Vector3.up * 1.35f);
            PlayIntroClip("tape_intro", 0.95f);
            ui.PlayLines(StoryText2.IntroTape);
            yield return Wait(13.8f);
            if (skipIntro) yield break;

            // 3. El segundo pabellón
            ui.Location("PABELLÓN C · PACIENTES", "Donde internaban a los pacientes más peligrosos", 6.5f);
            a = b; b = P["intro_door"];
            av.speed = 1f;
            av.transform.rotation = Quaternion.LookRotation(b - a);
            t = 0f;
            while (t < 1f && !skipIntro)
            {
                dt = Time.deltaTime;
                t += dt / 8f;
                av.transform.position = Vector3.Lerp(a, b, t);
                float e = Mathf.SmoothStep(0f, 1f, t);
                cam.transform.position = Vector3.Lerp(new Vector3(-7.5f, 2.7f, -15f), new Vector3(-2.4f, 1.85f, -6.8f), e);
                Vector3 look = Vector3.Lerp(av.transform.position + Vector3.up * 1.5f, new Vector3(0f, 2.4f, 0f), e);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - cam.transform.position), dt * 3f);
                yield return null;
            }
            av.speed = 0f;
            av.transform.rotation = Quaternion.identity;
            if (skipIntro) yield break;

            // 4. El altavoz
            SetCam(new Vector3(-0.9f, 1.55f, -3.6f), R2.speaker.position + Vector3.down * 0.2f);
            introSpeaker = audioMgr.Play3D("pa_voice", R2.speaker.position, 1f, 1f, 30f);
            ui.PlayLines(StoryText2.Speaker);
            t = 0f;
            while (t < 8.8f && !skipIntro)
            {
                t += Time.deltaTime;
                if (Random.value < 0.02f) R2.entranceLamp.Burst(0.25f);
                yield return null;
            }
            if (skipIntro) yield break;

            // 5. Las luces parpadean · «No debiste regresar»
            R2.entranceLamp.Burst(3.2f);
            audioMgr.Play3D("hum", R2.entranceLamp.transform.position, 0.8f, 0.8f, 10f);
            yield return Wait(1.2f);
            if (skipIntro) yield break;
            SetCam(new Vector3(0.7f, 1.6f, -4.6f), new Vector3(0f, 1.3f, 0f));
            PlayIntroClip("final_voice", 1f);
            ui.Subtitle("Voz", "No debiste regresar.", 3.2f);
            ui.Shock(0.45f);
            yield return Wait(3.4f);
            if (skipIntro) yield break;

            // 6. La puerta se abre lentamente
            var door = R2.doorEntrance;
            audioMgr.Play3D("metal_door", door.transform.position, 1f, 0.9f, 30f);
            t = 0f;
            while (t < 1f && !skipIntro)
            {
                dt = Time.deltaTime;
                t += dt / 4.2f;
                door.SetOpenInstant(-95f * Mathf.SmoothStep(0f, 1f, t));
                cam.transform.position = Vector3.Lerp(new Vector3(0.7f, 1.6f, -4.6f), new Vector3(0.3f, 1.6f, -3.3f), t);
                yield return null;
            }
            if (skipIntro) yield break;

            // 7. Título
            fadeTarget = 1f;
            yield return Wait(1.0f);
            if (skipIntro) yield break;
            ui.ChapterTitle(StoryText2.ChapterCard, 4.6f);
            audioMgr.Play2D("stinger2", 0.5f);
            yield return Wait(4.9f);
            if (skipIntro) yield break;
            flow = null;
            FinishIntro();
        }

        void FinishIntroCh2()
        {
            if (introSrc != null) introSrc.Stop();
            if (introSpeaker != null) { introSpeaker.Stop(); introSpeaker = null; }
            ui.ClearIntro();
            ui.ClearSubtitles();
            var R2 = Level2;
            if (level.avatar != null) level.avatar.gameObject.SetActive(false);
            R2.doorPB.SetOpenInstant(0f);
            R2.doorPB.locked = true;
            R2.doorEntrance.locked = false;
            R2.doorEntrance.SetOpenInstant(-95f);
            SpawnPlayer(level.playerStart, level.playerStartYaw);
            player.SetFlash(true, false);
            state = GState.Playing;
            cutscene = false;
            fadeTarget = 0f;
            RestoreAmbientMusic();
            story2.OnIntroFinished();
            RequestSave();
        }

        // ================================================================ captura
        IEnumerator JumpscareCh2()
        {
            cutscene = true;
            overlay = Overlay.None;
            Time.timeScale = 1f;
            ui.StopTape();
            if (player.hidden) player.ExitHide();
            player.locked = true;
            audioMgr.SetMusic("");
            Vector3 camPos = cam.transform.position;
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = player.transform.forward;
            fwd.Normalize();
            nurse.scripted = true;
            nurse.Body.SetVisible(true);
            nurse.transform.position = new Vector3(camPos.x, camPos.y - 1.66f, camPos.z) + fwd * 0.8f;
            nurse.transform.rotation = Quaternion.LookRotation(-fwd);
            nurse.scriptLunge = true; nurse.scriptStare = true; nurse.scriptSpeed = 0f; nurse.scriptCrouch = false;
            nurse.scriptLook = camPos;
            audioMgr.Play2D("nurse_scream", 1f);
            audioMgr.Play2D("stinger2", 0.8f);
            ui.Shock(1f);
            Quaternion baseRot = cam.transform.rotation;
            float t = 0f;
            while (t < 1.05f)
            {
                t += Time.deltaTime;
                cam.transform.rotation = baseRot * Quaternion.Euler(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 2.5f), Random.Range(-4f, 4f));
                nurse.scriptLook = cam.transform.position;
                if (t > 0.8f) fadeTarget = 1f;
                yield return null;
            }
            fadeSpeed = 5f;
            yield return new WaitForSeconds(0.35f);
            fadeSpeed = 1.4f;
            nurse.ResetAll();
            if (story2 != null && Level2 != null && Level2.alarm != null) Level2.alarm.Stop();
            audioMgr.breathTarget = 0f; audioMgr.heartTarget = 0f;
            state = GState.Dead;
            cutscene = false;
            fadeTarget = 0.35f;
            audioMgr.Play2D("thunder", 0.5f);
        }

        // ================================================================ final del capítulo
        public void FinishChapter2()
        {
            if (cutscene || state != GState.Playing) return;
            StartCoroutine(EndingCh2());
        }

        IEnumerator EndingCh2()
        {
            cutscene = true;
            overlay = Overlay.None;
            player.locked = true;
            if (player.hidden) player.ExitHide();
            var R2 = Level2;
            // la puerta se cierra a su espalda
            var door = R2.doorFinal;
            if (door.IsOpen) door.Slam();
            door.locked = true; door.jammed = true;
            level.grid.RefreshDoors();
            nurse.ResetAll();
            audioMgr.Play3D("metal_slam", door.transform.position, 1f, 1f, 40f);
            ui.Shock(0.6f);
            if (R2.alarm != null) R2.alarm.Stop();
            foreach (var l in R2.alarmLights) if (l != null) l.dead = true;
            audioMgr.SetMusic("");
            yield return new WaitForSeconds(0.9f);
            audioMgr.Play3D("door_bang", door.doorwayCenter + Vector3.up * 1.2f, 1f, 0.9f, 25f);
            ui.Shock(0.3f);
            yield return new WaitForSeconds(1.4f);
            // «Ahora ya sabes dónde están»
            PlayIntroClip("final_voice", 1f);
            ui.Subtitle("Voz", StoryText2.FinalVoice, 4.2f);
            float startYaw = player.Yaw;
            float t = 0f;
            while (t < 3.6f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3.6f));
                player.ForceLook(Mathf.LerpAngle(startYaw, 0f, k), Mathf.Lerp(0f, 28f, k));
                yield return null;
            }
            fadeSpeed = 0.8f;
            fadeTarget = 1f;
            while (fade < 0.99f) yield return null;
            fadeSpeed = 1.4f;
            mission.Complete(StoryFlowCh2.O_SURVIVE);
            Campaign.CompleteChapter2(playTime, mission.EvidenceCount);
            SaveSystem.Delete(2);
            audioMgr.SetMusic("music_menu");
            audioMgr.breathTarget = 0f; audioMgr.heartTarget = 0f;
            state = GState.Ending;
            cutscene = false;
            ui.BeginEndingScreen();
            yield return new WaitForSeconds(0.5f);
            fadeTarget = 0f;
        }
    }
}

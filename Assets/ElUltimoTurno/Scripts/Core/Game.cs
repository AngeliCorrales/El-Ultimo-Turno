using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    public enum GState { Boot, Menu, Intro, Playing, Dead, Ending }
    public enum Overlay { None, Pause, Inventory, Journal, Reading, Combination, Keypad, Options, OrderLock, SwitchPanel, Terminal, Examine, Monitor }

    /// <summary>
    /// Director del juego: crea la cámara (único AudioListener), el audio, la interfaz y el nivel;
    /// gestiona menú, introducción, partida, pausa, guardado, derrota y final del capítulo.
    /// </summary>
    public partial class Game : MonoBehaviour
    {
        public static Game I;

        public Camera cam;
        public AudioManager audioMgr;
        public GameUI ui;
        public readonly Inventory inv = new Inventory();
        public readonly Mission mission = new Mission();
        public IStory story;
        StoryFlow story1;   // flujo del Capítulo 1 (el del Capítulo 2 vive en Game.Ch2.cs)
        public ScareDirector scares;
        public LevelRefs level;
        public PlayerController player;
        public ObserverAI observer;

        public GState state = GState.Boot;
        public Overlay overlay = Overlay.None;
        public bool cutscene;
        public float playTime;
        public int timesDetected;
        public string CurrentZone { get; private set; }

        public float fade = 1f;
        public float fadeTarget = 1f;
        public float fadeSpeed = 1.4f;

        public float observerDetection = 13f;
        public float observerChase = 22f;

        readonly HashSet<string> flags = new HashSet<string>();
        Transform worldRoot;
        ParticleSystem rain;
        float lightningTimer = 6f;
        float menuT;
        bool pendingSave;
        bool insideCtx;
        bool ctxInit;
        bool skipIntro;
        Coroutine flow;
        bool transitioning;

        public bool CanControl { get { return state == GState.Playing && overlay == Overlay.None && !cutscene && player != null; } }

        // ================================================================ arranque
        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            CurrentZone = "exterior";
            Settings.Load();
            Time.timeScale = 1f;

            var cgo = new GameObject("Camara_Principal");
            cgo.tag = "MainCamera";
            cam = cgo.AddComponent<Camera>();
            cgo.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.012f, 0.018f);
            cam.fieldOfView = 55f;

            audioMgr = gameObject.AddComponent<AudioManager>();
            audioMgr.Init();
            ui = gameObject.AddComponent<GameUI>();
            story1 = new StoryFlow(this);
            story = story1;
            InitChapterSupport();

            SetupRender();
            CreateRain();
            BuildWorld();
            EnterMenu();
        }

        void SetupRender()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.032f, 0.035f, 0.045f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.014f, 0.017f, 0.024f);
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.reflectionIntensity = 0.15f;
        }

        void CreateRain()
        {
            var go = new GameObject("Lluvia");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = 0.025f;
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.55f, 0.6f, 0.7f, 0.35f);
            main.playOnAwake = false;
            var em = rain.emission;
            em.rateOverTime = 1500f;
            var sh = rain.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 0.5f, 26f);
            var vel = rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-15f);
            vel.z = new ParticleSystem.MinMaxCurve(0.4f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1f;
            r.material = MatLib.Particle(new Color(0.55f, 0.6f, 0.7f, 0.35f));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            rain.Play();
        }

        void BuildWorld()
        {
            flags.Clear();
            inv.Clear();
            mission.Configure(Chapters.ObjectiveCount(chapter));
            mission.Reset();
            playTime = 0f; timesDetected = 0; timesChased = 0;
            CurrentZone = "exterior";
            player = null;
            var wr = new GameObject("MUNDO");
            worldRoot = wr.transform;
            if (chapter == 2) { BuildWorldCh2(worldRoot); ctxInit = false; ApplyContext(false); return; }
            story = story1;
            story.Reset();
            level = LevelBuilder.Build(worldRoot);
            observer = level.observer;
            observer.detectionDistance = observerDetection;
            observer.chaseDistance = observerChase;
            scares = new ScareDirector(this, level);
            ctxInit = false;
            ApplyContext(false);
        }

        void DestroyWorld()
        {
            cam.transform.SetParent(null, true);
            audioMgr.StopAllWorld();
            if (worldRoot != null) DestroyImmediate(worldRoot.gameObject);
            worldRoot = null;
            level = null; player = null; observer = null;
            DestroyWorldCh2();
        }

        // ================================================================ flags
        public bool HasFlag(string f) { return flags.Contains(f); }
        public void SetFlag(string f) { flags.Add(f); }
        public void ClearFlag(string f) { flags.Remove(f); }

        public void Noise(Vector3 pos, float radius)
        {
            if (observer != null && state == GState.Playing) observer.HearNoise(pos, radius);
            if (nurse != null && state == GState.Playing) nurse.HearNoise(pos, radius);
        }

        // ================================================================ estados
        void EnterMenu()
        {
            state = GState.Menu;
            overlay = Overlay.None;
            cutscene = false;
            Time.timeScale = 1f;
            menuT = 0f;
            ui.ResetMenu();
            audioMgr.SetMusic("music_menu");
            audioMgr.breathTarget = 0f; audioMgr.heartTarget = 0f;
            fadeTarget = 0f;
            if (observer != null) { observer.scripted = true; observer.Body.SetVisible(false); observer.transform.position = new Vector3(4.2f, 0f, -3.2f); observer.transform.rotation = Quaternion.Euler(0f, 195f, 0f); observer.scriptLook = new Vector3(0f, 2f, -30f); observer.scriptStare = true; }
        }

        public void StartNewGame()
        {
            if (transitioning) return;
            SaveSystem.Delete(1);
            StartCoroutine(Transition(() =>
            {
                DestroyWorld();
                chapter = 1;
                BuildWorld();
                story.NewGame();
                flow = StartCoroutine(Intro());
            }, false));
        }

        public void ContinueGame()
        {
            if (transitioning) return;
            var d = SaveSystem.Read(1, Chapters.ObjectiveCount(1));
            if (d == null) { StartNewGame(); return; }
            StartCoroutine(Transition(() =>
            {
                DestroyWorld();
                chapter = 1;
                BuildWorld();
                ApplySave(d);
                SpawnPlayer(new Vector3(d.px, d.py, d.pz), d.yaw);
                player.battery = d.battery;
                player.SetFlash(d.flashOn, false);
                state = GState.Playing;
                cutscene = false;
                RestoreAmbientMusic();
                ui.Toast("Partida cargada (" + d.savedAt + ").");
            }, true));
        }

        public void RetryFromCheckpoint()
        {
            if (chapter == 2) { RetryChapter2(); return; }
            if (SaveSystem.HasSave(1)) ContinueGame();
            else StartNewGame();
        }

        public void ReturnToMenu()
        {
            if (transitioning) return;
            StartCoroutine(Transition(() =>
            {
                DestroyWorld();
                chapter = 1;
                BuildWorld();
                EnterMenu();
            }, true));
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator Transition(System.Action mid, bool fadeIn)
        {
            transitioning = true;
            Time.timeScale = 1f;
            overlay = Overlay.None;
            fadeTarget = 1f;
            while (fade < 0.99f) yield return null;
            if (flow != null) { StopCoroutine(flow); flow = null; }
            mid();
            yield return null;
            yield return null;
            if (fadeIn) fadeTarget = 0f;
            transitioning = false;
        }

        void SpawnPlayer(Vector3 pos, float yaw)
        {
            var go = new GameObject("Jugador");
            go.transform.SetParent(level.root, false);
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            player = go.AddComponent<PlayerController>();
            player.Init(cam, pos, yaw);
            CurrentZone = level.ZoneAt(pos);
            ctxInit = false;
        }

        // ================================================================ introducción
        IEnumerator Intro()
        {
            state = GState.Intro;
            cutscene = true;
            skipIntro = false;
            audioMgr.SetMusic("");
            observer.ResetAll();
            fadeTarget = 1f; fade = 1f;
            SetCam(new Vector3(16f, 6f, -38f), new Vector3(0f, 3.5f, 0f));
            yield return Wait(1.2f);
            if (skipIntro) yield break;
            ui.Caption("25 años después del incidente", 3.4f);
            yield return Wait(4.0f);
            if (skipIntro) yield break;

            fadeTarget = 0f;
            ui.Location("SANATORIO SANTA AMALIA · PABELLÓN B", 5.5f);
            lightningTimer = 2.2f;
            yield return CamMove(new Vector3(16f, 6f, -38f), new Vector3(8f, 4.2f, -33f), new Vector3(0f, 3.5f, 0f), new Vector3(0f, 3f, 0f), 6.5f);
            if (skipIntro) yield break;

            var av = level.avatar;
            av.gameObject.SetActive(true);
            Vector3 a = new Vector3(-7.4f, 0f, -29.4f), b = new Vector3(0f, 0f, -27.6f);
            av.transform.position = a;
            av.transform.rotation = Quaternion.LookRotation(b - a);
            av.speed = 1f;
            float t = 0f;
            while (t < 1f && !skipIntro)
            {
                t += Time.deltaTime / 6f;
                av.transform.position = Vector3.Lerp(a, b, t);
                if (t > 0.85f) av.transform.rotation = Quaternion.Slerp(av.transform.rotation, Quaternion.identity, Time.deltaTime * 3f);
                Vector3 head = av.transform.position + Vector3.up * 1.6f;
                cam.transform.position = Vector3.Lerp(new Vector3(-12f, 1.3f, -34f), new Vector3(-3.5f, 1.5f, -32.5f), t);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(head - cam.transform.position), Time.deltaTime * 4f);
                yield return null;
            }
            av.speed = 0f;
            av.transform.rotation = Quaternion.identity;
            if (skipIntro) yield break;

            SetCam(new Vector3(0.55f, 1.8f, -29.1f), new Vector3(0f, 3.2f, 0f));
            audioMgr.PlayUI("paper", 0.8f);
            ui.ShowEnvelope(true);
            yield return Wait(8.5f);
            if (skipIntro) yield break;
            ui.ShowEnvelope(false);
            ui.IntroObjective("Investiga el Sanatorio Santa Amalia", 3f);
            yield return Wait(2.6f);
            if (skipIntro) yield break;
            fadeTarget = 1f;
            yield return Wait(0.9f);
            if (skipIntro) yield break;
            flow = null;
            FinishIntro();
        }

        void FinishIntro()
        {
            if (state != GState.Intro) return;
            if (flow != null) { StopCoroutine(flow); flow = null; }
            if (chapter == 2) { FinishIntroCh2(); return; }
            ui.ShowEnvelope(false);
            ui.ClearIntro();
            if (level.avatar != null) level.avatar.gameObject.SetActive(false);
            SpawnPlayer(level.playerStart, level.playerStartYaw);
            player.SetFlash(true, false);
            state = GState.Playing;
            cutscene = false;
            fadeTarget = 0f;
            RestoreAmbientMusic();
            ui.Toast("WASD moverse · Shift correr · Ctrl agacharse · E interactuar · F linterna · I inventario · J diario");
            RequestSave();
        }

        IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s && !skipIntro) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator CamMove(Vector3 a, Vector3 b, Vector3 la, Vector3 lb, float dur)
        {
            float t = 0f;
            while (t < 1f && !skipIntro)
            {
                t += Time.deltaTime / dur;
                float e = Mathf.SmoothStep(0f, 1f, t);
                SetCam(Vector3.Lerp(a, b, e), Vector3.Lerp(la, lb, e));
                yield return null;
            }
        }

        void SetCam(Vector3 pos, Vector3 look)
        {
            cam.transform.SetParent(null, true);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            cam.fieldOfView = 55f;
        }

        // ================================================================ guardado
        public void RequestSave() { pendingSave = true; }

        bool SafeToSave(out string why)
        {
            why = "";
            if (state != GState.Playing || cutscene || player == null) { why = "Ahora no se puede guardar."; return false; }
            if (player.hidden) { why = "No puedes guardar mientras estás escondido."; return false; }
            if (observer != null && (observer.State == ObsState.Persecucion || observer.State == ObsState.Busqueda || observer.State == ObsState.Investigacion))
            { why = "No puedes guardar ahora: algo te está buscando."; return false; }
            if (nurse != null && nurse.BlocksSave)
            { why = "No puedes guardar ahora: La Enfermera te está buscando."; return false; }
            if (chapter == 2 && !Ch2SafeToSave(out why)) return false;
            return true;
        }

        public bool ManualSave()
        {
            string why;
            if (!SafeToSave(out why)) { ui.Toast(why); audioMgr.PlayUI("error", 0.5f); return false; }
            DoSave();
            return true;
        }

        void DoSave()
        {
            var d = new SaveData();
            d.chapter = chapter;
            d.objectives = (bool[])mission.done.Clone();
            d.docs.AddRange(mission.docs);
            d.items.AddRange(inv.ids);
            d.counts.AddRange(inv.counts);
            d.flags.AddRange(flags);
            Vector3 p = player.transform.position;
            d.px = p.x; d.py = p.y + 0.05f; d.pz = p.z; d.yaw = player.Yaw;
            d.battery = player.battery;
            d.flashOn = player.FlashOn;
            d.playTime = playTime;
            d.timesDetected = timesDetected;
            d.timesChased = timesChased;
            d.checkpoint = CurrentZone;
            SaveSystem.Write(d);
            if (chapter == 1) Campaign.RememberChapter1Docs(mission.docs);
            pendingSave = false;
            ui.SavedIndicator();
        }

        void ApplySave(SaveData d)
        {
            flags.Clear();
            foreach (var f in d.flags) flags.Add(f);
            inv.Load(d.items, d.counts);
            mission.Reset();
            for (int i = 0; i < mission.done.Length && i < d.objectives.Length; i++) mission.done[i] = d.objectives[i];
            mission.docs.AddRange(d.docs);
            playTime = d.playTime;
            timesDetected = d.timesDetected;
            timesChased = d.timesChased;
            foreach (var it in level.byId.Values) if (it != null) it.Restore();
            level.grid.RefreshDoors();
            story.ApplyLoaded();
        }

        // ================================================================ eventos de juego
        public void OnDetected()
        {
            timesDetected++;
            ui.Warn("TE HA VISTO · ¡CORRE!");
        }

        public void RestoreAmbientMusic()
        {
            if (state == GState.Menu) audioMgr.SetMusic("music_menu");
            else if (state == GState.Playing) audioMgr.SetMusic(chapter == 2 ? "drone_ch2" : "drone");
        }

        public void OnCaught()
        {
            if (state != GState.Playing || cutscene) return;
            if (chapter == 2) { StartCoroutine(JumpscareCh2()); return; }
            StartCoroutine(Jumpscare());
        }

        IEnumerator Jumpscare()
        {
            cutscene = true;
            overlay = Overlay.None;
            Time.timeScale = 1f;
            ui.StopTape();
            player.locked = true;
            audioMgr.SetMusic("");
            Vector3 camPos = cam.transform.position;
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = player.transform.forward;
            fwd.Normalize();
            observer.scripted = true;
            observer.Body.SetVisible(true);
            observer.transform.position = new Vector3(camPos.x, camPos.y - 2.12f, camPos.z) + fwd * 0.95f;
            observer.transform.rotation = Quaternion.LookRotation(-fwd);
            observer.scriptLunge = true; observer.scriptStare = true; observer.scriptSpeed = 0f;
            observer.scriptLook = camPos;
            audioMgr.Play2D("scream", 1f);
            audioMgr.Play2D("stinger", 0.8f);
            ui.Shock(1f);
            Quaternion baseRot = cam.transform.rotation;
            float t = 0f;
            while (t < 1.0f)
            {
                t += Time.deltaTime;
                cam.transform.rotation = baseRot * Quaternion.Euler(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 2.5f), Random.Range(-4f, 4f));
                observer.scriptLook = cam.transform.position;
                if (t > 0.75f) fadeTarget = 1f;
                yield return null;
            }
            fadeSpeed = 5f;
            yield return new WaitForSeconds(0.35f);
            fadeSpeed = 1.4f;
            observer.ResetAll();
            audioMgr.breathTarget = 0f; audioMgr.heartTarget = 0f;
            state = GState.Dead;
            cutscene = false;
            fadeTarget = 0.35f;
            audioMgr.Play2D("thunder", 0.5f);
        }

        public void StartEnding()
        {
            if (cutscene || state != GState.Playing) return;
            StartCoroutine(Ending());
        }

        IEnumerator Ending()
        {
            cutscene = true;
            overlay = Overlay.None;
            player.locked = true;
            if (player.hidden) player.ExitHide();
            var door = level.exitDoor;
            door.isExit = false;
            door.Open(player.transform.position, false);
            audioMgr.Play2D("unlock", 0.8f);
            yield return new WaitForSeconds(1.0f);

            // ruido detrás
            audioMgr.Play3D("bang", player.transform.position - player.transform.forward * 3f + Vector3.up * 1.2f, 1f, 0.9f, 20f);
            ui.Shock(0.4f);
            yield return new WaitForSeconds(0.5f);
            float startYaw = player.Yaw;
            float t = 0f;
            while (t < 1f) { t += Time.deltaTime / 0.85f; player.ForceLook(startYaw + 180f * Mathf.SmoothStep(0f, 1f, t), 0f); yield return null; }

            // El Observador aparece al fondo
            observer.ResetAll();
            observer.scripted = true;
            Vector3 op = level.points["end_observer"];
            observer.transform.position = op;
            observer.transform.rotation = Quaternion.LookRotation(Flat(player.transform.position - op));
            observer.Body.SetVisible(true);
            observer.scriptStare = true; observer.scriptSpeed = 0f; observer.scriptLunge = false;
            observer.scriptLook = player.head.position;
            yield return new WaitForSeconds(0.9f);
            audioMgr.Play2D("stinger", 0.9f);
            audioMgr.Play3D("scream", observer.Body.HeadPos, 1f, 0.95f, 40f);
            audioMgr.SetMusic("music_chase");
            observer.scriptSpeed = 4.5f; observer.scriptLunge = true;
            t = 0f;
            float endYaw = startYaw;
            float yawNow = player.Yaw;
            Vector3 pStart = player.transform.position;
            Vector3 pEnd = level.points["exit_outside"];
            player.cc.enabled = false;
            float turn = 0f;
            while (t < 3.2f)
            {
                float dt = Time.deltaTime;
                t += dt;
                // El Observador corre hacia la puerta y se detiene en el umbral
                Vector3 target = new Vector3(15f, 0f, 22.6f);
                Vector3 to = Flat(target - observer.transform.position);
                if (to.magnitude > 0.2f)
                {
                    observer.transform.position += to.normalized * Mathf.Min(to.magnitude, 4.5f * dt);
                    observer.transform.rotation = Quaternion.LookRotation(to);
                }
                else observer.scriptSpeed = 0f;
                observer.scriptLook = player.head.position;
                if (t > 0.5f)
                {
                    turn = Mathf.Min(1f, turn + dt / 0.45f);
                    player.ForceLook(Mathf.LerpAngle(yawNow, endYaw, Mathf.SmoothStep(0f, 1f, turn)), 0f);
                }
                if (t > 0.8f)
                {
                    float k = Mathf.Clamp01((t - 0.8f) / 2.4f);
                    player.transform.position = Vector3.Lerp(pStart, pEnd, k);
                    player.head.localPosition = new Vector3(0f, 1.62f + Mathf.Sin(t * 16f) * 0.05f, 0f);
                }
                if (t > 2.0f) fadeTarget = 1f;
                yield return null;
            }
            while (fade < 0.99f) yield return null;
            observer.ResetAll();
            mission.Complete(9);
            audioMgr.SetMusic("music_menu");
            audioMgr.breathTarget = 0f; audioMgr.heartTarget = 0f;
            Campaign.CompleteChapter1(mission.docs, playTime, timesDetected);
            SaveSystem.Delete(1);
            state = GState.Ending;
            cutscene = false;
            ui.BeginEndingScreen();
            yield return new WaitForSeconds(0.5f);
            fadeTarget = 0f;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v; }

        // ================================================================ overlays
        public void OpenOverlay(Overlay o)
        {
            overlay = o;
            ui.OnOverlayOpened(o);
        }

        public void CloseOverlay()
        {
            if (overlay == Overlay.Reading) ui.StopTape();
            overlay = Overlay.None;
        }

        // ================================================================ bucle
        void Update()
        {
            float udt = Time.unscaledDeltaTime;
            fade = Mathf.MoveTowards(fade, fadeTarget, udt * fadeSpeed);

            if (state == GState.Intro && GameInput.Skip && flow != null && !skipIntro)
            {
                skipIntro = true;
                StartCoroutine(SkipIntroRoutine());
            }

            if (state == GState.Playing && !cutscene && !transitioning)
            {
                if (GameInput.Pause)
                {
                    if (overlay == Overlay.None) OpenOverlay(Overlay.Pause);
                    else if (overlay == Overlay.Options) overlay = Overlay.Pause;
                    else CloseOverlay();
                }
                else if (GameInput.Inventory && !player.hidden)
                {
                    if (overlay == Overlay.None) OpenOverlay(Overlay.Inventory);
                    else if (overlay == Overlay.Inventory) CloseOverlay();
                }
                else if (GameInput.Journal)
                {
                    if (overlay == Overlay.None) OpenOverlay(Overlay.Journal);
                    else if (overlay == Overlay.Journal) CloseOverlay();
                }
            }

            // Los monitores de vigilancia (Capítulo 2) no pausan el juego: el mundo sigue vivo mientras miras.
            Time.timeScale = (state == GState.Playing && overlay != Overlay.None && overlay != Overlay.Monitor && !cutscene) ? 0f : 1f;

            bool cursor = state == GState.Menu || state == GState.Dead || state == GState.Ending || (state == GState.Playing && overlay != Overlay.None);
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursor;

            if (state == GState.Playing && overlay == Overlay.None)
            {
                if (!cutscene) playTime += Time.deltaTime;
                if (player != null && level != null)
                {
                    string z = level.ZoneAt(player.transform.position);
                    if (z != CurrentZone) { CurrentZone = z; story.OnZoneEnter(z); }
                }
                story.Tick(Time.deltaTime);
                if (scares != null) scares.Tick();
                if (pendingSave) { string why; if (SafeToSave(out why)) DoSave(); }
            }

            if (state == GState.Menu) UpdateMenuCamera(udt);

            bool inside = player != null && level != null && level.IsInside(player.transform.position);
            ApplyContext(inside);
            UpdateLightning(Time.deltaTime, inside);
        }

        IEnumerator SkipIntroRoutine()
        {
            fadeTarget = 1f;
            while (fade < 0.99f) yield return null;
            FinishIntro();
        }

        void LateUpdate()
        {
            if (rain != null && cam != null) rain.transform.position = cam.transform.position + Vector3.up * 7f;
        }

        void UpdateMenuCamera(float dt)
        {
            menuT += dt;
            float a = -25f + Mathf.Sin(menuT * 0.06f) * 32f;
            float r = 31f;
            Vector3 pos = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, 3.4f + Mathf.Sin(menuT * 0.11f) * 0.8f, -Mathf.Cos(a * Mathf.Deg2Rad) * r - 2f);
            SetCam(pos, new Vector3(-6f, 3.6f, 0f));
        }

        void ApplyContext(bool inside)
        {
            if (level == null) return;
            if (ctxInit && inside == insideCtx) return;
            ctxInit = true;
            insideCtx = inside;
            foreach (var kv in level.zoneLights)
            {
                bool ext = kv.Key == "exterior";
                foreach (var l in kv.Value) if (l != null) l.suppressed = ext ? inside : !inside;
            }
            foreach (var l in level.exteriorLights) if (l != null && l.GetComponentInParent<LightFlicker>() == null) l.enabled = !inside;
            if (level.moon != null) level.moon.enabled = !inside;
            RenderSettings.fogDensity = inside ? 0.05f : 0.032f;
            audioMgr.rainTarget = inside ? 0.12f : 0.55f;
            audioMgr.windTarget = inside ? 0.07f : 0.4f;
            audioMgr.humTarget = inside ? 0.1f : 0f;
            if (rain != null)
            {
                if (inside) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (!rain.isPlaying) rain.Play();
            }
        }

        void UpdateLightning(float dt, bool inside)
        {
            if (state != GState.Menu && state != GState.Intro && state != GState.Playing) return;
            if (state == GState.Playing && overlay != Overlay.None) return;
            lightningTimer -= dt;
            if (lightningTimer > 0f) return;
            lightningTimer = state == GState.Menu ? Random.Range(9f, 18f) : Random.Range(16f, 34f);
            StartCoroutine(Lightning(inside));
        }

        IEnumerator Lightning(bool inside)
        {
            var moon = level != null ? level.moon : null;
            bool showFigure = state == GState.Menu && observer != null && Random.value < 0.55f;
            if (!inside && moon != null)
            {
                float b = moon.intensity;
                if (showFigure) observer.Body.SetVisible(true);
                moon.intensity = 2.4f; yield return new WaitForSeconds(0.06f);
                moon.intensity = b; yield return new WaitForSeconds(0.08f);
                moon.intensity = 1.6f; yield return new WaitForSeconds(0.1f);
                moon.intensity = b;
                if (showFigure && observer != null) observer.Body.SetVisible(false);
            }
            yield return new WaitForSeconds(Random.Range(0.5f, 2.2f));
            audioMgr.Play2D("thunder", inside ? 0.3f : 0.7f);
        }

        public void UseItem(string id)
        {
            var def = ItemDB.Get(id);
            if (def == null) return;
            switch (id)
            {
                case "pilas":
                    if (player.battery >= 99f) { ui.Toast("La batería ya está llena."); return; }
                    inv.Remove("pilas");
                    player.AddBattery(40f);
                    audioMgr.Play2D("flash_click", 0.8f);
                    ui.Toast("Has cambiado las pilas de la linterna (+40%).");
                    break;
                case "linterna":
                    player.SetFlash(!player.FlashOn);
                    break;
                case "llave_recepcion":
                case "llave_archivo":
                case "llave_pabellon":
                    ui.Toast("Las llaves se usan solas al interactuar con la puerta correcta.");
                    break;
                case "tarjeta_acceso":
                    ui.Toast("La tarjeta se usa sola al acercarla a un lector de tarjetas.");
                    break;
                case "fusible":
                    ui.Toast("Los fusibles se colocan en el panel eléctrico de la sala de control.");
                    break;
                default:
                    if (!string.IsNullOrEmpty(def.docId)) { overlay = Overlay.Reading; ui.OpenDocDirect(def.docId); }
                    break;
            }
        }
    }
}

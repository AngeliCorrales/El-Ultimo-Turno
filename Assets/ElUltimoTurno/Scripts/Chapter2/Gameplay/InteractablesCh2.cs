using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    // ==================================================================== PUZLE 1: ARMARIO CON CIERRE DE SECUENCIA
    /// <summary>Armario de medicación de la enfermería. Se abre introduciendo las habitaciones en el orden de la ronda.</summary>
    public class OrderLockCabinet : Interactable
    {
        public Transform door;
        public float openAngle = -105f;
        public bool solved, open;
        public Renderer lamp;
        public int fails;
        Material lampMat;
        float t;
        Quaternion baseRot;
        bool inited;

        public void Setup()
        {
            if (door != null) { baseRot = door.localRotation; inited = true; }
            if (lamp != null) lampMat = lamp.material;
            SetLamp();
        }

        void SetLamp()
        {
            if (lampMat != null) MatLib.SetEmission(lampMat, solved ? new Color(0.1f, 1f, 0.3f) * 2f : new Color(1f, 0.08f, 0.05f) * 2f);
        }

        public override string Prompt
        {
            get
            {
                if (!solved) return "Examinar el cierre del armario (secuencia de 4 habitaciones)";
                return open ? "Cerrar el armario" : "Abrir el armario";
            }
        }

        public override void Interact(PlayerController p)
        {
            if (!solved) { G.ui.OpenOrderLock(this); return; }
            SetOpen(!open);
        }

        public void SetOpen(bool v)
        {
            open = v;
            G.audioMgr.Play3D("door_open", transform.position, 0.55f, 1.35f);
            if (v) G.SetFlag("open:" + id); else G.ClearFlag("open:" + id);
        }

        /// <summary>Comprueba la secuencia (números de habitación 1..5).</summary>
        public bool TryCode(List<int> seq)
        {
            if (seq.Count != StoryText2.RoundOrder.Length) return false;
            for (int i = 0; i < seq.Count; i++) if (seq[i] != StoryText2.RoundOrder[i]) return false;
            return true;
        }

        public void Solve()
        {
            solved = true;
            G.SetFlag("solved:" + id);
            SetLamp();
            G.audioMgr.Play3D("unlock", transform.position, 1f);
            SetOpen(true);
            G.story.OnPuzzleSolved(id);
        }

        public void Fail()
        {
            fails++;
            G.audioMgr.Play3D("door_locked", transform.position, 1f, 0.8f, 18f);
            G.story.OnPuzzleFailed(id);
        }

        void Update()
        {
            if (!inited || door == null) return;
            float target = open ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.deltaTime * 2.2f);
            door.localRotation = baseRot * Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, t), 0f);
        }

        void OnDestroy() { if (lampMat != null) Destroy(lampMat); }

        public override void Restore()
        {
            if (G.HasFlag("solved:" + id)) { solved = true; SetLamp(); }
            if (G.HasFlag("open:" + id)) { open = true; t = 1f; if (inited) door.localRotation = baseRot * Quaternion.Euler(0f, openAngle, 0f); }
        }
    }

    // ==================================================================== PUZLE 2: PANEL ELÉCTRICO
    /// <summary>
    /// Panel eléctrico de la sala de control: 2 fusibles y 5 interruptores
    /// (A Iluminación · B Cámaras · C Ventilación · D Puertas · E Principal).
    /// Secuencia válida: A → B → D, con C apagado, y E al final.
    /// </summary>
    public class ElectricPanel : Interactable
    {
        public const int Breakers = 5;
        public static readonly string[] Names = { "ILUMINACIÓN", "CÁMARAS", "VENTILACIÓN", "PUERTAS", "PRINCIPAL" };
        public int fuses;
        public bool powered;
        public readonly bool[] on = new bool[Breakers];
        public readonly List<int> order = new List<int>();
        public Transform[] levers = new Transform[Breakers];
        public Renderer[] lamps = new Renderer[Breakers];
        public GameObject[] fuseVisuals = new GameObject[2];
        public int overloads;
        Material[] lampMats;

        public void Setup()
        {
            lampMats = new Material[Breakers];
            for (int i = 0; i < Breakers; i++) if (lamps[i] != null) lampMats[i] = lamps[i].material;
            Refresh();
        }

        public override string Prompt
        {
            get
            {
                if (powered) return "Panel eléctrico (en funcionamiento)";
                if (fuses < 2 && G.inv.Count("fusible") > 0) return "Colocar fusibles en el panel eléctrico";
                return "Usar el panel eléctrico";
            }
        }

        public override void Interact(PlayerController p)
        {
            if (powered) { G.ui.Toast("El suministro está restablecido. Los interruptores ya no responden."); return; }
            int have = G.inv.Count("fusible");
            if (fuses < 2 && have > 0)
            {
                int n = Mathf.Min(2 - fuses, have);
                G.inv.Remove("fusible", n);
                fuses += n;
                G.SetFlag("panel:fuses" + fuses);
                G.audioMgr.Play3D("breaker", transform.position, 0.8f, 1.3f);
                G.ui.Toast(fuses >= 2 ? "Has colocado los dos fusibles. Ahora sigue el protocolo de arranque." : "Has colocado un fusible (1/2). Falta otro.");
                Refresh();
                G.story.OnPuzzleSolved("panel_fuse");
            }
            G.ui.OpenSwitchPanel(this);
        }

        public void Toggle(int i)
        {
            if (powered || i < 0 || i >= Breakers - 1) return;
            if (fuses < 2)
            {
                G.audioMgr.PlayUI("error", 0.5f);
                G.ui.PanelMessage("Sin fusibles el panel no responde (" + fuses + "/2).", false);
                return;
            }
            on[i] = !on[i];
            if (on[i]) order.Add(i); else order.Remove(i);
            G.audioMgr.Play3D("breaker", transform.position, 0.9f, on[i] ? 1f : 0.85f);
            Refresh();
        }

        /// <summary>Acciona el interruptor PRINCIPAL y evalúa la secuencia.</summary>
        public bool Main()
        {
            if (powered) return true;
            if (fuses < 2)
            {
                G.audioMgr.PlayUI("error", 0.5f);
                G.ui.PanelMessage("Sin fusibles el panel no responde (" + fuses + "/2).", false);
                return false;
            }
            on[4] = true;
            Refresh();
            G.audioMgr.Play3D("breaker", transform.position, 1f, 0.7f);
            bool ok = !on[2] && order.Count == 3 && order[0] == 0 && order[1] == 1 && order[2] == 3;
            if (ok)
            {
                powered = true;
                G.SetFlag("solved:panel");
                Refresh();
                G.story.OnPuzzleSolved("panel");
                return true;
            }
            overloads++;
            for (int i = 0; i < Breakers; i++) on[i] = false;
            order.Clear();
            Refresh();
            G.story.OnPuzzleFailed("panel");
            return false;
        }

        public string Diagnose()
        {
            if (on[2]) return "SOBRECARGA: la ventilación averiada quemó la línea.";
            if (order.Count < 3) return "SOBRECARGA: faltaban circuitos por activar antes del principal.";
            if (order.IndexOf(1) < order.IndexOf(0)) return "ERROR: las cámaras se activaron sin iluminación.";
            if (order.IndexOf(3) < order.IndexOf(1)) return "ERROR: las puertas se activaron sin cámaras.";
            return "SOBRECARGA: secuencia incorrecta.";
        }

        void Refresh()
        {
            for (int i = 0; i < Breakers; i++)
            {
                if (levers[i] != null) levers[i].localRotation = Quaternion.Euler(on[i] || powered ? -35f : 35f, 0f, 0f);
                if (lampMats != null && lampMats[i] != null)
                {
                    Color c = powered ? new Color(0.1f, 1f, 0.3f) : (on[i] ? new Color(1f, 0.65f, 0.1f) : (fuses >= 2 ? new Color(0.35f, 0.05f, 0.03f) : Color.black));
                    MatLib.SetEmission(lampMats[i], c * 2f);
                }
            }
            for (int i = 0; i < fuseVisuals.Length; i++) if (fuseVisuals[i] != null) fuseVisuals[i].SetActive(i < fuses);
        }

        void OnDestroy() { if (lampMats != null) foreach (var m in lampMats) if (m != null) Destroy(m); }

        public override void Restore()
        {
            if (G.HasFlag("panel:fuses2")) fuses = 2;
            else if (G.HasFlag("panel:fuses1")) fuses = 1;
            if (G.HasFlag("solved:panel")) { powered = true; fuses = 2; for (int i = 0; i < Breakers; i++) on[i] = i != 2; }
            Refresh();
        }
    }

    // ==================================================================== PUZLE 3: TERMINAL DE CONTRASEÑA
    public class PasswordTerminal : Interactable
    {
        public bool solved;
        public int fails;
        public Door door;
        public Renderer screen;
        Material screenMat;

        public void Setup()
        {
            if (screen != null) screenMat = screen.material;
            Refresh();
        }

        bool Powered { get { return G != null && G.HasFlag("solved:panel"); } }

        public void Refresh()
        {
            if (screenMat == null) return;
            Color c = !Powered ? Color.black : (solved ? new Color(0.1f, 0.9f, 0.3f) : new Color(0.15f, 0.55f, 0.25f));
            MatLib.SetEmission(screenMat, c * 1.2f);
        }

        public override string Prompt
        {
            get
            {
                if (!Powered) return "Terminal de acceso (sin energía)";
                if (solved) return "Terminal: acceso concedido";
                return "Usar el terminal de acceso restringido";
            }
        }

        public override void Interact(PlayerController p)
        {
            if (!Powered) { G.audioMgr.Play3D("card_bad", transform.position, 0.6f); G.ui.Toast("La pantalla está apagada. El pabellón no tiene energía."); return; }
            if (solved) { G.ui.Toast("La puerta de la zona restringida está abierta."); return; }
            G.ui.OpenTerminal(this);
        }

        public static string Normalize(string s)
        {
            if (s == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s.ToUpperInvariant())
            {
                char c = ch;
                switch (c) { case 'Á': c = 'A'; break; case 'É': c = 'E'; break; case 'Í': c = 'I'; break; case 'Ó': c = 'O'; break; case 'Ú': case 'Ü': c = 'U'; break; }
                if (c != ' ' && c != '-' && c != '.') sb.Append(c);
            }
            return sb.ToString();
        }

        public bool Try(string entry)
        {
            if (Normalize(entry) == StoryText2.Password)
            {
                solved = true;
                G.SetFlag("solved:terminal");
                Refresh();
                G.audioMgr.Play3D("card_ok", transform.position, 1f);
                if (door != null) door.Unlock(true);
                G.story.OnPuzzleSolved("terminal");
                return true;
            }
            fails++;
            G.audioMgr.Play3D("card_bad", transform.position, 1f);
            G.story.OnPuzzleFailed("terminal");
            return false;
        }

        void OnDestroy() { if (screenMat != null) Destroy(screenMat); }

        public override void Restore()
        {
            if (G.HasFlag("solved:terminal")) { solved = true; if (door != null) { door.locked = false; door.jammed = false; } }
            Refresh();
        }
    }

    // ==================================================================== MONITORES DE VIGILANCIA
    /// <summary>Cámaras de seguridad reales: una cámara renderiza a textura lo que ocurre en el pabellón.</summary>
    public class SurveillanceSystem : MonoBehaviour
    {
        public Camera cam;
        public RenderTexture rt;
        public readonly List<Vector3> positions = new List<Vector3>();
        public readonly List<Vector3> targets = new List<Vector3>();
        public readonly List<string> names = new List<string>();
        public readonly List<Renderer> screens = new List<Renderer>();
        /// <summary>Pantallas que solo funcionan con la energía restablecida (sala de control).</summary>
        public readonly List<Renderer> powerScreens = new List<Renderer>();
        public readonly List<Light> glows = new List<Light>();
        public bool powered;
        public int current;
        public float glitchUntil;
        public bool forceOn;
        Material screenMat, offMat;
        float sweep;

        public Material ScreenMaterial { get { return screenMat; } }

        public void Setup()
        {
            rt = new RenderTexture(512, 320, 16);
            rt.name = "EUT2_Vigilancia";
            rt.Create();
            var go = new GameObject("CamaraVigilancia");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.fieldOfView = 74f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.depth = -5f;
            cam.enabled = false;
            screenMat = MatLib.Make(new Color(0.02f, 0.02f, 0.02f), null, 0.85f);
            if (screenMat.HasProperty("_EmissionMap")) screenMat.SetTexture("_EmissionMap", rt);
            MatLib.SetEmission(screenMat, new Color(0.75f, 0.85f, 0.8f));
            offMat = MatLib.Make(new Color(0.03f, 0.035f, 0.035f), Tex.Static, 0.9f);
            MatLib.SetEmission(offMat, new Color(0.08f, 0.09f, 0.09f));
            SetCam(0);
        }

        public void AddCam(string n, Vector3 pos, Vector3 look) { names.Add(n); positions.Add(pos); targets.Add(look); }

        public void SetCam(int i)
        {
            if (positions.Count == 0) return;
            current = ((i % positions.Count) + positions.Count) % positions.Count;
            glitchUntil = Time.unscaledTime + 0.35f;
            cam.transform.position = positions[current];
            cam.transform.rotation = Quaternion.LookRotation(targets[current] - positions[current]);
        }

        public string CurrentName { get { return names.Count > 0 ? names[current] : ""; } }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || cam == null) return;
            bool watching = g.overlay == Overlay.Monitor;
            bool near = g.player != null && (g.CurrentZone == "observacion" || g.CurrentZone == "control");
            bool active = g.state == GState.Playing && (watching || near || forceOn);
            cam.enabled = active;
            // barrido lento de la cámara (como una cámara de seguridad real)
            sweep += Time.deltaTime * 0.35f;
            if (positions.Count > 0)
            {
                Vector3 dir = targets[current] - positions[current];
                dir = Quaternion.Euler(0f, Mathf.Sin(sweep) * 12f, 0f) * dir;
                cam.transform.rotation = Quaternion.LookRotation(dir);
            }
            bool glitch = Time.unscaledTime < glitchUntil;
            foreach (var r in screens) if (r != null) r.sharedMaterial = (active && !glitch && (powered || !powerScreens.Contains(r))) ? screenMat : offMat;
            foreach (var l in glows) if (l != null) { l.enabled = active; l.intensity = 0.35f + Random.Range(-0.05f, 0.05f); }
            if (glitch && offMat != null)
            {
                var off = new Vector2(Random.value, Random.value);
                if (offMat.HasProperty("_MainTex")) offMat.SetTextureOffset("_MainTex", off);
                if (offMat.HasProperty("_BaseMap")) offMat.SetTextureOffset("_BaseMap", off);
            }
        }

        void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (screenMat != null) Destroy(screenMat);
            if (offMat != null) Destroy(offMat);
        }
    }

    public class MonitorConsole : Interactable
    {
        public SurveillanceSystem system;
        public override string Prompt { get { return "Usar los monitores de vigilancia"; } }
        public override void Interact(PlayerController p)
        {
            if (system == null) return;
            G.audioMgr.Play3D("key_click", transform.position, 0.8f);
            G.ui.OpenMonitor(system);
            var s = G.story as StoryFlowCh2;
            if (s != null) s.OnMonitorOpened(system);
        }
    }

    // ==================================================================== OBJETO EXAMINABLE DE CERCA
    public class Examinable : Interactable
    {
        public Transform visual;
        public string title = "Objeto";
        [TextArea] public string text = "";
        public string docId;          // si se indica, queda registrado en el diario
        public string sound;          // sonido al examinar (p. ej. la caja de música)
        public float viewScale = 1f;
        public string verb = "Examinar";
        public bool examined;

        public override string Prompt { get { return verb + ": " + title; } }

        public override void Interact(PlayerController p)
        {
            examined = true;
            G.SetFlag("examined:" + id);
            if (!string.IsNullOrEmpty(sound)) G.audioMgr.Play3D(sound, transform.position, 0.8f, 1f, 12f);
            else G.audioMgr.PlayUI("pickup", 0.5f);
            if (!string.IsNullOrEmpty(docId)) G.story.OnDocRead(docId);
            G.ui.OpenExamine(this);
            var s = G.story as StoryFlowCh2;
            if (s != null) s.OnExamined(id);
        }

        public override void Restore() { if (G.HasFlag("examined:" + id)) examined = true; }
    }

    // ==================================================================== CERROJO (BLOQUEO TEMPORAL DE PUERTAS)
    /// <summary>
    /// Cerrojo interior de una habitación: bloquea la puerta durante un tiempo.
    /// La Enfermera no puede atravesarla: la golpea hasta que el cerrojo cede.
    /// </summary>
    public class DoorBolt : Interactable
    {
        public Door door;
        public Bounds room;              // interior de la habitación
        public Vector3 outsidePoint;     // punto del pasillo frente a la puerta
        public Transform bar;
        public float duration = 28f;
        public float strength = 7f;      // segundos de golpes que aguanta
        public float cooldown = 20f;
        public bool bolted;
        float left, health, readyAt;
        string savedMsg;
        Vector3 barOpen, barShut;
        bool inited;

        public void Setup()
        {
            if (bar != null) { barOpen = bar.localPosition; barShut = barOpen + new Vector3(0.14f, 0f, 0f); inited = true; }
        }

        public float Remaining { get { return bolted ? left : 0f; } }
        public float Health01 { get { return bolted ? Mathf.Clamp01(health / strength) : 0f; } }

        public override string Prompt
        {
            get
            {
                if (bolted) return "Quitar el cerrojo (" + Mathf.CeilToInt(left) + " s)";
                if (Time.time < readyAt) return "El cerrojo está atascado...";
                return "Echar el cerrojo (bloquea la puerta un tiempo)";
            }
        }

        public bool PlayerInside { get { var p = G.player; return p != null && room.Contains(new Vector3(p.transform.position.x, room.center.y, p.transform.position.z)); } }

        public override void Interact(PlayerController p)
        {
            if (bolted) { Release(false); return; }
            if (Time.time < readyAt) { G.audioMgr.Play3D("door_locked", transform.position, 0.6f); return; }
            if (door.locked && !bolted) { G.ui.Toast("La puerta ya está bloqueada."); return; }
            if (door.IsOpen) door.Close();
            bolted = true;
            left = duration;
            health = strength;
            savedMsg = door.lockedMessage;
            door.locked = true;
            door.jammed = false;
            door.lockedMessage = "Tiene el cerrojo echado.";
            if (G.level != null && G.level.grid != null) G.level.grid.RefreshDoors();
            G.audioMgr.Play3D("unlock", transform.position, 0.9f, 0.8f);
            G.ui.Toast("Has echado el cerrojo. Aguantará un tiempo... no para siempre.");
        }

        public void Release(bool broken)
        {
            if (!bolted) return;
            bolted = false;
            readyAt = Time.time + cooldown;
            door.locked = false;
            door.lockedMessage = savedMsg;
            if (G.level != null && G.level.grid != null) G.level.grid.RefreshDoors();
            if (broken)
            {
                G.audioMgr.Play3D("metal_slam", door.transform.position, 1f, 1.1f, 30f);
                G.ui.Shock(0.5f);
                G.ui.Toast("¡El cerrojo ha cedido!");
            }
            else G.audioMgr.Play3D("unlock", transform.position, 0.7f, 1.1f);
        }

        /// <summary>La Enfermera golpea la puerta.</summary>
        public void Damage(float dt, Vector3 from)
        {
            if (!bolted) return;
            health -= dt;
            if (health <= 0f)
            {
                Release(true);
                door.Open(from, false);
            }
        }

        void Update()
        {
            if (inited && bar != null) bar.localPosition = Vector3.Lerp(bar.localPosition, bolted ? barShut : barOpen, Time.deltaTime * 10f);
            if (!bolted) return;
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                Release(false);
                if (PlayerInside) G.ui.Toast("El cerrojo se ha soltado solo.");
            }
        }
    }

    // ==================================================================== INTERRUPTOR DE LUZ
    public class LightSwitch : Interactable
    {
        public readonly List<LightFlicker> lights = new List<LightFlicker>();
        public bool on = true;
        public Transform toggle;

        public override string Prompt { get { return on ? "Apagar la luz" : "Encender la luz"; } }

        public override void Interact(PlayerController p)
        {
            Set(!on, true);
            var s = G.story as StoryFlowCh2;
            if (s != null) s.OnLightSwitch(this);
        }

        public void Set(bool v, bool sound)
        {
            on = v;
            foreach (var l in lights) if (l != null) l.dead = !v;
            if (toggle != null) toggle.localRotation = Quaternion.Euler(v ? -20f : 20f, 0f, 0f);
            if (sound) G.audioMgr.Play3D("flash_click", transform.position, 0.8f, 0.8f);
            if (v) G.ClearFlag("lightoff:" + id); else G.SetFlag("lightoff:" + id);
        }

        public override void Restore() { if (G.HasFlag("lightoff:" + id)) Set(false, false); }
    }

    /// <summary>Objeto que puede moverse en un evento (cama que se desplaza, silla que gira...).</summary>
    public class MovingProp : MonoBehaviour
    {
        public Vector3 toPos;
        public Vector3 toEuler;
        public float duration = 1.2f;
        public string sound = "bed_screech";
        public bool moved;

        public void Move()
        {
            if (moved) return;
            moved = true;
            StartCoroutine(Run());
        }

        System.Collections.IEnumerator Run()
        {
            Vector3 a = transform.localPosition;
            Quaternion ra = transform.localRotation, rb = Quaternion.Euler(toEuler);
            if (Game.I != null && !string.IsNullOrEmpty(sound)) { Game.I.audioMgr.Play3D(sound, transform.position, 1f, 1f, 18f); Game.I.Noise(transform.position, 8f); }
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float e = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(a, toPos, e);
                transform.localRotation = Quaternion.Slerp(ra, rb, e);
                yield return null;
            }
        }

        public void SetMovedInstant()
        {
            moved = true;
            transform.localPosition = toPos;
            transform.localRotation = Quaternion.Euler(toEuler);
        }
    }
}

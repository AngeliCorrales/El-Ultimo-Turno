using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>Base de todo objeto con el que se puede interactuar con la tecla E.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string id = "";
        public virtual bool Available { get { return true; } }
        public abstract string Prompt { get; }
        public abstract void Interact(PlayerController p);
        /// <summary>Recupera el estado desde los flags de la partida guardada.</summary>
        public virtual void Restore() { }
        protected static Game G { get { return Game.I; } }
    }

    // ==================================================================== PUERTA
    public class Door : Interactable
    {
        public string displayName = "la puerta";
        public bool locked, jammed, isExit;
        public string keyId;
        public bool keepKey;                 // tarjetas de acceso: no se gastan al usarlas
        public string lockedMessage = "Está cerrada con llave.";
        public float openAngle = 100f;
        public Vector3 doorwayCenter;
        public float width = 1.5f;
        public bool alongX = true;

        float target, current, speed = 140f;
        bool closing, slamming;
        Quaternion baseRot;
        Collider[] cols;
        bool inited;

        public bool IsOpen { get { return Mathf.Abs(target) > 1f; } }
        public float OpenAmount { get { return Mathf.Abs(current) / openAngle; } }

        public void Init()
        {
            if (inited) return;
            baseRot = transform.localRotation;
            cols = GetComponentsInChildren<Collider>();
            inited = true;
        }

        public void SetCollidersEnabled(bool e)
        {
            Init();
            foreach (var c in cols) if (c != null) c.enabled = e;
        }

        public override string Prompt
        {
            get
            {
                if (locked)
                {
                    if (isExit) return "Puerta principal (bloqueo electromagnético)";
                    if (!jammed && !string.IsNullOrEmpty(keyId) && G.inv.Has(keyId)) return "Abrir con: " + ItemDB.Name(keyId);
                    return "Abrir " + displayName + " (cerrada)";
                }
                if (isExit) return "Salir del sanatorio";
                return (IsOpen ? "Cerrar " : "Abrir ") + displayName;
            }
        }

        public override void Interact(PlayerController p)
        {
            var g = G;
            if (locked)
            {
                g.audioMgr.Play3D("door_locked", transform.position, 0.8f);
                if (isExit) { g.ui.Toast("Bloqueo electromagnético. El panel junto a la puerta pide un código de 4 dígitos."); return; }
                if (jammed) { g.ui.Toast("La puerta no cede. Algo la sostiene desde el otro lado."); return; }
                if (!string.IsNullOrEmpty(keyId) && g.inv.Has(keyId))
                {
                    string keyName = ItemDB.Name(keyId);
                    Unlock(true);
                    if (keepKey) g.ui.Toast("Has usado: " + keyName + ".");
                    else
                    {
                        g.inv.Remove(keyId);
                        g.ui.Toast("Has usado: " + keyName + ". La llave se queda en la cerradura.");
                    }
                    g.story.OnDoorUnlocked(id);
                    Open(p.transform.position, true);
                    return;
                }
                g.ui.Toast(lockedMessage);
                return;
            }
            if (isExit) { g.StartEnding(); return; }
            if (IsOpen) Close(); else Open(p.transform.position, true);
        }

        public void Unlock(bool sound)
        {
            locked = false; jammed = false;
            if (G != null)
            {
                G.SetFlag("unlocked:" + id);
                if (G.level != null && G.level.grid != null) G.level.grid.RefreshDoors();
                if (sound) G.audioMgr.Play3D("unlock", transform.position, 0.9f);
            }
        }

        Vector3 ClosedForward()
        {
            Init();
            Quaternion pr = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            return pr * baseRot * Vector3.forward;
        }

        public void Open(Vector3 from, bool byPlayer)
        {
            if (locked || IsOpen) return;
            Init();
            Vector3 to = from - transform.position;
            float side = Vector3.Dot(to, ClosedForward());
            target = side >= 0f ? openAngle : -openAngle;
            speed = 140f; closing = false; slamming = false;
            if (G != null)
            {
                G.audioMgr.Play3D("door_open", transform.position, 0.75f, Random.Range(0.9f, 1.08f));
                if (byPlayer) G.Noise(transform.position, 7f);
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            target = 0f; speed = 140f; closing = true; slamming = false;
            if (G != null) G.audioMgr.Play3D("door_open", transform.position, 0.45f, 0.8f);
        }

        public void Slam()
        {
            if (!IsOpen) return;
            target = 0f; speed = 560f; closing = true; slamming = true;
            if (G != null) { G.audioMgr.Play3D("door_slam", transform.position, 1f, 1f, 35f); G.Noise(transform.position, 10f); }
        }

        public void SetOpenInstant(float angle)
        {
            Init();
            target = current = angle;
            transform.localRotation = baseRot * Quaternion.Euler(0f, current, 0f);
        }

        void Update()
        {
            if (!inited) return;
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, speed * Time.deltaTime);
            transform.localRotation = baseRot * Quaternion.Euler(0f, current, 0f);
            if (closing && Mathf.Approximately(current, 0f))
            {
                closing = false;
                if (!slamming && G != null) G.audioMgr.Play3D("door_close", transform.position, 0.7f);
            }
        }

        public override void Restore()
        {
            if (G.HasFlag("unlocked:" + id)) { locked = false; jammed = false; }
        }
    }

    // ==================================================================== CAJÓN / ARMARIO
    public class Drawer : Interactable
    {
        public string displayName = "el cajón";
        public Transform slide;
        public Vector3 closedLocal, openLocal;
        public bool rotateInstead;          // para puertas de armario
        public float rotateAngle = -100f;
        public string itemId;
        public int itemCount = 1;
        public GameObject itemVisual;
        public bool combo;
        public string comboCode;             // si está vacío se usa StoryText.DrawerCode (Capítulo 1)
        public string comboTitle;            // título de la ventana del candado
        public string comboDesc;             // descripción bajo el título
        public System.Func<string> comboHint; // pista dinámica según lo descubierto
        public string emptyText;
        public bool isOpen, taken, solved;
        float t;
        Quaternion baseRot;
        bool inited;

        void Init()
        {
            if (inited || slide == null) return;
            baseRot = slide.localRotation;
            inited = true;
        }

        bool HasItem { get { return !string.IsNullOrEmpty(itemId) && !taken; } }

        public override string Prompt
        {
            get
            {
                if (combo && !solved) return "Examinar el candado de " + displayName;
                if (!isOpen) return "Abrir " + displayName;
                if (HasItem) return "Coger: " + ItemDB.Name(itemId) + (itemCount > 1 ? " x" + itemCount : "");
                return "Cerrar " + displayName;
            }
        }

        public override void Interact(PlayerController p)
        {
            var g = G;
            if (combo && !solved) { g.ui.OpenCombination(this); return; }
            if (!isOpen)
            {
                SetOpen(true);
                if (!HasItem && !string.IsNullOrEmpty(emptyText)) g.ui.Toast(emptyText);
                return;
            }
            if (HasItem)
            {
                if (!g.inv.Add(itemId, itemCount)) { g.ui.Toast("Inventario lleno."); g.audioMgr.PlayUI("error", 0.5f); return; }
                taken = true;
                if (itemVisual != null) itemVisual.SetActive(false);
                g.SetFlag("taken:" + id);
                g.audioMgr.PlayUI("pickup", 0.8f);
                g.ui.Toast("Obtenido: " + ItemDB.Name(itemId) + (itemCount > 1 ? " x" + itemCount : ""));
                g.story.OnPicked(itemId);
                return;
            }
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            Init();
            isOpen = open;
            if (G != null)
            {
                G.audioMgr.Play3D(rotateInstead ? "door_open" : "drawer", transform.position, 0.6f, rotateInstead ? 1.4f : 1f);
                if (open) G.SetFlag("open:" + id); else G.ClearFlag("open:" + id);
            }
        }

        public void Solve()
        {
            solved = true;
            G.SetFlag("solved:" + id);
            G.audioMgr.Play3D("unlock", transform.position, 1f);
            SetOpen(true);
            G.story.OnPuzzleSolved(id);
        }

        void Update()
        {
            if (slide == null) return;
            Init();
            float target = isOpen ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.deltaTime * 2.5f);
            float s = Mathf.SmoothStep(0f, 1f, t);
            if (rotateInstead) slide.localRotation = baseRot * Quaternion.Euler(0f, rotateAngle * s, 0f);
            else slide.localPosition = Vector3.Lerp(closedLocal, openLocal, s);
        }

        public override void Restore()
        {
            if (G.HasFlag("taken:" + id)) { taken = true; if (itemVisual != null) itemVisual.SetActive(false); }
            if (G.HasFlag("solved:" + id)) solved = true;
            if (G.HasFlag("open:" + id)) { Init(); isOpen = true; }
        }
    }

    // ==================================================================== OBJETO RECOGIBLE / EVIDENCIA
    public class Pickup : Interactable
    {
        public string itemId;
        public int count = 1;
        public string docId;
        public string displayName = "objeto";
        public string verb = "Coger";
        public bool taken;

        public override string Prompt { get { return verb + ": " + displayName; } }

        public override void Interact(PlayerController p)
        {
            var g = G;
            if (!string.IsNullOrEmpty(itemId) && !g.inv.Add(itemId, count))
            {
                g.ui.Toast("Inventario lleno.");
                g.audioMgr.PlayUI("error", 0.5f);
                return;
            }
            taken = true;
            g.SetFlag("taken:" + id);
            g.audioMgr.PlayUI(string.IsNullOrEmpty(docId) ? "pickup" : "paper", 0.9f);
            g.ui.Toast("Obtenido: " + displayName + (count > 1 ? " x" + count : ""));
            gameObject.SetActive(false);
            g.story.OnPicked(!string.IsNullOrEmpty(itemId) ? itemId : docId);
            if (!string.IsNullOrEmpty(docId)) g.ui.OpenDoc(docId);
        }

        public override void Restore()
        {
            if (G.HasFlag("taken:" + id)) { taken = true; gameObject.SetActive(false); }
        }
    }

    // ==================================================================== DOCUMENTO FIJO (tablones, dibujos...)
    public class Readable : Interactable
    {
        public string docId;
        public string displayName = "documento";
        public string verb = "Leer";

        public override string Prompt { get { return verb + ": " + displayName; } }

        public override void Interact(PlayerController p)
        {
            G.audioMgr.PlayUI("paper", 0.7f);
            G.story.OnDocRead(docId);
            G.ui.OpenDoc(docId);
        }
    }

    // ==================================================================== ESCONDITE
    public class HidingSpot : Interactable
    {
        public string displayName = "la taquilla";
        public string prompt;               // texto propio (p. ej. "Esconderse debajo de la cama")
        public bool underBed;               // escondite bajo una cama
        public Transform camPoint;
        public Vector3 exitPos;
        public float exitYaw;
        public Vector3 frontPos;

        public override string Prompt { get { return !string.IsNullOrEmpty(prompt) ? prompt : "Esconderse en " + displayName; } }

        public override void Interact(PlayerController p)
        {
            p.EnterHide(this);
        }
    }

    // ==================================================================== TELÉFONO
    public class Phone : Interactable
    {
        public bool ringing, answered;
        AudioSource ring;
        float ringLeft;

        public void Setup()
        {
            ring = G.audioMgr.AttachLoop(gameObject, "phone_ring", 0.9f, 26f, false);
        }

        public void StartRinging(float maxTime)
        {
            if (answered || ringing) return;
            ringing = true;
            ringLeft = maxTime;
            if (ring != null) ring.Play();
        }

        void Update()
        {
            if (!ringing) return;
            ringLeft -= Time.deltaTime;
            if (ringLeft <= 0f)
            {
                ringing = false;
                if (ring != null) ring.Stop();
                G.SetFlag("evt:phone_done");
            }
        }

        public override string Prompt { get { return ringing ? "Contestar el teléfono" : "Examinar el teléfono antiguo"; } }

        public override void Interact(PlayerController p)
        {
            var g = G;
            if (ringing)
            {
                ringing = false; answered = true;
                if (ring != null) ring.Stop();
                g.SetFlag("evt:phone_done");
                g.audioMgr.Play2D("phone_voice", 0.95f);
                g.ui.PlayLines(StoryText.Phone);
                g.story.OnPhoneAnswered();
                return;
            }
            g.ui.Toast("El cable del teléfono está cortado. No hay tono.");
        }
    }

    // ==================================================================== TELEVISOR
    public class TVSet : Interactable
    {
        public Renderer screen;
        public Light glow;
        public bool on;
        Material mat;
        AudioSource src;

        public void Setup()
        {
            if (screen != null) mat = screen.material;
            src = G.audioMgr.AttachLoop(gameObject, "tv_static", 0.55f, 16f, false);
            SetOn(false);
        }

        public void SetOn(bool v)
        {
            on = v;
            if (src != null) { if (v) src.Play(); else src.Stop(); }
            if (glow != null) glow.enabled = v;
            if (mat != null && !v) MatLib.SetEmission(mat, Color.black);
        }

        void Update()
        {
            if (!on || mat == null) return;
            var off = new Vector2(Random.value, Random.value);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureOffset("_BaseMap", off);
            if (mat.HasProperty("_MainTex")) mat.SetTextureOffset("_MainTex", off);
            float k = Random.Range(0.5f, 0.9f);
            MatLib.SetEmission(mat, new Color(k, k, k * 1.08f) * 0.9f);
            if (glow != null) glow.intensity = Random.Range(0.5f, 1.0f);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }

        public override string Prompt { get { return on ? "Apagar el televisor" : "Encender el televisor"; } }

        public override void Interact(PlayerController p)
        {
            SetOn(!on);
            G.audioMgr.Play3D("flash_click", transform.position, 0.8f);
            if (!on) G.ui.Toast("La pantalla se apaga. Durante un instante, la imagen de una figura se queda grabada en el cristal.");
        }
    }

    // ==================================================================== RADIO
    public class Radio : Interactable
    {
        public bool on, played;
        AudioSource src;

        public void Setup()
        {
            src = G.audioMgr.AttachLoop(gameObject, "radio", 0.75f, 18f, false);
        }

        public void TurnOn()
        {
            on = true; played = true;
            if (src != null) src.Play();
        }

        public override string Prompt { get { return on ? "Apagar la radio" : "Examinar la radio"; } }

        public override void Interact(PlayerController p)
        {
            if (on)
            {
                on = false;
                if (src != null) src.Stop();
                G.audioMgr.Play3D("flash_click", transform.position, 0.8f);
                G.ui.Toast("Silencio. La radio no tiene pilas... y aun así sonaba.");
                return;
            }
            G.ui.Toast(played ? "La radio está muerta. El compartimento de las pilas está vacío." : "Una radio antigua. No tiene pilas.");
        }
    }

    // ==================================================================== PANEL DE CÓDIGO (SALIDA)
    public class Keypad : Interactable
    {
        public bool solved;
        public Renderer lamp;
        public Light lampLight;
        public Door exitDoor;
        public GameObject chains;
        Material lampMat;

        public void Setup()
        {
            if (lamp != null) lampMat = lamp.material;
            SetLamp(false);
        }

        void SetLamp(bool ok)
        {
            Color c = ok ? new Color(0.1f, 1f, 0.3f) : new Color(1f, 0.08f, 0.05f);
            if (lampMat != null) MatLib.SetEmission(lampMat, c * 2.5f);
            if (lampLight != null) lampLight.color = c;
        }

        void OnDestroy() { if (lampMat != null) Destroy(lampMat); }

        public override string Prompt { get { return solved ? "Panel desbloqueado" : "Usar el panel de código"; } }

        public override void Interact(PlayerController p)
        {
            if (solved) { G.ui.Toast("El bloqueo está desactivado. La puerta principal está abierta."); return; }
            G.ui.OpenKeypad(this);
        }

        public void Solve()
        {
            solved = true;
            G.SetFlag("solved:keypad");
            SetLamp(true);
            if (exitDoor != null) exitDoor.Unlock(true);
            if (chains != null) chains.SetActive(false);
            G.audioMgr.Play3D("chains", transform.position, 1f);
            G.story.OnExitUnlocked();
        }

        public override void Restore()
        {
            if (!G.HasFlag("solved:keypad")) return;
            solved = true;
            SetLamp(true);
            if (exitDoor != null) { exitDoor.locked = false; exitDoor.jammed = false; }
            if (chains != null) chains.SetActive(false);
        }
    }
}

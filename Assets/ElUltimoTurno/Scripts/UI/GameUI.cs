using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Interfaz completa (IMGUI, sin dependencias de paquetes): menú principal, opciones, créditos, introducción,
    /// HUD, inventario, diario, lectura/reproducción de evidencias, candado, panel de código, pausa, derrota y final.
    /// Estética: fondo oscuro, texto blanco y rojo como acento. Se escala a cualquier resolución (referencia 1080p).
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        Game G { get { return Game.I; } }
        const float H = 1080f;
        float W;

        static readonly Color cWhite = new Color(0.92f, 0.9f, 0.86f);
        static readonly Color cDim = new Color(0.62f, 0.6f, 0.57f);
        static readonly Color cRed = new Color(0.82f, 0.1f, 0.07f);
        static readonly Color cRedDim = new Color(0.45f, 0.05f, 0.04f);
        static readonly Color cPanel = new Color(0.035f, 0.035f, 0.04f, 0.94f);
        static readonly Color cInk = new Color(0.12f, 0.1f, 0.09f);
        static readonly Color cGreen = new Color(0.3f, 0.85f, 0.4f);

        bool ready;
        GUIStyle sTitle, sSubtitle, sBtn, sBtnSmall, sBtnOff, sBody, sSmall, sLabel, sRedLabel, sObjective, sHint, sPrompt,
                 sToast, sSub, sCaption, sHeader, sPaperTitle, sPaperBody, sDigit, sKey, sWarn, sBig, sStat, sTab, sListItem,
                 sNote, sCenterBody, sKeyInfo;
        Texture2D tWhite, tVignette, tGrain, tGradientLeft, tPaper, tBtnHover, tBtnActive, tClear;
        readonly Dictionary<IconKind, Texture2D> icons = new Dictionary<IconKind, Texture2D>();

        // mensajes
        class Toastm { public string text; public float t; public bool imp; }
        readonly List<Toastm> toasts = new List<Toastm>();
        string subSpeaker, subText; float subUntil;
        TimedLine[] lines; float linesStart;
        string warnText; float warnUntil;
        float flash, flashRed;
        float savedUntil;
        float objFlashUntil;

        // introducción
        string captionText; float captionStart, captionDur;
        string locationText, locationSub; float locationStart, locationDur;
        bool envelope; float envelopeT;
        string introObj; float introObjStart, introObjDur;

        // lectura
        string readDoc;
        Vector2 readScroll;
        AudioSource tapeSrc;

        // puzzles
        Drawer comboDrawer;
        readonly int[] dial = new int[3];
        int dialCursor;
        string pMsg; Color pMsgColor; float pMsgUntil, shakeUntil, closeAt = -1f;
        Keypad keypad;
        string keyEntry = "";
        int keyFails;

        // menús
        enum Page { Main, Options, Credits, ConfirmNew, Chapter2, ConfirmNew2 }
        Page page;
        int selItem;
        int journalTab, journalSel;
        Vector2 journalScroll;
        float endingStart;
        string lastHover = "";
        int activeSlider = -1;

        // ================================================================ API pública
        public void ResetMenu() { page = Page.Main; }

        public void Toast(string text, bool important = false)
        {
            toasts.Add(new Toastm { text = text, t = Time.unscaledTime, imp = important });
            if (toasts.Count > 5) toasts.RemoveAt(0);
        }

        public void ObjectiveCompleted(string title)
        {
            Toast("OBJETIVO COMPLETADO: " + title, true);
            objFlashUntil = Time.unscaledTime + 2.5f;
        }

        public void Subtitle(string speaker, string text, float dur)
        {
            subSpeaker = speaker; subText = text; subUntil = Time.unscaledTime + dur;
        }

        public void PlayLines(TimedLine[] l)
        {
            lines = l; linesStart = Time.unscaledTime;
        }

        public void Warn(string text) { warnText = text; warnUntil = Time.unscaledTime + 2.8f; }

        public void Shock(float amount)
        {
            flash = Mathf.Max(flash, amount * 0.35f);
            flashRed = Mathf.Max(flashRed, amount);
        }

        public void SavedIndicator() { savedUntil = Time.unscaledTime + 2.2f; }

        public void Caption(string t, float d) { captionText = t; captionStart = Time.unscaledTime; captionDur = d; }
        public void Location(string t, float d) { locationText = t; locationStart = Time.unscaledTime; locationDur = d; locationSub = "Noche del 13 de noviembre · 25 años después"; }
        public void Location(string t, string sub, float d) { locationText = t; locationStart = Time.unscaledTime; locationDur = d; locationSub = sub; }
        public void ShowEnvelope(bool v) { envelope = v; if (v) envelopeT = Time.unscaledTime; }
        public void IntroObjective(string t, float d) { introObj = t; introObjStart = Time.unscaledTime; introObjDur = d; }
        public void ClearIntro() { captionText = null; locationText = null; introObj = null; envelope = false; chapterTitle = null; }

        public void BeginEndingScreen() { endingStart = Time.unscaledTime; }

        public void OnOverlayOpened(Overlay o)
        {
            if (o == Overlay.Inventory) selItem = Mathf.Clamp(selItem, 0, Mathf.Max(0, G.inv.ids.Count - 1));
            if (o == Overlay.Journal) { journalSel = 0; journalScroll = Vector2.zero; }
            G.audioMgr.PlayUI("paper", 0.4f);
        }

        public void OpenDoc(string docId)
        {
            G.overlay = Overlay.Reading;
            OpenDocDirect(docId);
        }

        public void OpenDocDirect(string docId)
        {
            readDoc = docId;
            readScroll = Vector2.zero;
            var d = StoryText.Get(docId);
            if (d != null && d.type == DocType.Audio) PlayTape();
        }

        string TapeClip { get { var d = StoryText.Get(readDoc); return d != null && !string.IsNullOrEmpty(d.clip) ? d.clip : "tape"; } }
        TimedLine[] TapeLines { get { var d = StoryText.Get(readDoc); return d != null && d.tape != null ? d.tape : StoryText.Tape; } }

        void PlayTape()
        {
            if (tapeSrc == null)
            {
                tapeSrc = gameObject.AddComponent<AudioSource>();
                tapeSrc.playOnAwake = false; tapeSrc.spatialBlend = 0f; tapeSrc.ignoreListenerPause = true;
            }
            tapeSrc.clip = G.audioMgr.Clip(TapeClip);
            tapeSrc.volume = Settings.Sfx;
            tapeSrc.time = 0f;
            tapeSrc.Play();
        }

        public void StopTape()
        {
            if (tapeSrc != null && tapeSrc.isPlaying) tapeSrc.Stop();
        }

        public void OpenCombination(Drawer d)
        {
            comboDrawer = d;
            dialCursor = 0;
            pMsg = null; closeAt = -1f;
            G.overlay = Overlay.Combination;
            G.audioMgr.PlayUI("ui_click", 0.6f);
        }

        public void OpenKeypad(Keypad k)
        {
            keypad = k;
            keyEntry = "";
            pMsg = null; closeAt = -1f;
            G.overlay = Overlay.Keypad;
            G.audioMgr.PlayUI("beep", 0.5f);
        }

        // ================================================================ recursos
        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        void Init()
        {
            if (ready) return;
            ready = true;
            tWhite = Solid(Color.white);
            tClear = Solid(new Color(0, 0, 0, 0));
            tBtnHover = Solid(new Color(0.55f, 0.06f, 0.04f, 0.35f));
            tBtnActive = Solid(new Color(0.75f, 0.08f, 0.05f, 0.55f));

            int vs = 128;
            tVignette = new Texture2D(vs, vs, TextureFormat.RGBA32, false);
            for (int y = 0; y < vs; y++) for (int x = 0; x < vs; x++)
            {
                float dx = (x - vs / 2f) / (vs / 2f), dy = (y - vs / 2f) / (vs / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tVignette.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d))));
            }
            tVignette.wrapMode = TextureWrapMode.Clamp; tVignette.Apply();

            tGrain = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var r = new System.Random(3);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float v = (float)r.NextDouble(); tGrain.SetPixel(x, y, new Color(v, v, v, 0.05f)); }
            tGrain.wrapMode = TextureWrapMode.Repeat; tGrain.Apply();

            tGradientLeft = new Texture2D(256, 1, TextureFormat.RGBA32, false);
            for (int x = 0; x < 256; x++) tGradientLeft.SetPixel(x, 0, new Color(0, 0, 0, Mathf.Lerp(0.88f, 0f, x / 255f)));
            tGradientLeft.wrapMode = TextureWrapMode.Clamp; tGradientLeft.Apply();

            tPaper = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float n = Tex.Fbm(x / 128f, y / 128f, 4, 4, 9);
                float e = Mathf.Max(Mathf.Abs(x - 64f), Mathf.Abs(y - 64f)) / 64f;
                Color c = Color.Lerp(new Color(0.88f, 0.84f, 0.73f), new Color(0.7f, 0.62f, 0.47f), n * 0.6f + Mathf.Max(0f, e - 0.8f) * 2f);
                tPaper.SetPixel(x, y, c);
            }
            tPaper.Apply();

            foreach (IconKind k in System.Enum.GetValues(typeof(IconKind))) icons[k] = MakeIcon(k);

            var baseLabel = new GUIStyle(GUI.skin.label);
            baseLabel.richText = true;
            baseLabel.wordWrap = false;
            baseLabel.padding = new RectOffset(0, 0, 0, 0);
            baseLabel.margin = new RectOffset(0, 0, 0, 0);

            sTitle = St(baseLabel, 92, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, false);
            sSubtitle = St(baseLabel, 24, cRed, FontStyle.Bold, TextAnchor.UpperLeft, false);
            sBody = St(baseLabel, 22, cWhite, FontStyle.Normal, TextAnchor.UpperLeft, true);
            sCenterBody = St(baseLabel, 22, cWhite, FontStyle.Normal, TextAnchor.UpperCenter, true);
            sSmall = St(baseLabel, 17, cDim, FontStyle.Normal, TextAnchor.UpperLeft, true);
            sLabel = St(baseLabel, 16, cDim, FontStyle.Bold, TextAnchor.UpperLeft, false);
            sRedLabel = St(baseLabel, 16, cRed, FontStyle.Bold, TextAnchor.UpperLeft, false);
            sObjective = St(baseLabel, 25, cWhite, FontStyle.Normal, TextAnchor.UpperLeft, true);
            sHint = St(baseLabel, 18, cDim, FontStyle.Italic, TextAnchor.UpperLeft, true);
            sPrompt = St(baseLabel, 22, cWhite, FontStyle.Normal, TextAnchor.MiddleCenter, false);
            sToast = St(baseLabel, 20, cWhite, FontStyle.Normal, TextAnchor.MiddleLeft, true);
            sSub = St(baseLabel, 26, cWhite, FontStyle.Normal, TextAnchor.MiddleCenter, true);
            sCaption = St(baseLabel, 40, cWhite, FontStyle.Normal, TextAnchor.MiddleCenter, true);
            sHeader = St(baseLabel, 34, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, false);
            sPaperTitle = St(baseLabel, 30, cInk, FontStyle.Bold, TextAnchor.UpperLeft, true);
            sPaperBody = St(baseLabel, 22, cInk, FontStyle.Normal, TextAnchor.UpperLeft, true);
            sNote = St(baseLabel, 27, cInk, FontStyle.Italic, TextAnchor.MiddleCenter, true);
            sDigit = St(baseLabel, 78, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            sKey = St(baseLabel, 52, new Color(0.5f, 1f, 0.55f), FontStyle.Bold, TextAnchor.MiddleCenter, false);
            sWarn = St(baseLabel, 40, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            sBig = St(baseLabel, 74, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            sStat = St(baseLabel, 24, cWhite, FontStyle.Normal, TextAnchor.MiddleLeft, false);
            sKeyInfo = St(baseLabel, 20, new Color(1f, 0.8f, 0.75f), FontStyle.Normal, TextAnchor.UpperLeft, true);

            sBtn = new GUIStyle(GUI.skin.button);
            sBtn.fontSize = 26; sBtn.alignment = TextAnchor.MiddleLeft; sBtn.padding = new RectOffset(26, 10, 0, 0);
            sBtn.border = new RectOffset(0, 0, 0, 0); sBtn.margin = new RectOffset(0, 0, 0, 0); sBtn.richText = true;
            sBtn.normal.background = tClear; sBtn.hover.background = tBtnHover; sBtn.active.background = tBtnActive;
            sBtn.focused.background = tClear; sBtn.onNormal.background = tClear;
            sBtn.normal.textColor = cWhite; sBtn.hover.textColor = Color.white; sBtn.active.textColor = Color.white; sBtn.focused.textColor = cWhite;
            sBtnSmall = new GUIStyle(sBtn); sBtnSmall.fontSize = 20; sBtnSmall.alignment = TextAnchor.MiddleCenter; sBtnSmall.padding = new RectOffset(8, 8, 0, 0);
            sBtnSmall.normal.background = Solid(new Color(1f, 1f, 1f, 0.06f));
            sBtnOff = new GUIStyle(sBtn); sBtnOff.normal.textColor = new Color(0.35f, 0.34f, 0.33f); sBtnOff.hover.background = tClear; sBtnOff.active.background = tClear; sBtnOff.hover.textColor = sBtnOff.normal.textColor;
            sTab = new GUIStyle(sBtnSmall); sTab.fontSize = 20;
            sListItem = new GUIStyle(sBtn); sListItem.fontSize = 19; sListItem.wordWrap = true; sListItem.padding = new RectOffset(14, 8, 4, 4);
            InitCh2();
        }

        static GUIStyle St(GUIStyle b, int size, Color c, FontStyle fs, TextAnchor a, bool wrap)
        {
            var s = new GUIStyle(b);
            s.fontSize = size; s.normal.textColor = c; s.fontStyle = fs; s.alignment = a; s.wordWrap = wrap;
            return s;
        }

        Texture2D MakeIcon(IconKind k)
        {
            var p = new Painter(64, 64, new Color(0, 0, 0, 0));
            Color c = new Color(0.85f, 0.82f, 0.76f);
            Color a = new Color(0.82f, 0.12f, 0.08f);
            switch (k)
            {
                case IconKind.Flashlight:
                    p.Rect(12, 26, 42, 38, c); p.Rect(42, 22, 52, 42, c); p.Rect(18, 30, 22, 34, a);
                    p.Line(53, 26, 62, 18, 2, new Color(1f, 0.95f, 0.7f)); p.Line(53, 38, 62, 46, 2, new Color(1f, 0.95f, 0.7f)); break;
                case IconKind.Battery:
                    p.Rect(14, 20, 48, 44, c); p.Rect(48, 27, 53, 37, c); p.Rect(17, 23, 34, 41, new Color(0.85f, 0.55f, 0.1f)); break;
                case IconKind.Key:
                    p.Circle(18, 32, 9, c); p.Circle(18, 32, 4, new Color(0, 0, 0, 0)); p.Rect(26, 30, 54, 35, c); p.Rect(44, 22, 48, 30, c); p.Rect(50, 24, 54, 30, c); break;
                case IconKind.Photo:
                    p.Rect(10, 14, 54, 50, c); p.Rect(14, 18, 50, 46, new Color(0.45f, 0.38f, 0.28f));
                    for (int i = 0; i < 4; i++) { p.Circle(20 + i * 8, 34, 3, c); p.Rect(18 + i * 8, 22, 23 + i * 8, 31, c); }
                    p.Line(44, 30, 50, 38, 2, a); p.Line(50, 30, 44, 38, 2, a); break;
                case IconKind.Doc:
                    p.Rect(16, 8, 48, 56, c); for (int y = 14; y < 50; y += 6) p.Rect(20, y, 44, y + 2, new Color(0.3f, 0.28f, 0.26f)); break;
                case IconKind.Tape:
                    p.Rect(8, 18, 56, 46, new Color(0.25f, 0.24f, 0.24f)); p.Rect(14, 30, 50, 42, c);
                    p.Circle(22, 36, 4, new Color(0.25f, 0.24f, 0.24f)); p.Circle(42, 36, 4, new Color(0.25f, 0.24f, 0.24f)); p.Circle(50, 22, 2, a); break;
                case IconKind.Folder:
                    p.Rect(8, 12, 56, 48, new Color(0.72f, 0.58f, 0.34f)); p.Rect(8, 48, 28, 54, new Color(0.72f, 0.58f, 0.34f)); p.Rect(14, 18, 50, 22, a); break;
                case IconKind.Card:
                    p.Rect(8, 16, 56, 48, c); p.Rect(8, 36, 56, 42, new Color(0.15f, 0.15f, 0.16f)); p.Rect(12, 20, 26, 32, new Color(0.45f, 0.38f, 0.28f));
                    p.Rect(30, 22, 52, 25, new Color(0.3f, 0.28f, 0.26f)); p.Rect(30, 28, 46, 31, new Color(0.3f, 0.28f, 0.26f)); p.Circle(50, 20, 2, a); break;
                case IconKind.Fuse:
                    p.Rect(14, 26, 50, 38, new Color(0.75f, 0.72f, 0.62f)); p.Rect(8, 24, 16, 40, new Color(0.7f, 0.6f, 0.3f)); p.Rect(48, 24, 56, 40, new Color(0.7f, 0.6f, 0.3f));
                    p.Rect(20, 30, 44, 34, a); break;
                case IconKind.Drawing:
                    p.Rect(10, 8, 54, 56, new Color(0.86f, 0.84f, 0.78f)); p.Line(32, 18, 32, 46, 2, new Color(0.1f, 0.1f, 0.1f));
                    p.Circle(32, 49, 4, new Color(0.1f, 0.1f, 0.1f)); p.Rect(14, 14, 24, 20, a); p.Rect(40, 14, 50, 20, a); break;
            }
            return p.ToTex(true, false);
        }

        // ================================================================ utilidades de dibujo
        void Fill(Rect r, Color c)
        {
            var o = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * o.a);
            GUI.DrawTexture(r, tWhite);
            GUI.color = o;
        }

        void Frame(Rect r, Color c, float th = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, th), c);
            Fill(new Rect(r.x, r.yMax - th, r.width, th), c);
            Fill(new Rect(r.x, r.y, th, r.height), c);
            Fill(new Rect(r.xMax - th, r.y, th, r.height), c);
        }

        void Panel(Rect r)
        {
            Fill(r, cPanel);
            Frame(r, new Color(1f, 1f, 1f, 0.08f));
            Fill(new Rect(r.x, r.y, r.width, 3f), cRed);
        }

        void Label(Rect r, string t, GUIStyle s, Color? col = null)
        {
            if (col.HasValue)
            {
                var o = s.normal.textColor;
                s.normal.textColor = col.Value;
                GUI.Label(r, t, s);
                s.normal.textColor = o;
            }
            else GUI.Label(r, t, s);
        }

        void Shadowed(Rect r, string t, GUIStyle s)
        {
            var o = s.normal.textColor;
            s.normal.textColor = new Color(0, 0, 0, o.a * 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s);
            s.normal.textColor = o;
            GUI.Label(r, t, s);
        }

        bool Button(Rect r, string label, bool enabled = true, GUIStyle style = null)
        {
            var st = style ?? sBtn;
            if (!enabled) { GUI.Label(r, label, sBtnOff); return false; }
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                bool hov = r.Contains(e.mousePosition);
                if (hov && lastHover != label) { lastHover = label; G.audioMgr.PlayUI("ui_hover", 0.35f); }
                else if (!hov && lastHover == label) lastHover = "";
                if (hov && st == sBtn) Fill(new Rect(r.x, r.y + 8, 4, r.height - 16), cRed);
            }
            if (GUI.Button(r, label, st)) { G.audioMgr.PlayUI("ui_click", 0.6f); return true; }
            return false;
        }

        float Slider(Rect r, float v, float min, float max, int id)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { activeSlider = id; }
            if (activeSlider == id && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                v = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width));
                e.Use();
            }
            if (e.type == EventType.MouseUp && activeSlider == id) { activeSlider = -1; G.audioMgr.PlayUI("ui_click", 0.5f); e.Use(); }
            float k = Mathf.InverseLerp(min, max, v);
            Rect bar = new Rect(r.x, r.y + r.height * 0.5f - 3f, r.width, 6f);
            Fill(bar, new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * k, bar.height), cRed);
            Fill(new Rect(r.x + r.width * k - 6f, r.y + 2f, 12f, r.height - 4f), cWhite);
            return v;
        }

        bool Toggle(Rect r, bool v, string label)
        {
            Rect box = new Rect(r.x, r.y + (r.height - 24f) * 0.5f, 24f, 24f);
            Frame(box, cDim, 2f);
            if (v) Fill(new Rect(box.x + 5, box.y + 5, 14, 14), cRed);
            Label(new Rect(r.x + 38, r.y, r.width - 38, r.height), label, sStat);
            if (GUI.Button(r, "", GUIStyle.none)) { G.audioMgr.PlayUI("ui_click", 0.6f); return !v; }
            return v;
        }

        static string MMSS(float s)
        {
            int t = Mathf.FloorToInt(s);
            return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }

        static string Spaced(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s) { sb.Append(ch); sb.Append(' '); }
            return sb.ToString().TrimEnd();
        }

        // ================================================================ OnGUI
        void OnGUI()
        {
            if (G == null) return;
            Init();
            float s = Screen.height / H;
            W = Screen.width / s;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            GUI.color = Color.white;

            float udt = Time.unscaledDeltaTime;
            if (Event.current.type == EventType.Repaint)
            {
                flash = Mathf.MoveTowards(flash, 0f, udt * 1.5f);
                flashRed = Mathf.MoveTowards(flashRed, 0f, udt * 1.2f);
            }

            // capa de mundo
            if (G.state == GState.Playing || G.state == GState.Intro || G.state == GState.Dead)
            {
                float fear = G.player != null ? G.player.Fear : 0f;
                DrawVignette(fear, G.player != null && G.player.hidden);
            }
            if (G.state == GState.Playing && !G.cutscene) DrawHUD();
            if (G.state == GState.Playing && G.cutscene && G.player != null) DrawSubtitles();

            // fundido
            if (G.fade > 0.001f) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, G.fade));
            if (flashRed > 0.001f) Fill(new Rect(0, 0, W, H), new Color(0.5f, 0f, 0f, flashRed * 0.35f));
            if (flash > 0.001f) Fill(new Rect(0, 0, W, H), new Color(1f, 1f, 1f, flash * 0.25f));

            switch (G.state)
            {
                case GState.Menu: DrawMenu(); break;
                case GState.Intro: DrawIntro(); break;
                case GState.Playing: DrawOverlay(); break;
                case GState.Dead: DrawDefeat(); break;
                case GState.Ending: DrawEnding(); break;
            }
            DrawGrain();
        }

        void DrawVignette(float fear, bool hidden)
        {
            float a = 0.75f + (hidden ? 0.25f : 0f);
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(a));
            GUI.DrawTexture(new Rect(-40, -40, W + 80, H + 80), tVignette);
            if (fear > 0.05f)
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * (3f + fear * 6f));
                GUI.color = new Color(0.6f, 0f, 0f, fear * 0.55f * pulse);
                GUI.DrawTexture(new Rect(-80, -80, W + 160, H + 160), tVignette);
            }
            GUI.color = o;
        }

        void DrawGrain()
        {
            if (Event.current.type != EventType.Repaint) return;
            var off = new Rect(Random.value, Random.value, W / 128f, H / 128f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), tGrain, off);
        }

        // ================================================================ HUD
        void DrawHUD()
        {
            var p = G.player;
            if (p == null) return;
            float now = Time.unscaledTime;

            // objetivo
            int idx = G.mission.CurrentIndex;
            if (idx >= 0)
            {
                bool fl = now < objFlashUntil && Mathf.Repeat(now * 4f, 1f) > 0.5f;
                Fill(new Rect(28, 30, 640, 2), new Color(cRed.r, cRed.g, cRed.b, 0.8f));
                Label(new Rect(40, 40, 600, 22), "OBJETIVO  " + (idx + 1) + "/" + G.mission.done.Length, fl ? sLabel : sRedLabel);
                Shadowed(new Rect(40, 64, 640, 70), Chapters.Title(idx), sObjective);
                float hh = sObjective.CalcHeight(new GUIContent(Chapters.Title(idx)), 640);
                Label(new Rect(40, 70 + hh, 640, 60), Chapters.Hint(idx), sHint);
            }
            if (G.story.EncounterActive)
            {
                Shadowed(new Rect(40, 170, 640, 30), "<color=#d01a12>" + G.story.EncounterLabel + "</color>  " + Mathf.CeilToInt(G.story.EncounterRemaining) + " s", sObjective);
            }

            // toasts
            float ty = 230f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                if (now - toasts[i].t > 6f) toasts.RemoveAt(i);
            }
            foreach (var t in toasts)
            {
                float age = now - t.t;
                float a = Mathf.Clamp01(age * 5f) * Mathf.Clamp01((6f - age) * 1.5f);
                float h = sToast.CalcHeight(new GUIContent(t.text), 560) + 16;
                var o = GUI.color; GUI.color = new Color(1, 1, 1, a);
                Fill(new Rect(28, ty, 600, h), new Color(0, 0, 0, 0.55f));
                Fill(new Rect(28, ty, 3, h), t.imp ? cRed : cDim);
                Label(new Rect(42, ty + 8, 560, h - 16), t.text, sToast);
                GUI.color = o;
                ty += h + 6;
            }

            // retícula e indicador de interacción
            string prompt = p.hidden ? "Salir del escondite" : (p.target != null ? p.target.Prompt : null);
            float cx = W * 0.5f, cy = H * 0.5f;
            if (prompt != null)
            {
                Frame(new Rect(cx - 7, cy - 7, 14, 14), new Color(1, 1, 1, 0.75f), 2);
                string txt = "<color=#d01a12><b>[E]</b></color>  " + prompt;
                float w = sPrompt.CalcSize(new GUIContent(txt)).x + 50;
                Fill(new Rect(cx - w / 2, cy + 46, w, 44), new Color(0, 0, 0, 0.6f));
                Label(new Rect(cx - w / 2, cy + 46, w, 44), txt, sPrompt);
            }
            else if (!p.hidden) Fill(new Rect(cx - 2, cy - 2, 4, 4), new Color(1, 1, 1, 0.45f));

            // batería
            if (G.inv.Has("linterna"))
            {
                float bx = W - 330, by = H - 92;
                bool low = p.battery < 20f;
                Label(new Rect(bx, by, 200, 20), p.FlashOn ? "LINTERNA · ENCENDIDA" : "LINTERNA · APAGADA [F]", low ? sRedLabel : sLabel);
                Fill(new Rect(bx, by + 28, 230, 8), new Color(1, 1, 1, 0.12f));
                Fill(new Rect(bx, by + 28, 230 * p.battery / 100f, 8), low ? cRed : cWhite);
                Label(new Rect(bx + 240, by + 18, 70, 28), Mathf.CeilToInt(p.battery) + "%", sStat, low ? cRed : cWhite);
                if (G.inv.Count("pilas") > 0) Label(new Rect(bx, by + 44, 300, 20), "Pilas de repuesto: " + G.inv.Count("pilas"), sSmall);
            }
            if (now < savedUntil) Label(new Rect(W - 330, H - 130, 300, 22), "Guardando partida...", sRedLabel);

            // resistencia
            if (p.stamina < 99.5f)
            {
                float sw = 320;
                Fill(new Rect(cx - sw / 2, H - 44, sw, 4), new Color(1, 1, 1, 0.1f));
                Fill(new Rect(cx - sw / 2, H - 44, sw * p.stamina / 100f, 4), p.exhausted ? cRed : new Color(1, 1, 1, 0.7f));
                if (p.exhausted) Label(new Rect(cx - 160, H - 74, 320, 22), "SIN ALIENTO", sRedLabel);
            }

            // peligro
            float dng = G.ThreatDanger;
            {
                float dx = W - 260, dy = 40;
                Label(new Rect(dx, dy, 220, 20), "PRESENCIA", dng > 0.05f ? sRedLabel : sLabel);
                int lit = Mathf.CeilToInt(dng * 5f);
                float pulse = 0.6f + 0.4f * Mathf.Sin(now * 8f);
                for (int i = 0; i < 5; i++)
                {
                    Color c = i < lit ? new Color(cRed.r, cRed.g, cRed.b, i == lit - 1 ? pulse : 1f) : new Color(1, 1, 1, 0.12f);
                    Fill(new Rect(dx + i * 40, dy + 26, 34, 8), c);
                }
                string tl = G.ThreatLabel;
                if (!string.IsNullOrEmpty(tl)) Label(new Rect(dx, dy + 42, 260, 22), tl, sRedLabel);
            }

            // ayuda de teclas
            Label(new Rect(40, H - 44, 900, 22), "I  Inventario      J  Diario      F  Linterna      Shift  Correr      Ctrl  Agacharse      Esc  Pausa", sSmall, new Color(1, 1, 1, 0.3f));
            DrawHUDCh2();

            if (now < warnUntil)
            {
                float a = Mathf.Clamp01((warnUntil - now) * 2f);
                Shadowed(new Rect(0, H * 0.32f, W, 60), warnText, St(sWarn, 40, new Color(cRed.r, cRed.g, cRed.b, a), FontStyle.Bold, TextAnchor.MiddleCenter, false));
            }
            DrawSubtitles();
        }

        void DrawSubtitles()
        {
            float now = Time.unscaledTime;
            string speaker = null, text = null;
            if (lines != null)
            {
                float el = now - linesStart;
                bool any = false;
                foreach (var l in lines) if (el >= l.t0 && el <= l.t1 + 0.4f) { speaker = l.speaker; text = l.text; any = true; }
                if (!any && el > lines[lines.Length - 1].t1 + 0.5f) lines = null;
            }
            if (text == null && now < subUntil) { speaker = subSpeaker; text = subText; }
            if (text == null) return;
            string full = string.IsNullOrEmpty(speaker) ? text : "<color=#d01a12>" + speaker + ":</color> " + text;
            float w = Mathf.Min(1200, W - 100);
            float h = sSub.CalcHeight(new GUIContent(full), w) + 20;
            Fill(new Rect(W / 2 - w / 2 - 20, H - 210, w + 40, h), new Color(0, 0, 0, 0.55f));
            Label(new Rect(W / 2 - w / 2, H - 200, w, h - 20), full, sSub);
        }

        // ================================================================ menú principal
        void DrawMenu()
        {
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, 1f - G.fade);
            GUI.DrawTexture(new Rect(0, 0, 980, H), tGradientLeft);
            GUI.DrawTexture(new Rect(-40, -40, W + 80, H + 80), tVignette);

            Shadowed(new Rect(110, 170, 1100, 110), "EL ÚLTIMO TURNO", sTitle);
            Fill(new Rect(114, 292, 420, 3), cRed);
            Label(new Rect(114, 308, 900, 34), Spaced("CAPÍTULO 1: EL ÚLTIMO INGRESO"), sSubtitle);

            float x = 100, y = 450, bw = 460, bh = 58;
            switch (page)
            {
                case Page.Main:
                    bool has = SaveSystem.HasSave();
                    if (Button(new Rect(x, y, bw, bh), "NUEVA PARTIDA"))
                    {
                        if (has) page = Page.ConfirmNew; else G.StartNewGame();
                    }
                    if (Button(new Rect(x, y + 66, bw, bh), "CONTINUAR", has)) G.ContinueGame();
                    if (has) Label(new Rect(x + 30, y + 66 + 44, bw, 20), "Último guardado: " + SaveSystem.Info(), sSmall);
                    if (Button(new Rect(x, y + 146, bw, bh), "CAPÍTULO 2: LOS PACIENTES")) page = Page.Chapter2;
                    if (Button(new Rect(x, y + 212, bw, bh), "OPCIONES")) page = Page.Options;
                    if (Button(new Rect(x, y + 278, bw, bh), "CRÉDITOS")) page = Page.Credits;
                    if (Button(new Rect(x, y + 344, bw, bh), "SALIR")) G.QuitGame();
                    break;
                case Page.Chapter2:
                case Page.ConfirmNew2:
                    DrawChapter2Menu(x, y, bw, bh);
                    break;
                case Page.ConfirmNew:
                    Label(new Rect(x + 26, y, 700, 60), "Empezar una nueva partida borrará el progreso guardado. ¿Continuar?", sBody);
                    if (Button(new Rect(x, y + 90, bw, bh), "SÍ, EMPEZAR DE NUEVO")) G.StartNewGame();
                    if (Button(new Rect(x, y + 156, bw, bh), "VOLVER")) page = Page.Main;
                    break;
                case Page.Options:
                    DrawOptions(new Rect(x, y - 20, 760, 520), () => page = Page.Main);
                    break;
                case Page.Credits:
                    var cr = new Rect(x, y - 20, 760, 520);
                    Panel(cr);
                    Label(new Rect(cr.x + 34, cr.y + 30, cr.width - 68, 420), StoryText.Credits, sBody);
                    if (Button(new Rect(cr.x + 20, cr.yMax - 70, 240, 54), "VOLVER")) page = Page.Main;
                    break;
            }
            Label(new Rect(W - 520, H - 50, 480, 24), "Unity 6  ·  EL ÚLTIMO TURNO  ·  Capítulos 1 y 2", St(sSmall, 16, new Color(1, 1, 1, 0.35f), FontStyle.Normal, TextAnchor.MiddleRight, false));
            GUI.color = o;
        }

        void DrawOptions(Rect r, System.Action back)
        {
            Panel(r);
            Label(new Rect(r.x + 30, r.y + 24, 400, 40), "OPCIONES", sHeader);
            float y = r.y + 92, lx = r.x + 34, sx = r.x + 330, sw = r.width - 400;
            Label(new Rect(lx, y, 280, 30), "Volumen general", sStat);
            Settings.Master = Slider(new Rect(sx, y, sw, 30), Settings.Master, 0f, 1f, 1);
            Label(new Rect(sx + sw + 12, y, 60, 30), Mathf.RoundToInt(Settings.Master * 100) + "", sStat);
            y += 52;
            Label(new Rect(lx, y, 280, 30), "Música", sStat);
            Settings.Music = Slider(new Rect(sx, y, sw, 30), Settings.Music, 0f, 1f, 2);
            Label(new Rect(sx + sw + 12, y, 60, 30), Mathf.RoundToInt(Settings.Music * 100) + "", sStat);
            y += 52;
            Label(new Rect(lx, y, 280, 30), "Efectos de sonido", sStat);
            Settings.Sfx = Slider(new Rect(sx, y, sw, 30), Settings.Sfx, 0f, 1f, 3);
            Label(new Rect(sx + sw + 12, y, 60, 30), Mathf.RoundToInt(Settings.Sfx * 100) + "", sStat);
            y += 52;
            Label(new Rect(lx, y, 280, 30), "Sensibilidad del ratón", sStat);
            Settings.Sensitivity = Slider(new Rect(sx, y, sw, 30), Settings.Sensitivity, 0.3f, 6f, 4);
            Label(new Rect(sx + sw + 12, y, 60, 30), Settings.Sensitivity.ToString("0.0"), sStat);
            y += 56;
            Settings.InvertY = Toggle(new Rect(lx, y, 360, 34), Settings.InvertY, "Invertir eje vertical");
            bool fs = Toggle(new Rect(lx + 380, y, 300, 34), Screen.fullScreen, "Pantalla completa");
            if (fs != Screen.fullScreen) Screen.fullScreen = fs;
            y += 52;
            var names = QualitySettings.names;
            int q = QualitySettings.GetQualityLevel();
            Label(new Rect(lx, y + 6, 280, 30), "Calidad gráfica", sStat);
            if (names != null && names.Length > 0)
            {
                if (Button(new Rect(sx, y, 50, 40), "<", true, sBtnSmall)) QualitySettings.SetQualityLevel(Mathf.Max(0, q - 1), true);
                Label(new Rect(sx + 60, y, sw - 120, 40), names[Mathf.Clamp(q, 0, names.Length - 1)], St(sStat, 22, cWhite, FontStyle.Normal, TextAnchor.MiddleCenter, false));
                if (Button(new Rect(sx + sw - 50, y, 50, 40), ">", true, sBtnSmall)) QualitySettings.SetQualityLevel(Mathf.Min(names.Length - 1, q + 1), true);
            }
            Settings.Apply();
            if (Button(new Rect(r.x + 20, r.yMax - 70, 240, 54), "VOLVER")) { Settings.Save(); back(); }
            if (Button(new Rect(r.x + 280, r.yMax - 70, 300, 54), "RESTABLECER")) Settings.ResetDefaults();
        }

        // ================================================================ introducción
        void DrawIntro()
        {
            float now = Time.unscaledTime;
            if (captionText != null)
            {
                float t = now - captionStart;
                float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((captionDur - t) / 0.8f);
                if (a > 0f) Label(new Rect(0, H / 2 - 40, W, 80), captionText, St(sCaption, 40, new Color(cWhite.r, cWhite.g, cWhite.b, a), FontStyle.Normal, TextAnchor.MiddleCenter, false));
            }
            if (locationText != null)
            {
                float t = now - locationStart;
                float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((locationDur - t) / 0.8f);
                if (a > 0f)
                {
                    var o = GUI.color; GUI.color = new Color(1, 1, 1, a);
                    Fill(new Rect(110, H - 190, 3, 60), cRed);
                    Label(new Rect(130, H - 190, 900, 30), Spaced(locationText), St(sSubtitle, 22, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, false));
                    Label(new Rect(130, H - 156, 900, 30), locationSub ?? "", sSmall);
                    GUI.color = o;
                }
            }
            if (envelope) DrawEnvelope(now - envelopeT);
            DrawChapterTitle(now);
            if (introObj != null)
            {
                float t = now - introObjStart;
                float a = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((introObjDur - t) / 0.6f);
                if (a > 0f)
                {
                    var o = GUI.color; GUI.color = new Color(1, 1, 1, a);
                    Fill(new Rect(W / 2 - 360, H * 0.72f, 720, 96), new Color(0, 0, 0, 0.6f));
                    Fill(new Rect(W / 2 - 360, H * 0.72f, 720, 3), cRed);
                    Label(new Rect(W / 2 - 360, H * 0.72f + 14, 720, 24), "NUEVO OBJETIVO", St(sRedLabel, 18, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false));
                    Label(new Rect(W / 2 - 360, H * 0.72f + 42, 720, 40), introObj, St(sObjective, 30, cWhite, FontStyle.Normal, TextAnchor.MiddleCenter, false));
                    GUI.color = o;
                }
            }
            Label(new Rect(W - 520, H - 54, 480, 24), "Pulsa ESPACIO para omitir", St(sSmall, 17, new Color(1, 1, 1, 0.45f), FontStyle.Normal, TextAnchor.MiddleRight, false));
        }

        void DrawEnvelope(float t)
        {
            float a = Mathf.Clamp01(t * 1.5f);
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            Matrix4x4 m = GUI.matrix;
            float cx = W / 2, cy = H / 2;
            float slide = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.2f))) * 80f;

            GUIUtility.RotateAroundPivot(-5f, new Vector2(cx - 300, cy + 40));
            Fill(new Rect(cx - 640, cy - 200 + slide, 620, 420), new Color(0.55f, 0.45f, 0.3f));
            Fill(new Rect(cx - 640, cy - 200 + slide, 620, 6), new Color(0.4f, 0.31f, 0.2f));
            Label(new Rect(cx - 600, cy - 150 + slide, 560, 40), "Sin remitente", St(sNote, 24, new Color(0.25f, 0.18f, 0.1f), FontStyle.Italic, TextAnchor.UpperLeft, false));
            GUI.matrix = m;

            GUIUtility.RotateAroundPivot(7f, new Vector2(cx - 230, cy));
            Fill(new Rect(cx - 470, cy - 190 + slide * 1.3f, 470, 360), new Color(0.9f, 0.88f, 0.82f));
            GUI.DrawTexture(new Rect(cx - 455, cy - 175 + slide * 1.3f, 440, 330), Tex.Photo);
            GUI.matrix = m;

            float nt = Mathf.Clamp01((t - 1.2f) * 1.5f);
            GUI.color = new Color(1, 1, 1, a * nt);
            GUIUtility.RotateAroundPivot(-2f, new Vector2(cx + 300, cy));
            GUI.DrawTexture(new Rect(cx + 40, cy - 170, 560, 340), tPaper);
            Label(new Rect(cx + 80, cy - 150, 480, 300), StoryText.EnvelopeNote, sNote);
            GUI.matrix = m;
            GUI.color = o;
            Label(new Rect(0, H - 140, W, 40), "Un sobre anónimo. Dentro, una fotografía antigua del sanatorio y una nota.", St(sCenterBody, 22, new Color(cWhite.r, cWhite.g, cWhite.b, a), FontStyle.Italic, TextAnchor.MiddleCenter, false));
        }

        // ================================================================ superposiciones durante la partida
        void DrawOverlay()
        {
            if (G.overlay == Overlay.None) return;
            if (G.overlay != Overlay.Examine && G.overlay != Overlay.Monitor) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.62f));
            switch (G.overlay)
            {
                case Overlay.Pause: DrawPause(); break;
                case Overlay.Options: DrawOptions(new Rect(W / 2 - 380, H / 2 - 270, 760, 540), () => G.overlay = Overlay.Pause); break;
                case Overlay.Inventory: DrawInventory(); break;
                case Overlay.Journal: DrawJournal(); break;
                case Overlay.Reading: DrawReading(); break;
                case Overlay.Combination: DrawCombination(); break;
                case Overlay.Keypad: DrawKeypad(); break;
                case Overlay.OrderLock: DrawOrderLock(); break;
                case Overlay.SwitchPanel: DrawSwitchPanel(); break;
                case Overlay.Terminal: DrawTerminal(); break;
                case Overlay.Examine: DrawExamine(); break;
                case Overlay.Monitor: DrawMonitor(); break;
            }
        }

        void DrawPause()
        {
            var r = new Rect(W / 2 - 300, H / 2 - 270, 600, 540);
            Panel(r);
            Label(new Rect(r.x, r.y + 30, r.width, 50), "PAUSA", St(sHeader, 40, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Label(new Rect(r.x, r.y + 82, r.width, 24), Chapters.ShortName() + "   ·   Tiempo de juego " + MMSS(G.playTime) + "   ·   Evidencias " + G.mission.EvidenceCount + "/" + Chapters.EvidenceTotal(), St(sSmall, 17, cDim, FontStyle.Normal, TextAnchor.MiddleCenter, false));
            float x = r.x + 70, y = r.y + 130, bw = r.width - 140;
            if (Button(new Rect(x, y, bw, 56), "CONTINUAR")) G.CloseOverlay();
            if (Button(new Rect(x, y + 64, bw, 56), "GUARDAR PARTIDA")) { if (G.ManualSave()) Toast("Partida guardada."); }
            if (Button(new Rect(x, y + 128, bw, 56), "OPCIONES")) G.overlay = Overlay.Options;
            if (Button(new Rect(x, y + 192, bw, 56), "VOLVER AL MENÚ")) G.ReturnToMenu();
            if (Button(new Rect(x, y + 256, bw, 56), "SALIR DEL JUEGO")) G.QuitGame();
            Label(new Rect(r.x, r.yMax - 40, r.width, 24), "Se guarda automáticamente en cada evidencia y objetivo.", St(sSmall, 16, cDim, FontStyle.Normal, TextAnchor.MiddleCenter, false));
        }

        void DrawInventory()
        {
            var inv = G.inv;
            var r = new Rect(W / 2 - 600, H / 2 - 320, 1200, 640);
            Panel(r);
            Label(new Rect(r.x + 36, r.y + 26, 500, 44), "INVENTARIO", sHeader);
            Label(new Rect(r.x + 36, r.y + 72, 500, 24), inv.ids.Count + " / " + Inventory.Slots + " espacios ocupados", sSmall);
            float gx = r.x + 36, gy = r.y + 120, cs = 132, gap = 12;
            if (selItem >= inv.ids.Count) selItem = Mathf.Max(0, inv.ids.Count - 1);
            for (int i = 0; i < Inventory.Slots; i++)
            {
                int cx = i % 5, cy = i / 5;
                var cell = new Rect(gx + cx * (cs + gap), gy + cy * (cs + gap), cs, cs);
                Fill(cell, new Color(1, 1, 1, i == selItem && i < inv.ids.Count ? 0.1f : 0.04f));
                Frame(cell, i == selItem && i < inv.ids.Count ? cRed : new Color(1, 1, 1, 0.1f), i == selItem ? 2f : 1f);
                if (i < inv.ids.Count)
                {
                    var def = ItemDB.Get(inv.ids[i]);
                    if (def != null)
                    {
                        GUI.DrawTexture(new Rect(cell.x + 30, cell.y + 14, 72, 72), icons[def.icon]);
                        Label(new Rect(cell.x + 6, cell.y + 90, cs - 12, 40), def.name, St(sSmall, 15, cWhite, FontStyle.Normal, TextAnchor.UpperCenter, true));
                        if (inv.counts[i] > 1) Label(new Rect(cell.x + cs - 40, cell.y + 6, 34, 22), "x" + inv.counts[i], sRedLabel);
                    }
                    if (GUI.Button(cell, "", GUIStyle.none)) { selItem = i; G.audioMgr.PlayUI("ui_click", 0.5f); }
                }
            }
            // detalle
            var dr = new Rect(r.x + 760, r.y + 110, 400, 480);
            Fill(dr, new Color(1, 1, 1, 0.03f));
            if (selItem < inv.ids.Count)
            {
                var id = inv.ids[selItem];
                var def = ItemDB.Get(id);
                if (def != null)
                {
                    GUI.DrawTexture(new Rect(dr.x + 140, dr.y + 20, 120, 120), icons[def.icon]);
                    Label(new Rect(dr.x + 20, dr.y + 150, dr.width - 40, 36), def.name, St(sHeader, 28, cWhite, FontStyle.Bold, TextAnchor.UpperCenter, true));
                    Label(new Rect(dr.x + 24, dr.y + 200, dr.width - 48, 160), def.desc, sBody);
                    string act = null;
                    if (id == "pilas") act = "USAR (+40% BATERÍA)";
                    else if (id == "linterna") act = G.player.FlashOn ? "APAGAR" : "ENCENDER";
                    else if (id == "grabadora" || def.icon == IconKind.Tape) act = "ESCUCHAR";
                    else if (!string.IsNullOrEmpty(def.docId)) act = def.icon == IconKind.Photo ? "EXAMINAR" : "LEER";
                    if (act != null && Button(new Rect(dr.x + 20, dr.yMax - 76, dr.width - 40, 56), act, true, sBtnSmall)) G.UseItem(id);
                }
            }
            else Label(new Rect(dr.x + 20, dr.y + 20, dr.width - 40, 60), "No llevas nada.", sBody);
            Label(new Rect(r.x + 36, r.yMax - 46, 700, 24), "Batería de la linterna: " + Mathf.CeilToInt(G.player.battery) + "%   ·   I o Esc para cerrar", sSmall);
        }

        void DrawJournal()
        {
            var m = G.mission;
            var r = new Rect(W / 2 - 700, H / 2 - 380, 1400, 760);
            Panel(r);
            Label(new Rect(r.x + 36, r.y + 26, 400, 44), "DIARIO", sHeader);
            if (Button(new Rect(r.x + 420, r.y + 28, 260, 44), (journalTab == 0 ? "<color=#d01a12>•</color> " : "") + "EVIDENCIAS " + m.EvidenceCount + "/" + Chapters.EvidenceTotal(), true, sTab)) journalTab = 0;
            if (Button(new Rect(r.x + 690, r.y + 28, 260, 44), (journalTab == 1 ? "<color=#d01a12>•</color> " : "") + "OBJETIVOS " + m.CompletedCount + "/" + m.done.Length, true, sTab)) journalTab = 1;
            if (G.chapter == 2 && Button(new Rect(r.x + 960, r.y + 28, 200, 44), (journalTab == 2 ? "<color=#d01a12>•</color> " : "") + "CAPÍTULO 1", true, sTab)) { journalTab = 2; journalSel = 0; journalScroll = Vector2.zero; }
            if (G.chapter != 2 && journalTab == 2) journalTab = 0;
            Label(new Rect(r.xMax - 300, r.y + 40, 270, 24), "J o Esc para cerrar", St(sSmall, 16, cDim, FontStyle.Normal, TextAnchor.MiddleRight, false));

            if (journalTab == 0 || journalTab == 2)
            {
                var list = new List<string>();
                var src = journalTab == 2 ? Chapter1Archive() : m.docs;
                for (int ev = 1; ev <= 9; ev++) foreach (var id in src) { var d = StoryText.Get(id); if (d != null && d.evidence == ev) list.Add(id); }
                foreach (var id in src) { var d = StoryText.Get(id); if (d != null && d.evidence == 0) list.Add(id); }
                var lr = new Rect(r.x + 30, r.y + 100, 400, r.height - 130);
                Fill(lr, new Color(1, 1, 1, 0.03f));
                if (list.Count == 0)
                {
                    Label(new Rect(lr.x + 16, lr.y + 16, lr.width - 32, 160), journalTab == 2
                        ? "No hay evidencias del Capítulo 1 guardadas. Se conservan automáticamente al jugar (y guardar) el Capítulo 1."
                        : "Aún no has encontrado ninguna evidencia. Examina documentos, fotografías y grabaciones.", sSmall);
                    return;
                }
                journalSel = Mathf.Clamp(journalSel, 0, list.Count - 1);
                float rowH = list.Count > 10 ? Mathf.Max(40f, (lr.height - 12f) / list.Count) : 60f;
                for (int i = 0; i < list.Count; i++)
                {
                    var d = StoryText.Get(list[i]);
                    string tag = d.evidence > 0 ? "<color=#d01a12>EVIDENCIA " + d.evidence + "</color>" + (rowH < 56f ? "  " : "\n") : "<color=#9a948c>DOCUMENTO</color>" + (rowH < 56f ? "  " : "\n");
                    var ir = new Rect(lr.x + 6, lr.y + 6 + i * rowH, lr.width - 12, rowH - 4);
                    if (i == journalSel) Fill(ir, new Color(1, 1, 1, 0.07f));
                    if (GUI.Button(ir, tag + d.title, sListItem)) { journalSel = i; journalScroll = Vector2.zero; G.audioMgr.PlayUI("ui_click", 0.5f); }
                }
                var doc = StoryText.Get(list[journalSel]);
                var dr = new Rect(r.x + 460, r.y + 100, r.width - 490, r.height - 130);
                Label(new Rect(dr.x, dr.y, dr.width, 40), doc.title, St(sHeader, 30, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, true));
                Label(new Rect(dr.x, dr.y + 44, dr.width, 24), "Encontrado en: " + doc.location, sRedLabel);
                float infoH = string.IsNullOrEmpty(doc.keyInfo) ? 0f : sKeyInfo.CalcHeight(new GUIContent(doc.keyInfo), dr.width - 40) + 50;
                var body = new Rect(dr.x, dr.y + 80, dr.width, dr.height - 90 - infoH);
                float bh = sBody.CalcHeight(new GUIContent(doc.body), body.width - 30);
                journalScroll = GUI.BeginScrollView(body, journalScroll, new Rect(0, 0, body.width - 24, bh + 10));
                Label(new Rect(0, 0, body.width - 30, bh), doc.body, sBody);
                GUI.EndScrollView();
                if (infoH > 0f)
                {
                    var ir2 = new Rect(dr.x, dr.yMax - infoH, dr.width, infoH);
                    Fill(ir2, new Color(0.5f, 0.03f, 0.02f, 0.25f));
                    Fill(new Rect(ir2.x, ir2.y, 3, ir2.height), cRed);
                    Label(new Rect(ir2.x + 20, ir2.y + 10, 400, 20), "INFORMACIÓN IMPORTANTE", sRedLabel);
                    Label(new Rect(ir2.x + 20, ir2.y + 34, ir2.width - 40, infoH - 40), doc.keyInfo, sKeyInfo);
                }
            }
            else
            {
                int cur = m.CurrentIndex;
                float step = m.done.Length > 10 ? 47f : 60f;
                for (int i = 0; i < m.done.Length; i++)
                {
                    float y = r.y + 100 + i * step + (cur >= 0 && i > cur && step < 60f ? 18f : 0f);
                    var box = new Rect(r.x + 50, y + 8, 26, 26);
                    Frame(box, m.done[i] ? cRed : cDim, 2f);
                    if (m.done[i]) Fill(new Rect(box.x + 6, box.y + 6, 14, 14), cRed);
                    Color c = m.done[i] ? cDim : (i == cur ? Color.white : new Color(0.75f, 0.73f, 0.7f));
                    Label(new Rect(r.x + 96, y + 2, 800, 36), (i + 1) + ".  " + Chapters.Title(i) + (m.done[i] ? "   <color=#9a948c>— completado</color>" : ""), St(sObjective, step < 60f ? 22 : 24, c, i == cur ? FontStyle.Bold : FontStyle.Normal, TextAnchor.UpperLeft, false));
                    if (i == cur) Label(new Rect(r.x + 96, y + (step < 60f ? 30 : 34), 1200, 24), Chapters.Hint(i), sHint);
                }
            }
        }

        void DrawReading()
        {
            var d = StoryText.Get(readDoc);
            if (d == null) { G.CloseOverlay(); return; }
            Rect r;
            if (d.type == DocType.Audio)
            {
                r = new Rect(W / 2 - 560, H / 2 - 340, 1120, 680);
                Panel(r);
                Label(new Rect(r.x + 36, r.y + 26, 900, 44), d.title, sHeader);
                Label(new Rect(r.x + 36, r.y + 72, 900, 24), "Encontrado en: " + d.location, sRedLabel);
                var rec = new Rect(r.x + 36, r.y + 120, 360, 220);
                Fill(rec, new Color(0.08f, 0.08f, 0.085f));
                Frame(rec, new Color(1, 1, 1, 0.1f));
                GUI.DrawTexture(new Rect(rec.x + 120, rec.y + 20, 120, 120), icons[IconKind.Tape]);
                bool playing = tapeSrc != null && tapeSrc.isPlaying;
                float el = playing ? tapeSrc.time : 999f;
                float len = (tapeSrc != null && tapeSrc.clip != null) ? tapeSrc.clip.length : 21f;
                for (int i = 0; i < 40; i++)
                {
                    float hgt = playing ? (6f + Mathf.Abs(Mathf.PerlinNoise(i * 0.37f, Time.unscaledTime * 6f) - 0.3f) * 60f) : 4f;
                    Fill(new Rect(rec.x + 20 + i * 8, rec.y + 180 - hgt / 2, 5, hgt), playing ? cRed : cDim);
                }
                Fill(new Rect(rec.x, rec.yMax + 12, rec.width, 4), new Color(1, 1, 1, 0.1f));
                Fill(new Rect(rec.x, rec.yMax + 12, rec.width * Mathf.Clamp01(playing ? el / len : 1f), 4), cRed);
                Label(new Rect(rec.x, rec.yMax + 22, rec.width, 24), playing ? "REPRODUCIENDO  " + MMSS(el) : "FIN DE LA CINTA", sRedLabel);
                // transcripción progresiva
                var tr = new Rect(r.x + 430, r.y + 120, r.width - 470, 440);
                float y = tr.y;
                foreach (var l in TapeLines)
                {
                    if (el < l.t0) break;
                    bool active = el <= l.t1 + 0.3f;
                    string txt = string.IsNullOrEmpty(l.speaker) ? "<i>" + l.text + "</i>" : "<color=#d01a12>" + l.speaker + ":</color> " + l.text;
                    var st = St(sBody, 22, active ? Color.white : cDim, FontStyle.Normal, TextAnchor.UpperLeft, true);
                    float h = st.CalcHeight(new GUIContent(txt), tr.width);
                    Label(new Rect(tr.x, y, tr.width, h), txt, st);
                    y += h + 12;
                }
                if (Button(new Rect(r.x + 36, r.yMax - 76, 360, 56), playing ? "DETENER" : "REPRODUCIR DE NUEVO", true, sBtnSmall))
                {
                    if (playing) StopTape(); else PlayTape();
                }
                if (Button(new Rect(r.xMax - 300, r.yMax - 76, 264, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
                return;
            }

            if (d.type == DocType.Photo || d.type == DocType.Drawing)
            {
                r = new Rect(W / 2 - 720, H / 2 - 360, 1440, 720);
                Panel(r);
                var img = new Rect(r.x + 40, r.y + 60, 700, 525);
                Fill(new Rect(img.x - 12, img.y - 12, img.width + 24, img.height + 24), new Color(0.88f, 0.86f, 0.8f));
                if (d.type == DocType.Photo) GUI.DrawTexture(img, Tex.Photo);
                else if (d.drawing >= 0) GUI.DrawTexture(img, TexCh2.Drawing(d.drawing));
                else
                {
                    GUI.DrawTexture(new Rect(img.x, img.y, 350, 262), Tex.Drawing(0));
                    GUI.DrawTexture(new Rect(img.x + 350, img.y, 350, 262), Tex.Drawing(1));
                    GUI.DrawTexture(new Rect(img.x + 175, img.y + 263, 350, 262), Tex.Drawing(2));
                }
                var tr = new Rect(r.x + 790, r.y + 50, r.width - 830, r.height - 150);
                Label(new Rect(tr.x, tr.y, tr.width, 40), d.title, St(sHeader, 30, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, true));
                Label(new Rect(tr.x, tr.y + 44, tr.width, 24), "Encontrado en: " + d.location, sRedLabel);
                float bh = sBody.CalcHeight(new GUIContent(d.body), tr.width - 30);
                var body = new Rect(tr.x, tr.y + 84, tr.width, tr.height - 90);
                readScroll = GUI.BeginScrollView(body, readScroll, new Rect(0, 0, body.width - 24, bh + 10));
                Label(new Rect(0, 0, body.width - 30, bh), d.body, sBody);
                GUI.EndScrollView();
                Label(new Rect(r.x + 40, r.yMax - 64, 700, 24), G.mission.HasDoc(d.id) ? "Registrado en el diario (J)." : "", sSmall);
                if (Button(new Rect(r.xMax - 300, r.yMax - 76, 264, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
                return;
            }

            // papel
            r = new Rect(W / 2 - 470, H / 2 - 420, 940, 840);
            Fill(new Rect(r.x + 10, r.y + 12, r.width, r.height), new Color(0, 0, 0, 0.5f));
            GUI.DrawTexture(r, tPaper);
            Label(new Rect(r.x + 60, r.y + 50, r.width - 120, 50), d.title, sPaperTitle);
            Label(new Rect(r.x + 60, r.y + 98, r.width - 120, 24), "Encontrado en: " + d.location, St(sLabel, 16, new Color(0.5f, 0.08f, 0.05f), FontStyle.Bold, TextAnchor.UpperLeft, false));
            Fill(new Rect(r.x + 60, r.y + 130, r.width - 120, 2), new Color(0.3f, 0.25f, 0.2f, 0.5f));
            var br = new Rect(r.x + 60, r.y + 150, r.width - 120, r.height - 260);
            float h2 = sPaperBody.CalcHeight(new GUIContent(d.body), br.width - 30);
            readScroll = GUI.BeginScrollView(br, readScroll, new Rect(0, 0, br.width - 24, h2 + 10));
            Label(new Rect(0, 0, br.width - 30, h2), d.body, sPaperBody);
            GUI.EndScrollView();
            if (!string.IsNullOrEmpty(d.keyInfo))
                Label(new Rect(r.x + 60, r.yMax - 104, r.width - 340, 60), "<b>Clave:</b> " + d.keyInfo, St(sPaperBody, 17, new Color(0.45f, 0.06f, 0.04f), FontStyle.Normal, TextAnchor.UpperLeft, true));
            if (Button(new Rect(r.xMax - 270, r.yMax - 84, 220, 54), "CERRAR  [Esc]", true, St(sBtnSmall, 20, cInk, FontStyle.Bold, TextAnchor.MiddleCenter, false))) G.CloseOverlay();
        }

        void PuzzleMessage(string msg, Color c, float secs)
        {
            pMsg = msg; pMsgColor = c; pMsgUntil = Time.unscaledTime + secs;
        }

        void DrawCombination()
        {
            float now = Time.unscaledTime;
            if (closeAt > 0f && now >= closeAt) { closeAt = -1f; G.CloseOverlay(); return; }
            float shake = now < shakeUntil ? Mathf.Sin(now * 70f) * 10f : 0f;
            var r = new Rect(W / 2 - 380 + shake, H / 2 - 300, 760, 600);
            Panel(r);
            string cTitle = comboDrawer != null && !string.IsNullOrEmpty(comboDrawer.comboTitle) ? comboDrawer.comboTitle : "CANDADO DE COMBINACIÓN";
            string cDesc = comboDrawer != null && !string.IsNullOrEmpty(comboDrawer.comboDesc) ? comboDrawer.comboDesc : "Cajón del escritorio del Dr. Valdivia. Tres ruedas numeradas del 0 al 9.";
            Label(new Rect(r.x, r.y + 28, r.width, 44), cTitle, St(sHeader, 32, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Label(new Rect(r.x + 40, r.y + 80, r.width - 80, 50), cDesc, St(sSmall, 18, cDim, FontStyle.Normal, TextAnchor.UpperCenter, true));

            var ev = Event.current;
            if (ev.type == EventType.KeyDown && closeAt < 0f)
            {
                int dg = DigitFromKey(ev.keyCode);
                if (dg >= 0) { dial[dialCursor] = dg; dialCursor = (dialCursor + 1) % 3; G.audioMgr.PlayUI("ui_click", 0.5f); ev.Use(); }
                else if (ev.keyCode == KeyCode.LeftArrow) { dialCursor = (dialCursor + 2) % 3; ev.Use(); }
                else if (ev.keyCode == KeyCode.RightArrow) { dialCursor = (dialCursor + 1) % 3; ev.Use(); }
                else if (ev.keyCode == KeyCode.UpArrow) { dial[dialCursor] = (dial[dialCursor] + 1) % 10; G.audioMgr.PlayUI("ui_click", 0.5f); ev.Use(); }
                else if (ev.keyCode == KeyCode.DownArrow) { dial[dialCursor] = (dial[dialCursor] + 9) % 10; G.audioMgr.PlayUI("ui_click", 0.5f); ev.Use(); }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { TryCombination(); ev.Use(); }
            }

            for (int i = 0; i < 3; i++)
            {
                float x = r.x + 160 + i * 160;
                var dr = new Rect(x, r.y + 160, 120, 170);
                Fill(dr, new Color(0.65f, 0.5f, 0.22f));
                Fill(new Rect(dr.x + 8, dr.y + 8, dr.width - 16, dr.height - 16), new Color(0.12f, 0.1f, 0.08f));
                if (i == dialCursor) Frame(new Rect(dr.x - 4, dr.y - 4, dr.width + 8, dr.height + 8), cRed, 3);
                Label(dr, dial[i].ToString(), sDigit);
                if (Button(new Rect(x, dr.y - 52, 120, 44), "+", closeAt < 0f, sBtnSmall)) { dial[i] = (dial[i] + 1) % 10; dialCursor = i; }
                if (Button(new Rect(x, dr.yMax + 8, 120, 44), "-", closeAt < 0f, sBtnSmall)) { dial[i] = (dial[i] + 9) % 10; dialCursor = i; }
            }

            string hint;
            var m = G.mission;
            if (comboDrawer != null && comboDrawer.comboHint != null) hint = comboDrawer.comboHint();
            else if (m.HasDoc("ev_nota") && m.HasDoc("ev_registro")) hint = "Pista: la nota del médico habla del número de expediente del último paciente ingresado (consulta el diario, J).";
            else if (m.HasDoc("ev_nota")) hint = "Pista: la nota menciona el registro de ingresos. Está en el mostrador de recepción.";
            else hint = "Quizá haya alguna nota sobre esta combinación en el escritorio.";
            Label(new Rect(r.x + 50, r.y + 400, r.width - 100, 60), hint, St(sHint, 18, cDim, FontStyle.Italic, TextAnchor.UpperCenter, true));
            if (pMsg != null && now < pMsgUntil) Label(new Rect(r.x, r.y + 460, r.width, 30), pMsg, St(sStat, 24, pMsgColor, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            if (Button(new Rect(r.x + 60, r.yMax - 80, 300, 56), "PROBAR  [Enter]", closeAt < 0f, sBtnSmall)) TryCombination();
            if (Button(new Rect(r.xMax - 360, r.yMax - 80, 300, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
        }

        void TryCombination()
        {
            if (comboDrawer == null || closeAt > 0f) return;
            string code = "" + dial[0] + dial[1] + dial[2];
            string want = !string.IsNullOrEmpty(comboDrawer.comboCode) ? comboDrawer.comboCode : StoryText.DrawerCode;
            if (code == want)
            {
                PuzzleMessage("¡Clic! El candado se abre.", cGreen, 2f);
                G.audioMgr.PlayUI("success", 0.8f);
                comboDrawer.Solve();
                closeAt = Time.unscaledTime + 0.9f;
            }
            else
            {
                PuzzleMessage("La combinación no es correcta.", cRed, 2f);
                G.audioMgr.PlayUI("error", 0.6f);
                shakeUntil = Time.unscaledTime + 0.35f;
                if (G.story != null) G.story.OnPuzzleFailed(comboDrawer.id);
            }
        }

        void DrawKeypad()
        {
            float now = Time.unscaledTime;
            if (closeAt > 0f && now >= closeAt) { closeAt = -1f; G.CloseOverlay(); return; }
            float shake = now < shakeUntil ? Mathf.Sin(now * 70f) * 10f : 0f;
            var r = new Rect(W / 2 - 300 + shake, H / 2 - 400, 600, 800);
            Panel(r);
            Label(new Rect(r.x, r.y + 24, r.width, 40), "PANEL DE SEGURIDAD", St(sHeader, 30, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Label(new Rect(r.x + 30, r.y + 66, r.width - 60, 50), "Bloqueo electromagnético · Puerta principal del pabellón\nIntroduzca el código de 4 dígitos", St(sSmall, 17, cDim, FontStyle.Normal, TextAnchor.UpperCenter, true));

            var ev = Event.current;
            if (ev.type == EventType.KeyDown && closeAt < 0f)
            {
                int dg = DigitFromKey(ev.keyCode);
                if (dg >= 0) { PressKey(dg.ToString()); ev.Use(); }
                else if (ev.keyCode == KeyCode.Backspace) { PressKey("<"); ev.Use(); }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { PressKey("OK"); ev.Use(); }
            }

            var disp = new Rect(r.x + 60, r.y + 130, r.width - 120, 100);
            Fill(disp, new Color(0.02f, 0.06f, 0.03f));
            Frame(disp, new Color(0.3f, 0.6f, 0.35f, 0.4f), 2);
            string shown = "";
            for (int i = 0; i < 4; i++) shown += (i < keyEntry.Length ? keyEntry[i].ToString() : "_") + (i < 3 ? " " : "");
            Label(disp, shown, sKey);

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "OK" };
            for (int i = 0; i < 12; i++)
            {
                float x = r.x + 90 + (i % 3) * 145, y = r.y + 260 + (i / 3) * 92;
                string lbl = keys[i] == "<" ? "BORRAR" : keys[i];
                if (Button(new Rect(x, y, 130, 80), lbl, closeAt < 0f, St(sBtnSmall, keys[i].Length > 1 ? 20 : 34, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false))) PressKey(keys[i]);
            }
            if (pMsg != null && now < pMsgUntil) Label(new Rect(r.x, r.y + 636, r.width, 30), pMsg, St(sStat, 24, pMsgColor, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            if (keyFails >= 2) Label(new Rect(r.x + 30, r.y + 668, r.width - 60, 50), "Pista: formato DDMM. Revisa en el diario la orden de clausura y el expediente del paciente 017.", St(sHint, 16, cDim, FontStyle.Italic, TextAnchor.UpperCenter, true));
            if (Button(new Rect(r.x + 150, r.yMax - 72, 300, 54), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
        }

        void PressKey(string k)
        {
            if (keypad == null || closeAt > 0f) return;
            if (k == "<") { if (keyEntry.Length > 0) keyEntry = keyEntry.Substring(0, keyEntry.Length - 1); G.audioMgr.PlayUI("beep", 0.4f); return; }
            if (k == "OK")
            {
                if (keyEntry.Length < 4) { PuzzleMessage("Faltan dígitos.", cRed, 1.5f); G.audioMgr.PlayUI("error", 0.5f); return; }
                if (keyEntry == StoryText.ExitCode)
                {
                    PuzzleMessage("ACCESO CONCEDIDO", cGreen, 3f);
                    G.audioMgr.PlayUI("success", 0.9f);
                    keypad.Solve();
                    closeAt = Time.unscaledTime + 1.2f;
                }
                else
                {
                    keyFails++;
                    PuzzleMessage("CÓDIGO INCORRECTO", cRed, 2f);
                    G.audioMgr.PlayUI("error", 0.7f);
                    shakeUntil = Time.unscaledTime + 0.35f;
                    keyEntry = "";
                }
                return;
            }
            if (keyEntry.Length < 4) { keyEntry += k; G.audioMgr.PlayUI("beep", 0.5f); }
        }

        static int DigitFromKey(KeyCode k)
        {
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return k - KeyCode.Alpha0;
            if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return k - KeyCode.Keypad0;
            return -1;
        }

        // ================================================================ derrota y final
        void DrawDefeat()
        {
            Fill(new Rect(0, 0, W, H), new Color(0.05f, 0f, 0f, 0.6f));
            Shadowed(new Rect(0, H * 0.28f, W, 100), G.chapter == 2 ? "LA ENFERMERA TE HA ENCONTRADO" : "TE HA ENCONTRADO", G.chapter == 2 ? St(sBig, 60, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false) : sBig);
            Label(new Rect(0, H * 0.28f + 100, W, 40), G.chapter == 2 ? "La Enfermera nunca termina su ronda." : "No respondas cuando escuches tu nombre.", St(sCenterBody, 24, cDim, FontStyle.Italic, TextAnchor.MiddleCenter, false));
            float x = W / 2 - 260, y = H * 0.52f;
            if (Button(new Rect(x, y, 520, 60), "REINTENTAR  (último punto de control)")) G.RetryFromCheckpoint();
            if (Button(new Rect(x, y + 70, 520, 60), "VOLVER AL MENÚ")) G.ReturnToMenu();
        }

        void DrawEnding()
        {
            if (G.chapter == 2) { DrawEndingCh2(); return; }
            float t = Time.unscaledTime - endingStart;
            Fill(new Rect(0, 0, W, H), Color.black);
            float a1 = Mathf.Clamp01((t - 0.6f) / 1.2f);
            float a2 = Mathf.Clamp01((t - 2.4f) / 1.2f);
            float a3 = Mathf.Clamp01((t - 4.0f) / 1f);
            float a4 = Mathf.Clamp01((t - 5.0f) / 0.8f);
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, a1);
            Label(new Rect(0, 150, W, 80), "CAPÍTULO 1 COMPLETADO", St(sTitle, 64, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Fill(new Rect(W / 2 - 160, 245, 320, 3), cRed);
            GUI.color = new Color(1, 1, 1, a2);
            Label(new Rect(0, 275, W, 50), StoryText.EndingQuote, St(sCaption, 30, cWhite, FontStyle.Italic, TextAnchor.MiddleCenter, false));
            GUI.color = new Color(1, 1, 1, a3);
            var sr = new Rect(W / 2 - 330, 380, 660, 250);
            Fill(sr, new Color(1, 1, 1, 0.04f));
            Fill(new Rect(sr.x, sr.y, sr.width, 2), cRed);
            string[] labels = { "Tiempo de juego", "Evidencias encontradas", "Objetivos completados", "Veces que fuiste descubierto" };
            string[] vals = { MMSS(G.playTime), G.mission.EvidenceCount + " / 5", G.mission.CompletedCount + " / 10", G.timesDetected.ToString() };
            for (int i = 0; i < 4; i++)
            {
                Label(new Rect(sr.x + 40, sr.y + 30 + i * 52, 420, 40), labels[i], sStat, cDim);
                Label(new Rect(sr.x + 420, sr.y + 30 + i * 52, 200, 40), vals[i], St(sStat, 28, cWhite, FontStyle.Bold, TextAnchor.MiddleRight, false));
            }
            GUI.color = new Color(1, 1, 1, a4);
            if (a4 > 0.5f)
            {
                float bw = 300, x0 = W / 2 - (bw * 3 + 40) / 2, y0 = 690;
                if (Button(new Rect(W / 2 - 330, y0 + 80, 660, 60), "<color=#d01a12>▶</color>  CONTINUAR: CAPÍTULO 2 – LOS PACIENTES", true, sBtnSmall)) G.StartChapter2(true);
                if (Button(new Rect(x0, y0, bw, 60), "VOLVER AL MENÚ", true, sBtnSmall)) G.ReturnToMenu();
                if (Button(new Rect(x0 + bw + 20, y0, bw, 60), "REINTENTAR", true, sBtnSmall)) G.StartNewGame();
                if (Button(new Rect(x0 + 2 * (bw + 20), y0, bw, 60), "SALIR", true, sBtnSmall)) G.QuitGame();
            }
            Label(new Rect(0, H - 70, W, 30), "Fin del Capítulo 1 · EL ÚLTIMO TURNO · Tus evidencias pasan al Capítulo 2", St(sSmall, 16, new Color(1, 1, 1, 0.35f), FontStyle.Normal, TextAnchor.MiddleCenter, false));
            GUI.color = o;
        }
    }
}

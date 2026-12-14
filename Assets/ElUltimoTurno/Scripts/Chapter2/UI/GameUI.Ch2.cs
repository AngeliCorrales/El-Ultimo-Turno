using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Interfaz del Capítulo 2 (mismo estilo que el Capítulo 1): menú del capítulo, título, acertijos
    /// (armario de secuencia, panel eléctrico, terminal), examinar objetos, monitores de vigilancia y pantalla final.
    /// </summary>
    public partial class GameUI
    {
        static readonly Color cTerm = new Color(0.45f, 1f, 0.55f);
        static readonly Color cAmber = new Color(1f, 0.65f, 0.15f);

        GUIStyle sTerm, sTermBig, sTermSmall;
        string chapterTitle; float chapterTitleStart, chapterTitleDur;

        // menú del capítulo 2
        float ch2InfoAt = -99f;
        bool ch2HasSave, ch2Ch1Done;
        int ch2Ch1Evidence;
        string ch2SavedAt = "";
        List<string> ch1Archive = new List<string>();
        float ch1ArchiveAt = -99f;

        // puzle 1
        OrderLockCabinet orderCab;
        readonly List<int> orderSeq = new List<int>();
        // puzle 2
        ElectricPanel elPanel;
        string panelMsg; bool panelOk; float panelMsgUntil;
        // puzle 3
        PasswordTerminal term;
        string termEntry = "";
        // examinar
        Examinable exam;
        GameObject examClone, examBack;
        Transform examPivot;
        Light examLight;
        float examYaw = 160f, examPitch = -12f, examDist = 0.6f;
        // monitores
        SurveillanceSystem monSys;

        void InitCh2()
        {
            sTerm = St(sBody, 24, cTerm, FontStyle.Bold, TextAnchor.UpperLeft, true);
            sTermBig = St(sBody, 46, cTerm, FontStyle.Bold, TextAnchor.MiddleLeft, false);
            sTermSmall = St(sBody, 18, new Color(0.35f, 0.75f, 0.42f), FontStyle.Normal, TextAnchor.UpperLeft, true);
        }

        // ================================================================ API
        public void ChapterTitle(string t, float d) { chapterTitle = t; chapterTitleStart = Time.unscaledTime; chapterTitleDur = d; }

        public void ClearSubtitles() { lines = null; subUntil = 0f; }

        public void OpenOrderLock(OrderLockCabinet c)
        {
            orderCab = c;
            orderSeq.Clear();
            pMsg = null; closeAt = -1f;
            G.overlay = Overlay.OrderLock;
            G.audioMgr.PlayUI("beep", 0.5f);
        }

        public void OpenSwitchPanel(ElectricPanel p)
        {
            elPanel = p;
            if (panelMsgUntil < Time.unscaledTime) panelMsg = null;
            closeAt = -1f;
            G.overlay = Overlay.SwitchPanel;
            if (G.story != null) G.story.OnDocRead("c2_doc_protocolo");
            G.audioMgr.PlayUI("ui_click", 0.6f);
        }

        public void PanelMessage(string msg, bool ok)
        {
            panelMsg = msg; panelOk = ok; panelMsgUntil = Time.unscaledTime + 5f;
            if (!ok) shakeUntil = Time.unscaledTime + 0.4f;
            if (ok && G.overlay == Overlay.SwitchPanel) closeAt = Time.unscaledTime + 1.8f;
        }

        public void OpenTerminal(PasswordTerminal t)
        {
            term = t;
            termEntry = "";
            pMsg = null; closeAt = -1f;
            G.overlay = Overlay.Terminal;
            G.audioMgr.PlayUI("beep", 0.5f);
        }

        public void OpenMonitor(SurveillanceSystem s)
        {
            monSys = s;
            G.overlay = Overlay.Monitor;
            s.SetCam(s.current);
            G.audioMgr.PlayUI("beep", 0.4f);
        }

        public void OpenExamine(Examinable e)
        {
            CleanupExamine();
            exam = e;
            G.overlay = Overlay.Examine;
            if (e.visual == null || G.cam == null) return;
            var cam = G.cam.transform;
            examPivot = new GameObject("Examinar_Pivote").transform;
            examPivot.SetParent(cam, false);
            examDist = 0.6f;
            examPivot.localPosition = new Vector3(0f, -0.02f, examDist);
            examYaw = 160f; examPitch = -12f;
            examPivot.localRotation = Quaternion.Euler(examPitch, examYaw, 0f);
            examClone = Object.Instantiate(e.visual.gameObject);
            foreach (var c in examClone.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            examClone.transform.SetParent(examPivot, false);
            examClone.transform.localPosition = Vector3.zero;
            examClone.transform.localRotation = Quaternion.identity;
            examClone.transform.localScale = Vector3.one * Mathf.Max(0.05f, e.viewScale);
            // centra el objeto en el pivote
            var rends = examClone.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                Vector3 off = examPivot.position - b.center;
                examClone.transform.position += off;
            }
            var lg = new GameObject("Examinar_Luz");
            lg.transform.SetParent(cam, false);
            lg.transform.localPosition = new Vector3(0.3f, 0.35f, 0.05f);
            examLight = lg.AddComponent<Light>();
            examLight.type = LightType.Point; examLight.range = 3f; examLight.intensity = 1.7f; examLight.color = new Color(1f, 0.92f, 0.82f);
            examLight.shadows = LightShadows.None;
            examBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var bc = examBack.GetComponent<Collider>(); if (bc != null) Object.Destroy(bc);
            examBack.transform.SetParent(cam, false);
            examBack.transform.localPosition = new Vector3(0f, 0f, 1.5f);
            examBack.transform.localScale = new Vector3(5f, 3.2f, 1f);
            examBack.GetComponent<Renderer>().sharedMaterial = MatLib.Cached("c2_examback", () => MatLib.Make(new Color(0.005f, 0.005f, 0.006f), null, 0f));
        }

        void CleanupExamine()
        {
            if (examPivot != null) Object.Destroy(examPivot.gameObject);
            if (examLight != null) Object.Destroy(examLight.gameObject);
            if (examBack != null) Object.Destroy(examBack);
            examPivot = null; examClone = null; examLight = null; examBack = null;
        }

        List<string> Chapter1Archive()
        {
            if (Time.unscaledTime - ch1ArchiveAt > 3f) { ch1ArchiveAt = Time.unscaledTime; ch1Archive = Campaign.Chapter1Evidence(); }
            return ch1Archive;
        }

        // ================================================================ menú del capítulo 2
        void RefreshCh2Info()
        {
            if (Time.unscaledTime - ch2InfoAt < 1.5f) return;
            ch2InfoAt = Time.unscaledTime;
            ch2HasSave = SaveSystem.HasSave(2);
            ch2SavedAt = ch2HasSave ? SaveSystem.Info(2) : "";
            var c = Campaign.Load();
            ch2Ch1Done = c.chapter1Completed;
            ch2Ch1Evidence = 0;
            foreach (var id in Campaign.Chapter1Evidence()) { var d = StoryText.Get(id); if (d != null && d.evidence > 0) ch2Ch1Evidence++; }
        }

        void DrawChapter2Menu(float x, float y, float bw, float bh)
        {
            RefreshCh2Info();
            Label(new Rect(x + 26, y - 60, 900, 34), Spaced("CAPÍTULO 2: LOS PACIENTES"), sSubtitle);
            if (page == Page.ConfirmNew2)
            {
                Label(new Rect(x + 26, y, 700, 60), "Empezar el Capítulo 2 de nuevo borrará su progreso guardado. ¿Continuar?", sBody);
                if (Button(new Rect(x, y + 90, bw, bh), "SÍ, EMPEZAR DE NUEVO")) G.StartChapter2(true);
                if (Button(new Rect(x, y + 156, bw, bh), "VOLVER")) page = Page.Chapter2;
                return;
            }
            if (Button(new Rect(x, y, bw, bh), "EMPEZAR CAPÍTULO 2"))
            {
                if (ch2HasSave) page = Page.ConfirmNew2; else G.StartChapter2(true);
            }
            if (Button(new Rect(x, y + 66, bw, bh), "CONTINUAR CAPÍTULO 2", ch2HasSave)) G.ContinueChapter2();
            if (ch2HasSave) Label(new Rect(x + 30, y + 66 + 44, bw, 20), "Último guardado: " + ch2SavedAt, sSmall);
            if (Button(new Rect(x, y + 146, bw, bh), "VOLVER")) page = Page.Main;
            string info = (ch2Ch1Done ? "Capítulo 1 completado." : "Aún no has completado el Capítulo 1 (puedes jugar el 2 igualmente).") +
                          "\nEvidencias del Capítulo 1 conservadas: " + ch2Ch1Evidence + "/5 (se consultan en el diario).";
            Label(new Rect(x + 26, y + 230, 760, 80), info, sSmall);
        }

        // ================================================================ título del capítulo e indicadores del HUD
        void DrawChapterTitle(float now)
        {
            if (chapterTitle == null) return;
            float t = now - chapterTitleStart;
            if (t > chapterTitleDur) return;
            float a = Mathf.Clamp01(t / 0.9f) * Mathf.Clamp01((chapterTitleDur - t) / 0.9f);
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            Label(new Rect(0, H * 0.36f, W, 40), Spaced("EL ÚLTIMO TURNO"), St(sSubtitle, 22, cDim, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Shadowed(new Rect(0, H * 0.42f, W, 100), chapterTitle, St(sTitle, 66, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Fill(new Rect(W / 2 - 220, H * 0.42f + 108, 440, 3), cRed);
            GUI.color = o;
        }

        void DrawHUDCh2()
        {
            if (G.chapter != 2) return;
            var R2 = G.Level2;
            if (R2 == null) return;
            foreach (var b in R2.bolts)
            {
                if (b == null || !b.bolted || !b.PlayerInside) continue;
                string txt = "CERROJO ECHADO · " + Mathf.CeilToInt(b.Remaining) + " s" + (b.Health01 < 0.99f ? "   ·   CEDIENDO " + Mathf.CeilToInt(b.Health01 * 100f) + "%" : "");
                var st = St(sStat, 22, b.Health01 < 0.99f ? cRed : cAmber, FontStyle.Bold, TextAnchor.MiddleCenter, false);
                Fill(new Rect(W / 2 - 260, H - 118, 520, 36), new Color(0, 0, 0, 0.55f));
                Label(new Rect(W / 2 - 260, H - 118, 520, 36), txt, st);
                break;
            }
        }

        // ================================================================ PUZLE 1: ARMARIO DE SECUENCIA
        void DrawOrderLock()
        {
            float now = Time.unscaledTime;
            if (closeAt > 0f && now >= closeAt) { closeAt = -1f; G.CloseOverlay(); return; }
            if (orderCab == null) { G.CloseOverlay(); return; }
            float shake = now < shakeUntil ? Mathf.Sin(now * 70f) * 10f : 0f;
            var r = new Rect(W / 2 - 470 + shake, H / 2 - 340, 940, 680);
            Panel(r);
            Label(new Rect(r.x, r.y + 26, r.width, 44), "ARMARIO DE MEDICACIÓN · CIERRE DE SECUENCIA", St(sHeader, 30, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Label(new Rect(r.x + 60, r.y + 78, r.width - 120, 50), "Placa del cierre: «RONDA NOCTURNA · 4 HABITACIONES». Pulsa cuatro habitaciones en el orden de la ronda.", St(sSmall, 18, cDim, FontStyle.Normal, TextAnchor.UpperCenter, true));

            var ev = Event.current;
            if (ev.type == EventType.KeyDown && closeAt < 0f)
            {
                int dg = DigitFromKey(ev.keyCode);
                if (dg >= 1 && dg <= 5) { AddOrder(dg); ev.Use(); }
                else if (ev.keyCode == KeyCode.Backspace) { RemoveOrder(); ev.Use(); }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { TryOrder(); ev.Use(); }
            }

            for (int i = 0; i < 4; i++)
            {
                var sr = new Rect(r.x + 150 + i * 165, r.y + 140, 140, 120);
                Fill(sr, new Color(0.08f, 0.07f, 0.06f));
                Frame(sr, i == orderSeq.Count && closeAt < 0f ? cRed : new Color(1, 1, 1, 0.15f), i == orderSeq.Count ? 3f : 1f);
                Label(new Rect(sr.x, sr.y + 6, sr.width, 20), (i + 1) + "º", St(sSmall, 16, cDim, FontStyle.Normal, TextAnchor.UpperCenter, false));
                Label(sr, i < orderSeq.Count ? "0" + orderSeq[i] : "–", St(sDigit, 60, i < orderSeq.Count ? cWhite : cDim, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            }
            for (int k = 1; k <= 5; k++)
            {
                bool en = closeAt < 0f && !orderSeq.Contains(k) && orderSeq.Count < 4;
                if (Button(new Rect(r.x + 95 + (k - 1) * 152, r.y + 300, 140, 64), "HAB. 0" + k, en, St(sBtnSmall, 24, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false))) AddOrder(k);
            }
            if (Button(new Rect(r.x + 200, r.y + 390, 250, 54), "BORRAR  [Retroceso]", closeAt < 0f && orderSeq.Count > 0, sBtnSmall)) RemoveOrder();
            if (Button(new Rect(r.x + 490, r.y + 390, 250, 54), "PROBAR  [Enter]", closeAt < 0f && orderSeq.Count == 4, sBtnSmall)) TryOrder();

            var m = G.mission;
            string hint;
            if (!m.HasDoc("c2_ev_dibujo")) hint = "Pista: ¿quién conocía la ronda? Los pacientes la vivían cada noche. Una niña la dibujaba (habitación 03).";
            else if (!m.HasDoc("c2_ev_lista")) hint = "Pista: el dibujo muestra números de PACIENTE, no de habitación. La lista de pacientes del pasillo de ingreso dice dónde dormía cada uno.";
            else if (orderCab.fails >= 4) hint = "Pista: el primero del dibujo es el paciente 016, que dormía en la habitación 05.";
            else hint = "Pista: dibujo 016 · 008 · 011 · 013 → busca la habitación de cada paciente en la lista (diario, J).";
            Label(new Rect(r.x + 60, r.y + 470, r.width - 120, 70), hint, St(sHint, 18, cDim, FontStyle.Italic, TextAnchor.UpperCenter, true));
            if (pMsg != null && now < pMsgUntil) Label(new Rect(r.x, r.y + 548, r.width, 30), pMsg, St(sStat, 24, pMsgColor, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            if (Button(new Rect(r.xMax - 300, r.yMax - 76, 264, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
        }

        void AddOrder(int k)
        {
            if (orderSeq.Count >= 4 || orderSeq.Contains(k) || closeAt > 0f) return;
            orderSeq.Add(k);
            G.audioMgr.PlayUI("key_click", 0.7f);
        }

        void RemoveOrder()
        {
            if (orderSeq.Count == 0 || closeAt > 0f) return;
            orderSeq.RemoveAt(orderSeq.Count - 1);
            G.audioMgr.PlayUI("beep", 0.35f);
        }

        void TryOrder()
        {
            if (orderCab == null || closeAt > 0f) return;
            if (orderSeq.Count < 4) { PuzzleMessage("Faltan habitaciones.", cRed, 1.5f); G.audioMgr.PlayUI("error", 0.5f); return; }
            if (orderCab.TryCode(orderSeq))
            {
                PuzzleMessage("¡Clic! El armario se abre.", cGreen, 2f);
                G.audioMgr.PlayUI("success", 0.8f);
                orderCab.Solve();
                closeAt = Time.unscaledTime + 1.1f;
            }
            else
            {
                PuzzleMessage("SECUENCIA INCORRECTA · el cierre se bloquea con un zumbido", cRed, 2.4f);
                G.audioMgr.PlayUI("error", 0.7f);
                shakeUntil = Time.unscaledTime + 0.4f;
                orderSeq.Clear();
                orderCab.Fail();
            }
        }

        // ================================================================ PUZLE 2: PANEL ELÉCTRICO
        void DrawSwitchPanel()
        {
            float now = Time.unscaledTime;
            if (closeAt > 0f && now >= closeAt) { closeAt = -1f; G.CloseOverlay(); return; }
            var p = elPanel;
            if (p == null) { G.CloseOverlay(); return; }
            float shake = now < shakeUntil ? Mathf.Sin(now * 70f) * 10f : 0f;
            var r = new Rect(W / 2 - 660 + shake, H / 2 - 380, 1320, 760);
            Panel(r);
            Label(new Rect(r.x + 40, r.y + 26, 760, 44), "PANEL ELÉCTRICO · PABELLÓN C", St(sHeader, 30, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, false));

            var ev = Event.current;
            if (ev.type == EventType.KeyDown && closeAt < 0f && !p.powered)
            {
                int dg = DigitFromKey(ev.keyCode);
                if (dg >= 1 && dg <= 4) { p.Toggle(dg - 1); ev.Use(); }
                else if (dg == 5) { p.Main(); ev.Use(); }
            }

            // fusibles
            var fr = new Rect(r.x + 40, r.y + 84, 760, 70);
            Fill(fr, new Color(1, 1, 1, 0.03f));
            Label(new Rect(fr.x + 16, fr.y + 22, 220, 30), "FUSIBLES  " + p.fuses + "/2", St(sStat, 22, p.fuses >= 2 ? cGreen : cAmber, FontStyle.Bold, TextAnchor.MiddleLeft, false));
            for (int i = 0; i < 2; i++)
            {
                var so = new Rect(fr.x + 240 + i * 110, fr.y + 14, 90, 42);
                Fill(so, new Color(0.05f, 0.05f, 0.05f));
                Frame(so, new Color(1, 1, 1, 0.2f));
                if (i < p.fuses) { Fill(new Rect(so.x + 8, so.y + 12, 74, 18), new Color(0.82f, 0.8f, 0.72f)); Fill(new Rect(so.x + 30, so.y + 18, 30, 6), cRed); }
            }
            int inInv = G.inv.Count("fusible");
            if (p.fuses < 2)
            {
                if (inInv > 0) { if (Button(new Rect(fr.x + 480, fr.y + 12, 260, 46), "COLOCAR FUSIBLES (" + inInv + ")", true, sBtnSmall)) p.Interact(G.player); }
                else Label(new Rect(fr.x + 470, fr.y + 12, 290, 50), "Faltan fusibles. Mira el parte de mantenimiento (sala de observación).", St(sSmall, 15, cDim, FontStyle.Normal, TextAnchor.MiddleLeft, true));
            }

            // interruptores
            for (int i = 0; i < ElectricPanel.Breakers; i++)
            {
                var hr = new Rect(r.x + 40 + i * 152, r.y + 180, 140, 330);
                Fill(hr, new Color(0.07f, 0.07f, 0.075f));
                Frame(hr, new Color(1, 1, 1, 0.12f));
                bool on = p.on[i] || p.powered;
                Color lamp = p.powered ? cGreen : (p.on[i] ? cAmber : (p.fuses >= 2 ? new Color(0.45f, 0.05f, 0.04f) : new Color(0.15f, 0.15f, 0.15f)));
                Fill(new Rect(hr.x + 52, hr.y + 18, 36, 36), lamp);
                Label(new Rect(hr.x, hr.y + 62, hr.width, 40), "" + (char)('A' + i), St(sHeader, 34, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
                Label(new Rect(hr.x, hr.y + 104, hr.width, 24), ElectricPanel.Names[i], St(sSmall, 15, i == 4 ? cRed : cDim, FontStyle.Bold, TextAnchor.MiddleCenter, false));
                var slot = new Rect(hr.x + 50, hr.y + 140, 40, 140);
                Fill(slot, new Color(0.02f, 0.02f, 0.02f));
                var lever = new Rect(hr.x + 38, on ? hr.y + 146 : hr.y + 214, 64, 60);
                Fill(lever, i == 4 ? new Color(0.6f, 0.08f, 0.06f) : new Color(0.75f, 0.73f, 0.68f));
                Label(new Rect(hr.x, hr.y + 292, hr.width, 26), on ? "ON" : "OFF", St(sStat, 20, on ? cWhite : cDim, FontStyle.Bold, TextAnchor.MiddleCenter, false));
                if (i == 2) Label(new Rect(hr.x, hr.y + 124, hr.width, 18), "AVERIADO", St(sSmall, 13, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false));
                if (!p.powered && closeAt < 0f && GUI.Button(hr, "", GUIStyle.none))
                {
                    G.audioMgr.PlayUI("ui_click", 0.4f);
                    if (i < 4) p.Toggle(i); else p.Main();
                }
            }
            string ord = "";
            foreach (var k in p.order) ord += (ord.Length > 0 ? " → " : "") + (char)('A' + k);
            Label(new Rect(r.x + 40, r.y + 524, 760, 28), "Circuitos activados: " + (ord.Length > 0 ? ord : "ninguno") + "      ·      Clic o teclas 1-5", St(sSmall, 18, cDim, FontStyle.Normal, TextAnchor.MiddleLeft, false));
            if (panelMsg != null && now < panelMsgUntil)
                Label(new Rect(r.x + 40, r.y + 560, 760, 60), panelMsg, St(sStat, 22, panelOk ? cGreen : cRed, FontStyle.Bold, TextAnchor.UpperLeft, true));

            // hoja del protocolo pegada junto al panel (pista visual)
            var pr = new Rect(r.x + 830, r.y + 84, 450, 560);
            GUI.DrawTexture(pr, tPaper);
            var doc = StoryText2.Get("c2_doc_protocolo");
            Label(new Rect(pr.x + 26, pr.y + 22, pr.width - 52, 30), "Pegado junto al panel:", St(sLabel, 16, new Color(0.5f, 0.08f, 0.05f), FontStyle.Bold, TextAnchor.UpperLeft, false));
            if (doc != null) Label(new Rect(pr.x + 26, pr.y + 54, pr.width - 52, pr.height - 70), doc.body, St(sPaperBody, 19, cInk, FontStyle.Normal, TextAnchor.UpperLeft, true));
            if (Button(new Rect(r.xMax - 300, r.yMax - 76, 264, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
        }

        // ================================================================ PUZLE 3: TERMINAL
        void DrawTerminal()
        {
            float now = Time.unscaledTime;
            if (closeAt > 0f && now >= closeAt) { closeAt = -1f; G.CloseOverlay(); return; }
            if (term == null) { G.CloseOverlay(); return; }
            float shake = now < shakeUntil ? Mathf.Sin(now * 70f) * 10f : 0f;
            var r = new Rect(W / 2 - 540 + shake, H / 2 - 340, 1080, 680);
            Fill(r, new Color(0.01f, 0.025f, 0.015f, 0.98f));
            Frame(r, new Color(cTerm.r, cTerm.g, cTerm.b, 0.35f), 2f);
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && closeAt < 0f)
            {
                if (ev.keyCode == KeyCode.Backspace) { if (termEntry.Length > 0) termEntry = termEntry.Substring(0, termEntry.Length - 1); G.audioMgr.PlayUI("key_click", 0.4f); ev.Use(); }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { TryTerminal(); ev.Use(); }
                else if (ev.character != '\0' && char.IsLetter(ev.character))
                {
                    if (termEntry.Length < 12) { termEntry += char.ToUpperInvariant(ev.character); G.audioMgr.PlayUI("key_click", 0.5f); }
                    ev.Use();
                }
            }
            float y = r.y + 34;
            Label(new Rect(r.x + 50, y, r.width - 100, 30), "SANATORIO SANTA AMALIA · SISTEMA DE SEGURIDAD v2.1", sTerm); y += 36;
            Label(new Rect(r.x + 50, y, r.width - 100, 30), "PUERTA NORTE · ACCESO A ZONA RESTRINGIDA", sTerm); y += 60;
            Label(new Rect(r.x + 50, y, r.width - 100, 30), "> INTRODUZCA LA CONTRASEÑA:", sTerm); y += 46;
            bool blink = Mathf.Repeat(now * 2f, 1f) > 0.5f;
            Fill(new Rect(r.x + 50, y, r.width - 100, 80), new Color(0f, 0.08f, 0.03f));
            Label(new Rect(r.x + 74, y, r.width - 140, 80), Spaced(termEntry) + (blink && closeAt < 0f ? " _" : ""), sTermBig); y += 110;
            var m = G.mission;
            string frags = "";
            if (m.HasDoc("c2_clave1")) frags += "I ";
            if (m.HasDoc("c2_clave2")) frags += "II ";
            if (m.HasDoc("c2_clave3")) frags += "III ";
            Label(new Rect(r.x + 50, y, r.width - 100, 26), "Fragmentos en tu diario: " + (frags.Length > 0 ? frags : "ninguno") + "  (consulta el diario con J después de cerrar)", sTermSmall); y += 30;
            if (term.fails >= 2) { Label(new Rect(r.x + 50, y, r.width - 100, 26), "Pista: une los fragmentos en orden: I + II + III.", sTermSmall); y += 28; }
            if (term.fails >= 4) { Label(new Rect(r.x + 50, y, r.width - 100, 26), "Pista: es el nombre del proyecto (memorándum del archivo · informe de observación).", sTermSmall); y += 28; }
            if (pMsg != null && now < pMsgUntil) Label(new Rect(r.x + 50, r.y + 470, r.width - 100, 40), pMsg, St(sTerm, 30, pMsgColor, FontStyle.Bold, TextAnchor.MiddleLeft, false));
            Label(new Rect(r.x + 50, r.yMax - 128, r.width - 100, 26), "Escribe con el teclado · Retroceso borra · Enter envía · Esc cierra", sTermSmall);
            var bs = St(sBtnSmall, 20, cTerm, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            if (Button(new Rect(r.x + 50, r.yMax - 88, 240, 56), "ENVIAR", closeAt < 0f && termEntry.Length > 0, bs)) TryTerminal();
            if (Button(new Rect(r.x + 310, r.yMax - 88, 240, 56), "BORRAR", closeAt < 0f && termEntry.Length > 0, bs)) termEntry = "";
            if (Button(new Rect(r.xMax - 290, r.yMax - 88, 240, 56), "CERRAR", true, bs)) G.CloseOverlay();
        }

        void TryTerminal()
        {
            if (term == null || closeAt > 0f || termEntry.Length == 0) return;
            if (term.Try(termEntry))
            {
                PuzzleMessage("> ACCESO CONCEDIDO", cTerm, 3f);
                G.audioMgr.PlayUI("success", 0.8f);
                closeAt = Time.unscaledTime + 1.4f;
            }
            else
            {
                PuzzleMessage("> ACCESO DENEGADO · ALARMA LOCAL ACTIVADA", cRed, 2.6f);
                G.audioMgr.PlayUI("error", 0.8f);
                shakeUntil = Time.unscaledTime + 0.4f;
                termEntry = "";
            }
        }

        // ================================================================ EXAMINAR DE CERCA
        void DrawExamine()
        {
            if (exam == null || examPivot == null) { G.CloseOverlay(); return; }
            var ev = Event.current;
            if (ev.type == EventType.MouseDrag)
            {
                examYaw -= ev.delta.x * 0.6f;
                examPitch = Mathf.Clamp(examPitch + ev.delta.y * 0.6f, -80f, 80f);
                ev.Use();
            }
            else if (ev.type == EventType.ScrollWheel)
            {
                examDist = Mathf.Clamp(examDist + ev.delta.y * 0.03f, 0.32f, 1.0f);
                ev.Use();
            }
            else if (ev.type == EventType.KeyDown)
            {
                if (ev.keyCode == KeyCode.A || ev.keyCode == KeyCode.LeftArrow) { examYaw += 12f; ev.Use(); }
                else if (ev.keyCode == KeyCode.D || ev.keyCode == KeyCode.RightArrow) { examYaw -= 12f; ev.Use(); }
                else if (ev.keyCode == KeyCode.W || ev.keyCode == KeyCode.UpArrow) { examPitch = Mathf.Clamp(examPitch - 12f, -80f, 80f); ev.Use(); }
                else if (ev.keyCode == KeyCode.S || ev.keyCode == KeyCode.DownArrow) { examPitch = Mathf.Clamp(examPitch + 12f, -80f, 80f); ev.Use(); }
            }
            examPivot.localRotation = Quaternion.Euler(examPitch, examYaw, 0f);
            examPivot.localPosition = new Vector3(0f, -0.02f, examDist);

            var r = new Rect(W / 2 - 600, H - 270, 1200, 236);
            Fill(r, new Color(0, 0, 0, 0.72f));
            Fill(new Rect(r.x, r.y, r.width, 3), cRed);
            Label(new Rect(r.x + 30, r.y + 18, 900, 36), exam.title, St(sHeader, 28, cWhite, FontStyle.Bold, TextAnchor.UpperLeft, false));
            Label(new Rect(r.x + 30, r.y + 60, r.width - 320, 140), exam.text, sBody);
            Label(new Rect(r.x + 30, r.yMax - 32, 900, 24), "Arrastra con el ratón (o WASD) para girarlo · Rueda para acercar · Esc para cerrar", St(sSmall, 16, cDim, FontStyle.Normal, TextAnchor.UpperLeft, false));
            if (Button(new Rect(r.xMax - 270, r.yMax - 76, 240, 56), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
        }

        // ================================================================ MONITORES DE VIGILANCIA
        void DrawMonitor()
        {
            var s = monSys;
            if (s == null || s.rt == null) { G.CloseOverlay(); return; }
            float now = Time.unscaledTime;
            var ev = Event.current;
            if (ev.type == EventType.KeyDown)
            {
                int dg = DigitFromKey(ev.keyCode);
                if (dg >= 1 && dg <= s.positions.Count) { SwitchCam(dg - 1); ev.Use(); }
                else if (ev.keyCode == KeyCode.RightArrow || ev.keyCode == KeyCode.D) { SwitchCam(s.current + 1); ev.Use(); }
                else if (ev.keyCode == KeyCode.LeftArrow || ev.keyCode == KeyCode.A) { SwitchCam(s.current - 1); ev.Use(); }
            }
            var r = new Rect(W / 2 - 560, H / 2 - 430, 1120, 860);
            Panel(r);
            var feed = new Rect(r.x + 40, r.y + 60, 1040, 650);
            Fill(new Rect(feed.x - 6, feed.y - 6, feed.width + 12, feed.height + 12), new Color(0.12f, 0.12f, 0.1f));
            GUI.DrawTexture(feed, s.rt, ScaleMode.StretchToFill);
            var o = GUI.color;
            GUI.color = new Color(0.55f, 1f, 0.7f, 0.12f);
            GUI.DrawTexture(feed, tWhite);
            GUI.color = o;
            GUI.DrawTextureWithTexCoords(feed, TexCh2.Scanlines, new Rect(0f, now * 0.4f, feed.width / 64f, feed.height / 64f));
            if (now < s.glitchUntil) GUI.DrawTextureWithTexCoords(feed, Tex.Static, new Rect(Random.value, Random.value, 6f, 4f));
            GUI.DrawTexture(new Rect(feed.x - 30, feed.y - 30, feed.width + 60, feed.height + 60), tVignette);
            Label(new Rect(feed.x + 20, feed.y + 14, 700, 30), s.CurrentName, St(sStat, 24, Color.white, FontStyle.Bold, TextAnchor.UpperLeft, false));
            int sec = Mathf.FloorToInt(G.playTime);
            string clock = "03:" + ((12 + sec / 60) % 60).ToString("00") + ":" + (sec % 60).ToString("00");
            Label(new Rect(feed.xMax - 260, feed.y + 14, 240, 30), (Mathf.Repeat(now, 1f) > 0.5f ? "<color=#d01a12>●</color> REC  " : "      REC  ") + clock, St(sStat, 22, Color.white, FontStyle.Bold, TextAnchor.UpperRight, false));
            string tl = G.ThreatLabel;
            if (!string.IsNullOrEmpty(tl)) Label(new Rect(feed.x, feed.yMax - 50, feed.width, 36), "¡CUIDADO! " + tl, St(sWarn, 28, cRed, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Label(new Rect(r.x + 40, r.y + 20, 800, 30), "MONITORES DE VIGILANCIA · PABELLÓN C", sRedLabel);
            for (int i = 0; i < s.positions.Count; i++)
            {
                string lbl = (i == s.current ? "<color=#d01a12>•</color> " : "") + "CAM " + (i + 1);
                if (Button(new Rect(r.x + 40 + i * 200, r.yMax - 120, 180, 54), lbl, true, sBtnSmall)) SwitchCam(i);
            }
            if (Button(new Rect(r.xMax - 280, r.yMax - 120, 240, 54), "CERRAR  [Esc]", true, sBtnSmall)) G.CloseOverlay();
            Label(new Rect(r.x + 40, r.yMax - 54, r.width - 80, 24), "Teclas 1-4 o flechas para cambiar de cámara. El tiempo NO se detiene mientras miras.", St(sSmall, 16, cDim, FontStyle.Normal, TextAnchor.UpperLeft, false));
        }

        void SwitchCam(int i)
        {
            if (monSys == null) return;
            monSys.SetCam(i);
            G.audioMgr.PlayUI("key_click", 0.6f);
            var st = G.story as StoryFlowCh2;
            if (st != null) st.OnMonitorCam(monSys, monSys.current);
        }

        // ================================================================ FINAL DEL CAPÍTULO 2
        void DrawEndingCh2()
        {
            float t = Time.unscaledTime - endingStart;
            Fill(new Rect(0, 0, W, H), Color.black);
            float a1 = Mathf.Clamp01((t - 0.6f) / 1.2f);
            float a2 = Mathf.Clamp01((t - 2.4f) / 1.2f);
            float a3 = Mathf.Clamp01((t - 4.0f) / 1f);
            float a4 = Mathf.Clamp01((t - 5.0f) / 0.8f);
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, a1);
            Label(new Rect(0, 120, W, 80), "CAPÍTULO 2 COMPLETADO", St(sTitle, 64, cWhite, FontStyle.Bold, TextAnchor.MiddleCenter, false));
            Fill(new Rect(W / 2 - 160, 215, 320, 3), cRed);
            GUI.color = new Color(1, 1, 1, a2);
            Label(new Rect(0, 240, W, 50), StoryText2.EndingQuote, St(sCaption, 30, cWhite, FontStyle.Italic, TextAnchor.MiddleCenter, false));
            GUI.color = new Color(1, 1, 1, a3);
            var sr = new Rect(W / 2 - 340, 330, 680, 300);
            Fill(sr, new Color(1, 1, 1, 0.04f));
            Fill(new Rect(sr.x, sr.y, sr.width, 2), cRed);
            string[] labels = { "Tiempo de juego", "Evidencias encontradas", "Objetivos completados", "Veces descubierto", "Veces perseguido" };
            string[] vals = { MMSS(G.playTime), G.mission.EvidenceCount + " / 6", G.mission.CompletedCount + " / " + G.mission.done.Length, G.timesDetected.ToString(), G.timesChased.ToString() };
            for (int i = 0; i < labels.Length; i++)
            {
                Label(new Rect(sr.x + 40, sr.y + 24 + i * 52, 420, 40), labels[i], sStat, cDim);
                Label(new Rect(sr.x + 420, sr.y + 24 + i * 52, 220, 40), vals[i], St(sStat, 28, cWhite, FontStyle.Bold, TextAnchor.MiddleRight, false));
            }
            GUI.color = new Color(1, 1, 1, a4);
            if (a4 > 0.5f)
            {
                float bw = 300, x0 = W / 2 - (bw * 3 + 40) / 2, y0 = 690;
                if (Button(new Rect(x0, y0, bw, 60), "VOLVER AL MENÚ", true, sBtnSmall)) G.ReturnToMenu();
                if (Button(new Rect(x0 + bw + 20, y0, bw, 60), "REINTENTAR", true, sBtnSmall)) G.StartChapter2(true);
                if (Button(new Rect(x0 + 2 * (bw + 20), y0, bw, 60), "SALIR", true, sBtnSmall)) G.QuitGame();
            }
            Label(new Rect(0, H - 70, W, 30), "Fin del Capítulo 2 · EL ÚLTIMO TURNO · El Capítulo 3 todavía no está disponible", St(sSmall, 16, new Color(1, 1, 1, 0.35f), FontStyle.Normal, TextAnchor.MiddleCenter, false));
            GUI.color = o;
        }

        void LateUpdate()
        {
            // limpia la vista de «examinar» si se cerró la ventana por cualquier vía
            if (examPivot != null && (G == null || G.overlay != Overlay.Examine)) CleanupExamine();
        }
    }
}

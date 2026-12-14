using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>
    /// Construye el PABELLÓN C (Capítulo 2: Los pacientes) reutilizando las herramientas de LevelBuilder (Capítulo 1).
    ///
    /// Plano (metros, X = este, Z = norte). Edificio principal X[-24,24] Z[0,36] + anexo restringido.
    ///   Fila sur  Z[0,10]:  Lavandería X[-24,-14] · Enfermería X[-14,-2] · A. Pasillo de ingreso X[-2,2] ·
    ///                       E. Aislamiento: vestíbulo X[2,24] Z[6,10] + celdas A X[2,9], B X[9,16], 017 X[16,24] (Z[0,6])
    ///   Pasillo principal  X[-24,24] Z[10,14]
    ///   B. Habitaciones 01..05 X[-20,20] Z[14,22] (8 m cada una) + pasos laterales X[-24,-20] y X[20,24]
    ///   Galería de observación X[-24,24] Z[22,26] (cristales hacia las habitaciones)
    ///   Fila norte Z[26,36]: F. Archivo clínico X[-24,-8] · C. Sala de observación X[-8,8] · G. Sala de control X[8,24]
    ///   H. Zona restringida: pasillo X[14,18] Z[36,62] · habitación secreta X[18,26] Z[48,58] · escalera Z[62,68]
    ///   Patio exterior al sur (Z&lt;0) con la fachada trasera del Pabellón B (Capítulo 1) en Z = -24.
    /// </summary>
    public class LevelBuilderCh2 : LevelBuilder
    {
        LevelRefsCh2 R;
        Material mPadded, mChildDraw, mWallDraw, mNurseDraw, mTally, mPipe, mWarnPlate, mWarnText, mSheet, mGown, mCardLed;

        static readonly Color Warm = new Color(1f, 0.74f, 0.46f);
        static readonly Color EmergencyRed = new Color(1f, 0.12f, 0.08f);

        public static LevelRefsCh2 BuildCh2(Transform parent)
        {
            var b = new LevelBuilderCh2();
            return b.RunCh2(parent);
        }

        LevelRefsCh2 RunCh2(Transform parent)
        {
            R = new LevelRefsCh2();
            L = R;
            var go = new GameObject("NIVEL_2_Pabellon_C_Pacientes");
            go.transform.SetParent(parent, false);
            root = go.transform;
            L.root = root;
            L.building = new Bounds(new Vector3(1f, 2f, 34f), new Vector3(50.8f, 8f, 68.8f));

            InitMaterials();
            InitCh2Materials();
            BuildYard();
            BuildShellC();
            BuildSurveillance();
            BuildIngreso();
            BuildLavanderia();
            BuildEnfermeria();
            BuildAislamiento();
            BuildCorridorC();
            BuildRooms();
            BuildGallery();
            BuildObservacion();
            BuildControl();
            BuildArchivo();
            BuildRestricted();
            BuildZonesC();
            BakeGrid();
            BuildNurse();
            R.p017 = Patient017.Build(root);
            BuildAvatar();
            return R;
        }

        // ================================================================ materiales
        void InitCh2Materials()
        {
            mPadded = MatLib.Cached("c2_padded", () => MatLib.Make(new Color(0.72f, 0.7f, 0.62f), Tex.Fabric, 0.05f));
            mChildDraw = MatLib.Cached("c2_childdraw", () => MatLib.Make(Color.white, TexCh2.Drawing(0), 0.05f));
            mWallDraw = MatLib.Cached("c2_walldraw", () => MatLib.Make(Color.white, TexCh2.Drawing(1), 0.05f));
            mTally = MatLib.Cached("c2_tally", () => MatLib.Make(Color.white, TexCh2.Drawing(2), 0.05f));
            mNurseDraw = MatLib.Cached("c2_nursedraw", () => MatLib.Make(Color.white, TexCh2.Drawing(3), 0.05f));
            mPipe = MatLib.Cached("c2_pipe", () => MatLib.Make(new Color(0.3f, 0.27f, 0.22f), Tex.Metal, 0.4f, 0.4f));
            mWarnPlate = MatLib.Cached("c2_warnplate", () => MatLib.Make(new Color(0.62f, 0.5f, 0.08f), Tex.Metal, 0.3f));
            mWarnText = MatLib.Cached("c2_warntext", () => MatLib.Make(new Color(0.04f, 0.04f, 0.04f), null, 0.2f));
            mSheet = MatLib.Cached("c2_sheet", () => MatLib.Make(new Color(0.8f, 0.79f, 0.74f), Tex.Fabric, 0.05f));
            mGown = MatLib.Cached("c2_gownmat", () => MatLib.Make(Color.white, TexCh2.Gown, 0.08f));
            mCardLed = MatLib.Cached("c2_cardled", () => MatLib.Emissive(new Color(0.3f, 0.05f, 0.02f), new Color(1.2f, 0.15f, 0.05f)));
        }

        // ================================================================ utilidades
        protected struct Hole
        {
            public float c, w, y0, y1;
            public Hole(float c, float w, float y0, float y1) { this.c = c; this.w = w; this.y0 = y0; this.y1 = y1; }
        }
        static Hole DoorH(float c, float w) { return new Hole(c, w, 0f, DH); }
        static Hole Win(float c, float w) { return new Hole(c, w, 1.0f, 2.2f); }
        static Hole OpenH(float c, float w) { return new Hole(c, w, 0f, 2.7f); }

        void Seg(Vector3 c, Vector3 s, Material m)
        {
            if (s.x <= 0.001f || s.y <= 0.001f || s.z <= 0.001f) return;
            Geo.Box(root, c, s, m, 2.4f, 3.2f, true, "Muro");
        }

        /// <summary>Muro a lo largo de X (en z) con huecos de puerta/ventana (deben ir ordenados).</summary>
        void WallXH(float z, float x0, float x1, Material m, params Hole[] hs)
        {
            float cur = x0 - T * 0.5f, end = x1 + T * 0.5f;
            foreach (var h in hs)
            {
                float a = h.c - h.w * 0.5f, b = h.c + h.w * 0.5f;
                if (a > cur) Seg(new Vector3((cur + a) * 0.5f, H * 0.5f, z), new Vector3(a - cur, H, T), m);
                if (h.y0 > 0.01f) Seg(new Vector3(h.c, h.y0 * 0.5f, z), new Vector3(h.w, h.y0, T), m);
                if (h.y1 < H - 0.01f) Seg(new Vector3(h.c, (h.y1 + H) * 0.5f, z), new Vector3(h.w, H - h.y1, T), m);
                cur = b;
            }
            if (end > cur) Seg(new Vector3((cur + end) * 0.5f, H * 0.5f, z), new Vector3(end - cur, H, T), m);
        }

        /// <summary>Muro a lo largo de Z (en x) con huecos (ordenados por z).</summary>
        void WallZH(float x, float z0, float z1, Material m, params Hole[] hs)
        {
            float cur = z0 - T * 0.5f, end = z1 + T * 0.5f;
            foreach (var h in hs)
            {
                float a = h.c - h.w * 0.5f, b = h.c + h.w * 0.5f;
                if (a > cur) Seg(new Vector3(x, H * 0.5f, (cur + a) * 0.5f), new Vector3(T, H, a - cur), m);
                if (h.y0 > 0.01f) Seg(new Vector3(x, h.y0 * 0.5f, h.c), new Vector3(T, h.y0, h.w), m);
                if (h.y1 < H - 0.01f) Seg(new Vector3(x, (h.y1 + H) * 0.5f, h.c), new Vector3(T, H - h.y1, h.w), m);
                cur = b;
            }
            if (end > cur) Seg(new Vector3(x, H * 0.5f, (cur + end) * 0.5f), new Vector3(T, H, end - cur), m);
        }

        /// <summary>Cristal de vigilancia (transparente, sin collider: no bloquea la vista de nadie).</summary>
        void Glass(Vector3 center, bool alongX, float w, float y0, float y1, bool dirty, int seed)
        {
            float hgt = y1 - y0;
            Vector3 size = alongX ? new Vector3(w - 0.02f, hgt - 0.02f, 0.025f) : new Vector3(0.025f, hgt - 0.02f, w - 0.02f);
            var g = Geo.Box(root, new Vector3(center.x, (y0 + y1) * 0.5f, center.z), size, dirty ? MatLibCh2.DirtyGlass : MatLibCh2.Glass, 1f, 1f, false, "Cristal");
            g.layer = 2;
            var mr = g.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // marco
            Vector3 fx = alongX ? new Vector3(w + 0.06f, 0.06f, T + 0.04f) : new Vector3(T + 0.04f, 0.06f, w + 0.06f);
            Geo.Box(root, new Vector3(center.x, y0, center.z), fx, mDarkMetal, 1, 1, false, "Marco");
            Geo.Box(root, new Vector3(center.x, y1, center.z), fx, mDarkMetal, 1, 1, false, "Marco");
            // grietas y cinta
            var r = new System.Random(seed);
            var cr = new Geo.Batch();
            int n = 3 + r.Next(5);
            Vector3 nrm = alongX ? Vector3.forward : Vector3.right;
            for (int i = 0; i < n; i++)
            {
                float u = ((float)r.NextDouble() - 0.5f) * w * 0.8f, v = (float)r.NextDouble() * hgt * 0.8f + hgt * 0.1f;
                Vector3 p = new Vector3(center.x, y0 + v, center.z) + (alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u));
                float len = 0.15f + (float)r.NextDouble() * 0.45f;
                Quaternion q = Quaternion.AngleAxis((float)r.NextDouble() * 180f, nrm);
                cr.AddBox(p, alongX ? new Vector3(len, 0.006f, 0.03f) : new Vector3(0.03f, 0.006f, len), 1f, 1f, q);
            }
            if (seed % 3 == 0)
            {
                Quaternion q1 = Quaternion.AngleAxis(35f, nrm), q2 = Quaternion.AngleAxis(-35f, nrm);
                Vector3 c = new Vector3(center.x, (y0 + y1) * 0.5f, center.z);
                Vector3 tape = alongX ? new Vector3(Mathf.Min(w, 1.6f), 0.05f, 0.034f) : new Vector3(0.034f, 0.05f, Mathf.Min(w, 1.6f));
                var tb = new Geo.Batch();
                tb.AddBox(c, tape, 1f, 1f, q1); tb.AddBox(c, tape, 1f, 1f, q2);
                tb.Build(root, "Cinta", mChalk, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (cr.Count > 0) cr.Build(root, "Grietas", mBlack, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Mancha (sangre ficticia) sobre una superficie.</summary>
        void Stain(Vector3 pos, Vector3 normal, float size, int seed)
        {
            var b = new Geo.Batch();
            Vector3 up = Mathf.Abs(normal.y) > 0.5f ? Quaternion.Euler(0f, (seed * 47) % 360, 0f) * Vector3.forward : Vector3.up;
            b.AddQuad(pos + normal.normalized * (0.006f + (seed % 5) * 0.0008f), normal, new Vector2(size, size), up);
            var go = b.Build(root, "Mancha", MatLibCh2.Stain(seed % 4), false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void DragTrail(Vector3 a, Vector3 b, int n, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Mathf.Max(1, n - 1);
                Stain(Vector3.Lerp(a, b, t) + new Vector3(Mathf.Sin(i * 1.7f) * 0.15f, 0f, 0f), Vector3.up, 0.45f + (i % 3) * 0.15f, seed + i);
            }
        }

        LightFlicker RedLight(string zone, Vector3 pos, float intensity = 0.6f, float range = 5.5f)
        {
            var l = MakeLight(zone, pos, intensity, range, false, false, EmergencyRed, false);
            R.emergencyLights.Add(l);
            return l;
        }

        LightFlicker PowerLight(string zone, float x, float z, float intensity, float range, bool broken = false)
        {
            var l = CeilLight(zone, x, z, intensity, range, broken, true);
            R.powerLights.Add(l);
            return l;
        }

        static float YawOf(Vector3 n) { n.y = 0f; return n.sqrMagnitude < 0.001f ? 0f : Quaternion.LookRotation(n).eulerAngles.y; }

        HidingSpot HideBed(string id, Vector3 pos, float yaw, bool straps, out Transform bed)
        {
            bed = Bed(pos, yaw, straps);
            var cam = new GameObject("PuntoCamara").transform;
            cam.SetParent(bed, false);
            cam.localPosition = new Vector3(0.12f, 0.2f, -0.15f);
            cam.localRotation = Quaternion.Euler(4f, 90f, 0f);
            var h = AddI<HidingSpot>(bed.gameObject, id);
            h.displayName = "la cama";
            h.prompt = "Esconderse debajo de la cama";
            h.underBed = true;
            h.camPoint = cam;
            h.exitPos = bed.TransformPoint(new Vector3(1.05f, 0f, -0.2f)); h.exitPos.y = 0f;
            h.exitYaw = yaw + 90f;
            h.frontPos = bed.TransformPoint(new Vector3(1.2f, 0f, 0f)); h.frontPos.y = 0f;
            L.hidingSpots.Add(h);
            return h;
        }

        DoorBolt Bolt(string id, Door door, Vector3 pos, Vector3 normal, Bounds room, Vector3 outside)
        {
            var g = Geo.Group(root, "Cerrojo_" + id, pos, YawOf(normal));
            Geo.Box(g, Vector3.zero, new Vector3(0.26f, 0.12f, 0.02f), mDarkMetal, 1, 1, false, "Placa");
            Geo.Box(g, new Vector3(0.1f, 0f, 0.03f), new Vector3(0.05f, 0.06f, 0.04f), mDarkMetal, 1, 1, false, "Guia");
            var bar = Geo.Box(g, new Vector3(-0.05f, 0f, 0.03f), new Vector3(0.16f, 0.025f, 0.025f), mMetal, 1, 1, false, "Barra").transform;
            Geo.Box(bar, new Vector3(-0.04f, 0.035f, 0f), new Vector3(0.02f, 0.05f, 0.02f), mMetal, 1, 1, false, "Pomo");
            var col = new GameObject("Col"); col.transform.SetParent(g, false); col.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            col.AddComponent<BoxCollider>().size = new Vector3(0.34f, 0.22f, 0.1f);
            var b = AddI<DoorBolt>(g.gameObject, id);
            b.door = door; b.room = room; b.outsidePoint = outside; b.bar = bar;
            b.Setup();
            R.bolts.Add(b);
            return b;
        }

        LightSwitch Switch(string id, Vector3 pos, Vector3 normal, params LightFlicker[] lights)
        {
            var g = Geo.Group(root, "Interruptor_" + id, pos, YawOf(normal));
            Geo.Box(g, Vector3.zero, new Vector3(0.09f, 0.13f, 0.015f), mChalk, 1, 1, false, "Placa");
            var tg = Geo.Group(g, "Palanca", new Vector3(0f, 0f, 0.012f), 0f);
            Geo.Box(tg, new Vector3(0f, 0.012f, 0.01f), new Vector3(0.02f, 0.035f, 0.02f), mBlack, 1, 1, false, "Tecla");
            var col = new GameObject("Col"); col.transform.SetParent(g, false);
            col.AddComponent<BoxCollider>().size = new Vector3(0.2f, 0.22f, 0.08f);
            var s = AddI<LightSwitch>(g.gameObject, id);
            s.lights.AddRange(lights);
            s.toggle = tg;
            s.Set(true, false);
            R.switches.Add(s);
            return s;
        }

        Examinable Exam(string id, string title, string text, Vector3 pos, float yaw, Vector3 col, System.Action<Transform> visual, float scale = 1f, string docId = null, string sound = null)
        {
            var g = Geo.Group(root, "Examinable_" + id, pos, yaw);
            var vis = new GameObject("Visual").transform;
            vis.SetParent(g, false);
            visual(vis);
            var c = new GameObject("Col"); c.transform.SetParent(g, false); c.transform.localPosition = new Vector3(0f, col.y * 0.5f, 0f);
            c.AddComponent<BoxCollider>().size = col;
            var e = AddI<Examinable>(g.gameObject, id);
            e.visual = vis; e.title = title; e.text = text; e.viewScale = scale; e.docId = docId; e.sound = sound;
            return e;
        }

        GameObject Message(string key, Vector3 pos, Vector3 normal, string text, float pixel, Material m, bool visible)
        {
            var go = Geo.PixelText(root, text, pos + normal.normalized * 0.013f, normal, pixel, m, "Mensaje_" + key);
            go.SetActive(visible);
            if (!string.IsNullOrEmpty(key)) R.messages[key] = go;
            return go;
        }

        void CardReader(Vector3 pos, Vector3 normal)
        {
            var g = Geo.Group(root, "LectorTarjetas", pos, YawOf(normal));
            Geo.Box(g, Vector3.zero, new Vector3(0.12f, 0.18f, 0.04f), mDarkMetal, 1, 1, false, "Caja");
            Geo.Box(g, new Vector3(0f, 0.02f, 0.022f), new Vector3(0.08f, 0.01f, 0.006f), mBlack, 1, 1, false, "Ranura");
            Geo.Box(g, new Vector3(0f, 0.065f, 0.022f), new Vector3(0.02f, 0.02f, 0.006f), mCardLed, 1, 1, false, "Led");
        }

        void Drawings(Vector3 a, Vector3 b, Vector3 normal, int count, int seed, Material[] mats)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)r.NextDouble()) + Vector3.up * ((float)r.NextDouble() - 0.5f) * 0.9f;
                var q = Geo.Quad(root, p + normal.normalized * (0.012f + i * 0.0007f), normal, new Vector2(0.36f, 0.27f), mats[r.Next(mats.Length)], "Dibujo");
                q.transform.RotateAround(p, normal, ((float)r.NextDouble() - 0.5f) * 24f);
                q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void IVStand(Vector3 p)
        {
            var ivs = Geo.Group(root, "Gotero", p, 0f);
            Geo.Prim(PrimitiveType.Cylinder, ivs, new Vector3(0f, 0.9f, 0f), new Vector3(0.025f, 0.9f, 0.025f), mMetal);
            Geo.Box(ivs, new Vector3(0f, 1.8f, 0f), new Vector3(0.3f, 0.02f, 0.02f), mMetal, 1, 1, false, "Gancho");
            Geo.Box(ivs, new Vector3(0.12f, 1.62f, 0f), new Vector3(0.08f, 0.16f, 0.03f), mBottleC, 1, 1, false, "Bolsa");
            Geo.Prim(PrimitiveType.Cylinder, ivs, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.03f, 0.4f), mDarkMetal);
        }

        // ---- visuales de objetos pequeños
        void VisFuse(Transform t)
        {
            Material cer = MatLib.Cached("c2_ceramic", () => MatLib.Make(new Color(0.82f, 0.8f, 0.72f), null, 0.5f));
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, 0f), new Vector3(0.035f, 0.04f, 0.035f), cer, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(-0.045f, 0.02f, 0f), new Vector3(0.038f, 0.01f, 0.038f), mBrass, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0.045f, 0.02f, 0f), new Vector3(0.038f, 0.01f, 0.038f), mBrass, false, new Vector3(0f, 0f, 90f));
        }

        void VisPaper(Transform t)
        {
            Geo.Quad(t, new Vector3(0f, 0.004f, 0f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper, "Hoja");
        }

        void VisFolder(Transform t, Material m, string num)
        {
            Geo.Box(t, new Vector3(0f, 0.012f, 0f), new Vector3(0.24f, 0.022f, 0.32f), m, 1, 1, false, "Carpeta");
            Geo.Quad(t, new Vector3(0.01f, 0.025f, 0.01f), Vector3.up, new Vector2(0.2f, 0.28f), mPaper, "Hoja");
            if (!string.IsNullOrEmpty(num)) Geo.PixelText(t, num, new Vector3(0f, 0.026f, 0.12f), Vector3.up, 0.006f, mPaintRed, "Num");
        }

        void VisRecorder(Transform t)
        {
            Geo.Box(t, new Vector3(0f, 0.02f, 0f), new Vector3(0.11f, 0.035f, 0.17f), mBlack, 1, 1, false, "Cuerpo");
            Geo.Box(t, new Vector3(0f, 0.039f, 0.02f), new Vector3(0.07f, 0.004f, 0.05f), mGlass, 1, 1, false, "Ventana");
            Geo.Box(t, new Vector3(0.03f, 0.039f, -0.05f), new Vector3(0.02f, 0.006f, 0.02f), MatLib.Cached("recbtn", () => MatLib.Emissive(new Color(0.4f, 0.02f, 0.02f), new Color(0.8f, 0.02f, 0.02f))), 1, 1, false, "Boton");
        }

        void VisCard(Transform t)
        {
            Geo.Box(t, new Vector3(0f, 0.003f, 0f), new Vector3(0.085f, 0.004f, 0.054f), mChalk, 1, 1, false, "Tarjeta");
            Geo.Box(t, new Vector3(0f, 0.0055f, -0.012f), new Vector3(0.085f, 0.001f, 0.01f), mBlack, 1, 1, false, "Banda");
            Geo.Box(t, new Vector3(-0.025f, 0.0055f, 0.01f), new Vector3(0.022f, 0.001f, 0.026f), mManila, 1, 1, false, "Foto");
        }

        void VisTape(Transform t)
        {
            Geo.Box(t, new Vector3(0f, 0.009f, 0f), new Vector3(0.1f, 0.016f, 0.064f), MatLib.Cached("c2_cassette", () => MatLib.Make(new Color(0.15f, 0.14f, 0.13f), null, 0.6f)), 1, 1, false, "Casete");
            Geo.Box(t, new Vector3(0f, 0.0175f, 0f), new Vector3(0.08f, 0.001f, 0.035f), mChalk, 1, 1, false, "Etiqueta");
        }

        // ================================================================ PATIO (exterior) y fachada trasera del Pabellón B
        void BuildYard()
        {
            Geo.Box(root, new Vector3(0f, -0.12f, -42f), new Vector3(170f, 0.2f, 86f), mGround, 4f, 4f, true, "Terreno");
            // camino de grava desde la puerta del Pabellón B hasta la del Pabellón C
            var path = Geo.Group(root, "Camino", new Vector3(4f, 0f, -12f), -18f);
            Geo.Box(path, new Vector3(0f, -0.01f, 0f), new Vector3(2.4f, 0.02f, 25.5f), mGravel, 2f, 2f, false, "Grava");

            var pud = new Geo.Batch();
            var pr = new System.Random(21);
            for (int i = 0; i < 12; i++)
            {
                Vector3 c = new Vector3((float)(pr.NextDouble() * 2 - 1) * 16f, 0.012f, -3f - (float)pr.NextDouble() * 18f);
                pud.AddQuad(c, Vector3.up, new Vector2(0.8f + (float)pr.NextDouble() * 1.5f, 0.6f + (float)pr.NextDouble() * 1.1f), Vector3.forward);
            }
            pud.Build(root, "Charcos", mPuddle, false);

            // fachada trasera del Pabellón B (final del Capítulo 1)
            WallX(-24.3f, -34f, 42f, mFacade, 0.4f, 7.6f, 3f, 3f, new Op(8f, 1.7f));
            Geo.Box(root, new Vector3(4f, 7.75f, -28f), new Vector3(76f, 0.3f, 7.8f), mFacade, 3f, 3f, true, "TejadoB");
            R.doorPB = MakeDoor("c2_door_pb", new Vector3(8f, 0f, -24.3f), true, 1.62f, "la puerta del Pabellón B", mDarkMetal, false);
            R.doorPB.locked = true; R.doorPB.lockedMessage = "La salida del Pabellón B. Se ha cerrado a tu espalda.";
            float[] bw = { -26f, -18f, -10f, -2f, 16f, 24f, 32f };
            foreach (var x in bw) { BoardedWindow(new Vector3(x, 1.7f, -24.08f), Vector3.forward); BoardedWindow(new Vector3(x, 5.2f, -24.08f), Vector3.forward); }
            Sign(new Vector3(8f, 3.3f, -24.07f), Vector3.forward, "PABELLON B - SALIDA", 0.03f, mExitPlate, mExitText);
            var lb = MakeLight("exterior", new Vector3(8f, 2.75f, -23.75f), 1.0f, 8f, true, false, Warm, false);
            L.exteriorLights.Add(lb.lightSrc);

            // verjas laterales y límites del patio
            var bars = new Geo.Batch();
            for (float z = -24f; z <= -0.4f; z += 0.25f)
            {
                bars.AddBox(new Vector3(-27f, 1.1f, z), new Vector3(0.035f, 2.2f, 0.035f));
                bars.AddBox(new Vector3(27f, 1.1f, z), new Vector3(0.035f, 2.2f, 0.035f));
            }
            bars.AddBox(new Vector3(-27f, 2.0f, -12.2f), new Vector3(0.05f, 0.05f, 23.6f));
            bars.AddBox(new Vector3(27f, 2.0f, -12.2f), new Vector3(0.05f, 0.05f, 23.6f));
            bars.Build(root, "Verjas", mDarkMetal, false);
            Geo.InvisibleWall(root, new Vector3(-27f, 1.5f, -12f), new Vector3(0.3f, 3f, 24.6f));
            Geo.InvisibleWall(root, new Vector3(27f, 1.5f, -12f), new Vector3(0.3f, 3f, 24.6f));
            Geo.InvisibleWall(root, new Vector3(-25.6f, 1.5f, -0.4f), new Vector3(3f, 3f, 0.4f));
            Geo.InvisibleWall(root, new Vector3(25.6f, 1.5f, -0.4f), new Vector3(3f, 3f, 0.4f));

            // árboles secos, banco y camilla abandonada
            var r = new System.Random(33);
            for (int i = 0; i < 8; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (10f + (float)r.NextDouble() * 14f), z = -5f - (float)r.NextDouble() * 16f;
                float h = 4f + (float)r.NextDouble() * 3f;
                Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(x, h * 0.5f, z), new Vector3(0.28f, h * 0.5f, 0.28f), mBark, true);
                for (int k = 0; k < 4; k++)
                    Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(x, h * (0.55f + k * 0.1f), z), new Vector3(0.07f, 1.1f, 0.07f), mBark, false, new Vector3(40f + k * 7f, k * 90f + (float)r.NextDouble() * 40f, 0f));
            }
            Bench(new Vector3(-6f, 0f, -12f), 90f, 2f, true);
            Stretcher(new Vector3(12f, 0f, -9f), 30f);
            Wheelchair(new Vector3(-3.5f, 0f, -5.5f), 140f);

            // luna
            var moonGO = new GameObject("Luna");
            moonGO.transform.SetParent(root, false);
            moonGO.transform.rotation = Quaternion.Euler(36f, 155f, 0f);
            var moon = moonGO.AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.45f, 0.55f, 0.78f); moon.intensity = 0.16f;
            moon.shadows = LightShadows.Hard; moon.shadowStrength = 1f;
            L.moon = moon;

            L.playerStart = new Vector3(0f, 0f, -2.3f);
            L.playerStartYaw = 0f;
        }

        // ================================================================ CASCARÓN DEL PABELLÓN C
        void BuildShellC()
        {
            // suelos y techos
            Floor(-24, -14, 0, 10); Floor(-14, -2, 0, 10); Floor(-2, 2, 0, 10); Floor(2, 24, 6, 10);
            Floor(2, 9, 0, 6); Floor(9, 16, 0, 6); Floor(16, 24, 0, 6);
            Floor(-24, 24, 10, 14);
            Floor(-24, -20, 14, 22); Floor(20, 24, 14, 22);
            for (int i = 0; i < 5; i++) Floor(-20 + i * 8, -12 + i * 8, 14, 22);
            Floor(-24, 24, 22, 26);
            Floor(-24, -8, 26, 36); Floor(-8, 8, 26, 36); Floor(8, 24, 26, 36);
            Floor(14, 18, 36, 63.6f); Floor(18, 26, 48, 58);

            // muros exteriores
            WallXH(0f, -24f, 24f, mWall, DoorH(0f, 1.8f));
            WallXH(36f, -24f, 24f, mWall, DoorH(16f, 1.6f));
            WallZH(-24f, 0f, 36f, mWall);
            WallZH(24f, 0f, 36f, mWall);
            // fachada y tejado
            WallX(-0.18f, -24.2f, 24.2f, mFacade, 0.16f, 4.4f, 3f, 3f, new Op(0f, 1.8f));
            WallZ(-24.18f, -0.26f, 36.26f, mFacade, 0.16f, 4.4f, 3f, 3f);
            WallZ(24.18f, -0.26f, 36.26f, mFacade, 0.16f, 4.4f, 3f, 3f);
            Geo.Box(root, new Vector3(0f, 4.5f, 18f), new Vector3(48.8f, 0.3f, 36.8f), mFacade, 3f, 3f, true, "Tejado");
            Geo.Box(root, new Vector3(0f, 4.75f, -0.2f), new Vector3(48.8f, 0.5f, 0.3f), mFacade, 3f, 3f, false, "Peto");
            float[] wx = { -19f, -11f, 7f, 11f, 19f };
            foreach (var x in wx) BoardedWindow(new Vector3(x, 1.7f, -0.27f), Vector3.back);
            Geo.Box(root, new Vector3(0f, 3.1f, -1.1f), new Vector3(3.4f, 0.22f, 2.2f), mFacade, 2, 2, true, "Marquesina");

            // muros interiores
            WallXH(10f, -24f, 24f, mWall, DoorH(-19f, 1.5f), DoorH(-8f, 1.5f), DoorH(0f, 2.0f), DoorH(13f, 1.6f));
            WallZH(-14f, 0f, 10f, mWall);
            WallZH(-2f, 0f, 10f, mWall, Win(3.5f, 1.4f), DoorH(8.6f, 1.3f));
            WallZH(2f, 0f, 10f, mWall, DoorH(7.6f, 1.3f));
            WallXH(6f, 2f, 24f, mWall, DoorH(5.5f, 1.3f), DoorH(12.5f, 1.3f), DoorH(20f, 1.3f));
            WallZH(9f, 0f, 6f, mWall);
            WallZH(16f, 0f, 6f, mWall);
            WallXH(14f, -24f, 24f, mWall, OpenH(-22f, 4f), DoorH(-16f, 1.4f), DoorH(-8f, 1.4f), DoorH(0f, 1.4f), DoorH(8f, 1.4f), DoorH(16f, 1.4f), OpenH(22f, 4f));
            float[] sep = { -20f, -12f, -4f, 4f, 12f, 20f };
            foreach (var x in sep) WallZH(x, 14f, 22f, mWall);
            WallXH(22f, -24f, 24f, mWall, OpenH(-22f, 4f), Win(-16f, 2.4f), Win(-8f, 2.4f), Win(0f, 2.4f), Win(8f, 2.4f), Win(16f, 2.4f), OpenH(22f, 4f));
            WallXH(26f, -24f, 24f, mWall, DoorH(-16f, 1.5f), Win(-4.5f, 2.6f), DoorH(0f, 1.5f), Win(4.5f, 2.6f), DoorH(16f, 1.5f));
            WallZH(-8f, 26f, 36f, mWall);
            WallZH(8f, 26f, 36f, mWall);
            // anexo restringido
            WallZH(14f, 36f, 68f, mWall);
            WallZH(18f, 36f, 68f, mWall, DoorH(53f, 1.4f));
            WallXH(42f, 14f, 18f, mWall, DoorH(16f, 1.8f));
            WallXH(48f, 14f, 18f, mWall, DoorH(16f, 1.8f));
            WallXH(62f, 14f, 18f, mWall, DoorH(16f, 1.8f));
            WallXH(68f, 14f, 18f, mWall);
            WallXH(48f, 18f, 26f, mWall);
            WallXH(58f, 18f, 26f, mWall);
            WallZH(26f, 48f, 58f, mWall);

            // puertas
            R.doorEntrance = MakeDoor("c2_door_entrance", new Vector3(0f, 0f, 0f), true, 1.8f, "la puerta metálica", mDarkMetal, false);
            R.doorGate = MakeGate("c2_gate", new Vector3(0f, 0f, 10f), 2.0f);
            R.doorGate.locked = true; R.doorGate.keyId = "llave_pabellon";
            R.doorGate.lockedMessage = "Reja cerrada con llave. Chapa: «PABELLÓN C». La llave estará en admisión.";
            MakeDoor("c2_door_lav", new Vector3(-19f, 0f, 10f), true, 1.5f, "la puerta de la lavandería", mPaint, true);
            MakeDoor("c2_door_enf", new Vector3(-8f, 0f, 10f), true, 1.5f, "la puerta de la enfermería", mPaint, true);
            R.doorIso = MakeDoor("c2_door_iso", new Vector3(13f, 0f, 10f), true, 1.6f, "la puerta del aislamiento", mDarkMetal, true);
            R.doorIso.locked = true; R.doorIso.lockedMessage = "Puerta reforzada del aislamiento. El cierre electrónico no tiene energía.";
            var s1 = MakeDoor("c2_door_sealed1", new Vector3(-2f, 0f, 8.6f), false, 1.3f, "la puerta", mWoodDark, false);
            s1.locked = true; s1.lockedMessage = "Cerrada por el otro lado. Alguien la ha atrancado.";
            var s2 = MakeDoor("c2_door_sealed2", new Vector3(2f, 0f, 7.6f), false, 1.3f, "la puerta", mDarkMetal, false);
            s2.locked = true; s2.lockedMessage = "Cerrada. Al otro lado se oye respirar a alguien.";
            R.doorCellA = MakeDoor("c2_door_cellA", new Vector3(5.5f, 0f, 6f), true, 1.3f, "la celda A", mDarkMetal, true);
            R.doorCellB = MakeDoor("c2_door_cellB", new Vector3(12.5f, 0f, 6f), true, 1.3f, "la celda B", mDarkMetal, true);
            R.doorCell017 = MakeDoor("c2_door_cell017", new Vector3(20f, 0f, 6f), true, 1.3f, "la celda 017", mDarkMetal, true);
            foreach (var d in new[] { R.doorCellA, R.doorCellB, R.doorCell017 }) { d.locked = true; d.lockedMessage = "Celda de aislamiento. Cierre electrónico sin energía."; }
            MakeDoor("c2_door_arch", new Vector3(-16f, 0f, 26f), true, 1.5f, "la puerta del archivo", mPaint, false);
            R.doorObs = MakeDoor("c2_door_obs", new Vector3(0f, 0f, 26f), true, 1.5f, "la sala de observación", mPaint, true);
            R.doorCtrl = MakeDoor("c2_door_ctrl", new Vector3(16f, 0f, 26f), true, 1.5f, "la sala de control", mDarkMetal, false);
            foreach (var d in new[] { R.doorObs, R.doorCtrl })
            {
                d.locked = true; d.keyId = "tarjeta_acceso"; d.keepKey = true;
                d.lockedMessage = "Lector de tarjetas: ACCESO RESTRINGIDO. Necesitas una tarjeta de acceso.";
            }
            CardReader(new Vector3(1.05f, 1.25f, 25.86f), Vector3.back);
            CardReader(new Vector3(17.05f, 1.25f, 25.86f), Vector3.back);
            R.doorRestricted = MakeDoor("c2_door_restr", new Vector3(16f, 0f, 36f), true, 1.6f, "la zona restringida", mDarkMetal, false);
            R.doorRestricted.locked = true; R.doorRestricted.lockedMessage = "ZONA RESTRINGIDA. El terminal de la derecha pide una contraseña.";
            MakeDoor("c2_door_sec1", new Vector3(16f, 0f, 42f), true, 1.8f, "la puerta de seguridad", mDarkMetal, true);
            MakeDoor("c2_door_sec2", new Vector3(16f, 0f, 48f), true, 1.8f, "la puerta de seguridad", mDarkMetal, true);
            R.doorSecret = MakeDoor("c2_door_secret", new Vector3(18f, 0f, 53f), false, 1.4f, "la puerta", mWoodDark, false);
            R.doorFinal = MakeDoor("c2_door_final", new Vector3(16f, 0f, 62f), true, 1.8f, "la puerta de seguridad", mDarkMetal, false);
            R.doorFinal.locked = true;
            R.doorFinal.lockedMessage = "Puerta de seguridad «NIVEL INFERIOR». Solo se libera con la alarma de evacuación.";
        }

        /// <summary>Reja metálica (puerta de barrotes).</summary>
        Door MakeGate(string id, Vector3 doorway, float width)
        {
            Vector3 hinge = doorway + new Vector3(-width * 0.5f + 0.04f, 0f, 0f);
            var piv = new GameObject("Reja_" + id).transform;
            piv.SetParent(root, false);
            piv.localPosition = hinge;
            float lw = width - 0.08f;
            var b = new Geo.Batch();
            for (float x = 0.06f; x < lw; x += 0.12f) b.AddBox(new Vector3(x, 1.1f, 0f), new Vector3(0.025f, 2.16f, 0.025f));
            b.AddBox(new Vector3(lw * 0.5f, 0.06f, 0f), new Vector3(lw, 0.06f, 0.04f));
            b.AddBox(new Vector3(lw * 0.5f, 1.1f, 0f), new Vector3(lw, 0.05f, 0.04f));
            b.AddBox(new Vector3(lw * 0.5f, 2.15f, 0f), new Vector3(lw, 0.06f, 0.04f));
            b.Build(piv, "Barrotes", mDarkMetal, false);
            Geo.Box(piv, new Vector3(lw - 0.12f, 1.05f, 0f), new Vector3(0.12f, 0.16f, 0.1f), mMetal, 1, 1, false, "Cerradura");
            var col = new GameObject("Col"); col.transform.SetParent(piv, false); col.transform.localPosition = new Vector3(lw * 0.5f, 1.1f, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(lw, 2.2f, 0.06f);
            var d = piv.gameObject.AddComponent<Door>();
            d.id = id; d.displayName = "la reja"; d.doorwayCenter = doorway; d.width = width; d.alongX = true;
            d.Init();
            L.Register(d);
            Geo.Box(root, doorway + new Vector3(-width * 0.5f - 0.04f, DH * 0.5f, 0f), new Vector3(0.08f, DH, T + 0.06f), mDarkMetal, 1, 1, true, "Marco");
            Geo.Box(root, doorway + new Vector3(width * 0.5f + 0.04f, DH * 0.5f, 0f), new Vector3(0.08f, DH, T + 0.06f), mDarkMetal, 1, 1, true, "Marco");
            return d;
        }

        // ================================================================ CÁMARAS DE VIGILANCIA
        void BuildSurveillance()
        {
            var go = new GameObject("SistemaVigilancia");
            go.transform.SetParent(root, false);
            R.cams = go.AddComponent<SurveillanceSystem>();
            R.cams.AddCam("CAM 1 · PASILLO PRINCIPAL", new Vector3(23.4f, 2.85f, 13.5f), new Vector3(-8f, 0.8f, 11.8f));
            R.cams.AddCam("CAM 2 · GALERÍA DE OBSERVACIÓN", new Vector3(-23.4f, 2.85f, 25.5f), new Vector3(8f, 0.8f, 23.6f));
            R.cams.AddCam("CAM 3 · HABITACIÓN 03", new Vector3(-3.55f, 2.85f, 21.55f), new Vector3(0.6f, 0.3f, 16.5f));
            R.cams.AddCam("CAM 4 · AISLAMIENTO", new Vector3(23.5f, 2.85f, 9.6f), new Vector3(4f, 0.8f, 7.6f));
            R.cams.Setup();
            Vector3[] mounts = { new Vector3(23.6f, 2.95f, 13.6f), new Vector3(-23.6f, 2.95f, 25.6f), new Vector3(-3.75f, 2.95f, 21.75f), new Vector3(23.7f, 2.95f, 9.7f) };
            for (int i = 0; i < mounts.Length; i++)
            {
                var m = Geo.Group(root, "CamaraSeguridad", mounts[i], 0f);
                Geo.Box(m, Vector3.zero, new Vector3(0.1f, 0.2f, 0.1f), mDarkMetal, 1, 1, false, "Soporte");
                var body = Geo.Group(m, "Cuerpo", new Vector3(0f, -0.12f, 0f), 0f);
                body.rotation = Quaternion.LookRotation(R.cams.targets[i] - R.cams.positions[i]);
                Geo.Box(body, new Vector3(0f, 0f, 0.1f), new Vector3(0.14f, 0.12f, 0.3f), mChalk, 1, 1, false, "Carcasa");
                Geo.Box(body, new Vector3(0.05f, 0.04f, 0.26f), new Vector3(0.02f, 0.02f, 0.01f), mCardLed, 1, 1, false, "Rec");
            }
        }

        // ================================================================ A. PASILLO DE INGRESO
        void BuildIngreso()
        {
            // exterior: altavoz, carteles de advertencia y luz sobre la puerta
            var spk = Geo.Group(root, "Altavoz", new Vector3(1.55f, 2.75f, -0.14f), 180f);
            Geo.Box(spk, Vector3.zero, new Vector3(0.36f, 0.36f, 0.12f), mDarkMetal, 1, 1, false, "Caja");
            var grill = new Geo.Batch();
            for (int i = 0; i < 6; i++) grill.AddBox(new Vector3(0f, -0.13f + i * 0.05f, 0.065f), new Vector3(0.28f, 0.015f, 0.01f));
            grill.Build(spk, "Rejilla", mBlack, false);
            R.speaker = spk;
            R.entranceLamp = MakeLight("exterior", new Vector3(0f, 2.98f, -0.55f), 1.3f, 7.5f, false, false, Warm, false);
            L.exteriorLights.Add(R.entranceLamp.lightSrc);
            Sign(new Vector3(0f, 3.75f, -0.3f), Vector3.back, "PABELLON C - PACIENTES", 0.045f, mSignPlate, mSignText);
            Sign(new Vector3(-1.75f, 1.75f, -0.3f), Vector3.back, "PELIGRO", 0.03f, mWarnPlate, mWarnText);
            Sign(new Vector3(1.9f, 1.55f, -0.3f), Vector3.back, "PROHIBIDO\nEL PASO", 0.022f, mWarnPlate, mWarnText);
            Sign(new Vector3(-3.4f, 2.2f, -0.3f), Vector3.back, "PACIENTES\nPELIGROSOS", 0.022f, mExitPlate, mExitText);

            // camillas abandonadas y LISTA DE PACIENTES (EVIDENCIA 1)
            Stretcher(new Vector3(1.15f, 0f, 3.2f), 0f);
            Stretcher(new Vector3(-1.35f, 0f, 8.6f), 4f);
            PickupObj("pk_c2_lista", "c2_ev_lista", "c2_ev_lista", "Lista de pacientes", new Vector3(1.12f, 0.95f, 2.75f), 8f, new Vector3(0.34f, 0.08f, 0.44f), t =>
            {
                Geo.Box(t, new Vector3(0f, 0.008f, 0f), new Vector3(0.24f, 0.012f, 0.33f), mWoodDark, 1, 1, false, "Tablilla");
                Geo.Quad(t, new Vector3(0f, 0.016f, -0.01f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper, "Hoja");
                Geo.Box(t, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.1f, 0.015f, 0.03f), mMetal, 1, 1, false, "Pinza");
            }, "Leer");

            // mostrador de admisión con la llave del pabellón
            Box(new Vector3(-1.6f, 0.52f, 6.5f), new Vector3(0.6f, 1.04f, 1.8f), mWood, true);
            Box(new Vector3(-1.6f, 1.07f, 6.5f), new Vector3(0.75f, 0.05f, 1.9f), mWoodDark, false);
            var cab = Geo.Group(root, "MostradorAdmision", new Vector3(-1.6f, 0f, 6.5f), 90f);
            var dk = MakeDrawer("drw_c2_admision", cab, new Vector3(0.35f, 0.82f, 0.31f), Vector3.forward, new Vector2(0.75f, 0.24f), 0.42f, "el cajón del mostrador", "llave_pabellon", 1, VisKey);
            dk.emptyText = null;
            MakeDrawer("drw_c2_admision2", cab, new Vector3(-0.4f, 0.82f, 0.31f), Vector3.forward, new Vector2(0.75f, 0.24f), 0.42f, "el otro cajón", "pilas", 1, VisBattery);
            PaperOnWall(new Vector3(-1.55f, 1.1f, 7.1f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper);
            MakeReadable("rd_c2_admision", "c2_doc_admision", "Hoja de admisión", new Vector3(-1.55f, 1.12f, 7.1f), new Vector3(0.3f, 0.06f, 0.35f));

            // ventana a la enfermería (detrás de este cristal aparecerá La Enfermera)
            Glass(new Vector3(-2f, 0f, 3.5f), false, 1.4f, 1.0f, 2.0f, true, 7);

            // carteles, sangre y luces de emergencia
            Sign(new Vector3(-1.88f, 2.35f, 2.2f), Vector3.right, "ZONA DE\nPACIENTES", 0.02f, mWarnPlate, mWarnText);
            Sign(new Vector3(1.88f, 2.35f, 6.2f), Vector3.left, "NO ABRIR LAS\nHABITACIONES", 0.018f, mExitPlate, mExitText);
            Sign(new Vector3(0f, 2.78f, 9.88f), Vector3.back, "PABELLON C", 0.026f, mSignPlate, mSignText);
            DragTrail(new Vector3(0.1f, 0f, 1.2f), new Vector3(0.5f, 0f, 9.6f), 9, 100);
            Stain(new Vector3(1.9f, 1.0f, 4.6f), Vector3.left, 0.7f, 3);
            Stain(new Vector3(1.15f, 0.95f, 3.7f), Vector3.up, 0.35f, 2);
            Writing(new Vector3(1.9f, 1.55f, 8.2f), Vector3.left, "NO DEBISTE\nREGRESAR", 0.022f, mPaintRed);
            RedLight("ingreso", new Vector3(0f, 2.95f, 1.6f), 0.7f, 5.5f);
            CeilLight("ingreso", 0f, 6.8f, 0.85f, 6f, true);
            Papers(new Vector3(0f, 0f, 5f), 1.4f, 7, 201);
        }

        // ================================================================ LAVANDERÍA
        void BuildLavanderia()
        {
            Material drum = MatLib.Cached("c2_drum", () => MatLib.Make(new Color(0.08f, 0.09f, 0.1f), null, 0.9f));
            for (int i = 0; i < 3; i++)
            {
                float x = -23.1f + i * 1.05f;
                Box(new Vector3(x, 0.5f, 0.55f), new Vector3(0.95f, 1.0f, 0.8f), mPaint, true);
                Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(x, 0.55f, 0.96f), new Vector3(0.5f, 0.02f, 0.5f), drum, false, new Vector3(90f, 0f, 0f));
            }
            Box(new Vector3(-15.2f, 0.45f, 1.6f), new Vector3(1.0f, 0.9f, 1.4f), mDarkMetal, true);
            // carro con sábanas
            var cart = Geo.Group(root, "CarroRopa", new Vector3(-16.5f, 0f, 5.2f), 25f);
            Geo.Box(cart, new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.7f, 1.1f), mFabric, 1, 1, true, "Saco");
            for (int i = 0; i < 4; i++) Geo.Box(cart, new Vector3((i % 2 == 0 ? -0.33f : 0.33f), 0.45f, (i < 2 ? -0.53f : 0.53f)), new Vector3(0.03f, 0.9f, 0.03f), mMetal, 1, 1, false, "Barra");
            // sábanas colgadas
            Box(new Vector3(-19f, 2.55f, 7.6f), new Vector3(8.4f, 0.02f, 0.02f), mMetal, false);
            for (int i = 0; i < 6; i++)
                Geo.Box(root, new Vector3(-22.4f + i * 1.3f, 1.75f, 7.6f), new Vector3(1.1f, 1.55f, 0.02f), mSheet, 1, 1, false, "Sabana");
            // taquillas: 1 y 3 escondites, 2 con un fusible
            Locker("hide_c2_lav1", new Vector3(-23.55f, 0f, 4.3f), 90f, 0.8f, "la taquilla");
            Locker("hide_c2_lav3", new Vector3(-23.55f, 0f, 2.6f), 90f, 0.8f, "la taquilla");
            var t2 = Geo.Group(root, "Taquilla2", new Vector3(-23.55f, 0f, 3.45f), 90f);
            Geo.Box(t2, new Vector3(0f, 1f, -0.28f), new Vector3(0.8f, 2f, 0.04f), mPaint, 1, 1, true, "Fondo");
            Geo.Box(t2, new Vector3(-0.38f, 1f, 0f), new Vector3(0.04f, 2f, 0.6f), mPaint, 1, 1, true, "Lado");
            Geo.Box(t2, new Vector3(0.38f, 1f, 0f), new Vector3(0.04f, 2f, 0.6f), mPaint, 1, 1, true, "Lado");
            Geo.Box(t2, new Vector3(0f, 1.98f, 0f), new Vector3(0.8f, 0.04f, 0.6f), mPaint, 1, 1, true, "Techo");
            Geo.Box(t2, new Vector3(0f, 1.1f, 0f), new Vector3(0.72f, 0.02f, 0.5f), mPaint, 1, 1, false, "Balda");
            var fuseVis = Geo.Group(t2, "Fusible", new Vector3(0f, 1.12f, 0f), 0f);
            VisFuse(fuseVis);
            var piv = Geo.Group(t2, "PuertaTaquilla", new Vector3(-0.38f, 1f, 0.29f), 0f);
            Geo.Box(piv, new Vector3(0.38f, 0f, 0f), new Vector3(0.76f, 1.96f, 0.03f), mPaint, 1, 1, true, "Puerta");
            Geo.PixelText(piv, "2", new Vector3(0.38f, 0.75f, 0.02f), Vector3.forward, 0.02f, mSignText, "Num");
            var td = AddI<Drawer>(piv.gameObject, "c2_taquilla2");
            td.displayName = "la taquilla 2"; td.slide = piv; td.rotateInstead = true; td.rotateAngle = -110f;
            td.itemId = "fusible"; td.itemCount = 1; td.itemVisual = fuseVis.gameObject;
            td.emptyText = "Batas dobladas que huelen a lejía.";

            // mesa con la nota y un uniforme colgado (examinable)
            Box(new Vector3(-17f, 0.75f, 8.8f), new Vector3(1.2f, 0.05f, 0.7f), mWood, true);
            Box(new Vector3(-17f, 0.36f, 8.8f), new Vector3(1.1f, 0.72f, 0.6f), mWoodDark, true);
            PaperOnWall(new Vector3(-17.2f, 0.781f, 8.8f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper);
            MakeReadable("rd_c2_lavanderia", "c2_doc_lavanderia", "Nota de la lavandería", new Vector3(-17.2f, 0.8f, 8.8f), new Vector3(0.3f, 0.06f, 0.35f));
            Exam("ex_c2_uniforme", "Uniforme mojado", "Un uniforme antiguo de enfermera, empapado y frío. Bordado en el pecho: «R. VALCÁRCEL — SUPERVISORA».\nGotea sobre el suelo aunque nadie lo ha lavado.",
                new Vector3(-14.35f, 0.9f, 4.2f), -90f, new Vector3(0.5f, 1.3f, 0.3f), t =>
                {
                    var u = MatLib.Cached("nurse_uniform", () => MatLib.Make(Color.white, TexCh2.Uniform, 0.12f));
                    Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.32f, 0f), new Vector3(0.38f, 0.34f, 0.18f), u);
                    Geo.Prim(PrimitiveType.Capsule, t, new Vector3(0f, 0.95f, 0f), new Vector3(0.3f, 0.3f, 0.16f), u);
                    Geo.Box(t, new Vector3(0f, 1.3f, 0f), new Vector3(0.4f, 0.03f, 0.03f), mWoodDark, 1, 1, false, "Percha");
                }, 0.45f);
            Stain(new Vector3(-14.6f, 0f, 4.2f), Vector3.up, 0.6f, 9);
            MakeLight("lavanderia", new Vector3(-19f, 2.85f, 4.5f), 0.75f, 6.5f, true, false, Warm, false);
            Papers(new Vector3(-19f, 0f, 3f), 2f, 5, 210);
        }

        // ================================================================ D. ENFERMERÍA
        void BuildEnfermeria()
        {
            // PUZLE 1: armario de medicación con cierre de secuencia
            var g = Geo.Group(root, "ArmarioMedicacion", new Vector3(-8f, 0f, 0.38f), 0f);
            Geo.Box(g, new Vector3(0f, 1.05f, -0.22f), new Vector3(1.44f, 2.1f, 0.04f), mPaint, 1, 1, true, "Fondo");
            Geo.Box(g, new Vector3(-0.7f, 1.05f, 0f), new Vector3(0.04f, 2.1f, 0.48f), mPaint, 1, 1, true, "Lado");
            Geo.Box(g, new Vector3(0.7f, 1.05f, 0f), new Vector3(0.04f, 2.1f, 0.48f), mPaint, 1, 1, true, "Lado");
            Geo.Box(g, new Vector3(0f, 2.08f, 0f), new Vector3(1.44f, 0.04f, 0.48f), mPaint, 1, 1, true, "Techo");
            Geo.Box(g, new Vector3(0f, 0.04f, 0f), new Vector3(1.44f, 0.08f, 0.48f), mPaint, 1, 1, true, "Base");
            Geo.Box(g, new Vector3(0f, 1.1f, 0f), new Vector3(1.36f, 0.02f, 0.42f), mMetal, 1, 1, false, "Balda");
            Geo.Box(g, new Vector3(0f, 1.6f, 0f), new Vector3(1.36f, 0.02f, 0.42f), mMetal, 1, 1, false, "Balda");
            Bottles(g, new Vector3(-0.6f, 1.61f, 0f), 1.2f, 9, 61);
            var piv = Geo.Group(g, "Puerta", new Vector3(-0.7f, 1.05f, 0.25f), 0f);
            Geo.Box(piv, new Vector3(0.7f, 0f, 0f), new Vector3(1.4f, 2.06f, 0.035f), mPaint, 1, 1, true, "Hoja");
            Geo.Box(piv, new Vector3(1.25f, 0.05f, 0.03f), new Vector3(0.18f, 0.26f, 0.03f), mDarkMetal, 1, 1, false, "Cierre");
            var keyb = new Geo.Batch();
            for (int i = 0; i < 5; i++) keyb.AddBox(new Vector3(1.25f, 0.13f - i * 0.04f, 0.05f), new Vector3(0.1f, 0.028f, 0.012f));
            keyb.Build(piv, "Botones", mMetal, false);
            var lamp = Geo.Prim(PrimitiveType.Sphere, piv, new Vector3(1.25f, 0.21f, 0.05f), new Vector3(0.03f, 0.03f, 0.03f), MatLib.Make(Color.black)).GetComponent<Renderer>();
            Geo.PixelText(piv, "RONDA\nNOCTURNA", new Vector3(0.62f, 0.55f, 0.02f), Vector3.forward, 0.011f, mSignText, "Rotulo");
            var cab = AddI<OrderLockCabinet>(piv.gameObject, "c2_armario");
            cab.door = piv; cab.lamp = lamp;
            cab.Setup();
            R.cabinet = cab;
            Sign(new Vector3(-8f, 2.32f, 0.16f), Vector3.forward, "RONDA NOCTURNA: 4 HABITACIONES", 0.012f, mSignPlate, mSignText);
            Writing(new Vector3(-9.6f, 2.0f, 0.12f), Vector3.forward, "EN EL ORDEN\nDE SIEMPRE", 0.016f, mPaintRed);
            // contenido: grabadora (EVIDENCIA 3) y tarjeta de acceso
            PickupObj("pk_c2_grabadora", "grabadora_enf", "c2_ev_grabacion", "Grabadora de enfermería", new Vector3(-8.3f, 1.12f, 0.36f), 10f, new Vector3(0.28f, 0.1f, 0.3f), VisRecorder, "Reproducir");
            PickupObj("pk_c2_tarjeta", "tarjeta_acceso", null, "Tarjeta de acceso", new Vector3(-7.65f, 1.12f, 0.36f), -15f, new Vector3(0.2f, 0.06f, 0.2f), VisCard);

            // camas (una sirve de escondite), cortinas y goteros
            Transform b1;
            HideBed("hide_c2_enfbed", new Vector3(-13.37f, 0f, 6.4f), 0f, false, out b1);
            Bed(new Vector3(-13.37f, 0f, 3.2f), 0f, true);
            Box(new Vector3(-12.2f, 1.15f, 4.8f), new Vector3(0.03f, 1.9f, 2.2f), mCurtain, true);
            IVStand(new Vector3(-12.4f, 0f, 7.6f));
            IVStand(new Vector3(-12.4f, 0f, 2.1f));
            Shelf(new Vector3(-13.7f, 0f, 9.0f), 90f, 1.4f, 1.8f, 0.4f, 63, mBottleC);
            // escritorio
            Box(new Vector3(-5f, 0.75f, 7.8f), new Vector3(1.6f, 0.05f, 0.8f), mWoodDark, true);
            Box(new Vector3(-5f, 0.37f, 7.8f), new Vector3(1.5f, 0.72f, 0.7f), mWoodDark, true);
            Chair(new Vector3(-5f, 0f, 8.75f), 180f);
            Exam("ex_c2_somnalina", "Frasco de Somnalina", "«SOMNALINA 40 mg — USO EXCLUSIVO DEL PABELLÓN C».\nLa etiqueta tiene una anotación a mano: «dosis inversa: para mantenerlos despiertos».",
                new Vector3(-5.4f, 0.78f, 7.7f), 0f, new Vector3(0.12f, 0.16f, 0.12f), t =>
                {
                    Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.06f, 0f), new Vector3(0.06f, 0.06f, 0.06f), mBottleA);
                    Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.13f, 0f), new Vector3(0.045f, 0.012f, 0.045f), mChalk);
                    Geo.Box(t, new Vector3(0f, 0.06f, 0.031f), new Vector3(0.05f, 0.05f, 0.002f), mPaper, 1, 1, false, "Etiqueta");
                }, 2.2f);
            Exam("ex_c2_bandeja", "Bandeja de instrumental", "Pinzas, jeringas sin aguja y un electrodo con correas. En la bandeja alguien grabó con un bisturí: «NO LOS DEJÉIS DORMIR».",
                new Vector3(-4.5f, 0.78f, 7.85f), 20f, new Vector3(0.4f, 0.08f, 0.3f), t =>
                {
                    Geo.Box(t, new Vector3(0f, 0.01f, 0f), new Vector3(0.36f, 0.015f, 0.24f), mMetal, 1, 1, false, "Bandeja");
                    for (int i = 0; i < 4; i++) Geo.Box(t, new Vector3(-0.12f + i * 0.08f, 0.022f, 0f), new Vector3(0.012f, 0.01f, 0.16f), mMetal, 1, 1, false, "Pinza");
                }, 1.2f);
            Papers(new Vector3(-6f, 0f, 5f), 2f, 8, 220);
            Locker("hide_c2_enf", new Vector3(-2.45f, 0f, 6.1f), -90f, 0.8f, "la taquilla");
            // cerrojo de la puerta
            var enfDoor = L.doors["c2_door_enf"];
            Bolt("bolt_c2_enf", enfDoor, new Vector3(-6.95f, 1.15f, 9.88f), Vector3.back, new Bounds(new Vector3(-8f, 1.5f, 5f), new Vector3(11.8f, 3f, 9.8f)), new Vector3(-8f, 0f, 11.4f));
            Stain(new Vector3(-8f, 0f, 2.2f), Vector3.up, 0.9f, 12);
            CeilLight("enfermeria", -10.5f, 5f, 0.9f, 7f, false);
            CeilLight("enfermeria", -4.5f, 3f, 0.75f, 6f, true);
        }

        // ================================================================ E. SALA DE AISLAMIENTO
        void BuildAislamiento()
        {
            // vestíbulo
            var chair = Geo.Group(root, "SillaContencion", new Vector3(22.8f, 0f, 8f), -90f);
            Geo.Box(chair, new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.08f, 0.55f), mWoodDark, 1, 1, true, "Asiento");
            Geo.Box(chair, new Vector3(0f, 0.95f, -0.26f), new Vector3(0.55f, 1.0f, 0.06f), mWoodDark, 1, 1, false, "Respaldo");
            for (int i = 0; i < 3; i++) Geo.Box(chair, new Vector3(0f, 0.5f + i * 0.3f, -0.2f), new Vector3(0.6f, 0.04f, 0.1f), mBrownLeather(), 1, 1, false, "Correa");
            Bench(new Vector3(4f, 0f, 9.55f), 180f, 2f);
            Writing(new Vector3(2.12f, 1.9f, 9.0f), Vector3.right, "NO APAGUES\nLA LUZ", 0.02f, mPaintRed);
            Writing(new Vector3(8.5f, 2.2f, 9.88f), Vector3.back, "SI DUERMES TE CUENTA", 0.018f, mChalk);
            Sign(new Vector3(5.5f, 2.6f, 6.12f), Vector3.forward, "CELDA A", 0.02f, mSignPlate, mSignText);
            Sign(new Vector3(12.5f, 2.6f, 6.12f), Vector3.forward, "CELDA B", 0.02f, mSignPlate, mSignText);
            Sign(new Vector3(20f, 2.6f, 6.12f), Vector3.forward, "017", 0.04f, mExitPlate, mExitText);
            PowerLight("aislamiento", 7f, 8f, 0.85f, 7f);
            PowerLight("aislamiento", 18f, 8f, 0.85f, 7f);
            RedLight("aislamiento", new Vector3(13f, 2.95f, 9.6f), 0.5f, 5f);

            // CELDA A: acolchada, cama con correas (escondite) y marcas en la pared
            Box(new Vector3(5.5f, 1.5f, 0.15f), new Vector3(6.6f, 2.9f, 0.08f), mPadded, false);
            Box(new Vector3(2.15f, 1.5f, 3f), new Vector3(0.08f, 2.9f, 5.6f), mPadded, false);
            Box(new Vector3(8.85f, 1.5f, 3f), new Vector3(0.08f, 2.9f, 5.6f), mPadded, false);
            Transform bA;
            HideBed("hide_c2_cellA", new Vector3(2.65f, 0f, 2.6f), 0f, true, out bA);
            for (int i = 0; i < 4; i++) Geo.Quad(root, new Vector3(4.6f + i * 0.5f, 1.4f + (i % 2) * 0.25f, 0.2f), Vector3.forward, new Vector2(0.48f, 0.36f), mTally, "Rayas");
            MakeReadable("rd_c2_marcas", "c2_doc_marcas", "Marcas en la pared", new Vector3(5.4f, 1.5f, 0.3f), new Vector3(2.2f, 0.9f, 0.15f), "Examinar");
            PowerLight("celda_a", 5.5f, 3f, 0.6f, 5f);

            // CELDA B: cama volcada y mensajes
            var bb = Bed(new Vector3(12.5f, 0.45f, 2.6f), 90f, true);
            bb.localRotation = Quaternion.Euler(0f, 90f, 75f);
            Writing(new Vector3(15.88f, 1.7f, 3f), Vector3.left, "SE LOS LLEVA\nDE UNO EN UNO", 0.022f, mPaintRed);
            Papers(new Vector3(11f, 0f, 2f), 1.4f, 6, 230);
            Stain(new Vector3(10f, 0f, 4.2f), Vector3.up, 0.8f, 14);
            PowerLight("celda_b", 12.5f, 3f, 0.6f, 5f, true);

            // CELDA 017: habitación especial
            Transform b017 = Bed(new Vector3(20f, 0f, 2.4f), 90f, true);
            R.cellBed017 = b017;
            PickupObj("pk_c2_exp017", "c2_ev_exp017", "c2_ev_exp017", "Expediente del paciente 017", new Vector3(19.8f, 0.62f, 2.35f), 80f, new Vector3(0.4f, 0.1f, 0.45f), t => VisFolder(t, mManila, "017"), "Leer");
            R.frag2 = PickupObj("pk_c2_clave2", "c2_clave2", "c2_clave2", "Hoja de claves (II)", new Vector3(20.6f, 0.62f, 2.6f), 30f, new Vector3(0.3f, 0.08f, 0.35f), VisPaper, "Coger");
            R.tape017b = PickupObj("pk_c2_cinta017b", "cinta_017b", "c2_cinta017b", "Cinta sin etiqueta", new Vector3(19.3f, 0.62f, 2.1f), -20f, new Vector3(0.2f, 0.06f, 0.2f), VisTape, "Reproducir");
            R.frag2.SetActive(false);
            R.tape017b.SetActive(false);
            Writing(new Vector3(20f, 2.0f, 0.12f), Vector3.forward, "NO RESPONDAS", 0.045f, mPaintRed);
            Writing(new Vector3(23.88f, 1.8f, 3f), Vector3.left, "LA DE BLANCO\nNO ES ENFERMERA", 0.024f, mPaintRed);
            Writing(new Vector3(16.12f, 2.55f, 3f), Vector3.right, "96 HORAS", 0.03f, mChalk);
            Message("msg_cell", new Vector3(16.12f, 1.5f, 3f), Vector3.right, "ELLA YA VIENE", 0.04f, mPaintRed, false);
            var scratch = new Geo.Batch();
            for (int i = 0; i < 60; i++)
            {
                float x = 17f + (i % 15) * 0.09f, y = 0.4f + (i / 15) * 0.16f;
                scratch.AddQuad(new Vector3(x, y, 0.115f), Vector3.forward, new Vector2(0.008f, 0.13f), Vector3.up);
            }
            scratch.Build(root, "Marcas", mChalk, false);
            Drawings(new Vector3(22f, 1.6f, 5.85f), new Vector3(17f, 1.6f, 5.85f), Vector3.back, 6, 241, new[] { mNurseDraw, mTally });
            PowerLight("celda_017", 20f, 3f, 0.55f, 5f, true);
        }

        // ================================================================ PASILLO PRINCIPAL
        void BuildCorridorC()
        {
            Locker("hide_c2_corr1", new Vector3(-12f, 0f, 13.58f), 180f, 0.8f, "la taquilla");
            Locker("hide_c2_corr2", new Vector3(4.4f, 0f, 13.58f), 180f, 0.8f, "la taquilla");
            Locker("hide_c2_corr3", new Vector3(-4.2f, 0f, 10.42f), 0f, 0.8f, "la taquilla");
            Locker("hide_c2_corr4", new Vector3(19.2f, 0f, 10.42f), 0f, 0.8f, "la taquilla");
            Stretcher(new Vector3(-21.6f, 0f, 12.2f), 90f);
            Wheelchair(new Vector3(10.2f, 0f, 12.9f), 200f);
            Bench(new Vector3(6.8f, 0f, 10.45f), 0f, 2.0f);
            IVStand(new Vector3(-6.2f, 0f, 13.5f));
            IVStand(new Vector3(21.2f, 0f, 10.6f));
            var iv = Geo.Group(root, "GoteroCaido", new Vector3(2.3f, 0.05f, 11.4f), 30f);
            iv.localRotation = Quaternion.Euler(0f, 30f, 88f);
            Geo.Prim(PrimitiveType.Cylinder, iv, new Vector3(0f, 0.9f, 0f), new Vector3(0.025f, 0.9f, 0.025f), mMetal);
            for (int i = 1; i <= 5; i++) Sign(new Vector3(-20f + (i - 1) * 8f + 4f, 2.72f, 13.88f), Vector3.back, "HAB. 0" + i, 0.026f, mSignPlate, mSignText);
            Sign(new Vector3(-8f, 2.72f, 10.12f), Vector3.forward, "ENFERMERIA", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(-19f, 2.72f, 10.12f), Vector3.forward, "LAVANDERIA", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(13f, 2.72f, 10.12f), Vector3.forward, "AISLAMIENTO", 0.022f, mExitPlate, mExitText);
            Sign(new Vector3(-22f, 2.95f, 13.88f), Vector3.back, "GALERIA", 0.016f, mSignPlate, mSignText);
            Sign(new Vector3(22f, 2.95f, 13.88f), Vector3.back, "GALERIA", 0.016f, mSignPlate, mSignText);
            Writing(new Vector3(-17.5f, 1.4f, 10.11f), Vector3.forward, "NO RESPONDAS A TU NOMBRE", 0.016f, mPaintRed);
            Writing(new Vector3(9.8f, 1.9f, 13.89f), Vector3.back, "SILENCIO", 0.03f, mSignText);
            Message("msg_corr", new Vector3(-10.4f, 1.6f, 10.11f), Vector3.forward, "NO TE QUEDES QUIETO\nCUANDO CANTE", 0.02f, mChalk, false);
            DragTrail(new Vector3(16f, 0f, 13.4f), new Vector3(20.5f, 0f, 11.2f), 6, 300);
            Stain(new Vector3(16.9f, 1.1f, 13.89f), Vector3.back, 0.6f, 5);
            Stain(new Vector3(-0.5f, 0f, 12.2f), Vector3.up, 0.7f, 8);
            Papers(new Vector3(-10f, 0f, 12f), 1.8f, 7, 310);
            Papers(new Vector3(12f, 0f, 12f), 1.6f, 6, 311);
            float[] xs = { -20f, -12f, -4f, 4f, 12f, 20f };
            for (int i = 0; i < xs.Length; i++) CeilLight("pasillo", xs[i], 12f, 0.9f, 7f, i == 1 || i == 4);
            RedLight("pasillo", new Vector3(-23.6f, 2.95f, 12f), 0.55f, 5f);
            RedLight("pasillo", new Vector3(23.6f, 2.95f, 12f), 0.55f, 5f);
            // ambiente: voces de pacientes y ventilación
            var amb = new GameObject("AmbientePacientes");
            amb.transform.SetParent(root, false);
            amb.transform.localPosition = new Vector3(0f, 1.5f, 18f);
            R.ambience.Add(Game.I.audioMgr.AttachLoop(amb, "patients", 0.22f, 30f, false));
            Vector3[] vents = { new Vector3(-12f, 3.0f, 12f), new Vector3(10f, 3.0f, 24f), new Vector3(0f, 3.0f, 31f), new Vector3(16f, 3.0f, 45f) };
            foreach (var v in vents)
            {
                var vg = Geo.Group(root, "Rejilla", v, 0f);
                var vb = new Geo.Batch();
                for (int i = 0; i < 5; i++) vb.AddBox(new Vector3(0f, 0.05f, -0.2f + i * 0.1f), new Vector3(0.6f, 0.02f, 0.03f));
                vb.Build(vg, "Lamas", mDarkMetal, false);
                R.ambience.Add(Game.I.audioMgr.AttachLoop(vg.gameObject, "vent", 0.3f, 12f, false));
            }
        }

        // ================================================================ B. HABITACIONES DE PACIENTES
        void BuildRooms()
        {
            Material[] childMats = { mWallDraw, mNurseDraw, mDraw2 };
            for (int i = 1; i <= 5; i++)
            {
                float a = -20f + (i - 1) * 8f;
                string n = "0" + i;
                R.roomCenters.Add(new Vector3(a + 4f, 0f, 18f));
                Transform bed;
                HideBed("hide_c2_bed" + n, new Vector3(a + 0.62f, 0f, 19.4f), 0f, i == 4, out bed);
                Box(new Vector3(a + 0.4f, 0.3f, 21.2f), new Vector3(0.5f, 0.6f, 0.45f), mWood, true);
                // mesa, silla y ficha
                Box(new Vector3(a + 7f, 0.74f, 20.6f), new Vector3(0.9f, 0.05f, 0.6f), mWood, true);
                Box(new Vector3(a + 7f, 0.36f, 20.6f), new Vector3(0.8f, 0.72f, 0.5f), mWoodDark, true);
                PaperOnWall(new Vector3(a + 7.1f, 0.771f, 20.6f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper);
                MakeReadable("rd_c2_exp" + n, "c2_doc_exp" + n, "Ficha de la habitación " + n, new Vector3(a + 7.1f, 0.79f, 20.6f), new Vector3(0.3f, 0.06f, 0.35f));
                // número de habitación e identificación
                Writing(new Vector3(a + 7.88f, 2.1f, 17.5f), Vector3.left, n, 0.08f, mChalk);
                Writing(new Vector3(a + 7.88f, 1.55f, 17.5f), Vector3.left, "PACIENTE " + StoryText2.RoomPatient[i], 0.014f, mChalk);
                // cristal deteriorado hacia la galería
                Glass(new Vector3(a + 4f, 0f, 22f), true, 2.4f, 1.0f, 2.2f, i % 2 == 0, 10 + i);
                // luz, interruptor y cerrojo
                var lf = CeilLight("hab" + n, a + 4f, 17.5f, 0.75f, 6.5f, i == 2 || i == 5);
                Switch("sw_c2_hab" + n, new Vector3(a + 2.75f, 1.3f, 14.12f), Vector3.forward, lf);
                var door = MakeDoor("c2_door_hab" + n, new Vector3(a + 4f, 0f, 14f), true, 1.4f, "la habitación " + n, mPaint, true);
                Bolt("bolt_c2_hab" + n, door, new Vector3(a + 5.2f, 1.15f, 14.12f), Vector3.forward,
                    new Bounds(new Vector3(a + 4f, 1.5f, 18f), new Vector3(7.8f, 3f, 7.8f)), new Vector3(a + 4f, 0f, 12.6f));
                Papers(new Vector3(a + 4f, 0f, 17.5f), 1.6f, 4, 400 + i);
                Stain(new Vector3(a + 3.5f + (i % 3) * 0.6f, 0f, 16f + (i % 2)), Vector3.up, 0.5f + (i % 3) * 0.2f, 20 + i);

                switch (i)
                {
                    case 1:
                        Exam("ex_c2_pulsera", "Pulsera de identificación", "«PACIENTE 011 · HAB. 01 · VIDAL, E.»\nPor dentro, alguien grabó con una aguja: «no me duermo».",
                            new Vector3(a + 0.42f, 0.61f, 21.2f), 30f, new Vector3(0.15f, 0.05f, 0.15f), t =>
                            {
                                Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.008f, 0f), new Vector3(0.08f, 0.006f, 0.08f), MatLib.Cached("p017_band", () => MatLib.Make(new Color(0.85f, 0.83f, 0.78f), null, 0.3f)));
                                Geo.Box(t, new Vector3(0f, 0.012f, 0.04f), new Vector3(0.04f, 0.004f, 0.02f), mPaper, 1, 1, false, "Etiqueta");
                            }, 3f);
                        Writing(new Vector3(a + 0.12f, 2.2f, 16.5f), Vector3.right, "NO APAGUEIS\nLA LUZ", 0.022f, mPaintRed);
                        break;
                    case 2:
                        // espejo tapado y cama que se moverá
                        Box(new Vector3(a + 7.9f, 1.55f, 15.6f), new Vector3(0.04f, 0.9f, 0.6f), mGlass, false);
                        Box(new Vector3(a + 7.86f, 1.5f, 15.6f), new Vector3(0.03f, 1.1f, 0.75f), mSheet, false);
                        var mp = bed.gameObject.AddComponent<MovingProp>();
                        mp.toPos = bed.localPosition + new Vector3(0.45f, 0f, -0.55f);
                        mp.toEuler = new Vector3(0f, 14f, 0f);
                        R.bed02 = mp;
                        Exam("ex_c2_gafas", "Gafas rotas", "Unas gafas de pasta con un cristal hecho añicos. Están dobladas, como si alguien las hubiera pisado al arrastrar a su dueño.",
                            new Vector3(a + 4.6f, 0f, 16.6f), 40f, new Vector3(0.18f, 0.06f, 0.12f), t =>
                            {
                                Geo.Box(t, new Vector3(-0.035f, 0.02f, 0f), new Vector3(0.05f, 0.035f, 0.006f), mBlack, 1, 1, false, "Montura");
                                Geo.Box(t, new Vector3(0.035f, 0.02f, 0f), new Vector3(0.05f, 0.035f, 0.006f), mBlack, 1, 1, false, "Montura");
                                Geo.Box(t, new Vector3(0f, 0.025f, 0f), new Vector3(0.02f, 0.006f, 0.006f), mBlack, 1, 1, false, "Puente");
                            }, 3.2f);
                        break;
                    case 3:
                        // habitación de la niña: dibujos por todas partes, DIBUJO INFANTIL (EVIDENCIA 2)
                        Drawings(new Vector3(a + 0.12f, 1.4f, 15f), new Vector3(a + 0.12f, 1.4f, 18f), Vector3.right, 7, 501, childMats);
                        Drawings(new Vector3(a + 7.88f, 1.1f, 19f), new Vector3(a + 7.88f, 1.1f, 21.6f), Vector3.left, 5, 502, childMats);
                        Drawings(new Vector3(a + 1f, 1.2f, 21.88f), new Vector3(a + 2.6f, 1.2f, 21.88f), Vector3.back, 3, 503, childMats);
                        PickupObj("pk_c2_dibujo", "c2_ev_dibujo", "c2_ev_dibujo", "Dibujo infantil", new Vector3(a + 0.12f, 1.3f, 17.3f), 90f, new Vector3(0.48f, 0.36f, 0.06f), t =>
                        {
                            var q = Geo.Quad(t, new Vector3(0f, 0.18f, 0.008f), Vector3.forward, new Vector2(0.46f, 0.345f), mChildDraw, "Dibujo");
                            q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                            Geo.Box(t, new Vector3(0f, 0.34f, 0.01f), new Vector3(0.06f, 0.02f, 0.006f), mChalk, 1, 1, false, "Cinta");
                        }, "Examinar");
                        Writing(new Vector3(a + 3.2f, 2.4f, 14.12f), Vector3.forward, "LA SENORA DE BLANCO", 0.016f, mChalk);
                        Exam("ex_c2_osito", "Osito de peluche", "Un osito de trapo con un ojo arrancado. Lleva una etiqueta cosida: «LUCÍA». Huele a humedad... y a lejía.",
                            new Vector3(a + 2.0f, 0f, 20.9f), -30f, new Vector3(0.3f, 0.3f, 0.25f), t =>
                            {
                                Material fur = MatLib.Cached("c2_fur", () => MatLib.Make(new Color(0.45f, 0.32f, 0.2f), Tex.Fabric, 0.05f));
                                Geo.Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0.1f, 0f), new Vector3(0.18f, 0.2f, 0.15f), fur);
                                Geo.Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0.25f, 0f), new Vector3(0.13f, 0.12f, 0.12f), fur);
                                Geo.Prim(PrimitiveType.Sphere, t, new Vector3(-0.05f, 0.31f, 0f), new Vector3(0.05f, 0.05f, 0.03f), fur);
                                Geo.Prim(PrimitiveType.Sphere, t, new Vector3(0.05f, 0.31f, 0f), new Vector3(0.05f, 0.05f, 0.03f), fur);
                                Geo.Prim(PrimitiveType.Sphere, t, new Vector3(0.03f, 0.27f, 0.055f), new Vector3(0.015f, 0.015f, 0.01f), mBlack);
                            }, 1.4f);
                        Exam("ex_c2_cajamusica", "Caja de música", "Una cajita de música de latón. Al abrirla suena una nana desafinada... la misma que tararea algo en los pasillos.",
                            new Vector3(a + 6.85f, 0.765f, 20.5f), 0f, new Vector3(0.16f, 0.1f, 0.12f), t =>
                            {
                                Geo.Box(t, new Vector3(0f, 0.035f, 0f), new Vector3(0.14f, 0.07f, 0.1f), mWoodDark, 1, 1, false, "Caja");
                                Geo.Box(t, new Vector3(0f, 0.08f, -0.045f), new Vector3(0.14f, 0.09f, 0.01f), mWoodDark, 1, 1, false, "Tapa");
                                Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.075f, 0f), new Vector3(0.02f, 0.008f, 0.02f), mBrass);
                            }, 2.6f, null, "music_box");
                        break;
                    case 4:
                        // marcas de días; la habitación cambiará después de salir
                        for (int k = 0; k < 5; k++) Geo.Quad(root, new Vector3(a + 7.885f, 1.2f + (k % 2) * 0.5f, 15.2f + k * 0.55f), Vector3.left, new Vector2(0.5f, 0.38f), mTally, "Rayas");
                        var before = new GameObject("Hab04_Antes"); before.transform.SetParent(root, false);
                        var after = new GameObject("Hab04_Despues"); after.transform.SetParent(root, false);
                        var c1 = Geo.Group(before.transform, "Silla", new Vector3(a + 6.3f, 0f, 19.6f), -60f);
                        ChairInto(c1);
                        var c2 = Geo.Group(after.transform, "Silla", new Vector3(a + 7.4f, 0f, 15.0f), 90f);
                        ChairInto(c2);
                        Geo.PixelText(after.transform, "NO DUERMAS", new Vector3(a + 4f, 1.9f, 14.115f), Vector3.forward, 0.05f, mPaintRed, "Mensaje");
                        Geo.Box(after.transform, new Vector3(a + 2.6f, 0.012f, 18.5f), new Vector3(0.9f, 0.02f, 1.6f), mSheet, 1, 1, false, "SabanaSuelo");
                        after.SetActive(false);
                        R.room04Before = before; R.room04After = after;
                        Exam("ex_c2_zapatillas", "Zapatillas", "Unas zapatillas de paciente, perfectamente alineadas junto a la cama. Las suelas están mojadas, como si alguien acabara de quitárselas.",
                            new Vector3(a + 1.5f, 0f, 18.0f), 90f, new Vector3(0.3f, 0.08f, 0.3f), t =>
                            {
                                Geo.Box(t, new Vector3(-0.06f, 0.025f, 0f), new Vector3(0.09f, 0.05f, 0.26f), mGown, 1, 1, false, "Zapatilla");
                                Geo.Box(t, new Vector3(0.06f, 0.025f, 0f), new Vector3(0.09f, 0.05f, 0.26f), mGown, 1, 1, false, "Zapatilla");
                            }, 1.8f);
                        break;
                    case 5:
                        Exam("ex_c2_foto", "Fotografía familiar", "Una foto de Inés con sus padres en la playa. Alguien rascó la cara de Inés con una uña hasta borrarla. En el reverso: «Me llaman con tu voz, mamá».",
                            new Vector3(a + 6.75f, 0.765f, 20.75f), 160f, new Vector3(0.2f, 0.16f, 0.1f), t =>
                            {
                                var fr = Geo.Group(t, "Marco", new Vector3(0f, 0.08f, 0f), 0f);
                                fr.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                                Geo.Box(fr, Vector3.zero, new Vector3(0.18f, 0.14f, 0.015f), mWoodDark, 1, 1, false, "Marco");
                                Geo.Quad(fr, new Vector3(0f, 0f, 0.009f), Vector3.forward, new Vector2(0.15f, 0.11f), mPhoto, "Foto");
                            }, 2.6f);
                        Writing(new Vector3(a + 0.12f, 1.8f, 17f), Vector3.right, "NO ME LLAMES", 0.03f, mPaintRed);
                        break;
                }
            }
        }

        void ChairInto(Transform g)
        {
            Geo.Box(g, new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.05f, 0.46f), mPaint, 1, 1, true, "Asiento");
            Geo.Box(g, new Vector3(0f, 0.78f, -0.21f), new Vector3(0.46f, 0.5f, 0.04f), mPaint, 1, 1, true, "Respaldo");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.2f : 0.2f), z = (i < 2 ? -0.2f : 0.2f);
                Geo.Box(g, new Vector3(x, 0.22f, z), new Vector3(0.03f, 0.44f, 0.03f), mDarkMetal, 1, 1, false, "Pata");
            }
        }

        // ================================================================ GALERÍA DE OBSERVACIÓN
        void BuildGallery()
        {
            for (int i = 0; i < 5; i++)
            {
                float x = -16f + i * 8f;
                if (i != 2) Chair(new Vector3(x + 0.8f, 0f, 23.1f), 180f + (i - 2) * 6f, i == 4);
            }
            Wheelchair(new Vector3(-10.8f, 0f, 25.1f), 70f);
            Bench(new Vector3(10.6f, 0f, 25.5f), 180f, 2.2f);
            Sign(new Vector3(-16f, 2.72f, 25.88f), Vector3.back, "ARCHIVO", 0.024f, mSignPlate, mSignText);
            Sign(new Vector3(0f, 2.72f, 25.88f), Vector3.back, "OBSERVACION", 0.024f, mSignPlate, mSignText);
            Sign(new Vector3(16f, 2.72f, 25.88f), Vector3.back, "CONTROL", 0.024f, mSignPlate, mSignText);
            Writing(new Vector3(-20f, 1.7f, 25.88f), Vector3.back, "NOS MIRABAN DORMIR", 0.02f, mPaintRed);
            Message("msg_gallery", new Vector3(-12.5f, 1.6f, 25.88f), Vector3.back, "LA PALABRA ES LO\nQUE NOS QUITARON", 0.018f, mChalk, false);
            Stain(new Vector3(4f, 0f, 24f), Vector3.up, 0.8f, 30);
            Papers(new Vector3(-4f, 0f, 24f), 1.8f, 5, 600);
            float[] xs = { -18f, -6f, 6f, 18f };
            foreach (var x in xs) PowerLight("galeria", x, 24f, 0.8f, 7f, x > 10f);
            RedLight("galeria", new Vector3(-12f, 2.95f, 25.6f), 0.5f, 5.5f);
            RedLight("galeria", new Vector3(12f, 2.95f, 25.6f), 0.5f, 5.5f);
        }

        // ================================================================ C. SALA DE OBSERVACIÓN
        void BuildObservacion()
        {
            // consola de vigilancia con 4 monitores
            Box(new Vector3(0f, 0.4f, 35.35f), new Vector3(9f, 0.8f, 0.9f), mDarkMetal, true);
            Material crt = MatLib.Cached("c2_crt", () => MatLib.Make(new Color(0.16f, 0.15f, 0.13f), null, 0.4f));
            float[] mx = { -3.3f, -1.1f, 1.1f, 3.3f };
            foreach (var x in mx)
            {
                Box(new Vector3(x, 1.05f, 35.45f), new Vector3(0.62f, 0.5f, 0.5f), crt, false);
                var scr = Geo.Quad(root, new Vector3(x, 1.06f, 35.19f), Vector3.back, new Vector2(0.48f, 0.36f), R.cams.ScreenMaterial, "Pantalla");
                R.cams.screens.Add(scr.GetComponent<Renderer>());
            }
            var glowGO = new GameObject("BrilloMonitores");
            glowGO.transform.SetParent(root, false);
            glowGO.transform.localPosition = new Vector3(0f, 1.1f, 34.2f);
            var glow = glowGO.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 4.5f; glow.intensity = 0.4f; glow.color = new Color(0.6f, 0.8f, 0.75f); glow.shadows = LightShadows.None;
            R.cams.glows.Add(glow);
            // panel con botones (interactivo)
            var panel = Geo.Group(root, "ConsolaVigilancia", new Vector3(0f, 0.8f, 35.0f), 0f);
            Geo.Box(panel, new Vector3(0f, 0.04f, 0f), new Vector3(1.4f, 0.08f, 0.35f), mDarkMetal, 1, 1, false, "Teclado");
            var bt = new Geo.Batch();
            for (int i = 0; i < 4; i++) bt.AddBox(new Vector3(-0.45f + i * 0.3f, 0.09f, 0f), new Vector3(0.16f, 0.025f, 0.12f));
            bt.Build(panel, "Botones", MatLib.Cached("c2_btn", () => MatLib.Emissive(new Color(0.3f, 0.25f, 0.05f), new Color(0.5f, 0.35f, 0.05f))), false);
            for (int i = 0; i < 4; i++) Geo.PixelText(panel, "" + (i + 1), new Vector3(-0.45f + i * 0.3f, 0.104f, 0f), Vector3.up, 0.008f, mBlack, "N");
            var pc = new GameObject("Col"); pc.transform.SetParent(panel, false); pc.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            pc.AddComponent<BoxCollider>().size = new Vector3(1.5f, 0.2f, 0.45f);
            var mc = AddI<MonitorConsole>(panel.gameObject, "c2_consola");
            mc.system = R.cams;
            // INFORME DE OBSERVACIÓN (EVIDENCIA 5) y cinta del 017
            PickupObj("pk_c2_observacion", "c2_ev_observacion", "c2_ev_observacion", "Informe de observación", new Vector3(-3.9f, 0.81f, 34.95f), 5f, new Vector3(0.35f, 0.08f, 0.42f), t => VisFolder(t, mRedFolder, "C"), "Leer");
            var deck = Geo.Group(root, "Magnetofon", new Vector3(3.9f, 0.8f, 35.1f), 0f);
            Geo.Box(deck, new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.12f, 0.32f), crt, 1, 1, false, "Cuerpo");
            Geo.Prim(PrimitiveType.Cylinder, deck, new Vector3(-0.12f, 0.125f, 0f), new Vector3(0.14f, 0.008f, 0.14f), mBlack);
            Geo.Prim(PrimitiveType.Cylinder, deck, new Vector3(0.12f, 0.125f, 0f), new Vector3(0.14f, 0.008f, 0.14f), mBlack);
            PickupObj("pk_c2_cinta017a", "cinta_017a", "c2_cinta017a", "Cinta: sujeto 017", new Vector3(3.9f, 0.93f, 34.95f), 0f, new Vector3(0.35f, 0.1f, 0.3f), VisTape, "Reproducir");
            // escritorio con el fusible
            Box(new Vector3(-6.95f, 0.38f, 29.5f), new Vector3(0.7f, 0.76f, 1.4f), mWoodDark, true);
            Box(new Vector3(-6.95f, 0.78f, 29.5f), new Vector3(0.8f, 0.05f, 1.5f), mWood, false);
            var desk = Geo.Group(root, "EscritorioObs", new Vector3(-6.95f, 0f, 29.5f), 90f);
            var fd = MakeDrawer("drw_c2_obs_fusible", desk, new Vector3(0f, 0.6f, 0.36f), Vector3.forward, new Vector2(0.9f, 0.22f), 0.45f, "el cajón del escritorio", "fusible", 1, VisFuse);
            fd.emptyText = null;
            Chair(new Vector3(-6.1f, 0f, 29.4f), -90f);
            PaperOnWall(new Vector3(-7.88f, 1.5f, 31.6f), Vector3.right, new Vector2(0.3f, 0.42f), mPaper);
            MakeReadable("rd_c2_mantenimiento", "c2_doc_mantenimiento", "Parte de mantenimiento", new Vector3(-7.8f, 1.5f, 31.6f), new Vector3(0.15f, 0.5f, 0.4f));
            // pizarra con los horarios de ronda
            Box(new Vector3(7.88f, 1.6f, 30.5f), new Vector3(0.04f, 1.0f, 1.8f), mChalk, false);
            Writing(new Vector3(7.85f, 1.6f, 30.5f), Vector3.left, "RONDA\n00:00 00:40\n01:20 02:00", 0.022f, mBlack);
            Chair(new Vector3(-0.8f, 0f, 34.2f), 0f);
            Chair(new Vector3(1.6f, 0f, 34.0f), 20f);
            Locker("hide_c2_obs", new Vector3(7.55f, 0f, 33.6f), -90f, 0.8f, "la taquilla");
            // ventanales a la galería
            Glass(new Vector3(-4.5f, 0f, 26f), true, 2.6f, 1.0f, 2.2f, false, 41);
            Glass(new Vector3(4.5f, 0f, 26f), true, 2.6f, 1.0f, 2.2f, true, 42);
            MakeLight("observacion", new Vector3(-6.95f, 1.25f, 30.2f), 0.55f, 4.5f, false, false, Warm, false);
            PowerLight("observacion", 0f, 31f, 0.9f, 7.5f);
            RedLight("observacion", new Vector3(-7.6f, 2.95f, 26.5f), 0.45f, 5f);
            Papers(new Vector3(2f, 0f, 30f), 2.2f, 7, 700);
        }

        // ================================================================ G. SALA DE CONTROL
        void BuildControl()
        {
            // PUZLE 2: panel eléctrico
            var pg = Geo.Group(root, "PanelElectrico", new Vector3(23.72f, 0f, 31f), -90f);
            Geo.Box(pg, new Vector3(0f, 1.15f, -0.05f), new Vector3(1.7f, 1.9f, 0.3f), mPaint, 1, 1, false, "Armario");
            Geo.Box(pg, new Vector3(0f, 1.15f, 0.105f), new Vector3(1.5f, 1.7f, 0.01f), mDarkMetal, 1, 1, false, "Placa");
            var panel = AddI<ElectricPanel>(pg.gameObject, "c2_panel");
            Material lampOff = MatLib.Make(Color.black);
            for (int i = 0; i < ElectricPanel.Breakers; i++)
            {
                float x = -0.56f + i * 0.28f;
                var lv = Geo.Group(pg, "Palanca" + i, new Vector3(x, 1.2f, 0.12f), 0f);
                Geo.Box(lv, new Vector3(0f, 0.09f, 0.03f), new Vector3(0.05f, 0.18f, 0.05f), i == 4 ? mPaintRed : mBlack, 1, 1, false, "Palanca");
                Geo.Box(pg, new Vector3(x, 1.2f, 0.115f), new Vector3(0.12f, 0.24f, 0.02f), mMetal, 1, 1, false, "Base");
                panel.levers[i] = lv;
                panel.lamps[i] = Geo.Prim(PrimitiveType.Sphere, pg, new Vector3(x, 1.58f, 0.12f), new Vector3(0.05f, 0.05f, 0.05f), new Material(lampOff)).GetComponent<Renderer>();
                Geo.PixelText(pg, "" + (char)('A' + i), new Vector3(x, 1.45f, 0.112f), Vector3.forward, 0.012f, mSignText, "Letra");
            }
            Geo.Box(pg, new Vector3(-0.0f, 1.32f, 0.125f), new Vector3(0.1f, 0.04f, 0.005f), mPaintRed, 1, 1, false, "CintaAveriado");
            Geo.PixelText(pg, "AVERIADO", new Vector3(0f, 0.94f, 0.112f), Vector3.forward, 0.008f, mPaintRed, "Averiado");
            for (int f = 0; f < 2; f++)
            {
                float fx = -0.2f + f * 0.4f;
                Geo.Box(pg, new Vector3(fx, 0.7f, 0.11f), new Vector3(0.2f, 0.1f, 0.02f), mBlack, 1, 1, false, "Zocalo");
                var fv = Geo.Group(pg, "Fusible" + f, new Vector3(fx, 0.68f, 0.14f), 0f);
                VisFuse(fv);
                panel.fuseVisuals[f] = fv.gameObject;
            }
            Geo.PixelText(pg, "FUSIBLES", new Vector3(0f, 0.55f, 0.112f), Vector3.forward, 0.009f, mSignText, "Rotulo");
            Geo.PixelText(pg, "PANEL GENERAL - PABELLON C", new Vector3(0f, 1.92f, 0.112f), Vector3.forward, 0.01f, mSignText, "Rotulo");
            var col = new GameObject("Col"); col.transform.SetParent(pg, false); col.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(1.7f, 1.9f, 0.32f);
            panel.Setup();
            R.panel = panel;
            PaperOnWall(new Vector3(23.88f, 1.5f, 32.35f), Vector3.left, new Vector2(0.3f, 0.42f), mPaper);
            MakeReadable("rd_c2_protocolo", "c2_doc_protocolo", "Protocolo de arranque", new Vector3(23.8f, 1.5f, 32.35f), new Vector3(0.15f, 0.5f, 0.4f));
            Writing(new Vector3(23.88f, 2.25f, 32.35f), Vector3.left, "A > B > D > E", 0.016f, mChalk);

            // escritorio con la HOJA DE CLAVES (III)
            Box(new Vector3(11f, 0.38f, 35.3f), new Vector3(1.6f, 0.76f, 0.7f), mWoodDark, true);
            Box(new Vector3(11f, 0.78f, 35.3f), new Vector3(1.7f, 0.05f, 0.8f), mWood, false);
            var desk = Geo.Group(root, "EscritorioControl", new Vector3(11f, 0f, 35.3f), 180f);
            MakeDrawer("drw_c2_clave3", desk, new Vector3(0f, 0.6f, 0.36f), Vector3.forward, new Vector2(1.2f, 0.22f), 0.45f, "el cajón del escritorio", "c2_clave3", 1, VisPaper);
            Chair(new Vector3(11f, 0f, 34.3f), 0f);
            // monitores de seguridad (necesitan energía)
            Material crt = MatLib.Cached("c2_crt", () => MatLib.Make(new Color(0.16f, 0.15f, 0.13f), null, 0.4f));
            for (int i = 0; i < 3; i++)
            {
                float x = 19.2f + i * 0.9f;
                Box(new Vector3(x, 0.4f, 35.4f), new Vector3(0.85f, 0.8f, 0.6f), mDarkMetal, true);
                Box(new Vector3(x, 1.08f, 35.5f), new Vector3(0.6f, 0.5f, 0.5f), crt, false);
                var scr = Geo.Quad(root, new Vector3(x, 1.09f, 35.24f), Vector3.back, new Vector2(0.48f, 0.36f), R.cams.ScreenMaterial, "Pantalla");
                var rr = scr.GetComponent<Renderer>();
                R.cams.screens.Add(rr);
                R.cams.powerScreens.Add(rr);
            }
            // terminal de la contraseña junto a la puerta norte
            var tg = Geo.Group(root, "TerminalAcceso", new Vector3(17.75f, 1.35f, 35.86f), 180f);
            Geo.Box(tg, Vector3.zero, new Vector3(0.48f, 0.4f, 0.1f), mDarkMetal, 1, 1, false, "Caja");
            var tscr = Geo.Quad(tg, new Vector3(0f, 0.04f, 0.052f), Vector3.forward, new Vector2(0.36f, 0.22f), MatLib.Make(new Color(0.02f, 0.05f, 0.03f), null, 0.9f), "Pantalla");
            Geo.Box(tg, new Vector3(0f, -0.25f, 0.12f), new Vector3(0.45f, 0.03f, 0.22f), mDarkMetal, 1, 1, false, "Teclado");
            var tcol = new GameObject("Col"); tcol.transform.SetParent(tg, false); tcol.transform.localPosition = new Vector3(0f, -0.08f, 0.08f);
            tcol.AddComponent<BoxCollider>().size = new Vector3(0.55f, 0.6f, 0.3f);
            var term = AddI<PasswordTerminal>(tg.gameObject, "c2_terminal");
            term.door = R.doorRestricted;
            term.screen = tscr.GetComponent<Renderer>();
            term.Setup();
            R.terminal = term;
            Sign(new Vector3(16f, 2.72f, 35.88f), Vector3.back, "ZONA RESTRINGIDA", 0.022f, mExitPlate, mExitText);
            Shelf(new Vector3(8.4f, 0f, 33.6f), 90f, 2.2f, 2.1f, 0.5f, 81, mBlack);
            Locker("hide_c2_ctrl", new Vector3(8.45f, 0f, 29.4f), 90f, 0.8f, "la taquilla");
            Papers(new Vector3(15f, 0f, 30f), 2.2f, 6, 800);
            PowerLight("control", 12f, 31f, 0.9f, 7f);
            PowerLight("control", 20f, 31f, 0.9f, 7f);
            RedLight("control", new Vector3(16f, 2.95f, 26.5f), 0.55f, 6f);
        }

        // ================================================================ F. ARCHIVO CLÍNICO
        void BuildArchivo()
        {
            float[] rows = { 28.6f, 31.1f, 33.6f };
            float[] cols = { -21.6f, -17.4f, -13.2f };
            int seed = 900;
            foreach (var z in rows) foreach (var x in cols) Shelf(new Vector3(x, 0f, z), 0f, 3.0f, 2.2f, 0.45f, seed++, (seed % 2 == 0) ? mManila : mRedFolder);
            // archivadores
            for (int i = 0; i < 3; i++) Box(new Vector3(-23.6f, 0.65f, 27f + i * 0.8f), new Vector3(0.6f, 1.3f, 0.7f), mDarkMetal, true);
            // mesa con la CAJA CERRADA (combinación) y documentos clasificados
            Box(new Vector3(-9.8f, 0.74f, 34.8f), new Vector3(2.2f, 0.05f, 0.9f), mWood, true);
            Box(new Vector3(-9.8f, 0.36f, 34.8f), new Vector3(2.1f, 0.72f, 0.8f), mWoodDark, true);
            var box = Geo.Group(root, "CajaCerrada", new Vector3(-9.5f, 0.765f, 34.8f), 180f);
            Geo.Box(box, new Vector3(0f, 0.18f, -0.02f), new Vector3(0.5f, 0.36f, 0.36f), mDarkMetal, 1, 1, true, "Cuerpo");
            var inside = Geo.Group(box, "Contenido", new Vector3(0f, 0.05f, 0.02f), 0f);
            VisPaper(inside);
            var piv = Geo.Group(box, "Puerta", new Vector3(-0.25f, 0.18f, 0.165f), 0f);
            Geo.Box(piv, new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 0.34f, 0.03f), mMetal, 1, 1, true, "Hoja");
            Geo.Prim(PrimitiveType.Cylinder, piv, new Vector3(0.25f, 0f, 0.025f), new Vector3(0.12f, 0.015f, 0.12f), mBrass, false, new Vector3(90f, 0f, 0f));
            Geo.PixelText(piv, "FASE 1", new Vector3(0.25f, 0.12f, 0.02f), Vector3.forward, 0.008f, mPaintRed, "Rotulo");
            var bd = AddI<Drawer>(piv.gameObject, "c2_caja");
            bd.displayName = "la caja cerrada"; bd.slide = piv; bd.rotateInstead = true; bd.rotateAngle = -100f;
            bd.combo = true; bd.comboCode = StoryText2.BoxCode;
            bd.comboTitle = "CAJA CERRADA · FASE 1";
            bd.comboDesc = "Caja metálica del archivo. Candado de tres ruedas numeradas del 0 al 9.";
            bd.comboHint = () =>
            {
                var m = Game.I.mission;
                if (m.HasDoc("c2_ev_observacion") && m.HasDoc("c2_ev_exp017")) return "Pista: el informe de observación dice que son las horas de vigilia del 017. Su expediente tiene el récord (3 cifras).";
                if (m.HasDoc("c2_ev_observacion")) return "Pista: son las horas de vigilia del sujeto 017. Busca su expediente en el aislamiento.";
                return "La caja guarda los registros de la «Fase 1». Quizá la sala de observación tenga alguna nota sobre ella.";
            };
            bd.itemId = "c2_clave1"; bd.itemCount = 1; bd.itemVisual = inside.gameObject;
            PaperOnWall(new Vector3(-10.4f, 0.771f, 34.7f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper);
            MakeReadable("rd_c2_memo", "c2_doc_memo", "Memorándum de seguridad", new Vector3(-10.4f, 0.79f, 34.7f), new Vector3(0.3f, 0.06f, 0.35f));
            for (int i = 0; i < 4; i++)
            {
                var f = Geo.Group(root, "Clasificado", new Vector3(-8.9f, 0.77f + i * 0.025f, 34.6f), i * 9f);
                VisFolder(f, mRedFolder, null);
            }
            Writing(new Vector3(-8.12f, 1.9f, 31f), Vector3.left, "CLASIFICADO", 0.03f, mPaintRed);
            Papers(new Vector3(-15f, 0f, 30f), 3f, 12, 950);
            Locker("hide_c2_arch", new Vector3(-23.55f, 0f, 35.0f), 90f, 0.8f, "la taquilla");
            CeilLight("archivo", -16f, 30.5f, 0.7f, 6.5f, true);
            PowerLight("archivo", -10.5f, 33f, 0.65f, 6f);
        }

        // ================================================================ H. ZONA RESTRINGIDA
        void BuildRestricted()
        {
            // tuberías del techo
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(14.35f, 2.85f, 49f), new Vector3(0.12f, 13f, 0.12f), mPipe, false, new Vector3(90f, 0f, 0f));
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(17.65f, 2.95f, 49f), new Vector3(0.08f, 13f, 0.08f), mPipe, false, new Vector3(90f, 0f, 0f));
            Sign(new Vector3(16f, 2.72f, 36.12f), Vector3.forward, "ZONA RESTRINGIDA", 0.022f, mExitPlate, mExitText);
            Sign(new Vector3(14.12f, 1.9f, 39f), Vector3.right, "SOLO PERSONAL\nAUTORIZADO", 0.018f, mWarnPlate, mWarnText);
            Sign(new Vector3(16f, 2.72f, 61.88f), Vector3.back, "NIVEL INFERIOR", 0.024f, mExitPlate, mExitText);
            Sign(new Vector3(17.88f, 1.9f, 59f), Vector3.left, "EVACUACION", 0.02f, mWarnPlate, mWarnText);
            Writing(new Vector3(14.12f, 1.4f, 45f), Vector3.right, "ABAJO", 0.05f, mPaintRed);
            Message("msg_final", new Vector3(17.88f, 1.5f, 40f), Vector3.left, "ESTAN DEBAJO", 0.03f, mPaintRed, false);
            DragTrail(new Vector3(15.6f, 0f, 49f), new Vector3(16.3f, 0f, 61.4f), 10, 1000);
            RedLight("restringida", new Vector3(16f, 2.95f, 39f), 0.4f, 5f);
            RedLight("restringida", new Vector3(16f, 2.95f, 45f), 0.35f, 5f);
            RedLight("restringida", new Vector3(16f, 2.95f, 55f), 0.35f, 5f);
            float[] az = { 41f, 51f, 59.5f };
            foreach (var z in az)
            {
                var al = MakeLight("restringida", new Vector3(16f, 2.95f, z), 1.2f, 7f, true, true, EmergencyRed, false);
                R.alarmLights.Add(al);
            }
            // habitación secreta: escritorio con el INFORME DEL EXPERIMENTO (EVIDENCIA 6)
            Box(new Vector3(22f, 0.38f, 57.2f), new Vector3(1.8f, 0.76f, 0.8f), mWoodDark, true);
            Box(new Vector3(22f, 0.78f, 57.2f), new Vector3(1.9f, 0.05f, 0.9f), mWood, false);
            Chair(new Vector3(22f, 0f, 56.2f), 0f);
            PickupObj("pk_c2_experimento", "c2_ev_experimento", "c2_ev_experimento", "Informe del experimento", new Vector3(22f, 0.81f, 57.1f), 0f, new Vector3(0.35f, 0.08f, 0.42f), t => VisFolder(t, mRedFolder, "VIGILIA"), "Leer");
            for (int i = 0; i < 10; i++)
                Geo.Quad(root, new Vector3(19.2f + (i % 5) * 0.55f, 1.3f + (i / 5) * 0.5f, 48.12f), Vector3.forward, new Vector2(0.24f, 0.18f), mPhoto, "FotoPaciente");
            var strings = new Geo.Batch();
            for (int i = 0; i < 6; i++) strings.AddBox(new Vector3(20.3f + i * 0.4f, 1.55f, 48.13f), new Vector3(0.6f, 0.006f, 0.004f), 1f, 1f, Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 25f : -30f)));
            strings.Build(root, "Hilos", mPaintRed, false);
            Writing(new Vector3(25.88f, 1.9f, 53f), Vector3.left, "PROYECTO VIGILIA", 0.03f, mPaintRed);
            Box(new Vector3(25.5f, 0.7f, 50f), new Vector3(0.7f, 1.4f, 0.8f), mDarkMetal, true);
            MakeLight("secreta", new Vector3(21.2f, 1.35f, 57.4f), 0.75f, 5.5f, false, false, Warm, false);
            Papers(new Vector3(22f, 0f, 52f), 2f, 9, 1100);
            // escalera hacia el nivel inferior
            for (int k = 0; k < 9; k++)
                Geo.Box(root, new Vector3(16f, -0.11f - k * 0.21f, 63.85f + k * 0.5f), new Vector3(3.8f, 0.22f, 0.5f), mStone, 1f, 1f, true, "Escalon");
            Geo.Box(root, new Vector3(14f, -1.2f, 65.5f), new Vector3(T, 2.4f, 4.2f), mWall, 2.4f, 3.2f, true, "MuroEscalera");
            Geo.Box(root, new Vector3(18f, -1.2f, 65.5f), new Vector3(T, 2.4f, 4.2f), mWall, 2.4f, 3.2f, true, "MuroEscalera");
            Geo.Box(root, new Vector3(16f, -2.2f, 67.9f), new Vector3(4.2f, 4.4f, T), mBlack, 1f, 1f, true, "Fondo");
            Geo.Box(root, new Vector3(16f, H + 0.1f, 65.8f), new Vector3(4.2f, 0.2f, 4.4f), mCeil, 1.2f, 1.2f, true, "Techo");
        }

        // ================================================================ ZONAS, PUNTOS Y NAVEGACIÓN
        void BuildZonesC()
        {
            L.zones.Add(new Zone("ingreso", new Vector3(-2f, 0f, 0f), new Vector3(2f, 4f, 10f)));
            L.zones.Add(new Zone("lavanderia", new Vector3(-24f, 0f, 0f), new Vector3(-14f, 4f, 10f)));
            L.zones.Add(new Zone("enfermeria", new Vector3(-14f, 0f, 0f), new Vector3(-2f, 4f, 10f)));
            L.zones.Add(new Zone("aislamiento", new Vector3(2f, 0f, 6f), new Vector3(24f, 4f, 10f)));
            L.zones.Add(new Zone("celda_a", new Vector3(2f, 0f, 0f), new Vector3(9f, 4f, 6f)));
            L.zones.Add(new Zone("celda_b", new Vector3(9f, 0f, 0f), new Vector3(16f, 4f, 6f)));
            L.zones.Add(new Zone("celda_017", new Vector3(16f, 0f, 0f), new Vector3(24f, 4f, 6f)));
            L.zones.Add(new Zone("pasillo", new Vector3(-24f, 0f, 10f), new Vector3(24f, 4f, 14f)));
            L.zones.Add(new Zone("paso_o", new Vector3(-24f, 0f, 14f), new Vector3(-20f, 4f, 22f)));
            L.zones.Add(new Zone("paso_e", new Vector3(20f, 0f, 14f), new Vector3(24f, 4f, 22f)));
            for (int i = 1; i <= 5; i++)
                L.zones.Add(new Zone("hab0" + i, new Vector3(-20f + (i - 1) * 8f, 0f, 14f), new Vector3(-12f + (i - 1) * 8f, 4f, 22f)));
            L.zones.Add(new Zone("galeria", new Vector3(-24f, 0f, 22f), new Vector3(24f, 4f, 26f)));
            L.zones.Add(new Zone("archivo", new Vector3(-24f, 0f, 26f), new Vector3(-8f, 4f, 36f)));
            L.zones.Add(new Zone("observacion", new Vector3(-8f, 0f, 26f), new Vector3(8f, 4f, 36f)));
            L.zones.Add(new Zone("control", new Vector3(8f, 0f, 26f), new Vector3(24f, 4f, 36f)));
            L.zones.Add(new Zone("restringida", new Vector3(14f, 0f, 36f), new Vector3(18f, 4f, 62.6f)));
            L.zones.Add(new Zone("secreta", new Vector3(18f, 0f, 48f), new Vector3(26f, 4f, 58f)));
            L.zones.Add(new Zone("escalera", new Vector3(14f, -3f, 62.6f), new Vector3(18f, 4f, 68f)));

            var P = L.points;
            P["nurse_hub"] = new Vector3(0f, 0f, 12f);
            P["nurse_fallback"] = new Vector3(-22f, 0f, 12f);
            P["intro_pb_inside"] = new Vector3(8f, 0f, -25.4f);
            P["intro_pb_out"] = new Vector3(7.2f, 0f, -19.5f);
            P["intro_listen"] = new Vector3(6.2f, 0f, -16.5f);
            P["intro_door"] = new Vector3(0.35f, 0f, -2.9f);
            P["ap_enf_window"] = new Vector3(-3.3f, 0f, 3.5f);
            P["ap_corr_w"] = new Vector3(-22.6f, 0f, 12f);
            P["ap_corr_e"] = new Vector3(22.6f, 0f, 12f);
            P["ap_gallery_w"] = new Vector3(-22.6f, 0f, 24f);
            P["ap_gallery_e"] = new Vector3(22.6f, 0f, 24f);
            P["ap_room05"] = new Vector3(14.6f, 0f, 20.6f);
            P["p017_room04"] = new Vector3(6.6f, 0f, 21.0f);
            P["p017_room03"] = new Vector3(-0.8f, 0f, 18.6f);
            P["p017_cell"] = new Vector3(23.2f, 0f, 0.9f);
            P["p017_corr_end"] = new Vector3(22.8f, 0f, 12.2f);
            P["p017_gallery"] = new Vector3(-22.7f, 0f, 24.2f);
            P["p017_archive"] = new Vector3(-19.2f, 0f, 30f);
            P["final_nurse"] = new Vector3(16f, 0f, 38.2f);
            P["final_door"] = new Vector3(16f, 0f, 62f);
            P["final_stairs"] = new Vector3(16f, -0.6f, 64.6f);
            P["room05_voice"] = new Vector3(16f, 1.4f, 19f);

            Vector3[] pp =
            {
                new Vector3(-22, 0, 12), new Vector3(-14, 0, 12), new Vector3(-6, 0, 12), new Vector3(2, 0, 12), new Vector3(10, 0, 12),
                new Vector3(18, 0, 12), new Vector3(22, 0, 12), new Vector3(-22, 0, 18), new Vector3(22, 0, 18),
                new Vector3(-22, 0, 24), new Vector3(-12, 0, 24), new Vector3(-2, 0, 24), new Vector3(8, 0, 24), new Vector3(18, 0, 24), new Vector3(22, 0, 24),
                new Vector3(-16, 0, 17), new Vector3(-8, 0, 17), new Vector3(0, 0, 17), new Vector3(8, 0, 17), new Vector3(16, 0, 17),
                new Vector3(-8, 0, 6), new Vector3(-10.5f, 0, 3), new Vector3(-19, 0, 5.5f), new Vector3(0, 0, 6),
                new Vector3(0, 0, 31), new Vector3(-4, 0, 29), new Vector3(12, 0, 30), new Vector3(19, 0, 32),
                new Vector3(-10.5f, 0, 30), new Vector3(-19.5f, 0, 32.3f), new Vector3(7, 0, 8), new Vector3(19, 0, 8),
                new Vector3(5.5f, 0, 3), new Vector3(12.5f, 0, 3), new Vector3(20, 0, 3.6f), new Vector3(16, 0, 40), new Vector3(16, 0, 53)
            };
            L.patrolPoints.AddRange(pp);
        }

        void BakeGrid()
        {
            // bloques temporales: el exterior que queda dentro de los límites de la rejilla no es transitable
            var blockers = new List<GameObject>();
            System.Action<Vector3, Vector3> block = (min, max) =>
            {
                var go = new GameObject("BloqueoNav");
                go.transform.SetParent(root, false);
                go.transform.localPosition = (min + max) * 0.5f;
                go.AddComponent<BoxCollider>().size = max - min;
                blockers.Add(go);
            };
            block(new Vector3(24.15f, 0f, -0.6f), new Vector3(26.6f, 3f, 36.1f));
            block(new Vector3(-24.6f, 0f, 36.15f), new Vector3(13.85f, 3f, 68.6f));
            block(new Vector3(18.15f, 0f, 36.15f), new Vector3(26.6f, 3f, 47.85f));
            block(new Vector3(18.15f, 0f, 58.15f), new Vector3(26.6f, 3f, 68.6f));
            block(new Vector3(26.15f, 0f, 47.8f), new Vector3(26.6f, 3f, 58.2f));
            block(new Vector3(-24.6f, 0f, -0.6f), new Vector3(-0.95f, 3f, -0.12f));
            block(new Vector3(0.95f, 0f, -0.6f), new Vector3(24.2f, 3f, -0.12f));
            block(new Vector3(14f, 0f, 62.7f), new Vector3(18f, 3f, 68.6f));
            L.grid = new NavGrid();
            L.grid.Bake(new Vector3(-24.5f, 0f, -0.5f), new Vector3(26.5f, 0f, 68.5f), L.doorList);
            foreach (var b in blockers) Object.DestroyImmediate(b);
            Physics.SyncTransforms();
        }

        void BuildNurse()
        {
            var go = new GameObject("La_Enfermera");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0f, -100f);
            var body = NurseBody.Build(go.transform);
            var ai = go.AddComponent<NurseAI>();
            ai.Setup(L, body);
            R.nurse = ai;
        }
    }
}

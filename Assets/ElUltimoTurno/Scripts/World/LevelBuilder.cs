using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>
    /// Construye el Sanatorio Santa Amalia completo: exterior, 9 zonas conectadas, mobiliario,
    /// puertas, luces, evidencias, puzzles, escondites, El Observador y la rejilla de navegación.
    ///
    /// Plano (metros, X = este, Z = norte). Edificio: X[-22,22] Z[0,24].
    ///   Sur del pasillo:  Sala de espera X[-22,-6] · Recepción X[-6,6] · Oficina X[6,14] · Archivo X[14,22]   (Z[0,10])
    ///   Pasillo principal X[-22,22] Z[10,14]
    ///   Norte del pasillo: Enfermería X[-22,-8] · Hab. 017 X[-8,2] · Limpieza X[2,8] · Vestíbulo de salida X[8,22] (Z[14,24])
    /// </summary>
    public class LevelBuilder
    {
        protected const float H = 3.2f;     // altura de muros interiores
        protected const float T = 0.2f;     // grosor de muros
        protected const float DH = 2.25f;   // altura de vanos de puerta

        protected LevelRefs L;
        protected Transform root;

        protected Material mFloor, mWall, mCeil, mFacade, mGround, mGravel, mAsphalt, mWood, mWoodDark, mMetal, mDarkMetal, mPaint,
                 mFabric, mBlack, mPaper, mPaintRed, mChalk, mSignPlate, mSignText, mLeaf, mBark, mCar, mGlass, mRubber,
                 mPhoto, mDraw0, mDraw1, mDraw2, mScreen, mBottleA, mBottleB, mBottleC, mCurtain, mManila, mRedFolder,
                 mBrass, mStone, mPuddle, mExitPlate, mExitText, mSkin, mCoat;

        public static LevelRefs Build(Transform parent)
        {
            var b = new LevelBuilder();
            return b.Run(parent);
        }

        LevelRefs Run(Transform parent)
        {
            L = new LevelRefs();
            var go = new GameObject("NIVEL_1_Sanatorio_Santa_Amalia");
            go.transform.SetParent(parent, false);
            root = go.transform;
            L.root = root;
            L.building = new Bounds(new Vector3(0f, 2f, 12f), new Vector3(44.4f, 8f, 24.4f));

            InitMaterials();
            BuildExterior();
            BuildShell();
            BuildReception();
            BuildWaitingRoom();
            BuildOffice();
            BuildArchive();
            BuildCorridor();
            BuildNursing();
            BuildRoom017();
            BuildCloset();
            BuildExitHall();
            BuildZonesAndPoints();

            L.grid = new NavGrid();
            L.grid.Bake(new Vector3(-22f, 0f, 0f), new Vector3(22f, 0f, 24f), L.doorList);

            BuildObserver();
            BuildAvatar();
            return L;
        }

        // ================================================================ materiales
        protected void InitMaterials()
        {
            mFloor = MatLib.Cached("floor", () => MatLib.Make(Color.white, Tex.Floor, 0.42f));
            mWall = MatLib.Cached("wall", () => MatLib.Make(Color.white, Tex.Wall, 0.08f));
            mCeil = MatLib.Cached("ceil", () => MatLib.Make(new Color(0.8f, 0.8f, 0.78f), Tex.Ceiling, 0.05f));
            mFacade = MatLib.Cached("facade", () => MatLib.Make(new Color(0.85f, 0.83f, 0.8f), Tex.Concrete, 0.12f));
            mGround = MatLib.Cached("ground", () => MatLib.Make(Color.white, Tex.Ground, 0.25f));
            mGravel = MatLib.Cached("gravel", () => MatLib.Make(Color.white, Tex.Gravel, 0.3f));
            mAsphalt = MatLib.Cached("asphalt", () => MatLib.Make(Color.white, Tex.Asphalt, 0.55f));
            mWood = MatLib.Cached("wood", () => MatLib.Make(Color.white, Tex.Wood, 0.25f));
            mWoodDark = MatLib.Cached("wooddark", () => MatLib.Make(new Color(0.55f, 0.5f, 0.48f), Tex.Wood, 0.3f));
            mMetal = MatLib.Cached("metal", () => MatLib.Make(Color.white, Tex.Metal, 0.45f, 0.6f));
            mDarkMetal = MatLib.Cached("darkmetal", () => MatLib.Make(new Color(0.35f, 0.36f, 0.37f), Tex.Metal, 0.4f, 0.5f));
            mPaint = MatLib.Cached("paint", () => MatLib.Make(new Color(0.42f, 0.5f, 0.46f), Tex.Metal, 0.3f, 0.2f));
            mFabric = MatLib.Cached("fabric", () => MatLib.Make(Color.white, Tex.Fabric, 0.05f));
            mCurtain = MatLib.Cached("curtain", () => MatLib.Make(new Color(0.55f, 0.65f, 0.62f), Tex.Fabric, 0.05f));
            mBlack = MatLib.Cached("black", () => MatLib.Make(new Color(0.03f, 0.03f, 0.035f), null, 0.3f));
            mPaper = MatLib.Cached("paper", () => MatLib.Make(Color.white, Tex.PaperLines, 0.05f));
            mPaintRed = MatLib.Cached("paintred", () => MatLib.Make(new Color(0.42f, 0.03f, 0.02f), null, 0.5f));
            mChalk = MatLib.Cached("chalk", () => MatLib.Make(new Color(0.75f, 0.73f, 0.68f), null, 0.05f));
            mSignPlate = MatLib.Cached("signplate", () => MatLib.Make(new Color(0.1f, 0.12f, 0.12f), null, 0.3f));
            mSignText = MatLib.Cached("signtext", () => MatLib.Make(new Color(0.78f, 0.75f, 0.65f), null, 0.2f));
            mLeaf = MatLib.Cached("leaf", () => MatLib.Make(new Color(0.08f, 0.13f, 0.06f), Tex.Ground, 0.15f));
            mBark = MatLib.Cached("bark", () => MatLib.Make(Color.white, Tex.Bark, 0.1f));
            mCar = MatLib.Cached("car", () => MatLib.Make(new Color(0.12f, 0.14f, 0.18f), null, 0.75f, 0.6f));
            mGlass = MatLib.Cached("glass", () => MatLib.Make(new Color(0.02f, 0.025f, 0.03f), null, 0.95f));
            mRubber = MatLib.Cached("rubber", () => MatLib.Make(new Color(0.04f, 0.04f, 0.04f), null, 0.2f));
            mPhoto = MatLib.Cached("photo", () => MatLib.Make(Color.white, Tex.Photo, 0.3f));
            mDraw0 = MatLib.Cached("draw0", () => MatLib.Make(Color.white, Tex.Drawing(0), 0.05f));
            mDraw1 = MatLib.Cached("draw1", () => MatLib.Make(Color.white, Tex.Drawing(1), 0.05f));
            mDraw2 = MatLib.Cached("draw2", () => MatLib.Make(Color.white, Tex.Drawing(2), 0.05f));
            mBottleA = MatLib.Cached("bottleA", () => MatLib.Make(new Color(0.3f, 0.18f, 0.08f), null, 0.85f));
            mBottleB = MatLib.Cached("bottleB", () => MatLib.Make(new Color(0.12f, 0.25f, 0.3f), null, 0.85f));
            mBottleC = MatLib.Cached("bottleC", () => MatLib.Make(new Color(0.75f, 0.73f, 0.7f), null, 0.6f));
            mManila = MatLib.Cached("manila", () => MatLib.Make(new Color(0.72f, 0.6f, 0.38f), null, 0.1f));
            mRedFolder = MatLib.Cached("redfolder", () => MatLib.Make(new Color(0.55f, 0.06f, 0.05f), null, 0.2f));
            mBrass = MatLib.Cached("brass", () => MatLib.Make(new Color(0.75f, 0.58f, 0.25f), null, 0.75f, 0.9f));
            mStone = MatLib.Cached("stone", () => MatLib.Make(new Color(0.55f, 0.53f, 0.5f), Tex.Concrete, 0.1f));
            mPuddle = MatLib.Cached("puddle", () => MatLib.Make(new Color(0.03f, 0.035f, 0.04f), null, 0.97f));
            mExitPlate = MatLib.Cached("exitplate", () => MatLib.Emissive(new Color(0.08f, 0.01f, 0.01f), new Color(0.25f, 0.01f, 0.01f)));
            mExitText = MatLib.Cached("exittext", () => MatLib.Emissive(new Color(0.5f, 0.05f, 0.04f), new Color(2.2f, 0.12f, 0.08f)));
            mScreen = MatLib.Make(new Color(0.12f, 0.12f, 0.13f), Tex.Static, 0.9f);
            mSkin = MatLib.Cached("avatar_skin", () => MatLib.Make(new Color(0.55f, 0.42f, 0.35f), null, 0.3f));
            mCoat = MatLib.Cached("avatar_coat", () => MatLib.Make(new Color(0.16f, 0.15f, 0.13f), Tex.Fabric, 0.15f));
        }

        // ================================================================ helpers
        protected GameObject Box(Vector3 c, Vector3 s, Material m, bool col = true, float tu = 1f, float tv = 1f)
        {
            return Geo.Box(root, c, s, m, tu, tv, col);
        }

        protected T AddI<T>(GameObject go, string id) where T : Interactable
        {
            var c = go.AddComponent<T>();
            c.id = id;
            L.Register(c);
            return c;
        }

        protected struct Op
        {
            public float c, w, h;
            public Op(float c, float w, float h = DH) { this.c = c; this.w = w; this.h = h; }
        }

        protected void WallX(float z, float x0, float x1, Material m, float th, float height, float tu, float tv, params Op[] ops)
        {
            float cur = x0 - th * 0.5f, end = x1 + th * 0.5f;
            foreach (var op in ops)
            {
                float a = op.c - op.w * 0.5f, b = op.c + op.w * 0.5f;
                if (a > cur) Geo.Box(root, new Vector3((cur + a) * 0.5f, height * 0.5f, z), new Vector3(a - cur, height, th), m, tu, tv, true, "Muro");
                Geo.Box(root, new Vector3(op.c, (op.h + height) * 0.5f, z), new Vector3(op.w, height - op.h, th), m, tu, tv, true, "Dintel");
                cur = b;
            }
            if (end > cur) Geo.Box(root, new Vector3((cur + end) * 0.5f, height * 0.5f, z), new Vector3(end - cur, height, th), m, tu, tv, true, "Muro");
        }

        protected void WallZ(float x, float z0, float z1, Material m, float th, float height, float tu, float tv, params Op[] ops)
        {
            float cur = z0 - th * 0.5f, end = z1 + th * 0.5f;
            foreach (var op in ops)
            {
                float a = op.c - op.w * 0.5f, b = op.c + op.w * 0.5f;
                if (a > cur) Geo.Box(root, new Vector3(x, height * 0.5f, (cur + a) * 0.5f), new Vector3(th, height, a - cur), m, tu, tv, true, "Muro");
                Geo.Box(root, new Vector3(x, (op.h + height) * 0.5f, op.c), new Vector3(th, height - op.h, op.w), m, tu, tv, true, "Dintel");
                cur = b;
            }
            if (end > cur) Geo.Box(root, new Vector3(x, height * 0.5f, (cur + end) * 0.5f), new Vector3(th, height, end - cur), m, tu, tv, true, "Muro");
        }

        /// <summary>Suelo y techo troceados en piezas de hasta ~5,5 m (en URP Forward cada objeto admite un número limitado de luces).</summary>
        protected void Floor(float x0, float x1, float z0, float z1)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 5.5f));
            int nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 5.5f));
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float ax = x0 + i * sx, az = z0 + j * sz;
                    float ex = (i == 0 ? T * 0.5f : 0f) + (i == nx - 1 ? T * 0.5f : 0f);
                    float ez = (j == 0 ? T * 0.5f : 0f) + (j == nz - 1 ? T * 0.5f : 0f);
                    float cx = ax + sx * 0.5f + ((i == nx - 1 ? T * 0.25f : 0f) - (i == 0 ? T * 0.25f : 0f));
                    float cz = az + sz * 0.5f + ((j == nz - 1 ? T * 0.25f : 0f) - (j == 0 ? T * 0.25f : 0f));
                    Geo.Box(root, new Vector3(cx, -0.1f, cz), new Vector3(sx + ex, 0.2f, sz + ez), mFloor, 1.2f, 1.2f, true, "Suelo");
                    Geo.Box(root, new Vector3(cx, H + 0.1f, cz), new Vector3(sx + ex, 0.2f, sz + ez), mCeil, 1.2f, 1.2f, true, "Techo");
                }
        }

        protected Door MakeDoor(string id, Vector3 doorway, bool alongX, float width, string display, Material leaf, bool withWindow)
        {
            Vector3 hinge = alongX ? doorway + new Vector3(-width * 0.5f + 0.04f, 0f, 0f) : doorway + new Vector3(0f, 0f, width * 0.5f - 0.04f);
            var piv = new GameObject("Puerta_" + id).transform;
            piv.SetParent(root, false);
            piv.localPosition = hinge;
            piv.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            float lw = width - 0.08f;
            Geo.Box(piv, new Vector3(lw * 0.5f, 1.1f, 0f), new Vector3(lw, 2.18f, 0.06f), leaf, 1f, 1f, true, "Hoja");
            if (withWindow) Geo.Box(piv, new Vector3(lw * 0.5f, 1.62f, 0f), new Vector3(lw * 0.42f, 0.42f, 0.075f), mGlass, 1f, 1f, false, "Ventanuco");
            Geo.Box(piv, new Vector3(lw - 0.1f, 1.02f, 0f), new Vector3(0.13f, 0.03f, 0.14f), mMetal, 1f, 1f, false, "Manilla");
            Geo.Box(piv, new Vector3(lw * 0.5f, 0.1f, 0f), new Vector3(lw, 0.18f, 0.07f), mDarkMetal, 1f, 1f, false, "Zocalo");
            var d = piv.gameObject.AddComponent<Door>();
            d.id = id; d.displayName = display; d.doorwayCenter = doorway; d.width = width; d.alongX = alongX;
            d.Init();
            L.Register(d);

            // marco
            Material fm = mWoodDark;
            if (alongX)
            {
                Geo.Box(root, doorway + new Vector3(-width * 0.5f - 0.04f, DH * 0.5f, 0f), new Vector3(0.08f, DH, T + 0.06f), fm, 1, 1, true, "Marco");
                Geo.Box(root, doorway + new Vector3(width * 0.5f + 0.04f, DH * 0.5f, 0f), new Vector3(0.08f, DH, T + 0.06f), fm, 1, 1, true, "Marco");
                Geo.Box(root, doorway + new Vector3(0f, DH + 0.04f, 0f), new Vector3(width + 0.16f, 0.08f, T + 0.06f), fm, 1, 1, false, "Marco");
            }
            else
            {
                Geo.Box(root, doorway + new Vector3(0f, DH * 0.5f, -width * 0.5f - 0.04f), new Vector3(T + 0.06f, DH, 0.08f), fm, 1, 1, true, "Marco");
                Geo.Box(root, doorway + new Vector3(0f, DH * 0.5f, width * 0.5f + 0.04f), new Vector3(T + 0.06f, DH, 0.08f), fm, 1, 1, true, "Marco");
                Geo.Box(root, doorway + new Vector3(0f, DH + 0.04f, 0f), new Vector3(T + 0.06f, 0.08f, width + 0.16f), fm, 1, 1, false, "Marco");
            }
            return d;
        }

        protected LightFlicker CeilLight(string zone, float x, float z, float intensity, float range, bool broken, bool dead = false)
        {
            return MakeLight(zone, new Vector3(x, H - 0.04f, z), intensity, range, broken, dead, new Color(0.82f, 0.92f, 1f), true);
        }

        protected LightFlicker MakeLight(string zone, Vector3 pos, float intensity, float range, bool broken, bool dead, Color col, bool tube)
        {
            var g = new GameObject("Lampara_" + zone).transform;
            g.SetParent(root, false);
            g.localPosition = pos;
            Renderer panel;
            if (tube)
            {
                Geo.Box(g, Vector3.zero, new Vector3(1.3f, 0.07f, 0.34f), mDarkMetal, 1, 1, false, "Carcasa");
                panel = Geo.Box(g, new Vector3(0f, -0.05f, 0f), new Vector3(1.18f, 0.03f, 0.22f), MatLib.Cached("lamp", () => MatLib.Emissive(new Color(0.6f, 0.62f, 0.6f), Color.white)), 1, 1, false, "Difusor").GetComponent<Renderer>();
            }
            else
            {
                Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(0f, 0.2f, 0f), new Vector3(0.015f, 0.2f, 0.015f), mBlack);
                panel = Geo.Prim(PrimitiveType.Sphere, g, Vector3.zero, new Vector3(0.11f, 0.13f, 0.11f), MatLib.Cached("bulb", () => MatLib.Emissive(new Color(0.7f, 0.6f, 0.45f), Color.white))).GetComponent<Renderer>();
            }
            var lo = new GameObject("Luz");
            lo.transform.SetParent(g, false);
            lo.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            var l = lo.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = col; l.shadows = LightShadows.None;
            var f = g.gameObject.AddComponent<LightFlicker>();
            f.lightSrc = l; f.panel = panel; f.baseIntensity = intensity; f.broken = broken; f.dead = dead; f.emission = col;
            f.Setup();
            L.AddLight(zone, f);
            return f;
        }

        protected void Sign(Vector3 pos, Vector3 normal, string text, float pixel, Material plate, Material ink)
        {
            if (font_w(text) <= 0) return;
            float wdt = font_w(text) * pixel + 0.12f;
            float hgt = (text.Split('\n').Length * 9f - 2f) * pixel + 0.1f;
            Vector3 n = normal.normalized;
            Vector3 size = Mathf.Abs(n.x) > 0.5f ? new Vector3(0.03f, hgt, wdt) : new Vector3(wdt, hgt, 0.03f);
            Geo.Box(root, pos, size, plate, 1, 1, false, "Cartel");
            Geo.PixelText(root, text, pos + n * 0.018f, n, pixel, ink, "Rotulo");
        }

        protected static float font_w(string text)
        {
            int max = 0;
            foreach (var line in text.Split('\n')) max = Mathf.Max(max, line.Length);
            return max * 6f - 1f;
        }

        protected void Writing(Vector3 pos, Vector3 normal, string text, float pixel, Material ink)
        {
            Geo.PixelText(root, text, pos + normal.normalized * 0.012f, normal, pixel, ink, "Escritura");
        }

        protected void Papers(Vector3 center, float radius, int count, int seed)
        {
            var b = new Geo.Batch();
            var r = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = center + new Vector3((float)(r.NextDouble() * 2 - 1) * radius, 0.006f + i * 0.0015f, (float)(r.NextDouble() * 2 - 1) * radius);
                float a = (float)r.NextDouble() * 360f;
                Vector3 up = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                b.AddQuad(p, Vector3.up, new Vector2(0.21f, 0.29f), up);
            }
            var go = b.Build(root, "Papeles", mPaper, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- mobiliario
        protected void Chair(Vector3 pos, float yaw, bool fallen = false)
        {
            var g = Geo.Group(root, "Silla", pos, yaw);
            if (fallen) { g.localPosition = pos + Vector3.up * 0.22f; g.localRotation = Quaternion.Euler(-82f, yaw, 0f); }
            Geo.Box(g, new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.05f, 0.46f), mPaint, 1, 1, true, "Asiento");
            Geo.Box(g, new Vector3(0f, 0.78f, -0.21f), new Vector3(0.46f, 0.5f, 0.04f), mPaint, 1, 1, !fallen, "Respaldo");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.2f : 0.2f), z = (i < 2 ? -0.2f : 0.2f);
                Geo.Box(g, new Vector3(x, 0.22f, z), new Vector3(0.03f, 0.44f, 0.03f), mDarkMetal, 1, 1, false, "Pata");
            }
        }

        protected void Bench(Vector3 pos, float yaw, float len, bool fallen = false)
        {
            var g = Geo.Group(root, "Banco", pos, yaw);
            if (fallen) { g.localPosition = pos + Vector3.up * 0.25f; g.localRotation = Quaternion.Euler(-85f, yaw, 0f); }
            Geo.Box(g, new Vector3(0f, 0.45f, 0f), new Vector3(len, 0.06f, 0.45f), mWood, 1, 1, true, "Asiento");
            Geo.Box(g, new Vector3(0f, 0.8f, -0.2f), new Vector3(len, 0.35f, 0.04f), mWood, 1, 1, false, "Respaldo");
            Geo.Box(g, new Vector3(-len * 0.45f, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.4f), mDarkMetal, 1, 1, false, "Pata");
            Geo.Box(g, new Vector3(len * 0.45f, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.4f), mDarkMetal, 1, 1, false, "Pata");
        }

        protected Transform Bed(Vector3 pos, float yaw, bool straps)
        {
            var g = Geo.Group(root, "Cama", pos, yaw);
            Geo.Box(g, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.12f, 2.05f), mMetal, 1, 1, true, "Somier");
            Geo.Box(g, new Vector3(0f, 0.53f, 0f), new Vector3(0.9f, 0.15f, 2f), mFabric, 1, 1, false, "Colchon");
            Geo.Box(g, new Vector3(0f, 0.64f, 0.8f), new Vector3(0.6f, 0.1f, 0.35f), mFabric, 1, 1, false, "Almohada");
            Geo.Box(g, new Vector3(0f, 0.75f, 1.02f), new Vector3(0.95f, 0.75f, 0.04f), mMetal, 1, 1, true, "Cabecero");
            Geo.Box(g, new Vector3(0f, 0.55f, -1.02f), new Vector3(0.95f, 0.4f, 0.04f), mMetal, 1, 1, false, "Piecero");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.44f : 0.44f), z = (i < 2 ? -0.98f : 0.98f);
                Geo.Box(g, new Vector3(x, 0.2f, z), new Vector3(0.04f, 0.4f, 0.04f), mMetal, 1, 1, false, "Pata");
            }
            if (straps)
            {
                for (int i = 0; i < 3; i++)
                    Geo.Box(g, new Vector3(0f, 0.61f, -0.6f + i * 0.6f), new Vector3(0.98f, 0.02f, 0.09f), mBrownLeather(), 1, 1, false, "Correa");
            }
            return g;
        }

        protected Material mBrownLeather() { return MatLib.Cached("leather", () => MatLib.Make(new Color(0.22f, 0.13f, 0.08f), null, 0.4f)); }

        protected void Stretcher(Vector3 pos, float yaw)
        {
            var g = Geo.Group(root, "Camilla", pos, yaw);
            Geo.Box(g, new Vector3(0f, 0.8f, 0f), new Vector3(0.65f, 0.08f, 1.95f), mMetal, 1, 1, true, "Base");
            Geo.Box(g, new Vector3(0f, 0.87f, 0f), new Vector3(0.6f, 0.06f, 1.9f), mFabric, 1, 1, false, "Colchoneta");
            Geo.Box(g, new Vector3(0.05f, 0.92f, -0.3f), new Vector3(0.55f, 0.05f, 1.1f), mCurtain, 1, 1, false, "Sabana");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.28f : 0.28f), z = (i < 2 ? -0.85f : 0.85f);
                Geo.Box(g, new Vector3(x, 0.42f, z), new Vector3(0.035f, 0.76f, 0.035f), mMetal, 1, 1, false, "Pata");
                Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(x, 0.05f, z), new Vector3(0.1f, 0.02f, 0.1f), mRubber, false, new Vector3(0f, 0f, 90f));
            }
        }

        protected Transform Wheelchair(Vector3 pos, float yaw)
        {
            var g = Geo.Group(root, "SillaDeRuedas", pos, yaw);
            Geo.Box(g, new Vector3(0f, 0.5f, 0f), new Vector3(0.48f, 0.05f, 0.45f), mBlack, 1, 1, true, "Asiento");
            Geo.Box(g, new Vector3(0f, 0.8f, -0.22f), new Vector3(0.48f, 0.55f, 0.03f), mBlack, 1, 1, false, "Respaldo");
            Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(-0.29f, 0.32f, -0.05f), new Vector3(0.62f, 0.015f, 0.62f), mMetal, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(0.29f, 0.32f, -0.05f), new Vector3(0.62f, 0.015f, 0.62f), mMetal, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(-0.2f, 0.08f, 0.32f), new Vector3(0.15f, 0.02f, 0.15f), mRubber, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, g, new Vector3(0.2f, 0.08f, 0.32f), new Vector3(0.15f, 0.02f, 0.15f), mRubber, false, new Vector3(0f, 0f, 90f));
            Geo.Box(g, new Vector3(-0.24f, 0.98f, -0.27f), new Vector3(0.03f, 0.03f, 0.15f), mRubber, 1, 1, false, "Puño");
            Geo.Box(g, new Vector3(0.24f, 0.98f, -0.27f), new Vector3(0.03f, 0.03f, 0.15f), mRubber, 1, 1, false, "Puño");
            return g;
        }

        protected Transform Shelf(Vector3 pos, float yaw, float width, float height, float depth, int seed, Material stuff)
        {
            var g = Geo.Group(root, "Estanteria", pos, yaw);
            Geo.Box(g, new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(0.04f, height, depth), mDarkMetal, 1, 1, false, "Lateral");
            Geo.Box(g, new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(0.04f, height, depth), mDarkMetal, 1, 1, false, "Lateral");
            var col = new GameObject("Col");
            col.transform.SetParent(g, false);
            col.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(width, height, depth);
            var b = new Geo.Batch();
            var r = new System.Random(seed);
            int levels = Mathf.Max(2, (int)(height / 0.45f));
            for (int i = 0; i < levels; i++)
            {
                float y = 0.08f + i * (height - 0.12f) / (levels - 1);
                Geo.Box(g, new Vector3(0f, y, 0f), new Vector3(width, 0.025f, depth), mDarkMetal, 1, 1, false, "Balda");
                if (i == levels - 1) break;
                float x = -width * 0.5f + 0.06f;
                while (x < width * 0.5f - 0.15f)
                {
                    float bw = 0.12f + (float)r.NextDouble() * 0.3f;
                    float bh = 0.15f + (float)r.NextDouble() * 0.22f;
                    if (r.NextDouble() < 0.82)
                        b.AddBox(new Vector3(x + bw * 0.5f, y + 0.012f + bh * 0.5f, 0f), new Vector3(bw * 0.9f, bh, depth * 0.8f), 0.5f, 0.5f);
                    x += bw;
                }
            }
            var items = b.Build(g, "Contenido", stuff, false);
            items.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        protected void Bottles(Transform parent, Vector3 start, float len, int n, int seed)
        {
            var r = new System.Random(seed);
            Material[] ms = { mBottleA, mBottleB, mBottleC };
            for (int i = 0; i < n; i++)
            {
                float hgt = 0.08f + (float)r.NextDouble() * 0.1f;
                Geo.Prim(PrimitiveType.Cylinder, parent, start + new Vector3(i * len / n, hgt * 0.5f, ((float)r.NextDouble() - 0.5f) * 0.12f), new Vector3(0.05f, hgt * 0.5f, 0.05f), ms[r.Next(3)]);
            }
        }

        protected HidingSpot Locker(string id, Vector3 pos, float yaw, float width, string display)
        {
            var g = Geo.Group(root, "Escondite_" + id, pos, yaw);
            float hw = width * 0.5f;
            Geo.Box(g, new Vector3(0f, 1f, -0.28f), new Vector3(width, 2f, 0.04f), mPaint, 1, 1, false, "Fondo");
            Geo.Box(g, new Vector3(-hw + 0.02f, 1f, 0f), new Vector3(0.04f, 2f, 0.6f), mPaint, 1, 1, false, "Lado");
            Geo.Box(g, new Vector3(hw - 0.02f, 1f, 0f), new Vector3(0.04f, 2f, 0.6f), mPaint, 1, 1, false, "Lado");
            Geo.Box(g, new Vector3(0f, 1.98f, 0f), new Vector3(width, 0.04f, 0.6f), mPaint, 1, 1, false, "Techo");
            Geo.Box(g, new Vector3(0f, 0.03f, 0f), new Vector3(width, 0.06f, 0.6f), mPaint, 1, 1, false, "Base");
            Geo.Box(g, new Vector3(0f, 0.66f, 0.285f), new Vector3(width - 0.04f, 1.28f, 0.03f), mPaint, 1, 1, false, "PuertaInf");
            var slats = new Geo.Batch();
            for (float y = 1.32f; y < 1.94f; y += 0.068f)
                slats.AddBox(new Vector3(0f, y, 0.285f), new Vector3(width - 0.04f, 0.036f, 0.03f));
            slats.AddBox(new Vector3(0f, 1.96f, 0.285f), new Vector3(width - 0.04f, 0.04f, 0.03f));
            slats.Build(g, "Rejilla", mPaint, false);
            Geo.Box(g, new Vector3(hw - 0.12f, 1.1f, 0.31f), new Vector3(0.03f, 0.12f, 0.03f), mMetal, 1, 1, false, "Tirador");
            var col = new GameObject("Col");
            col.transform.SetParent(g, false);
            col.transform.localPosition = new Vector3(0f, 1f, 0f);
            col.AddComponent<BoxCollider>().size = new Vector3(width, 2f, 0.6f);

            var cam = new GameObject("PuntoCamara").transform;
            cam.SetParent(g, false);
            cam.localPosition = new Vector3(0f, 1.6f, 0.1f);
            var h = AddI<HidingSpot>(g.gameObject, id);
            h.displayName = display;
            h.camPoint = cam;
            h.exitPos = g.TransformPoint(new Vector3(0f, 0f, 0.95f));
            h.exitPos.y = 0f;
            h.exitYaw = yaw;
            h.frontPos = h.exitPos;
            L.hidingSpots.Add(h);
            return h;
        }

        protected Drawer MakeDrawer(string id, Transform parent, Vector3 frontCenter, Vector3 outDir, Vector2 front, float depth, string display, string itemId, int count, System.Action<Transform> visual)
        {
            var slide = new GameObject("Cajon_" + id).transform;
            slide.SetParent(parent, false);
            slide.localPosition = frontCenter;
            slide.localRotation = Quaternion.LookRotation(outDir.normalized, Vector3.up);
            Geo.Box(slide, Vector3.zero, new Vector3(front.x, front.y, 0.03f), mWoodDark, 1, 1, true, "Frente");
            Geo.Box(slide, new Vector3(0f, 0f, 0.03f), new Vector3(0.14f, 0.025f, 0.03f), mMetal, 1, 1, false, "Tirador");
            Geo.Box(slide, new Vector3(0f, -front.y * 0.5f + 0.02f, -depth * 0.5f), new Vector3(front.x - 0.04f, 0.015f, depth), mWood, 1, 1, false, "Fondo");
            Geo.Box(slide, new Vector3(-front.x * 0.5f + 0.03f, -0.02f, -depth * 0.5f), new Vector3(0.015f, front.y - 0.06f, depth), mWood, 1, 1, false, "Lado");
            Geo.Box(slide, new Vector3(front.x * 0.5f - 0.03f, -0.02f, -depth * 0.5f), new Vector3(0.015f, front.y - 0.06f, depth), mWood, 1, 1, false, "Lado");
            GameObject vis = null;
            if (visual != null)
            {
                var vt = new GameObject("Contenido").transform;
                vt.SetParent(slide, false);
                vt.localPosition = new Vector3(0f, -front.y * 0.5f + 0.03f, -depth * 0.5f);
                visual(vt);
                vis = vt.gameObject;
            }
            var d = AddI<Drawer>(slide.gameObject, id);
            d.displayName = display;
            d.slide = slide;
            d.closedLocal = frontCenter;
            d.openLocal = frontCenter + outDir.normalized * depth * 0.8f;
            d.itemId = itemId;
            d.itemCount = count;
            d.itemVisual = vis;
            return d;
        }

        // visuales de objetos pequeños
        protected void VisKey(Transform t)
        {
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(-0.05f, 0.005f, 0f), new Vector3(0.05f, 0.004f, 0.05f), mBrass);
            Geo.Box(t, new Vector3(0.03f, 0.005f, 0f), new Vector3(0.11f, 0.008f, 0.015f), mBrass, 1, 1, false, "Paleta");
            Geo.Box(t, new Vector3(0.07f, 0.005f, 0.012f), new Vector3(0.02f, 0.008f, 0.02f), mBrass, 1, 1, false, "Diente");
            Geo.Box(t, new Vector3(-0.1f, 0.003f, 0.02f), new Vector3(0.05f, 0.004f, 0.03f), mPaper, 1, 1, false, "Etiqueta");
        }

        protected void VisBattery(Transform t)
        {
            Material bm = MatLib.Cached("battery", () => MatLib.Make(new Color(0.75f, 0.45f, 0.08f), null, 0.6f));
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(-0.02f, 0.016f, 0f), new Vector3(0.03f, 0.03f, 0.03f), bm, false, new Vector3(0f, 0f, 90f));
            Geo.Prim(PrimitiveType.Cylinder, t, new Vector3(0.02f, 0.016f, 0.02f), new Vector3(0.03f, 0.03f, 0.03f), bm, false, new Vector3(0f, 0f, 90f));
        }

        protected GameObject PickupObj(string id, string itemId, string docId, string display, Vector3 pos, float yaw, Vector3 colSize, System.Action<Transform> visual, string verb = "Coger")
        {
            var g = Geo.Group(root, "Recogible_" + id, pos, yaw);
            if (visual != null) visual(g);
            var col = new GameObject("Col");
            col.transform.SetParent(g, false);
            col.transform.localPosition = new Vector3(0f, colSize.y * 0.5f, 0f);
            col.AddComponent<BoxCollider>().size = colSize;
            var p = AddI<Pickup>(g.gameObject, id);
            p.itemId = itemId; p.docId = docId; p.displayName = display; p.verb = verb;
            return g.gameObject;
        }

        protected Readable MakeReadable(string id, string docId, string display, Vector3 center, Vector3 colSize, string verb = "Leer")
        {
            var go = new GameObject("Leible_" + id);
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = colSize;
            var r = AddI<Readable>(go, id);
            r.docId = docId; r.displayName = display; r.verb = verb;
            return r;
        }

        protected void PaperOnWall(Vector3 pos, Vector3 normal, Vector2 size, Material m)
        {
            var go = Geo.Quad(root, pos + normal.normalized * 0.012f, normal, size, m, "Papel");
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================ EXTERIOR
        protected void BuildExterior()
        {
            Geo.Box(root, new Vector3(0f, -0.12f, 2f), new Vector3(140f, 0.2f, 120f), mGround, 4f, 4f, true, "Terreno");
            Geo.Box(root, new Vector3(0f, -0.01f, -12f), new Vector3(3f, 0.02f, 24f), mGravel, 2f, 2f, false, "Camino");
            Geo.Box(root, new Vector3(15f, -0.01f, 33f), new Vector3(3f, 0.02f, 18f), mGravel, 2f, 2f, false, "CaminoNorte");
            Geo.Box(root, new Vector3(0f, -0.005f, -31f), new Vector3(140f, 0.02f, 6f), mAsphalt, 3f, 3f, false, "Carretera");
            var pud = new Geo.Batch();
            var pr = new System.Random(4);
            for (int i = 0; i < 14; i++)
            {
                Vector3 c = new Vector3((float)(pr.NextDouble() * 2 - 1) * 14f, 0.012f, -4f - (float)pr.NextDouble() * 30f);
                if (Mathf.Abs(c.x) < 2f && c.z > -24f) c.x += 3f;
                pud.AddQuad(c, Vector3.up, new Vector2(0.8f + (float)pr.NextDouble() * 1.6f, 0.6f + (float)pr.NextDouble() * 1.2f), Vector3.forward);
            }
            pud.Build(root, "Charcos", mPuddle, false);

            // --- verja
            var bars = new Geo.Batch();
            for (float x = -26f; x <= 26f; x += 0.25f)
            {
                if (Mathf.Abs(x) < 2.6f) continue;
                bars.AddBox(new Vector3(x, 1.1f, -24f), new Vector3(0.035f, 2.2f, 0.035f));
            }
            bars.AddBox(new Vector3(-14.3f, 0.25f, -24f), new Vector3(23.4f, 0.05f, 0.05f));
            bars.AddBox(new Vector3(14.3f, 0.25f, -24f), new Vector3(23.4f, 0.05f, 0.05f));
            bars.AddBox(new Vector3(-14.3f, 2.0f, -24f), new Vector3(23.4f, 0.05f, 0.05f));
            bars.AddBox(new Vector3(14.3f, 2.0f, -24f), new Vector3(23.4f, 0.05f, 0.05f));
            for (float z = -24f; z <= 0.4f; z += 0.25f)
            {
                bars.AddBox(new Vector3(-26f, 1.1f, z), new Vector3(0.035f, 2.2f, 0.035f));
                bars.AddBox(new Vector3(26f, 1.1f, z), new Vector3(0.035f, 2.2f, 0.035f));
            }
            bars.AddBox(new Vector3(-26f, 2.0f, -11.8f), new Vector3(0.05f, 0.05f, 24.4f));
            bars.AddBox(new Vector3(26f, 2.0f, -11.8f), new Vector3(0.05f, 0.05f, 24.4f));
            bars.AddBox(new Vector3(-26f, 0.25f, -11.8f), new Vector3(0.05f, 0.05f, 24.4f));
            bars.AddBox(new Vector3(26f, 0.25f, -11.8f), new Vector3(0.05f, 0.05f, 24.4f));
            for (float x = -26f; x <= 26f; x += 3f) if (Mathf.Abs(x) > 3f) bars.AddBox(new Vector3(x, 1.2f, -24f), new Vector3(0.1f, 2.4f, 0.1f));
            bars.Build(root, "Rejas", mDarkMetal, false);
            Geo.InvisibleWall(root, new Vector3(-14.3f, 1.5f, -24f), new Vector3(23.4f, 3f, 0.3f));
            Geo.InvisibleWall(root, new Vector3(14.3f, 1.5f, -24f), new Vector3(23.4f, 3f, 0.3f));
            Geo.InvisibleWall(root, new Vector3(-26f, 1.5f, -17f), new Vector3(0.3f, 3f, 36f));
            Geo.InvisibleWall(root, new Vector3(26f, 1.5f, -17f), new Vector3(0.3f, 3f, 36f));
            Geo.InvisibleWall(root, new Vector3(-24.1f, 1.5f, 0.4f), new Vector3(4f, 3f, 0.4f));
            Geo.InvisibleWall(root, new Vector3(24.1f, 1.5f, 0.4f), new Vector3(4f, 3f, 0.4f));
            Geo.InvisibleWall(root, new Vector3(0f, 1.5f, -34.6f), new Vector3(54f, 3f, 0.3f));

            // pilares y hojas de la reja de entrada (abiertas)
            Geo.Box(root, new Vector3(-2.45f, 1.4f, -24f), new Vector3(0.6f, 2.8f, 0.6f), mStone, 1.5f, 1.5f, true, "Pilar");
            Geo.Box(root, new Vector3(2.45f, 1.4f, -24f), new Vector3(0.6f, 2.8f, 0.6f), mStone, 1.5f, 1.5f, true, "Pilar");
            for (int s = -1; s <= 1; s += 2)
            {
                var gate = Geo.Group(root, "HojaReja", new Vector3(2.1f * s, 0f, -24f), s < 0 ? 115f : -115f);
                var gb = new Geo.Batch();
                for (float x = 0.1f; x < 2.0f; x += 0.16f) gb.AddBox(new Vector3(x * -s, 1.05f, 0f), new Vector3(0.03f, 2.1f, 0.03f));
                gb.AddBox(new Vector3(-s * 1.0f, 0.3f, 0f), new Vector3(2f, 0.05f, 0.05f));
                gb.AddBox(new Vector3(-s * 1.0f, 1.9f, 0f), new Vector3(2f, 0.05f, 0.05f));
                gb.Build(gate, "Barrotes", mDarkMetal, false);
            }

            // cartel del sanatorio junto a la reja
            Geo.Box(root, new Vector3(3.6f, 1.3f, -24.8f), new Vector3(0.12f, 2.6f, 0.12f), mDarkMetal, 1, 1, true, "Poste");
            Geo.Box(root, new Vector3(7.4f, 1.3f, -24.8f), new Vector3(0.12f, 2.6f, 0.12f), mDarkMetal, 1, 1, true, "Poste");
            Geo.Box(root, new Vector3(5.5f, 2.05f, -24.82f), new Vector3(4.1f, 1.25f, 0.08f), mSignPlate, 1, 1, false, "CartelSanatorio");
            Geo.PixelText(root, "SANATORIO\nSANTA AMALIA", new Vector3(5.5f, 2.22f, -24.87f), Vector3.back, 0.05f, mSignText, "Rotulo");
            Geo.PixelText(root, "PABELLON B - 1948", new Vector3(5.5f, 1.6f, -24.87f), Vector3.back, 0.022f, mSignText, "Rotulo");
            var plank = Geo.Box(root, new Vector3(5.5f, 1.85f, -24.9f), new Vector3(4.3f, 0.2f, 0.04f), mWood, 1, 1, false, "TablonClausura");
            plank.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);
            var cl = Geo.PixelText(root, "CLAUSURADO", Vector3.zero, Vector3.back, 0.022f, mPaintRed, "Clausurado");
            cl.transform.localPosition = new Vector3(5.5f, 1.85f, -24.93f);
            cl.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);

            // farola
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(-4.5f, 2.3f, -25.3f), new Vector3(0.12f, 2.3f, 0.12f), mDarkMetal, true);
            Geo.Box(root, new Vector3(-4.0f, 4.55f, -25.3f), new Vector3(1.1f, 0.08f, 0.08f), mDarkMetal, 1, 1, false, "Brazo");
            var lamp = MakeLight("exterior", new Vector3(-3.5f, 4.45f, -25.3f), 2.4f, 14f, false, false, new Color(1f, 0.62f, 0.3f), false);
            L.exteriorLights.Add(lamp.lightSrc);

            // coche del protagonista
            var car = Geo.Group(root, "Coche", new Vector3(-8.5f, 0f, -31f), 90f);
            Geo.Box(car, new Vector3(0f, 0.62f, 0f), new Vector3(1.8f, 0.62f, 4.3f), mCar, 1, 1, true, "Carroceria");
            Geo.Box(car, new Vector3(0f, 1.18f, -0.25f), new Vector3(1.62f, 0.55f, 2.2f), mCar, 1, 1, false, "Cabina");
            Geo.Box(car, new Vector3(0f, 1.18f, -0.25f), new Vector3(1.64f, 0.42f, 2.0f), mGlass, 1, 1, false, "Ventanas");
            for (int i = 0; i < 4; i++)
                Geo.Prim(PrimitiveType.Cylinder, car, new Vector3(i % 2 == 0 ? -0.85f : 0.85f, 0.35f, i < 2 ? -1.35f : 1.35f), new Vector3(0.66f, 0.12f, 0.66f), mRubber, false, new Vector3(0f, 0f, 90f));
            var hlMat = MatLib.Cached("headlight", () => MatLib.Emissive(new Color(0.9f, 0.9f, 0.8f), new Color(3f, 2.9f, 2.4f)));
            for (int s = -1; s <= 1; s += 2)
            {
                Geo.Prim(PrimitiveType.Sphere, car, new Vector3(0.6f * s, 0.72f, 2.15f), new Vector3(0.22f, 0.16f, 0.06f), hlMat);
                var hl = new GameObject("Faro").AddComponent<Light>();
                hl.transform.SetParent(car, false);
                hl.transform.localPosition = new Vector3(0.6f * s, 0.72f, 2.25f);
                hl.transform.localRotation = Quaternion.Euler(6f, -18f, 0f);
                hl.type = LightType.Spot; hl.range = 18f; hl.spotAngle = 55f; hl.intensity = 2.2f; hl.color = new Color(1f, 0.95f, 0.85f);
                L.exteriorLights.Add(hl);
            }
            Geo.Box(car, new Vector3(0f, 0.75f, -2.16f), new Vector3(1.5f, 0.12f, 0.03f), MatLib.Cached("taillight", () => MatLib.Emissive(new Color(0.3f, 0.02f, 0.02f), new Color(1.2f, 0.05f, 0.03f))), 1, 1, false, "Pilotos");

            // vegetación
            var r = new System.Random(77);
            Vector2[] trees = { new Vector2(-12, -14), new Vector2(-18, -6), new Vector2(14, -11), new Vector2(19, -19), new Vector2(-21, -20), new Vector2(9, -20), new Vector2(-6, -18), new Vector2(22, -4) };
            foreach (var tp in trees)
            {
                float hgt = 4.5f + (float)r.NextDouble() * 2.5f;
                var tr = Geo.Group(root, "ArbolMuerto", new Vector3(tp.x, 0f, tp.y), (float)r.NextDouble() * 360f);
                Geo.Prim(PrimitiveType.Cylinder, tr, new Vector3(0f, hgt * 0.5f, 0f), new Vector3(0.32f, hgt * 0.5f, 0.32f), mBark, true);
                for (int b = 0; b < 5; b++)
                {
                    float y = hgt * (0.45f + 0.12f * b);
                    float len = 1.2f + (float)r.NextDouble() * 1.5f;
                    var br = Geo.Group(tr, "Rama", new Vector3(0f, y, 0f), b * 77f);
                    Geo.Prim(PrimitiveType.Cylinder, br, new Vector3(0f, len * 0.4f, len * 0.35f), new Vector3(0.09f, len * 0.5f, 0.09f), mBark, false, new Vector3(50f + (float)r.NextDouble() * 20f, 0f, 0f));
                }
            }
            for (int i = 0; i < 34; i++)
            {
                float x, z;
                if (i < 16) { x = (i < 8 ? -1 : 1) * (4f + (float)r.NextDouble() * 17f); z = -1.2f - (float)r.NextDouble() * 1.8f; }
                else { x = ((float)r.NextDouble() * 2 - 1) * 24f; z = -22.6f - (float)r.NextDouble() * 1f; if (Mathf.Abs(x) < 3.5f) x += 6f; }
                float s = 0.8f + (float)r.NextDouble() * 1.1f;
                Geo.Prim(PrimitiveType.Sphere, root, new Vector3(x, s * 0.35f, z), new Vector3(s * 1.5f, s * 0.9f, s * 1.3f), mLeaf);
            }
            var grass = new Geo.Batch();
            for (int i = 0; i < 520; i++)
            {
                float x = ((float)r.NextDouble() * 2 - 1) * 25f, z = -23.5f + (float)r.NextDouble() * 22.5f;
                if (Mathf.Abs(x) < 2.2f) continue;
                float hgt = 0.25f + (float)r.NextDouble() * 0.55f;
                grass.AddBox(new Vector3(x, hgt * 0.5f, z), new Vector3(0.02f, hgt, 0.02f), 1f, 1f, Quaternion.Euler(((float)r.NextDouble() - 0.5f) * 30f, (float)r.NextDouble() * 180f, ((float)r.NextDouble() - 0.5f) * 30f));
            }
            var gr = grass.Build(root, "Hierba", mLeaf, false);
            gr.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 10; i++)
            {
                float x = 8f + (float)r.NextDouble() * 16f, z = 27f + (float)r.NextDouble() * 14f;
                if (Mathf.Abs(x - 15f) < 2.5f) x += 5f;
                float s = 1f + (float)r.NextDouble();
                Geo.Prim(PrimitiveType.Sphere, root, new Vector3(x, s * 0.35f, z), new Vector3(s * 1.5f, s * 0.9f, s * 1.3f), mLeaf);
            }

            // luna
            var moonGO = new GameObject("Luna");
            moonGO.transform.SetParent(root, false);
            moonGO.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            var moon = moonGO.AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.45f, 0.55f, 0.78f); moon.intensity = 0.14f;
            moon.shadows = LightShadows.Hard; moon.shadowStrength = 1f;
            L.moon = moon;

            L.playerStart = new Vector3(0f, 0f, -27.5f);
            L.playerStartYaw = 0f;
        }

        // ================================================================ CASCARÓN DEL EDIFICIO
        protected void BuildShell()
        {
            // suelos y techos por zona
            Floor(-6, 6, 0, 10); Floor(-22, -6, 0, 10); Floor(6, 14, 0, 10); Floor(14, 22, 0, 10);
            Floor(-22, 22, 10, 14);
            Floor(-22, -8, 14, 24); Floor(-8, 2, 14, 24); Floor(2, 8, 14, 24); Floor(8, 22, 14, 24);

            // muros exteriores (interior + fachada)
            WallX(0f, -22f, 22f, mWall, T, H, 2.4f, 3.2f, new Op(0f, 1.7f));
            WallX(24f, -22f, 22f, mWall, T, H, 2.4f, 3.2f, new Op(15f, 1.7f));
            WallZ(-22f, 0f, 24f, mWall, T, H, 2.4f, 3.2f);
            WallZ(22f, 0f, 24f, mWall, T, H, 2.4f, 3.2f);
            WallX(-0.18f, -22.2f, 22.2f, mFacade, 0.16f, 7.6f, 3f, 3f, new Op(0f, 1.7f));
            WallX(24.18f, -22.2f, 22.2f, mFacade, 0.16f, 7.6f, 3f, 3f, new Op(15f, 1.7f));
            WallZ(-22.18f, -0.26f, 24.26f, mFacade, 0.16f, 7.6f, 3f, 3f);
            WallZ(22.18f, -0.26f, 24.26f, mFacade, 0.16f, 7.6f, 3f, 3f);
            Geo.Box(root, new Vector3(0f, 7.75f, 12f), new Vector3(45f, 0.3f, 25f), mFacade, 3f, 3f, true, "Tejado");
            Geo.Box(root, new Vector3(0f, 7.95f, -0.2f), new Vector3(45f, 0.5f, 0.3f), mFacade, 3f, 3f, false, "Peto");

            // ventanas tapiadas de la fachada
            float[] wx = { -18f, -13f, -8f, 8f, 13f, 18f };
            foreach (var x in wx) BoardedWindow(new Vector3(x, 1.7f, -0.27f), Vector3.back);
            float[] wx2 = { -18f, -13f, -8f, -3f, 3f, 8f, 13f, 18f };
            foreach (var x in wx2) BoardedWindow(new Vector3(x, 5.2f, -0.27f), Vector3.back);
            foreach (var x in wx2) BoardedWindow(new Vector3(x, 5.2f, 24.27f), Vector3.forward);
            float[] wz = { 4f, 12f, 20f };
            foreach (var z in wz) { BoardedWindow(new Vector3(-22.27f, 1.7f, z), Vector3.left); BoardedWindow(new Vector3(22.27f, 1.7f, z), Vector3.right); BoardedWindow(new Vector3(-22.27f, 5.2f, z), Vector3.left); BoardedWindow(new Vector3(22.27f, 5.2f, z), Vector3.right); }

            // marquesina de entrada
            Geo.Box(root, new Vector3(0f, 3.15f, -1.45f), new Vector3(4.6f, 0.25f, 2.5f), mFacade, 2, 2, true, "Marquesina");
            Geo.Box(root, new Vector3(-2.05f, 1.5f, -2.5f), new Vector3(0.3f, 3f, 0.3f), mStone, 1, 1, true, "Columna");
            Geo.Box(root, new Vector3(2.05f, 1.5f, -2.5f), new Vector3(0.3f, 3f, 0.3f), mStone, 1, 1, true, "Columna");
            Sign(new Vector3(0f, 4.4f, -0.3f), Vector3.back, "SANATORIO SANTA AMALIA", 0.05f, mSignPlate, mSignText);
            var can = MakeLight("exterior", new Vector3(0f, 2.98f, -1.4f), 1.5f, 7.5f, false, false, new Color(1f, 0.7f, 0.42f), false);
            L.exteriorLights.Add(can.lightSrc);
            var back = MakeLight("exterior", new Vector3(15f, 2.9f, 24.8f), 1.0f, 8f, true, false, new Color(1f, 0.7f, 0.42f), false);
            L.exteriorLights.Add(back.lightSrc);

            // muros interiores
            WallX(10f, -22f, 22f, mWall, T, H, 2.4f, 3.2f, new Op(-12f, 1.6f), new Op(0f, 3.0f, 2.6f), new Op(10f, 1.6f), new Op(18f, 1.6f));
            WallX(14f, -22f, 22f, mWall, T, H, 2.4f, 3.2f, new Op(-15f, 1.6f), new Op(-3f, 1.6f), new Op(5f, 1.6f), new Op(15f, 1.8f));
            WallZ(-6f, 0f, 10f, mWall, T, H, 2.4f, 3.2f, new Op(5f, 2.2f, 2.6f));
            WallZ(6f, 0f, 10f, mWall, T, H, 2.4f, 3.2f);
            WallZ(14f, 0f, 10f, mWall, T, H, 2.4f, 3.2f);
            WallZ(-8f, 14f, 24f, mWall, T, H, 2.4f, 3.2f);
            WallZ(2f, 14f, 24f, mWall, T, H, 2.4f, 3.2f);
            WallZ(8f, 14f, 24f, mWall, T, H, 2.4f, 3.2f);

            // puertas
            Material doorWood = mWood;
            Material doorPaint = mPaint;
            L.entrance = MakeDoor("door_entrance", new Vector3(0f, 0f, 0f), true, 1.62f, "la puerta principal", doorWood, true);
            MakeDoor("door_waiting", new Vector3(-12f, 0f, 10f), true, 1.52f, "la puerta", doorPaint, true);
            MakeDoor("door_office", new Vector3(10f, 0f, 10f), true, 1.52f, "la puerta", doorWood, false);
            var archive = MakeDoor("door_archive", new Vector3(18f, 0f, 10f), true, 1.52f, "la puerta del archivo", doorPaint, false);
            archive.locked = true; archive.keyId = "llave_archivo"; archive.lockedMessage = "Cerrada con llave. Placa: «ARCHIVO — solo personal autorizado».";
            MakeDoor("door_nursing", new Vector3(-15f, 0f, 14f), true, 1.52f, "la puerta", doorPaint, true);
            var d017 = MakeDoor("door_017", new Vector3(-3f, 0f, 14f), true, 1.52f, "la habitación 017", doorPaint, true);
            d017.locked = true; d017.keyId = "llave_recepcion"; d017.lockedMessage = "Cerrada con llave. En la placa alguien rayó: «NO ABRIR DESPUÉS DE MEDIANOCHE».";
            MakeDoor("door_closet", new Vector3(5f, 0f, 14f), true, 1.52f, "la puerta", doorWood, false);
            MakeDoor("door_exithall", new Vector3(15f, 0f, 14f), true, 1.72f, "la puerta", doorPaint, true);
            var exit = MakeDoor("door_exit", new Vector3(15f, 0f, 24f), true, 1.62f, "la puerta principal", mDarkMetal, false);
            exit.locked = true; exit.isExit = true;
            L.exitDoor = exit;
        }

        protected void BoardedWindow(Vector3 c, Vector3 n)
        {
            bool alongX = Mathf.Abs(n.z) > 0.5f;
            Vector3 size = alongX ? new Vector3(1.4f, 1.6f, 0.06f) : new Vector3(0.06f, 1.6f, 1.4f);
            Geo.Box(root, c, size, mBlack, 1, 1, false, "Ventana");
            var b = new Geo.Batch();
            for (int i = 0; i < 4; i++)
            {
                float y = -0.6f + i * 0.4f;
                Quaternion q = Quaternion.AngleAxis((i % 2 == 0 ? 7f : -5f), n);
                Vector3 ps = alongX ? new Vector3(1.6f, 0.18f, 0.04f) : new Vector3(0.04f, 0.18f, 1.6f);
                b.AddBox(c + n * 0.05f + Vector3.up * y, ps, 1f, 1f, q);
            }
            b.Build(root, "Tablones", mWood, false);
        }

        // ================================================================ B. RECEPCIÓN
        protected void BuildReception()
        {
            Box(new Vector3(2.6f, 0.55f, 5f), new Vector3(0.6f, 1.1f, 5f), mWood, true, 1f, 1f);
            Box(new Vector3(2.6f, 1.12f, 5f), new Vector3(0.78f, 0.05f, 5.1f), mWoodDark, false);
            Box(new Vector3(4.25f, 0.55f, 7.5f), new Vector3(2.7f, 1.1f, 0.6f), mWood, true);
            Box(new Vector3(4.25f, 1.12f, 7.5f), new Vector3(2.8f, 0.05f, 0.78f), mWoodDark, false);
            Chair(new Vector3(4.0f, 0f, 4.2f), -90f);
            Chair(new Vector3(4.2f, 0f, 2.8f), 160f, true);

            // armario con tres cajones (detrás del mostrador)
            var cab = Geo.Group(root, "CajoneraRecepcion", new Vector3(5.6f, 0f, 5f), -90f);
            Geo.Box(cab, new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 1.0f, 0.55f), mWoodDark, 1, 1, true, "Cuerpo");
            var dk = MakeDrawer("drw_rec_key", cab, new Vector3(0f, 0.82f, 0.29f), Vector3.forward, new Vector2(1.4f, 0.26f), 0.45f, "el cajón superior", "llave_recepcion", 1, VisKey);
            MakeDrawer("drw_rec_bat", cab, new Vector3(0f, 0.52f, 0.29f), Vector3.forward, new Vector2(1.4f, 0.26f), 0.45f, "el cajón central", "pilas", 1, VisBattery);
            var de = MakeDrawer("drw_rec_empty", cab, new Vector3(0f, 0.22f, 0.29f), Vector3.forward, new Vector2(1.4f, 0.26f), 0.45f, "el cajón inferior", null, 0, null);
            de.emptyText = "Recibos viejos y una foto de cumpleaños del personal. En todas las caras, alguien ha pintado los ojos de negro.";
            dk.emptyText = null;

            // teléfono antiguo
            var ph = Geo.Group(root, "Telefono", new Vector3(2.55f, 1.145f, 3.4f), -90f);
            Material bake = MatLib.Cached("bakelite", () => MatLib.Make(new Color(0.05f, 0.04f, 0.035f), null, 0.75f));
            Geo.Box(ph, new Vector3(0f, 0.05f, 0f), new Vector3(0.22f, 0.1f, 0.2f), bake, 1, 1, false, "Base");
            Geo.Box(ph, new Vector3(0f, 0.12f, 0f), new Vector3(0.26f, 0.045f, 0.06f), bake, 1, 1, false, "Auricular");
            Geo.Prim(PrimitiveType.Cylinder, ph, new Vector3(0f, 0.1f, 0.09f), new Vector3(0.12f, 0.005f, 0.12f), mMetal, false, new Vector3(70f, 0f, 0f));
            var phc = new GameObject("Col"); phc.transform.SetParent(ph, false); phc.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            phc.AddComponent<BoxCollider>().size = new Vector3(0.36f, 0.22f, 0.32f);
            L.phone = AddI<Phone>(ph.gameObject, "phone");
            L.phone.Setup();

            // EVIDENCIA 1: fotografía (marco sobre el mostrador)
            PickupObj("pk_foto", "ev_foto", "ev_foto", "Fotografía del personal", new Vector3(2.55f, 1.145f, 4.5f), -90f, new Vector3(0.36f, 0.3f, 0.2f), t =>
            {
                var fr = Geo.Group(t, "Marco", new Vector3(0f, 0.12f, 0f), 0f);
                fr.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                Geo.Box(fr, Vector3.zero, new Vector3(0.3f, 0.23f, 0.02f), mWoodDark, 1, 1, false, "Marco");
                Geo.Quad(fr, new Vector3(0f, 0f, 0.012f), Vector3.forward, new Vector2(0.26f, 0.195f), mPhoto, "Foto");
            }, "Examinar");

            // EVIDENCIA 2: libro de registro abierto
            PickupObj("pk_registro", "ev_registro", "ev_registro", "Registro de ingresos", new Vector3(2.55f, 1.145f, 5.8f), -90f, new Vector3(0.5f, 0.12f, 0.4f), t =>
            {
                var l1 = Geo.Box(t, new Vector3(-0.12f, 0.02f, 0f), new Vector3(0.24f, 0.03f, 0.32f), mRedFolder, 1, 1, false, "Tapa");
                l1.transform.localRotation = Quaternion.Euler(0f, 0f, 5f);
                var l2 = Geo.Box(t, new Vector3(0.12f, 0.02f, 0f), new Vector3(0.24f, 0.03f, 0.32f), mRedFolder, 1, 1, false, "Tapa");
                l2.transform.localRotation = Quaternion.Euler(0f, 0f, -5f);
                Geo.Quad(t, new Vector3(-0.115f, 0.045f, 0f), Vector3.up, new Vector2(0.22f, 0.3f), mPaper, "Hoja");
                Geo.Quad(t, new Vector3(0.115f, 0.045f, 0f), Vector3.up, new Vector2(0.22f, 0.3f), mPaper, "Hoja");
            }, "Leer");

            // reloj detenido a las 00:17
            var clock = Geo.Group(root, "RelojDetenido", new Vector3(-3.5f, 2.45f, 9.88f), 180f);
            Geo.Prim(PrimitiveType.Cylinder, clock, Vector3.zero, new Vector3(0.42f, 0.02f, 0.42f), mBlack, false, new Vector3(90f, 0f, 0f));
            Geo.Prim(PrimitiveType.Cylinder, clock, new Vector3(0f, 0f, 0.022f), new Vector3(0.38f, 0.005f, 0.38f), mChalk, false, new Vector3(90f, 0f, 0f));
            var hour = Geo.Group(clock, "Horaria", new Vector3(0f, 0f, 0.03f), 0f);
            hour.localRotation = Quaternion.Euler(0f, 0f, -8.5f);
            Geo.Box(hour, new Vector3(0f, 0.06f, 0f), new Vector3(0.018f, 0.12f, 0.006f), mBlack, 1, 1, false, "Aguja");
            var minute = Geo.Group(clock, "Minutero", new Vector3(0f, 0f, 0.034f), 0f);
            minute.localRotation = Quaternion.Euler(0f, 0f, -102f);
            Geo.Box(minute, new Vector3(0f, 0.085f, 0f), new Vector3(0.012f, 0.17f, 0.006f), mBlack, 1, 1, false, "Aguja");
            for (int i = 0; i < 12; i++)
            {
                var mk = Geo.Group(clock, "Marca", new Vector3(0f, 0f, 0.03f), 0f);
                mk.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
                Geo.Box(mk, new Vector3(0f, 0.16f, 0f), new Vector3(0.012f, 0.03f, 0.004f), mBlack, 1, 1, false, "M");
            }

            // sillas de espera, banco y tablón
            for (int i = 0; i < 4; i++) Chair(new Vector3(-5.35f, 0f, 7.0f + i * 0.7f), 90f, i == 2);
            for (int i = 0; i < 3; i++) Chair(new Vector3(-5.35f, 0f, 1.2f + i * 0.7f), 90f);
            Bench(new Vector3(-3.1f, 0f, 0.55f), 0f, 2.2f);
            Box(new Vector3(-3.5f, 1.6f, 0.13f), new Vector3(1.3f, 0.9f, 0.04f), MatLib.Cached("cork", () => MatLib.Make(new Color(0.45f, 0.32f, 0.2f), Tex.Concrete, 0.05f)), false);
            PaperOnWall(new Vector3(-3.8f, 1.65f, 0.15f), Vector3.forward, new Vector2(0.3f, 0.4f), mPaper);
            PaperOnWall(new Vector3(-3.25f, 1.55f, 0.16f), Vector3.forward, new Vector2(0.25f, 0.33f), mPaper);
            Writing(new Vector3(-3.5f, 1.88f, 0.17f), Vector3.forward, "NO CONTESTEIS", 0.012f, mPaintRed);
            MakeReadable("rd_tablon", "doc_tablon", "Tablón de avisos", new Vector3(-3.5f, 1.6f, 0.25f), new Vector3(1.3f, 0.9f, 0.2f));

            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(5.3f, 0.22f, 0.7f), new Vector3(0.38f, 0.22f, 0.38f), mStone, true);
            for (int i = 0; i < 5; i++)
                Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(5.3f, 0.7f, 0.7f), new Vector3(0.02f, 0.4f, 0.02f), mBark, false, new Vector3(25f, i * 72f, 0f));

            Sign(new Vector3(2.6f, 2.55f, 5f), Vector3.left, "RECEPCION", 0.035f, mSignPlate, mSignText);
            Sign(new Vector3(-5.88f, 2.88f, 5f), Vector3.right, "< SALA DE ESPERA", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(0f, 2.9f, 9.88f), Vector3.back, "PABELLON B", 0.024f, mSignPlate, mSignText);
            Papers(new Vector3(-1.5f, 0f, 4.5f), 2f, 9, 1);
            Papers(new Vector3(4.3f, 0f, 5.5f), 1.1f, 6, 2);

            CeilLight("recepcion", -2.5f, 5f, 1.15f, 7.5f, false);
            CeilLight("recepcion", 3.6f, 4.2f, 1.0f, 6.5f, true);
        }

        // ================================================================ E. SALA DE ESPERA
        protected void BuildWaitingRoom()
        {
            var tvg = Geo.Group(root, "Televisor", new Vector3(-21.45f, 0f, 5f), 90f);
            Geo.Box(tvg, new Vector3(0f, 0.36f, 0f), new Vector3(1.1f, 0.72f, 0.5f), mWoodDark, 1, 1, true, "Mueble");
            Geo.Box(tvg, new Vector3(0f, 1.0f, 0f), new Vector3(0.62f, 0.52f, 0.52f), MatLib.Cached("tvcase", () => MatLib.Make(new Color(0.2f, 0.17f, 0.13f), Tex.Wood, 0.35f)), 1, 1, true, "Carcasa");
            var screen = Geo.Quad(tvg, new Vector3(0f, 1.02f, 0.265f), Vector3.forward, new Vector2(0.48f, 0.38f), mScreen, "Pantalla");
            Geo.Prim(PrimitiveType.Cylinder, tvg, new Vector3(-0.12f, 1.38f, 0f), new Vector3(0.01f, 0.18f, 0.01f), mMetal, false, new Vector3(0f, 0f, 25f));
            Geo.Prim(PrimitiveType.Cylinder, tvg, new Vector3(0.12f, 1.38f, 0f), new Vector3(0.01f, 0.18f, 0.01f), mMetal, false, new Vector3(0f, 0f, -25f));
            var glow = new GameObject("BrilloTV").AddComponent<Light>();
            glow.transform.SetParent(tvg, false);
            glow.transform.localPosition = new Vector3(0f, 1.0f, 0.9f);
            glow.type = LightType.Point; glow.range = 6f; glow.intensity = 0.8f; glow.color = new Color(0.7f, 0.8f, 1f); glow.shadows = LightShadows.None;
            L.tv = AddI<TVSet>(tvg.gameObject, "tv");
            L.tv.screen = screen.GetComponent<Renderer>();
            L.tv.glow = glow;
            L.tv.Setup();

            float[] rows = { -12.2f, -14.7f, -17.2f };
            int k = 0;
            foreach (var x in rows)
                for (int i = 0; i < 6; i++)
                {
                    bool fallen = (k == 4 || k == 11 || k == 15);
                    Chair(new Vector3(x, 0f, 2.4f + i * 0.85f), -90f, fallen);
                    k++;
                }
            Box(new Vector3(-21.2f, 0.25f, 1.2f), new Vector3(0.9f, 0.5f, 0.9f), mWoodDark, true);
            var mags = new Geo.Batch();
            for (int i = 0; i < 5; i++) mags.AddBox(new Vector3(-21.2f + i * 0.04f, 0.51f + i * 0.012f, 1.2f), new Vector3(0.22f, 0.01f, 0.3f), 1, 1, Quaternion.Euler(0f, i * 23f, 0f));
            mags.Build(root, "Revistas", mPaper, false);
            // objetos abandonados
            Box(new Vector3(-7.4f, 0.3f, 1.1f), new Vector3(0.7f, 0.5f, 0.28f), MatLib.Cached("suitcase", () => MatLib.Make(new Color(0.25f, 0.15f, 0.1f), null, 0.4f)), true);
            var bear = Geo.Group(root, "Osito", new Vector3(-14.7f, 0.47f, 4.1f), -60f);
            Material fur = MatLib.Cached("fur", () => MatLib.Make(new Color(0.35f, 0.24f, 0.14f), Tex.Fabric, 0.05f));
            Geo.Prim(PrimitiveType.Sphere, bear, new Vector3(0f, 0.1f, 0f), new Vector3(0.18f, 0.2f, 0.15f), fur);
            Geo.Prim(PrimitiveType.Sphere, bear, new Vector3(0f, 0.26f, 0f), new Vector3(0.14f, 0.14f, 0.13f), fur);
            Geo.Prim(PrimitiveType.Sphere, bear, new Vector3(-0.05f, 0.33f, 0f), new Vector3(0.05f, 0.05f, 0.04f), fur);
            Geo.Prim(PrimitiveType.Sphere, bear, new Vector3(0.05f, 0.33f, 0f), new Vector3(0.05f, 0.05f, 0.04f), fur);
            Geo.Box(root, new Vector3(-17.2f, 0.52f, 6.6f), new Vector3(0.42f, 0.06f, 0.5f), mCoat, 1, 1, false, "Abrigo");
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(-9f, 0.45f, 9.5f), new Vector3(0.04f, 0.45f, 0.04f), mBlack, false, new Vector3(0f, 0f, 14f));
            Geo.Box(root, new Vector3(-10.5f, 0.05f, 1.0f), new Vector3(0.12f, 0.1f, 0.28f), mBlack, 1, 1, false, "Zapato");

            Locker("hide_wait", new Vector3(-21.6f, 0f, 8.6f), 90f, 0.8f, "la taquilla");
            Sign(new Vector3(-12f, 2.72f, 10.12f), Vector3.forward, "SALA DE ESPERA", 0.022f, mSignPlate, mSignText);
            Papers(new Vector3(-9f, 0f, 5f), 2.5f, 8, 3);
            CeilLight("sala_espera", -9.5f, 5f, 1.1f, 7.5f, false);
            CeilLight("sala_espera", -16.5f, 5f, 0f, 1f, false, true);
        }

        // ================================================================ D. OFICINA ADMINISTRATIVA
        protected void BuildOffice()
        {
            var desk = Geo.Group(root, "EscritorioMedico", new Vector3(10f, 0f, 5.2f), 0f);
            Geo.Box(desk, new Vector3(0f, 0.77f, 0f), new Vector3(2.0f, 0.05f, 0.95f), mWoodDark, 1, 1, true, "Tablero");
            Geo.Box(desk, new Vector3(-0.85f, 0.38f, 0f), new Vector3(0.28f, 0.75f, 0.9f), mWoodDark, 1, 1, true, "PataIzq");
            Geo.Box(desk, new Vector3(0.68f, 0.38f, 0.05f), new Vector3(0.6f, 0.75f, 0.8f), mWoodDark, 1, 1, true, "Cajonera");
            Geo.Box(desk, new Vector3(0f, 0.45f, 0.4f), new Vector3(1.4f, 0.55f, 0.03f), mWoodDark, 1, 1, false, "Faldon");
            var combo = MakeDrawer("drw_doctor", desk, new Vector3(0.68f, 0.58f, -0.37f), Vector3.back, new Vector2(0.54f, 0.24f), 0.5f, "el cajón del médico", "llave_archivo", 1, VisKey);
            combo.combo = true;
            Geo.Box(combo.slide, new Vector3(0.0f, -0.05f, 0.04f), new Vector3(0.07f, 0.09f, 0.03f), mBrass, 1, 1, false, "Candado");
            var lowDrawer = MakeDrawer("drw_doctor_low", desk, new Vector3(0.68f, 0.26f, -0.37f), Vector3.back, new Vector2(0.54f, 0.3f), 0.5f, "el cajón inferior", null, 0, null);
            lowDrawer.emptyText = "Recetas en blanco firmadas por el Dr. Valdivia. Todas tienen la misma fecha: 13/11/2001.";

            // monitor CRT, teclado
            Material beige = MatLib.Cached("beige", () => MatLib.Make(new Color(0.62f, 0.58f, 0.5f), null, 0.3f));
            Geo.Box(desk, new Vector3(-0.5f, 1.02f, 0.15f), new Vector3(0.42f, 0.38f, 0.4f), beige, 1, 1, true, "Monitor");
            Geo.Quad(desk, new Vector3(-0.5f, 1.04f, -0.055f), Vector3.back, new Vector2(0.32f, 0.26f), mGlass, "PantallaCRT");
            Geo.Box(desk, new Vector3(-0.5f, 0.81f, -0.25f), new Vector3(0.45f, 0.03f, 0.16f), beige, 1, 1, false, "Teclado");
            // EVIDENCIA 5: nota del médico (visible desde el lado de la puerta)
            PickupObj("pk_nota", "ev_nota", "ev_nota", "Nota del médico", new Vector3(10.15f, 0.8f, 5.5f), 12f, new Vector3(0.36f, 0.06f, 0.4f), t =>
            {
                Geo.Quad(t, new Vector3(0f, 0.004f, 0f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper, "Hoja");
            }, "Leer");
            Chair(new Vector3(9.4f, 0f, 3.9f), 10f);
            Chair(new Vector3(10.2f, 0f, 6.6f), 180f);
            MakeLight("oficina", new Vector3(10.8f, 1.15f, 5.45f), 0.9f, 4.5f, false, false, new Color(1f, 0.75f, 0.45f), false);
            Geo.Box(root, new Vector3(10.8f, 0.85f, 5.45f), new Vector3(0.14f, 0.12f, 0.14f), mBlack, 1, 1, false, "PieLampara");

            // archivador con un cajón
            var fc = Geo.Group(root, "Archivador", new Vector3(13.6f, 0f, 8.8f), -90f);
            Geo.Box(fc, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 1.4f, 0.6f), mPaint, 1, 1, true, "Cuerpo");
            var fd = MakeDrawer("drw_office_file", fc, new Vector3(0f, 1.15f, 0.31f), Vector3.forward, new Vector2(0.46f, 0.3f), 0.5f, "el archivador", null, 0, null);
            fd.emptyText = "Fichas del personal. En la de cinco trabajadores del turno de noche alguien escribió a lápiz: «NO VOLVIÓ».";

            // estantería con libros y pilas
            Shelf(new Vector3(13.65f, 0f, 3.8f), -90f, 2.2f, 2.0f, 0.4f, 9, mManila);
            PickupObj("pk_bat_office", "pilas", null, "Pilas", new Vector3(13.55f, 1.13f, 2.9f), 0f, new Vector3(0.3f, 0.12f, 0.3f), VisBattery);

            // radio (grabación que se activa sola)
            Box(new Vector3(6.55f, 0.4f, 1.0f), new Vector3(0.6f, 0.8f, 0.6f), mWoodDark, true);
            var rad = Geo.Group(root, "Radio", new Vector3(6.55f, 0.8f, 1.0f), 90f);
            Geo.Box(rad, new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.26f, 0.18f), MatLib.Cached("radiocase", () => MatLib.Make(new Color(0.3f, 0.2f, 0.12f), Tex.Wood, 0.5f)), 1, 1, false, "Caja");
            Geo.Quad(rad, new Vector3(-0.08f, 0.13f, 0.092f), Vector3.forward, new Vector2(0.2f, 0.18f), MatLib.Cached("grill", () => MatLib.Make(new Color(0.55f, 0.48f, 0.35f), Tex.Fabric, 0.1f)), "Rejilla");
            Geo.Prim(PrimitiveType.Cylinder, rad, new Vector3(0.12f, 0.13f, 0.095f), new Vector3(0.06f, 0.01f, 0.06f), mBrass, false, new Vector3(90f, 0f, 0f));
            var rc = new GameObject("Col"); rc.transform.SetParent(rad, false); rc.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            rc.AddComponent<BoxCollider>().size = new Vector3(0.5f, 0.32f, 0.3f);
            L.radio = AddI<Radio>(rad.gameObject, "radio");
            L.radio.Setup();

            // calendario y diplomas
            PaperOnWall(new Vector3(6.1f, 1.75f, 6.5f), Vector3.right, new Vector2(0.4f, 0.55f), mPaper);
            Geo.PixelText(root, "NOVIEMBRE\n2001", new Vector3(6.125f, 1.9f, 6.5f), Vector3.right, 0.012f, mPaintRed, "Calendario");
            Box(new Vector3(9f, 1.8f, 0.12f), new Vector3(0.45f, 0.35f, 0.03f), mWoodDark, false);
            Box(new Vector3(11f, 1.8f, 0.12f), new Vector3(0.45f, 0.35f, 0.03f), mWoodDark, false);
            PaperOnWall(new Vector3(9f, 1.8f, 0.14f), Vector3.forward, new Vector2(0.38f, 0.28f), mChalk);
            PaperOnWall(new Vector3(11f, 1.8f, 0.14f), Vector3.forward, new Vector2(0.38f, 0.28f), mChalk);
            Papers(new Vector3(8f, 0f, 3f), 1.2f, 7, 4);
            Sign(new Vector3(10f, 2.72f, 10.12f), Vector3.forward, "DIRECCION", 0.022f, mSignPlate, mSignText);
            CeilLight("oficina", 10f, 4.5f, 0.8f, 6f, true);
        }

        // ================================================================ H. ARCHIVO
        protected void BuildArchive()
        {
            Shelf(new Vector3(14.45f, 0f, 2.5f), 90f, 2.4f, 2.3f, 0.5f, 21, mManila);
            Shelf(new Vector3(14.45f, 0f, 5.2f), 90f, 2.4f, 2.3f, 0.5f, 22, mManila);
            Shelf(new Vector3(17.0f, 0f, 2.6f), 90f, 2.4f, 2.3f, 0.5f, 23, mManila);
            Shelf(new Vector3(17.0f, 0f, 5.2f), 90f, 2.4f, 2.3f, 0.5f, 24, mManila);
            Shelf(new Vector3(21.55f, 0f, 3.2f), -90f, 2.4f, 2.3f, 0.5f, 25, mManila);
            Shelf(new Vector3(21.55f, 0f, 5.8f), -90f, 2.4f, 2.3f, 0.5f, 26, mManila);

            Box(new Vector3(19.2f, 0.75f, 1.2f), new Vector3(1.6f, 0.05f, 0.8f), mWoodDark, true);
            Box(new Vector3(19.2f, 0.37f, 1.2f), new Vector3(1.5f, 0.72f, 0.7f), mWoodDark, true);
            Chair(new Vector3(19.2f, 0f, 2.15f), 180f);
            // documento clasificado (carpeta roja)
            PickupObj("pk_clasificado", "doc_clasificado", "doc_clasificado", "Documento clasificado", new Vector3(19.1f, 0.78f, 1.25f), 8f, new Vector3(0.45f, 0.08f, 0.45f), t =>
            {
                Geo.Box(t, new Vector3(0f, 0.01f, 0f), new Vector3(0.25f, 0.02f, 0.33f), mRedFolder, 1, 1, false, "Carpeta");
                Geo.PixelText(t, "CONFIDENCIAL", new Vector3(0f, 0.022f, 0.05f), Vector3.up, 0.0035f, mChalk, "Sello");
            }, "Leer");

            var fc = Geo.Group(root, "ArchivadorArchivo", new Vector3(21.6f, 0f, 8.6f), -90f);
            Geo.Box(fc, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 1.4f, 0.6f), mPaint, 1, 1, true, "Cuerpo");
            MakeDrawer("drw_archive_bat", fc, new Vector3(0f, 1.15f, 0.31f), Vector3.forward, new Vector2(0.46f, 0.3f), 0.5f, "el cajón superior", "pilas", 1, VisBattery);
            var de = MakeDrawer("drw_archive_empty", fc, new Vector3(0f, 0.75f, 0.31f), Vector3.forward, new Vector2(0.46f, 0.3f), 0.5f, "el cajón central", null, 0, null);
            de.emptyText = "Expedientes del personal desaparecido. Las fotografías han sido arrancadas.";

            // caja que caerá
            var boxGo = Geo.Box(root, new Vector3(17.0f, 2.42f, 4.1f), new Vector3(0.4f, 0.3f, 0.35f), mManila, 1, 1, false, "CajaInestable");
            var fp = boxGo.AddComponent<FallingProp>();
            fp.fallTo = new Vector3(17.75f, 0.15f, 4.4f); fp.fallEuler = new Vector3(8f, 35f, 12f); fp.sound = "bang";
            L.archiveBox = fp;
            Papers(new Vector3(18.6f, 0f, 6.5f), 1.4f, 10, 5);
            Sign(new Vector3(18f, 2.72f, 10.12f), Vector3.forward, "ARCHIVO", 0.024f, mSignPlate, mSignText);
            CeilLight("archivo", 18.5f, 5.5f, 0.75f, 6.5f, true);
        }

        // ================================================================ C. PASILLO PRINCIPAL
        protected void BuildCorridor()
        {
            Locker("hide_corr_w", new Vector3(-9.6f, 0f, 13.58f), 180f, 0.8f, "la taquilla");
            Locker("hide_corr_e", new Vector3(11.6f, 0f, 13.58f), 180f, 0.8f, "la taquilla");
            Box(new Vector3(-10.45f, 1f, 13.6f), new Vector3(0.8f, 2f, 0.6f), mPaint, true);
            Box(new Vector3(12.45f, 1f, 13.6f), new Vector3(0.8f, 2f, 0.6f), mPaint, true);

            Stretcher(new Vector3(-19.2f, 0f, 10.55f), 90f);
            Stretcher(new Vector3(8.6f, 0f, 13.45f), 90f);
            Wheelchair(new Vector3(-6.3f, 0f, 13.25f), 200f);
            L.wheelchair = Wheelchair(new Vector3(2.8f, 0f, 10.7f), 90f);
            Bench(new Vector3(-19.6f, 0f, 13.55f), 180f, 2f);
            Bench(new Vector3(20.2f, 0f, 10.5f), 0f, 2f, true);

            // gotero tirado
            var iv = Geo.Group(root, "GoteroCaido", new Vector3(-0.5f, 0.05f, 12.4f), 30f);
            iv.localRotation = Quaternion.Euler(0f, 30f, 88f);
            Geo.Prim(PrimitiveType.Cylinder, iv, new Vector3(0f, 0.9f, 0f), new Vector3(0.025f, 0.9f, 0.025f), mMetal);

            // plano de evacuación
            PaperOnWall(new Vector3(-3.6f, 1.6f, 10.1f), Vector3.forward, new Vector2(0.75f, 0.55f), mPaper);
            Geo.PixelText(root, "PLANO DE\nEVACUACION", new Vector3(-3.6f, 1.78f, 10.125f), Vector3.forward, 0.011f, mPaintRed, "Plano");
            var mapLines = new Geo.Batch();
            mapLines.AddQuad(new Vector3(-3.6f, 1.52f, 10.123f), Vector3.forward, new Vector2(0.55f, 0.02f), Vector3.up);
            mapLines.AddQuad(new Vector3(-3.6f, 1.42f, 10.123f), Vector3.forward, new Vector2(0.55f, 0.02f), Vector3.up);
            mapLines.AddQuad(new Vector3(-3.6f, 1.47f, 10.123f), Vector3.forward, new Vector2(0.02f, 0.2f), Vector3.up);
            mapLines.Build(root, "PlanoLineas", mBlack, false);
            MakeReadable("rd_plano", "doc_plano", "Plano de evacuación", new Vector3(-3.6f, 1.6f, 10.2f), new Vector3(0.8f, 0.6f, 0.12f));

            Writing(new Vector3(0.6f, 1.9f, 13.89f), Vector3.back, "SILENCIO", 0.03f, mSignText);
            Writing(new Vector3(-17.5f, 1.4f, 10.11f), Vector3.forward, "NO TE GIRES", 0.022f, mPaintRed);

            // rótulos de puertas
            Sign(new Vector3(-15f, 2.72f, 13.88f), Vector3.back, "ENFERMERIA", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(-3f, 2.72f, 13.88f), Vector3.back, "HAB. 017", 0.026f, mSignPlate, mSignText);
            Sign(new Vector3(5f, 2.72f, 13.88f), Vector3.back, "LIMPIEZA", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(15f, 2.72f, 13.88f), Vector3.back, "SALIDA >", 0.03f, mExitPlate, mExitText);
            Sign(new Vector3(0f, 2.9f, 10.12f), Vector3.forward, "RECEPCION", 0.022f, mSignPlate, mSignText);
            Sign(new Vector3(-21.88f, 2.3f, 12f), Vector3.right, "PABELLON B", 0.03f, mSignPlate, mSignText);
            Sign(new Vector3(21.88f, 2.3f, 12f), Vector3.left, "< SALIDA", 0.03f, mExitPlate, mExitText);

            Papers(new Vector3(-12f, 0f, 12f), 1.8f, 7, 6);
            Papers(new Vector3(7f, 0f, 11.8f), 1.5f, 6, 7);

            float[] xs = { -19f, -12.5f, -6f, 1f, 8f, 15f };
            for (int i = 0; i < xs.Length; i++) CeilLight("pasillo", xs[i], 12f, 1.05f, 7f, i == 2 || i == 5);
        }

        // ================================================================ F. ENFERMERÍA
        protected void BuildNursing()
        {
            Bed(new Vector3(-20.3f, 0f, 22.5f), 0f, false);
            Bed(new Vector3(-17.3f, 0f, 22.5f), 0f, false);
            Bed(new Vector3(-14.3f, 0f, 22.5f), 0f, false);
            Box(new Vector3(-18.8f, 1.15f, 22.6f), new Vector3(0.03f, 1.9f, 2.0f), mCurtain, true);
            Box(new Vector3(-15.8f, 1.15f, 22.6f), new Vector3(0.03f, 1.9f, 2.0f), mCurtain, true);
            Box(new Vector3(-17.3f, 2.4f, 22.6f), new Vector3(6.2f, 0.03f, 0.03f), mMetal, false);

            // armario médico con puerta (contiene pilas)
            var cab = Geo.Group(root, "ArmarioMedico", new Vector3(-21.6f, 0f, 16.4f), 90f);
            Geo.Box(cab, new Vector3(0f, 1f, -0.05f), new Vector3(1.0f, 2f, 0.45f), mPaint, 1, 1, true, "Cuerpo");
            Geo.Box(cab, new Vector3(0f, 1.1f, 0.12f), new Vector3(0.9f, 0.02f, 0.25f), mMetal, 1, 1, false, "Balda");
            Bottles(cab, new Vector3(-0.38f, 1.12f, 0.12f), 0.8f, 7, 31);
            var doorPivot = new GameObject("PuertaArmario").transform;
            doorPivot.SetParent(cab, false);
            doorPivot.localPosition = new Vector3(-0.48f, 1f, 0.2f);
            Geo.Box(doorPivot, new Vector3(0.48f, 0f, 0f), new Vector3(0.95f, 1.9f, 0.03f), mPaint, 1, 1, true, "Puerta");
            Geo.Box(doorPivot, new Vector3(0.48f, 0.25f, 0f), new Vector3(0.6f, 0.9f, 0.035f), mGlass, 1, 1, false, "Cristal");
            var batVis = new GameObject("Pilas").transform;
            batVis.SetParent(cab, false);
            batVis.localPosition = new Vector3(0.1f, 0.62f, 0.05f);
            Geo.Box(cab, new Vector3(0f, 0.6f, 0.05f), new Vector3(0.9f, 0.02f, 0.3f), mMetal, 1, 1, false, "BaldaInf");
            VisBattery(batVis);
            var cd = AddI<Drawer>(doorPivot.gameObject, "cab_nurse");
            cd.displayName = "el armario médico";
            cd.slide = doorPivot; cd.rotateInstead = true; cd.rotateAngle = -105f;
            cd.itemId = "pilas"; cd.itemCount = 1; cd.itemVisual = batVis.gameObject;

            Shelf(new Vector3(-21.6f, 0f, 19.4f), 90f, 1.8f, 1.8f, 0.4f, 33, mBottleC);
            var tray = Geo.Group(root, "Bandeja", new Vector3(-21.45f, 1.84f, 19.2f), 0f);
            Geo.Box(tray, Vector3.zero, new Vector3(0.35f, 0.02f, 0.5f), mMetal, 1, 1, false, "Bandeja");
            Bottles(tray, new Vector3(-0.1f, 0.01f, 0f), 0.25f, 3, 34);
            var fp = tray.gameObject.AddComponent<FallingProp>();
            fp.fallTo = new Vector3(-20.75f, 0.03f, 19.6f); fp.fallEuler = new Vector3(0f, 40f, 4f); fp.sound = "clatter";
            L.nurseTray = fp;

            // escritorio de enfermería con la grabadora
            Box(new Vector3(-10.0f, 0.75f, 16.3f), new Vector3(1.6f, 0.05f, 0.8f), mWoodDark, true);
            Box(new Vector3(-10.0f, 0.37f, 16.3f), new Vector3(1.5f, 0.72f, 0.7f), mWoodDark, true);
            Chair(new Vector3(-10.0f, 0f, 17.25f), 180f);
            PickupObj("pk_grabadora", "grabadora", "ev_grabacion", "Grabadora", new Vector3(-10.2f, 0.78f, 16.2f), 20f, new Vector3(0.3f, 0.1f, 0.3f), t =>
            {
                Geo.Box(t, new Vector3(0f, 0.02f, 0f), new Vector3(0.11f, 0.035f, 0.17f), mBlack, 1, 1, false, "Cuerpo");
                Geo.Box(t, new Vector3(0f, 0.039f, 0.02f), new Vector3(0.07f, 0.004f, 0.05f), mGlass, 1, 1, false, "Ventana");
                Geo.Box(t, new Vector3(0.03f, 0.039f, -0.05f), new Vector3(0.02f, 0.006f, 0.02f), MatLib.Cached("recbtn", () => MatLib.Emissive(new Color(0.4f, 0.02f, 0.02f), new Color(0.8f, 0.02f, 0.02f))), 1, 1, false, "Boton");
            }, "Reproducir");
            PaperOnWall(new Vector3(-9.6f, 0.781f, 16.5f), Vector3.up, new Vector2(0.21f, 0.29f), mPaper);
            MakeReadable("rd_turnos", "doc_turnos", "Hoja de turnos", new Vector3(-9.6f, 0.8f, 16.5f), new Vector3(0.3f, 0.06f, 0.35f));
            PaperOnWall(new Vector3(-21.88f, 1.5f, 17.6f), Vector3.right, new Vector2(0.3f, 0.42f), mPaper);
            MakeReadable("rd_farmacia", "doc_farmacia", "Inventario de farmacia", new Vector3(-21.8f, 1.5f, 17.6f), new Vector3(0.15f, 0.5f, 0.4f));

            Stretcher(new Vector3(-13.2f, 0f, 18.6f), 15f);
            for (int i = 0; i < 2; i++)
            {
                var ivs = Geo.Group(root, "Gotero", new Vector3(-19.4f + i * 3f, 0f, 20.6f), 0f);
                Geo.Prim(PrimitiveType.Cylinder, ivs, new Vector3(0f, 0.9f, 0f), new Vector3(0.025f, 0.9f, 0.025f), mMetal);
                Geo.Box(ivs, new Vector3(0f, 1.8f, 0f), new Vector3(0.3f, 0.02f, 0.02f), mMetal, 1, 1, false, "Gancho");
                Geo.Box(ivs, new Vector3(0.12f, 1.62f, 0f), new Vector3(0.08f, 0.16f, 0.03f), mBottleC, 1, 1, false, "Bolsa");
                Geo.Prim(PrimitiveType.Cylinder, ivs, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.03f, 0.4f), mDarkMetal);
            }
            Locker("hide_nurse", new Vector3(-8.45f, 0f, 19.5f), -90f, 0.8f, "la taquilla");
            Papers(new Vector3(-12f, 0f, 20f), 1.5f, 6, 8);
            CeilLight("enfermeria", -18f, 19f, 1.0f, 7f, false);
            CeilLight("enfermeria", -12f, 19f, 0.9f, 6.5f, true);
        }

        // ================================================================ G. HABITACIÓN DEL PACIENTE 017
        protected void BuildRoom017()
        {
            Bed(new Vector3(-6.4f, 0f, 21.6f), 0f, true);
            // EVIDENCIA 4: expediente sobre la cama
            PickupObj("pk_expediente", "ev_expediente", "ev_expediente", "Expediente del paciente 017", new Vector3(-6.35f, 0.62f, 21.0f), -15f, new Vector3(0.4f, 0.1f, 0.45f), t =>
            {
                Geo.Box(t, new Vector3(0f, 0.012f, 0f), new Vector3(0.24f, 0.022f, 0.32f), mManila, 1, 1, false, "Carpeta");
                Geo.Quad(t, new Vector3(0.01f, 0.025f, 0.01f), Vector3.up, new Vector2(0.2f, 0.28f), mPaper, "Hoja");
                Geo.PixelText(t, "742", new Vector3(0f, 0.026f, 0.12f), Vector3.up, 0.006f, mPaintRed, "Num");
            }, "Leer");

            // dibujos en la pared oeste
            var r = new System.Random(17);
            Material[] dm = { mDraw0, mDraw1, mDraw2 };
            for (int i = 0; i < 16; i++)
            {
                float z = 15.2f + (float)r.NextDouble() * 6.8f;
                float y = 0.6f + (float)r.NextDouble() * 1.7f;
                var q = Geo.Quad(root, new Vector3(-7.885f + i * 0.0006f, y, z), Vector3.right, new Vector2(0.42f, 0.42f), dm[i % 3], "Dibujo");
                q.transform.RotateAround(new Vector3(-7.885f, y, z), Vector3.right, ((float)r.NextDouble() - 0.5f) * 20f);
            }
            MakeReadable("rd_dibujo", "doc_dibujo", "Dibujos del paciente", new Vector3(-7.8f, 1.5f, 18.6f), new Vector3(0.2f, 1.8f, 6.8f), "Examinar");

            // polaroids en la pared este
            for (int i = 0; i < 9; i++)
            {
                float z = 16.5f + (i % 3) * 0.35f + (float)r.NextDouble() * 0.05f;
                float y = 1.3f + (i / 3) * 0.3f;
                Geo.Quad(root, new Vector3(1.885f, y, z), Vector3.left, new Vector2(0.2f, 0.16f), mPhoto, "Polaroid");
            }

            // mensajes en las paredes
            Writing(new Vector3(-3.2f, 1.95f, 23.9f), Vector3.back, "NO RESPONDAS", 0.045f, mPaintRed);
            Writing(new Vector3(-3.2f, 1.25f, 23.9f), Vector3.back, "NO RESPONDAS NO RESPONDAS", 0.018f, mPaintRed);
            Writing(new Vector3(1.9f, 1.75f, 20.6f), Vector3.left, "ME LLAMA\nPOR MI\nNOMBRE", 0.03f, mPaintRed);
            Writing(new Vector3(-7.9f, 2.65f, 18.6f), Vector3.right, "EL OBSERVADOR", 0.03f, mChalk);
            Writing(new Vector3(-6f, 1.75f, 14.1f), Vector3.forward, "NO ABRAS\nLA PUERTA", 0.028f, mPaintRed);
            Writing(new Vector3(0.2f, 2.5f, 14.1f), Vector3.forward, "00:17", 0.05f, mChalk);
            var scratch = new Geo.Batch();
            for (int i = 0; i < 40; i++)
            {
                float x = -1f + (i % 10) * 0.07f, y = 0.4f + (i / 10) * 0.15f;
                scratch.AddQuad(new Vector3(x, y, 23.888f), Vector3.back, new Vector2(0.008f, 0.12f), Vector3.up);
            }
            scratch.Build(root, "Marcas", mChalk, false);

            Chair(new Vector3(1.2f, 0f, 23.2f), 45f);
            Box(new Vector3(-1.1f, 0.3f, 22.9f), new Vector3(0.7f, 0.6f, 0.5f), mWood, true);
            Bottles(root, new Vector3(-1.35f, 0.6f, 22.9f), 0.5f, 4, 41);
            Papers(new Vector3(-4f, 0f, 18f), 2f, 12, 9);
            CeilLight("hab017", -3f, 19f, 0.65f, 6f, true);
        }

        // ================================================================ CUARTO DE LIMPIEZA
        protected void BuildCloset()
        {
            Shelf(new Vector3(2.45f, 0f, 18.2f), 90f, 2.2f, 1.9f, 0.4f, 51, mBottleB);
            PickupObj("pk_bat_closet", "pilas", null, "Pilas", new Vector3(2.5f, 1.02f, 17.6f), 0f, new Vector3(0.3f, 0.12f, 0.3f), VisBattery);
            Locker("hide_closet", new Vector3(5f, 0f, 23.55f), 180f, 1.1f, "el armario");
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(6.9f, 0.2f, 16.2f), new Vector3(0.4f, 0.2f, 0.4f), MatLib.Cached("bucket", () => MatLib.Make(new Color(0.55f, 0.45f, 0.08f), null, 0.5f)), true);
            Geo.Prim(PrimitiveType.Cylinder, root, new Vector3(6.75f, 0.9f, 16.3f), new Vector3(0.03f, 0.75f, 0.03f), mWood, false, new Vector3(12f, 0f, -10f));
            Box(new Vector3(7.6f, 0.45f, 21f), new Vector3(0.6f, 0.9f, 1.2f), mPaint, true);
            MakeLight("limpieza", new Vector3(5f, 2.85f, 19f), 0.7f, 5.5f, false, false, new Color(1f, 0.78f, 0.5f), false);
        }

        // ================================================================ I. VESTÍBULO DE SALIDA
        protected void BuildExitHall()
        {
            Bench(new Vector3(8.6f, 0f, 19.5f), 90f, 2.4f);
            Bench(new Vector3(21.5f, 0f, 19.5f), -90f, 2.4f);
            Bench(new Vector3(12f, 0f, 21.8f), 20f, 2.2f, true);
            Stretcher(new Vector3(19.5f, 0f, 16.2f), 80f);
            Wheelchair(new Vector3(10.3f, 0f, 22.9f), 160f);

            // cadenas y cerradura electromagnética
            var chains = new GameObject("Cadenas").transform;
            chains.SetParent(root, false);
            var cb = new Geo.Batch();
            cb.AddBox(new Vector3(15f, 1.2f, 23.84f), new Vector3(2.2f, 0.06f, 0.05f), 1, 1, Quaternion.Euler(0f, 0f, 32f));
            cb.AddBox(new Vector3(15f, 1.2f, 23.84f), new Vector3(2.2f, 0.06f, 0.05f), 1, 1, Quaternion.Euler(0f, 0f, -32f));
            cb.AddBox(new Vector3(15f, 1.2f, 23.8f), new Vector3(0.14f, 0.16f, 0.07f));
            cb.Build(chains, "CadenasMalla", mMetal, false);
            Box(new Vector3(15f, 2.38f, 23.86f), new Vector3(1.4f, 0.18f, 0.12f), mDarkMetal, false);

            var kp = Geo.Group(root, "PanelCodigo", new Vector3(16.35f, 1.35f, 23.87f), 180f);
            Geo.Box(kp, Vector3.zero, new Vector3(0.24f, 0.34f, 0.05f), mDarkMetal, 1, 1, false, "Caja");
            var keys = new Geo.Batch();
            for (int i = 0; i < 12; i++)
                keys.AddBox(new Vector3(-0.06f + (i % 3) * 0.06f, -0.08f + (i / 3) * -0.045f + 0.1f, 0.028f), new Vector3(0.045f, 0.035f, 0.012f));
            keys.Build(kp, "Teclas", mMetal, false);
            Geo.Box(kp, new Vector3(0f, 0.12f, 0.028f), new Vector3(0.18f, 0.05f, 0.01f), MatLib.Cached("lcd", () => MatLib.Emissive(new Color(0.05f, 0.1f, 0.05f), new Color(0.15f, 0.4f, 0.15f))), 1, 1, false, "Pantalla");
            var lampR = Geo.Prim(PrimitiveType.Sphere, kp, new Vector3(0f, 0.22f, 0.02f), new Vector3(0.04f, 0.04f, 0.04f), MatLib.Make(Color.black)).GetComponent<Renderer>();
            var kl = new GameObject("LuzPanel").AddComponent<Light>();
            kl.transform.SetParent(kp, false);
            kl.transform.localPosition = new Vector3(0f, 0.2f, 0.25f);
            kl.type = LightType.Point; kl.range = 2.2f; kl.intensity = 0.8f; kl.shadows = LightShadows.None;
            var kc = new GameObject("Col"); kc.transform.SetParent(kp, false);
            kc.AddComponent<BoxCollider>().size = new Vector3(0.4f, 0.5f, 0.15f);
            L.keypad = AddI<Keypad>(kp.gameObject, "keypad");
            L.keypad.lamp = lampR; L.keypad.lampLight = kl; L.keypad.exitDoor = L.exitDoor; L.keypad.chains = chains.gameObject;
            L.keypad.Setup();

            Sign(new Vector3(15f, 2.78f, 23.86f), Vector3.back, "SALIDA", 0.04f, mExitPlate, mExitText);
            Writing(new Vector3(10.2f, 1.6f, 23.9f), Vector3.back, "DIA Y MES", 0.02f, mChalk);
            Papers(new Vector3(15f, 0f, 19f), 2.5f, 9, 10);
            CeilLight("salida", 11f, 19f, 1.0f, 7f, false);
            CeilLight("salida", 19f, 19f, 0.9f, 7f, true);
        }

        // ================================================================ ZONAS Y PUNTOS
        protected void BuildZonesAndPoints()
        {
            L.zones.Add(new Zone("recepcion", new Vector3(-6f, 0f, 1.6f), new Vector3(6f, 4f, 10f)));
            L.zones.Add(new Zone("sala_espera", new Vector3(-22f, 0f, 0f), new Vector3(-6f, 4f, 10f)));
            L.zones.Add(new Zone("oficina", new Vector3(6f, 0f, 0f), new Vector3(14f, 4f, 10f)));
            L.zones.Add(new Zone("archivo", new Vector3(14f, 0f, 0f), new Vector3(22f, 4f, 10f)));
            L.zones.Add(new Zone("pasillo", new Vector3(-22f, 0f, 10f), new Vector3(22f, 4f, 14f)));
            L.zones.Add(new Zone("enfermeria", new Vector3(-22f, 0f, 14f), new Vector3(-8f, 4f, 24f)));
            L.zones.Add(new Zone("hab017", new Vector3(-8f, 0f, 14f), new Vector3(2f, 4f, 24f)));
            L.zones.Add(new Zone("limpieza", new Vector3(2f, 0f, 14f), new Vector3(8f, 4f, 24f)));
            L.zones.Add(new Zone("salida", new Vector3(8f, 0f, 14f), new Vector3(22f, 4f, 24f)));
            L.zones.Add(new Zone("recepcion_umbral", new Vector3(-6f, 0f, 0f), new Vector3(6f, 4f, 1.6f)));

            L.points["appear_waiting"] = new Vector3(-20.4f, 0f, 7.2f);
            L.points["corr_w_end"] = new Vector3(-21.0f, 0f, 12f);
            L.points["corr_e_end"] = new Vector3(21.0f, 0f, 12f);
            L.points["end_observer"] = new Vector3(10.2f, 0f, 15.4f);
            L.points["exit_outside"] = new Vector3(15f, 0f, 31f);
            L.points["encounter_call"] = new Vector3(-12f, 1.5f, 12f);

            Vector3[] pp =
            {
                new Vector3(-19, 0, 12), new Vector3(-12, 0, 12), new Vector3(-5, 0, 12), new Vector3(2, 0, 12), new Vector3(9, 0, 12),
                new Vector3(16, 0, 12), new Vector3(20.5f, 0, 12), new Vector3(-1, 0, 6), new Vector3(-4, 0, 8.5f), new Vector3(-9, 0, 8.6f),
                new Vector3(-19, 0, 3.5f), new Vector3(8.5f, 0, 7.5f), new Vector3(-15, 0, 18), new Vector3(-11, 0, 21), new Vector3(5, 0, 18),
                new Vector3(15, 0, 19), new Vector3(19, 0, 21), new Vector3(-3, 0, 18), new Vector3(18.6f, 0, 7.5f), new Vector3(11, 0, 17)
            };
            L.patrolPoints.AddRange(pp);
        }

        // ================================================================ EL OBSERVADOR
        protected void BuildObserver()
        {
            var go = new GameObject("El_Observador");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0f, 30f);
            var body = ObserverBody.Build(go.transform);
            var ai = go.AddComponent<ObserverAI>();
            ai.Setup(L, body);
            L.observer = ai;
        }

        // ================================================================ PROTAGONISTA (introducción)
        protected void BuildAvatar()
        {
            var g = Geo.Group(root, "Protagonista_Intro", new Vector3(-7.4f, 0f, -29.4f), 30f);
            var legL = Geo.Group(g, "PiernaI", new Vector3(-0.11f, 0.95f, 0f), 0f);
            Geo.Prim(PrimitiveType.Capsule, legL, new Vector3(0f, -0.47f, 0f), new Vector3(0.15f, 0.47f, 0.15f), mBlack);
            var legR = Geo.Group(g, "PiernaD", new Vector3(0.11f, 0.95f, 0f), 0f);
            Geo.Prim(PrimitiveType.Capsule, legR, new Vector3(0f, -0.47f, 0f), new Vector3(0.15f, 0.47f, 0.15f), mBlack);
            Geo.Prim(PrimitiveType.Capsule, g, new Vector3(0f, 1.28f, 0f), new Vector3(0.44f, 0.42f, 0.3f), mCoat);
            Geo.Prim(PrimitiveType.Sphere, g, new Vector3(0f, 1.78f, 0f), new Vector3(0.21f, 0.25f, 0.23f), mSkin);
            Geo.Prim(PrimitiveType.Sphere, g, new Vector3(0f, 1.86f, -0.02f), new Vector3(0.23f, 0.15f, 0.24f), mBlack);
            var armL = Geo.Group(g, "BrazoI", new Vector3(-0.27f, 1.55f, 0f), 0f);
            Geo.Prim(PrimitiveType.Capsule, armL, new Vector3(0f, -0.33f, 0f), new Vector3(0.11f, 0.34f, 0.11f), mCoat);
            var armR = Geo.Group(g, "BrazoD", new Vector3(0.27f, 1.55f, 0f), 0f);
            Geo.Prim(PrimitiveType.Capsule, armR, new Vector3(0f, -0.33f, 0f), new Vector3(0.11f, 0.34f, 0.11f), mCoat);
            Geo.Prim(PrimitiveType.Cylinder, armR, new Vector3(0f, -0.68f, 0.06f), new Vector3(0.05f, 0.1f, 0.05f), mBlack);
            var fl = new GameObject("Linterna").AddComponent<Light>();
            fl.transform.SetParent(armR, false);
            fl.transform.localPosition = new Vector3(0f, -0.75f, 0.1f);
            fl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fl.type = LightType.Spot; fl.range = 18f; fl.spotAngle = 45f; fl.intensity = 2.8f; fl.color = new Color(1f, 0.95f, 0.85f);
            var av = g.gameObject.AddComponent<IntroAvatar>();
            av.legL = legL; av.legR = legR; av.armL = armL; av.armR = armR;
            L.avatar = av;
            g.gameObject.SetActive(false);
        }
    }
}

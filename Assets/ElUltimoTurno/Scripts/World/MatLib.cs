using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Crea materiales compatibles con el pipeline activo (URP o Built-in) usando el shader Lit del proyecto.
    /// </summary>
    public static class MatLib
    {
        static Shader lit;
        static Material particleTemplate;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void Configure(Material litTemplate, Material particle)
        {
            if (litTemplate != null && litTemplate.shader != null) lit = litTemplate.shader;
            particleTemplate = particle;
        }

        public static Shader Lit
        {
            get
            {
                if (lit == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var r = go.GetComponent<MeshRenderer>();
                    if (r != null && r.sharedMaterial != null) lit = r.sharedMaterial.shader;
                    Object.DestroyImmediate(go);
                    if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (lit == null) lit = Shader.Find("Standard");
                }
                return lit;
            }
        }

        public static Material Make(Color c, Texture2D tex = null, float smooth = 0.15f, float metal = 0f)
        {
            var m = new Material(Lit);
            SetColor(m, c);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 1f);
            return m;
        }

        public static Material Cached(string key, System.Func<Material> make)
        {
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = make();
            m.name = "EUT_" + key;
            cache[key] = m;
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static void SetEmission(Material m, Color c)
        {
            if (!m.HasProperty("_EmissionColor")) return;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        public static Material Emissive(Color baseC, Color emis)
        {
            var m = Make(baseC, null, 0.3f);
            SetEmission(m, emis);
            return m;
        }

        public static Material Particle(Color c)
        {
            Material m = null;
            if (particleTemplate != null) m = new Material(particleTemplate);
            else
            {
                string[] names = { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended", "Sprites/Default" };
                foreach (var n in names)
                {
                    var s = Shader.Find(n);
                    if (s != null) { m = new Material(s); break; }
                }
                if (m == null) m = Make(c);
            }
            SetColor(m, c);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c);
            return m;
        }
    }

    /// <summary>Lienzo simple para pintar texturas por código.</summary>
    public class Painter
    {
        public readonly int w, h;
        public readonly Color[] px;

        public Painter(int w, int h, Color fill)
        {
            this.w = w; this.h = h;
            px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = fill;
        }

        public void Blend(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            var o = px[i];
            px[i] = new Color(Mathf.Lerp(o.r, c.r, a), Mathf.Lerp(o.g, c.g, a), Mathf.Lerp(o.b, c.b, a), Mathf.Max(o.a, a * c.a));
        }

        public void Rect(int x0, int y0, int x1, int y1, Color c, float a = 1f)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) Blend(x, y, c, a);
        }

        public void Circle(float cx, float cy, float r, Color c, float a = 1f)
        {
            for (int y = (int)(cy - r - 1); y <= (int)(cy + r + 1); y++)
                for (int x = (int)(cx - r - 1); x <= (int)(cx + r + 1); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float k = Mathf.Clamp01(r - d + 0.5f);
                    if (k > 0) Blend(x, y, c, a * k);
                }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c, float a = 1f)
        {
            for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
                for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Blend(x, y, c, a);
                }
        }

        public void Line(float x0, float y0, float x1, float y1, float th, Color c, float a = 1f)
        {
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            int steps = Mathf.Max(1, (int)(len * 2f));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Circle(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), th * 0.5f, c, a * 0.5f);
            }
        }

        public Texture2D ToTex(bool clamp = false, bool mip = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
            t.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels(px);
            t.Apply(mip, false);
            return t;
        }
    }

    /// <summary>Texturas procedurales (sin archivos externos). Todas son repetibles sin costuras.</summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D C(string k, System.Func<Texture2D> f)
        {
            Texture2D t;
            if (cache.TryGetValue(k, out t) && t != null) return t;
            t = f(); t.name = "EUT_" + k;
            cache[k] = t;
            return t;
        }

        // ---- ruido repetible
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }
        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
        static float VNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int X0 = Mod(x0, period), X1 = Mod(x0 + 1, period), Y0 = Mod(y0, period), Y1 = Mod(y0 + 1, period);
            float a = Hash(X0, Y0, seed), b = Hash(X1, Y0, seed), c = Hash(X0, Y1, seed), d = Hash(X1, Y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        /// <summary>Ruido fractal repetible. u,v en [0,1).</summary>
        public static float Fbm(float u, float v, int basePeriod, int oct, int seed)
        {
            float s = 0, a = 0.5f, norm = 0; int per = basePeriod;
            for (int o = 0; o < oct; o++)
            {
                s += a * VNoise(u * per, v * per, per, seed + o * 13);
                norm += a; a *= 0.5f; per *= 2;
            }
            return s / norm;
        }

        static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        // ---- superficies
        public static Texture2D Floor { get { return C("floor", () =>
        {
            int S = 256; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                int tx = x / 64, ty = y / 64;
                bool alt = ((tx + ty) & 1) == 0;
                Color b = alt ? new Color(0.58f, 0.6f, 0.55f) : new Color(0.33f, 0.38f, 0.36f);
                int lx = x % 64, ly = y % 64;
                bool grout = lx < 2 || ly < 2;
                float dirt = Fbm(u, v, 4, 4, 3);
                float speck = Fbm(u, v, 64, 2, 7);
                Color c = grout ? new Color(0.11f, 0.11f, 0.1f) : Mul(b, 0.75f + 0.4f * speck);
                c = Color.Lerp(c, new Color(0.14f, 0.12f, 0.09f), Mathf.Clamp01((dirt - 0.45f) * 1.8f));
                p.px[y * S + x] = c;
            }
            var r = new System.Random(11);
            for (int k = 0; k < 6; k++)
            {
                float x = r.Next(S), y = r.Next(S);
                for (int s = 0; s < 6; s++) { float nx = x + r.Next(-14, 15), ny = y + r.Next(-14, 15); p.Line(x, y, nx, ny, 1f, new Color(0.08f, 0.08f, 0.07f), 0.8f); x = nx; y = ny; }
            }
            return p.ToTex();
        }); } }

        public static Texture2D Wall { get { return C("wall", () =>
        {
            int S = 256; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float hy = v * 3.2f;
                Color c;
                if (hy < 1.05f) c = new Color(0.19f, 0.29f, 0.27f);
                else if (hy < 1.12f) c = new Color(0.26f, 0.1f, 0.08f);
                else c = new Color(0.64f, 0.61f, 0.53f);
                float n = Fbm(u, v, 4, 5, 21);
                c = Mul(c, 0.7f + 0.45f * n);
                float grime = Fbm(u, v, 8, 3, 33);
                c = Color.Lerp(c, new Color(0.18f, 0.16f, 0.12f), Mathf.Clamp01((grime - 0.55f) * 1.6f));
                float peel = Fbm(u, v, 6, 3, 44);
                if (peel > 0.66f && hy > 1.2f) c = Color.Lerp(new Color(0.48f, 0.46f, 0.42f), new Color(0.3f, 0.28f, 0.25f), (peel - 0.66f) * 6f);
                if (hy < 0.12f) c = Mul(c, 0.55f + hy * 3.5f);
                p.px[y * S + x] = c;
            }
            var r = new System.Random(5);
            for (int k = 0; k < 22; k++)
            {
                int x = r.Next(S), y0 = r.Next(S / 2, S), len = r.Next(20, 140), wdt = r.Next(1, 4);
                for (int j = 0; j < len; j++)
                    for (int ww = 0; ww < wdt; ww++)
                        p.Blend((x + ww) % S, y0 - j, new Color(0.22f, 0.17f, 0.11f), 0.45f * (1f - (float)j / len));
            }
            return p.ToTex();
        }); } }

        public static Texture2D Ceiling { get { return C("ceil", () =>
        {
            int S = 256; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                bool line = (x % 128) < 2 || (y % 128) < 2;
                Color c = line ? new Color(0.2f, 0.2f, 0.19f) : Mul(new Color(0.58f, 0.57f, 0.52f), 0.8f + 0.3f * Fbm(u, v, 32, 2, 4));
                float st = Fbm(u, v, 3, 4, 9);
                if (st > 0.6f) c = Color.Lerp(c, new Color(0.35f, 0.26f, 0.15f), Mathf.Clamp01((st - 0.6f) * 4f));
                p.px[y * S + x] = c;
            }
            return p.ToTex();
        }); } }

        public static Texture2D Concrete { get { return C("concrete", () => Noise(256, new Color(0.4f, 0.39f, 0.37f), new Color(0.2f, 0.2f, 0.19f), 4, 61, true)); } }
        public static Texture2D Ground { get { return C("ground", () => Noise(256, new Color(0.13f, 0.16f, 0.09f), new Color(0.12f, 0.09f, 0.06f), 6, 71, false)); } }
        public static Texture2D Gravel { get { return C("gravel", () => Noise(256, new Color(0.32f, 0.3f, 0.27f), new Color(0.14f, 0.13f, 0.11f), 48, 81, false)); } }
        public static Texture2D Asphalt { get { return C("asphalt", () => Noise(256, new Color(0.13f, 0.13f, 0.14f), new Color(0.06f, 0.06f, 0.07f), 40, 91, false)); } }
        public static Texture2D Metal { get { return C("metal", () =>
        {
            int S = 128; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                Color c = Mul(new Color(0.45f, 0.46f, 0.47f), 0.8f + 0.25f * Fbm(u, v * 0.2f, 32, 2, 3));
                float rust = Fbm(u, v, 4, 4, 13);
                if (rust > 0.58f) c = Color.Lerp(c, new Color(0.35f, 0.17f, 0.07f), Mathf.Clamp01((rust - 0.58f) * 5f));
                p.px[y * S + x] = c;
            }
            return p.ToTex();
        }); } }
        public static Texture2D Wood { get { return C("wood", () =>
        {
            int S = 128; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float grain = Fbm(u * 1f, v, 8, 3, 17);
                float rings = Mathf.Sin((u * 40f + grain * 6f) * Mathf.PI) * 0.5f + 0.5f;
                Color c = Mul(new Color(0.34f, 0.22f, 0.13f), 0.7f + 0.25f * rings + 0.2f * grain);
                if (x % 32 < 1) c = Mul(c, 0.4f);
                p.px[y * S + x] = c;
            }
            return p.ToTex();
        }); } }
        public static Texture2D Fabric { get { return C("fabric", () => Noise(128, new Color(0.7f, 0.69f, 0.64f), new Color(0.5f, 0.45f, 0.32f), 4, 23, true)); } }
        public static Texture2D Bark { get { return C("bark", () =>
        {
            int S = 128; var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float n = Fbm(u, v * 0.15f, 16, 3, 5);
                p.px[y * S + x] = Mul(new Color(0.16f, 0.12f, 0.09f), 0.5f + n);
            }
            return p.ToTex();
        }); } }

        static Texture2D Noise(int S, Color a, Color b, int period, int seed, bool stains)
        {
            var p = new Painter(S, S, Color.white);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float n = Fbm(u, v, period, 4, seed);
                Color c = Color.Lerp(b, a, n * 1.3f - 0.1f);
                if (stains)
                {
                    float st = Fbm(u, v, 3, 3, seed + 100);
                    if (st > 0.6f) c = Color.Lerp(c, Mul(b, 0.7f), Mathf.Clamp01((st - 0.6f) * 3f));
                }
                c.a = 1f;
                p.px[y * S + x] = c;
            }
            return p.ToTex();
        }

        // ---- papeles, fotos y dibujos
        public static Texture2D PaperLines { get { return C("paper", () =>
        {
            int S = 128; var p = new Painter(S, S, new Color(0.84f, 0.8f, 0.69f));
            for (int y = 10; y < S - 12; y += 7) p.Rect(12, y, S - 12 - (y * 7) % 30, y + 2, new Color(0.25f, 0.23f, 0.22f), 0.7f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) p.Blend(x, y, new Color(0.5f, 0.42f, 0.25f), Mathf.Clamp01((Fbm((float)x / S, (float)y / S, 3, 3, 8) - 0.55f) * 2f));
            return p.ToTex(true);
        }); } }

        public static Texture2D Photo { get { return C("photo", () =>
        {
            int W = 256, H = 192;
            var p = new Painter(W, H, new Color(0.62f, 0.55f, 0.43f));
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float k = 0.85f + 0.2f * Fbm((float)x / W, (float)y / H, 4, 3, 2);
                Color c = y < 60 ? new Color(0.36f, 0.31f, 0.24f) : new Color(0.55f, 0.48f, 0.37f);
                p.px[y * W + x] = Mul(c, k);
            }
            p.Rect(20, 40, 236, 70, new Color(0.3f, 0.25f, 0.18f)); // mostrador
            float[] xs = { 30, 62, 94, 126, 158, 190, 222 };
            for (int i = 0; i < xs.Length; i++)
            {
                bool coat = i < 4;
                bool patient = i == 6;
                Color body = patient ? new Color(0.68f, 0.66f, 0.6f) : (coat ? new Color(0.8f, 0.76f, 0.66f) : new Color(0.25f, 0.22f, 0.18f));
                p.Rect((int)xs[i] - 11, 46, (int)xs[i] + 11, 112, body);
                p.Rect((int)xs[i] - 11, 30, (int)xs[i] - 5, 50, new Color(0.2f, 0.17f, 0.13f));
                p.Rect((int)xs[i] + 5, 30, (int)xs[i] + 11, 50, new Color(0.2f, 0.17f, 0.13f));
                p.Circle(xs[i], 124, 10, new Color(0.7f, 0.6f, 0.48f));
                p.Ellipse(xs[i], 131, 10, 4, new Color(0.22f, 0.18f, 0.13f));
                if (!patient) { p.Circle(xs[i] - 3, 125, 1.3f, new Color(0.15f, 0.12f, 0.1f)); p.Circle(xs[i] + 3, 125, 1.3f, new Color(0.15f, 0.12f, 0.1f)); }
            }
            var r = new System.Random(3);
            for (int k = 0; k < 70; k++)
            {
                float a = 222 + r.Next(-12, 13), b = 124 + r.Next(-12, 13);
                p.Line(a, b, 222 + r.Next(-13, 14), 124 + r.Next(-13, 14), 2.2f, new Color(0.04f, 0.04f, 0.06f), 0.9f);
            }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x - W / 2f) / (W / 2f), dy = (y - H / 2f) / (H / 2f);
                p.Blend(x, y, Color.black, Mathf.Clamp01((dx * dx + dy * dy) * 0.45f - 0.05f));
            }
            for (int k = 0; k < 8; k++) { int x = r.Next(W); p.Rect(x, 0, x + 1, H, new Color(0.85f, 0.8f, 0.7f), 0.25f); }
            p.Rect(0, 0, W, 6, new Color(0.9f, 0.88f, 0.82f)); p.Rect(0, H - 6, W, H, new Color(0.9f, 0.88f, 0.82f));
            p.Rect(0, 0, 6, H, new Color(0.9f, 0.88f, 0.82f)); p.Rect(W - 6, 0, W, H, new Color(0.9f, 0.88f, 0.82f));
            return p.ToTex(true);
        }); } }

        public static Texture2D Drawing(int variant)
        {
            return C("drawing" + variant, () =>
            {
                int S = 128; var p = new Painter(S, S, new Color(0.86f, 0.84f, 0.78f));
                var ink = new Color(0.05f, 0.05f, 0.06f);
                var red = new Color(0.6f, 0.05f, 0.04f);
                if (variant == 0)
                {
                    p.Line(64, 18, 64, 92, 3, ink); p.Ellipse(64, 100, 7, 11, ink);
                    p.Line(64, 86, 44, 22, 2.5f, ink); p.Line(64, 86, 84, 22, 2.5f, ink);
                    p.Line(64, 18, 54, 4, 2.5f, ink); p.Line(64, 18, 74, 4, 2.5f, ink);
                    p.Circle(61, 101, 1.6f, new Color(1f, 0.9f, 0.8f)); p.Circle(67, 101, 1.6f, new Color(1f, 0.9f, 0.8f));
                    p.Line(18, 8, 18, 34, 2, ink); p.Circle(18, 39, 5, ink);
                    p.Line(10, 44, 26, 44, 1.5f, red);
                }
                else if (variant == 1)
                {
                    p.Line(10, 4, 54, 64, 2, ink); p.Line(118, 4, 74, 64, 2, ink);
                    p.Line(10, 124, 54, 76, 2, ink); p.Line(118, 124, 74, 76, 2, ink);
                    p.Rect(54, 64, 74, 76, ink, 0.25f);
                    p.Line(64, 62, 64, 74, 1.5f, ink); p.Circle(64, 76, 1.5f, ink);
                    p.Circle(62, 75, 0.8f, red); p.Circle(66, 75, 0.8f, red);
                }
                else
                {
                    var r = new System.Random(variant * 7);
                    for (int k = 0; k < 26; k++)
                    {
                        float x = r.Next(10, 118), y = r.Next(10, 118);
                        p.Ellipse(x, y, 7, 4, ink); p.Circle(x, y, 2, new Color(0.85f, 0.83f, 0.78f)); p.Circle(x, y, 1, red);
                    }
                }
                return p.ToTex(true);
            });
        }

        public static Texture2D Static { get { return C("static", () =>
        {
            int S = 64; var p = new Painter(S, S, Color.black);
            var r = new System.Random(1);
            for (int i = 0; i < p.px.Length; i++) { float g = (float)r.NextDouble(); p.px[i] = new Color(g, g, g, 1f); }
            var t = p.ToTex(false, false);
            t.filterMode = FilterMode.Point;
            return t;
        }); } }
    }
}

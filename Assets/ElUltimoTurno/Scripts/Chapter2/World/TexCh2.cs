using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>Texturas procedurales del Capítulo 2 (dibujos infantiles, manchas, monitores...).</summary>
    public static class TexCh2
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D C(string k, System.Func<Texture2D> f)
        {
            Texture2D t;
            if (cache.TryGetValue(k, out t) && t != null) return t;
            t = f(); t.name = "EUT2_" + k;
            cache[k] = t;
            return t;
        }

        // Dígitos 5x7 para escribir números dentro de las texturas.
        static readonly string[] Digits =
        {
            ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.", "..#..|.##..|..#..|..#..|..#..|..#..|.###.",
            ".###.|#...#|....#|...#.|..#..|.#...|#####", "####.|....#|....#|.###.|....#|....#|####.",
            "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.", "#####|#....|####.|....#|....#|#...#|.###.",
            ".###.|#....|#....|####.|#...#|#...#|.###.", "#####|....#|...#.|..#..|.#...|.#...|.#...",
            ".###.|#...#|#...#|.###.|#...#|#...#|.###.", ".###.|#...#|#...#|.####|....#|....#|.###.",
        };

        /// <summary>Escribe un número con trazo de cera (y crece hacia arriba en la textura).</summary>
        static void Number(Painter p, string s, float x, float y, float px, Color c, int seed)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < s.Length; i++)
            {
                int d = s[i] - '0';
                if (d < 0 || d > 9) continue;
                var rows = Digits[d].Split('|');
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if (rows[row][col] != '#') continue;
                        float cx = x + (i * 6 + col) * px + (float)(r.NextDouble() - 0.5) * px * 0.3f;
                        float cy = y + (6 - row) * px + (float)(r.NextDouble() - 0.5) * px * 0.3f;
                        p.Circle(cx, cy, px * 0.62f, c, 0.9f);
                    }
            }
        }

        static void Bed(Painter p, float x, float y, float w, Color ink)
        {
            p.Line(x, y, x + w, y, 2.2f, ink);
            p.Line(x, y, x, y + w * 0.55f, 2.2f, ink);
            p.Line(x + w, y, x + w, y + w * 0.3f, 2.2f, ink);
            p.Line(x, y + w * 0.22f, x + w, y + w * 0.22f, 1.6f, ink);
            p.Ellipse(x + w * 0.18f, y + w * 0.32f, w * 0.12f, w * 0.06f, new Color(0.85f, 0.85f, 0.9f));
            p.Line(x + 2, y - 8, x + 2, y, 1.6f, ink);
            p.Line(x + w - 2, y - 8, x + w - 2, y, 1.6f, ink);
        }

        static void Nurse(Painter p, float x, float y, float h, Color ink, Color red)
        {
            // vestido
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f;
                p.Line(x - h * 0.08f - t * h * 0.1f, y + h * 0.45f - t * h * 0.45f, x + h * 0.08f + t * h * 0.1f, y + h * 0.45f - t * h * 0.45f, 1.4f, new Color(0.92f, 0.92f, 0.95f));
            }
            p.Line(x - h * 0.18f, y, x + h * 0.18f, y, 1.8f, ink);
            p.Line(x - h * 0.08f, y + h * 0.45f, x - h * 0.18f, y, 1.8f, ink);
            p.Line(x + h * 0.08f, y + h * 0.45f, x + h * 0.18f, y, 1.8f, ink);
            p.Line(x, y + h * 0.45f, x, y + h * 0.72f, 2.4f, ink);
            // brazos largos
            p.Line(x, y + h * 0.66f, x - h * 0.28f, y + h * 0.3f, 1.8f, ink);
            p.Line(x, y + h * 0.66f, x + h * 0.34f, y + h * 0.52f, 1.8f, ink);
            // cabeza con pelo negro
            p.Circle(x, y + h * 0.8f, h * 0.09f, new Color(0.95f, 0.93f, 0.9f));
            p.Circle(x, y + h * 0.8f, h * 0.09f, ink, 0.25f);
            for (int i = -3; i <= 3; i++) p.Line(x + i * h * 0.02f, y + h * 0.88f, x + i * h * 0.03f, y + h * 0.64f, 1.3f, ink);
            // cofia con cruz
            p.Rect((int)(x - h * 0.08f), (int)(y + h * 0.88f), (int)(x + h * 0.08f), (int)(y + h * 0.95f), new Color(0.95f, 0.95f, 0.95f));
            p.Rect((int)(x - 1), (int)(y + h * 0.885f), (int)(x + 2), (int)(y + h * 0.945f), red);
            p.Rect((int)(x - 4), (int)(y + h * 0.905f), (int)(x + 5), (int)(y + h * 0.925f), red);
        }

        static void PaperBase(Painter p, int seed)
        {
            int W = p.w, H = p.h;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float n = Tex.Fbm((float)x / W, (float)y / H, 4, 3, seed);
                p.px[y * W + x] = Color.Lerp(new Color(0.9f, 0.88f, 0.82f), new Color(0.76f, 0.7f, 0.58f), n * 0.7f);
            }
        }

        /// <summary>
        /// 0: dibujo infantil (EVIDENCIA 2): figura de blanco junto a 4 camas con los números 016 008 011 013 y un «4».
        /// 1: dibujos de pared de la niña (casa, sol, figuras).  2: rayas de un calendario hecho a mano.
        /// 3: dibujo de pared «la señora de blanco».
        /// </summary>
        public static Texture2D Drawing(int v)
        {
            return C("draw" + v, () =>
            {
                int W = 256, H = 192;
                var p = new Painter(W, H, Color.white);
                PaperBase(p, 40 + v);
                var ink = new Color(0.08f, 0.08f, 0.1f);
                var red = new Color(0.75f, 0.08f, 0.06f);
                var blue = new Color(0.15f, 0.25f, 0.6f);
                if (v == 0)
                {
                    p.Line(6, 22, W - 6, 22, 2f, new Color(0.35f, 0.25f, 0.15f));
                    Nurse(p, 30, 24, 150, ink, red);
                    string[] nums = { "016", "008", "011", "013" };
                    for (int i = 0; i < 4; i++)
                    {
                        float bx = 62 + i * 47;
                        Bed(p, bx, 40, 38, blue);
                        Number(p, nums[i], bx + 1, 78, 2.1f, red, 9 + i);
                    }
                    p.Line(64, 112, 56, 102, 1.6f, ink); // la figura señala la primera cama
                    Number(p, "4", 210, 120, 7f, red, 3);
                    for (int k = 0; k < 4; k++) Number(p, "4", 210 + k * 0.6f, 120 + k * 0.5f, 7f, red, 30 + k);
                }
                else if (v == 1)
                {
                    p.Circle(214, 160, 16, new Color(0.95f, 0.75f, 0.1f));
                    for (int k = 0; k < 10; k++) { float a = k * 0.628f; p.Line(214 + Mathf.Cos(a) * 20, 160 + Mathf.Sin(a) * 20, 214 + Mathf.Cos(a) * 30, 160 + Mathf.Sin(a) * 30, 2f, new Color(0.95f, 0.75f, 0.1f)); }
                    p.Rect(40, 30, 120, 90, new Color(0.7f, 0.3f, 0.2f));
                    p.Line(30, 90, 80, 135, 3f, ink); p.Line(130, 90, 80, 135, 3f, ink);
                    p.Rect(70, 30, 90, 62, new Color(0.3f, 0.2f, 0.1f));
                    for (int i = 0; i < 3; i++)
                    {
                        float fx = 150 + i * 26;
                        p.Circle(fx, 70, 7, ink, 0.8f); p.Line(fx, 63, fx, 38, 2f, ink);
                        p.Line(fx, 38, fx - 8, 24, 2f, ink); p.Line(fx, 38, fx + 8, 24, 2f, ink);
                        p.Line(fx - 10, 55, fx + 10, 55, 2f, ink);
                    }
                    p.Line(10, 22, W - 10, 22, 3f, new Color(0.2f, 0.55f, 0.2f));
                }
                else if (v == 2)
                {
                    for (int g = 0; g < 26; g++)
                    {
                        float gx = 14 + (g % 9) * 26, gy = 20 + (g / 9) * 56;
                        for (int k = 0; k < 4; k++) p.Line(gx + k * 4, gy, gx + k * 4 + 1, gy + 36, 1.4f, ink);
                        p.Line(gx - 3, gy + 6, gx + 17, gy + 30, 1.4f, ink);
                    }
                }
                else
                {
                    Nurse(p, 128, 12, 170, ink, red);
                    for (int k = 0; k < 18; k++) { float a = k * 0.35f; p.Line(128 + Mathf.Cos(a) * 92, 100 + Mathf.Sin(a) * 82, 128 + Mathf.Cos(a + 0.2f) * 96, 100 + Mathf.Sin(a + 0.2f) * 86, 2f, red, 0.6f); }
                }
                return p.ToTex(true);
            });
        }

        /// <summary>Mancha (sangre ficticia / humedad) con canal alfa.</summary>
        public static Texture2D Stain(int seed)
        {
            return C("stain" + seed, () =>
            {
                int S = 128;
                var p = new Painter(S, S, new Color(0.25f, 0.02f, 0.02f, 0f));
                var r = new System.Random(seed);
                for (int k = 0; k < 14; k++)
                {
                    float x = 64 + (float)(r.NextDouble() - 0.5) * 50, y = 64 + (float)(r.NextDouble() - 0.5) * 50;
                    float rad = 6 + (float)r.NextDouble() * 22;
                    for (int yy = (int)(y - rad); yy <= (int)(y + rad); yy++)
                        for (int xx = (int)(x - rad); xx <= (int)(x + rad); xx++)
                        {
                            if (xx < 0 || yy < 0 || xx >= S || yy >= S) continue;
                            float d = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)) / rad;
                            if (d > 1f) continue;
                            int i = yy * S + xx;
                            float a = Mathf.Clamp01((1f - d) * 2.2f) * (0.65f + 0.35f * Tex.Fbm((float)xx / S, (float)yy / S, 8, 2, seed));
                            p.px[i] = new Color(0.24f + 0.06f * (float)r.NextDouble(), 0.015f, 0.015f, Mathf.Max(p.px[i].a, a * 0.9f));
                        }
                }
                for (int k = 0; k < 9; k++)
                {
                    float x = (float)r.NextDouble() * S, y = (float)r.NextDouble() * S;
                    p.Circle(x, y, 1.5f + (float)r.NextDouble() * 3f, new Color(0.22f, 0.01f, 0.01f, 1f), 0.9f);
                }
                for (int i = 0; i < p.px.Length; i++) if (p.px[i].a < 0.02f) p.px[i].a = 0f;
                var t = p.ToTex(true);
                return t;
            });
        }

        /// <summary>Fondo de monitor apagado con líneas de barrido.</summary>
        public static Texture2D Scanlines
        {
            get
            {
                return C("scan", () =>
                {
                    int S = 64; var p = new Painter(S, S, new Color(0, 0, 0, 0));
                    for (int y = 0; y < S; y += 2) for (int x = 0; x < S; x++) p.px[y * S + x] = new Color(0, 0, 0, 0.28f);
                    var t = p.ToTex(false, false);
                    t.wrapMode = TextureWrapMode.Repeat;
                    return t;
                });
            }
        }

        /// <summary>Tela del uniforme de La Enfermera (blanco sucio, manchado).</summary>
        public static Texture2D Uniform
        {
            get
            {
                return C("uniform", () =>
                {
                    int S = 128; var p = new Painter(S, S, Color.white);
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                    {
                        float u = (float)x / S, v = (float)y / S;
                        float n = Tex.Fbm(u, v, 8, 3, 77);
                        float st = Tex.Fbm(u, v, 3, 4, 78);
                        Color c = Color.Lerp(new Color(0.78f, 0.77f, 0.72f), new Color(0.6f, 0.57f, 0.5f), n);
                        if (st > 0.62f) c = Color.Lerp(c, new Color(0.3f, 0.06f, 0.05f), Mathf.Clamp01((st - 0.62f) * 4f));
                        if (y % 32 < 1) c *= 0.85f;
                        c.a = 1f;
                        p.px[y * S + x] = c;
                    }
                    return p.ToTex();
                });
            }
        }

        /// <summary>Bata de paciente (gris azulado con estampado tenue).</summary>
        public static Texture2D Gown
        {
            get
            {
                return C("gown", () =>
                {
                    int S = 128; var p = new Painter(S, S, Color.white);
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                    {
                        float n = Tex.Fbm((float)x / S, (float)y / S, 8, 3, 91);
                        Color c = Color.Lerp(new Color(0.55f, 0.62f, 0.66f), new Color(0.38f, 0.42f, 0.44f), n);
                        if ((x / 8 + y / 8) % 4 == 0 && (x % 8 == 3) && (y % 8 == 3)) c *= 0.7f;
                        c.a = 1f;
                        p.px[y * S + x] = c;
                    }
                    return p.ToTex();
                });
            }
        }
    }

    /// <summary>Materiales extra del Capítulo 2 (transparentes: cristales y manchas).</summary>
    public static class MatLibCh2
    {
        static Material transparentTemplate;
        static bool searched;

        /// <summary>
        /// Plantilla transparente: Resources/ElUltimoTurno/Materiales/EUT_Transparente (la crea el configurador del editor;
        /// al estar en Resources, su variante de shader siempre se incluye en la compilación).
        /// </summary>
        static Material Template
        {
            get
            {
                if (!searched)
                {
                    searched = true;
                    transparentTemplate = Resources.Load<Material>("ElUltimoTurno/Materiales/EUT_Transparente");
                }
                return transparentTemplate;
            }
        }

        /// <summary>Configura un material Lit (URP o Standard) como transparente.</summary>
        public static void MakeTransparent(Material m)
        {
            if (m == null) return;
            // URP Lit
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            // Standard
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            // comunes
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 1f);      // One (alfa premultiplicado)
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 10f);     // OneMinusSrcAlpha
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
        }

        public static Material Transparent(Color c, Texture2D tex, float smooth)
        {
            Material m;
            if (Template != null) m = new Material(Template);
            else { m = MatLib.Make(c); MakeTransparent(m); }
            MatLib.SetColor(m, c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            return m;
        }

        public static Material Glass
        {
            get { return MatLib.Cached("c2_glass", () => Transparent(new Color(0.55f, 0.62f, 0.66f, 0.16f), null, 0.92f)); }
        }

        public static Material DirtyGlass
        {
            get { return MatLib.Cached("c2_glass_dirty", () => Transparent(new Color(0.42f, 0.44f, 0.4f, 0.32f), null, 0.75f)); }
        }

        public static Material Stain(int seed)
        {
            return MatLib.Cached("c2_stain" + seed, () => Transparent(Color.white, TexCh2.Stain(seed), 0.6f));
        }
    }
}

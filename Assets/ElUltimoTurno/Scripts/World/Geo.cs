using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>Utilidades de geometría: cajas con UV en metros, lotes de mallas y texto de píxeles en 3D.</summary>
    public static class Geo
    {
        public static Transform Group(Transform parent, string name, Vector3 pos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go.transform;
        }

        /// <summary>Caja con UVs en coordenadas de mundo (la textura se repite cada tu x tv metros).</summary>
        public static GameObject Box(Transform parent, Vector3 center, Vector3 size, Material m, float tu = 1f, float tv = 1f, bool collider = true, string name = "Box")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var b = new Batch();
            b.AddBox(Vector3.zero, size, tu, tv, Quaternion.identity, center);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = false, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(t);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        public static GameObject Quad(Transform parent, Vector3 center, Vector3 normal, Vector2 size, Material m, string name = "Quad")
        {
            var b = new Batch();
            b.AddQuad(center, normal, size, Vector3.up);
            return b.Build(parent, name, m, false);
        }

        public static void InvisibleWall(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Limite");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Acumula muchas cajas/quads en una única malla (rendimiento).</summary>
        public class Batch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tr = new List<int>();
            public int Count { get { return v.Count; } }

            static readonly Vector3[] Normals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };

            public void AddBox(Vector3 c, Vector3 size, float tu = 1f, float tv = 1f, Quaternion? rot = null, Vector3? uvOffset = null)
            {
                Quaternion q = rot.HasValue ? rot.Value : Quaternion.identity;
                Vector3 off = uvOffset.HasValue ? uvOffset.Value : c;
                Vector3 h = size * 0.5f;
                foreach (var nn in Normals)
                {
                    Vector3 up = Mathf.Abs(nn.y) > 0.5f ? Vector3.forward : Vector3.up;
                    Vector3 f = -nn;
                    Vector3 t = Vector3.Cross(up, f);
                    float ht = Mathf.Abs(t.x) * h.x + Mathf.Abs(t.y) * h.y + Mathf.Abs(t.z) * h.z;
                    float hb = Mathf.Abs(up.x) * h.x + Mathf.Abs(up.y) * h.y + Mathf.Abs(up.z) * h.z;
                    float hn = Mathf.Abs(nn.x) * h.x + Mathf.Abs(nn.y) * h.y + Mathf.Abs(nn.z) * h.z;
                    Vector3 fc = nn * hn;
                    Vector3[] corners = { fc - t * ht - up * hb, fc - t * ht + up * hb, fc + t * ht + up * hb, fc + t * ht - up * hb };
                    int b0 = v.Count;
                    foreach (var co in corners)
                    {
                        Vector3 local = co;
                        Vector3 w = local + off;
                        v.Add(c + q * local);
                        n.Add(q * nn);
                        uv.Add(new Vector2(Vector3.Dot(w, t) / tu, Vector3.Dot(w, up) / tv));
                    }
                    tr.Add(b0); tr.Add(b0 + 1); tr.Add(b0 + 2);
                    tr.Add(b0); tr.Add(b0 + 2); tr.Add(b0 + 3);
                }
            }

            /// <summary>Quad de una sola cara, visible desde el lado al que apunta "normal".</summary>
            public void AddQuad(Vector3 c, Vector3 normal, Vector2 size, Vector3 up, Vector2? uv0 = null, Vector2? uv1 = null)
            {
                normal.Normalize();
                if (Mathf.Abs(Vector3.Dot(up, normal)) > 0.99f) up = Vector3.forward;
                Vector3 f = -normal;
                Vector3 t = Vector3.Cross(up, f).normalized;
                Vector3 b = Vector3.Cross(f, t).normalized;
                b = -b; // b apunta "arriba" para el observador
                if (Vector3.Dot(b, up) < 0) b = -b;
                Vector2 a0 = uv0.HasValue ? uv0.Value : Vector2.zero;
                Vector2 a1 = uv1.HasValue ? uv1.Value : Vector2.one;
                float hx = size.x * 0.5f, hy = size.y * 0.5f;
                int b0 = v.Count;
                v.Add(c - t * hx - b * hy); uv.Add(new Vector2(a0.x, a0.y));
                v.Add(c - t * hx + b * hy); uv.Add(new Vector2(a0.x, a1.y));
                v.Add(c + t * hx + b * hy); uv.Add(new Vector2(a1.x, a1.y));
                v.Add(c + t * hx - b * hy); uv.Add(new Vector2(a1.x, a0.y));
                for (int i = 0; i < 4; i++) n.Add(normal);
                tr.Add(b0); tr.Add(b0 + 1); tr.Add(b0 + 2);
                tr.Add(b0); tr.Add(b0 + 2); tr.Add(b0 + 3);
            }

            public Mesh ToMesh()
            {
                var m = new Mesh();
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(tr, 0);
                m.RecalculateBounds();
                return m;
            }

            public GameObject Build(Transform parent, string name, Material m, bool meshCollider)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = ToMesh();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
                if (meshCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                return go;
            }
        }

        // ------------------------------------------------------------------ texto de píxeles
        static Dictionary<char, string[]> font;

        static void InitFont()
        {
            font = new Dictionary<char, string[]>();
            string data =
                "A:.###.|#...#|#...#|#####|#...#|#...#|#...#;" +
                "B:####.|#...#|#...#|####.|#...#|#...#|####.;" +
                "C:.###.|#...#|#....|#....|#....|#...#|.###.;" +
                "D:####.|#...#|#...#|#...#|#...#|#...#|####.;" +
                "E:#####|#....|#....|####.|#....|#....|#####;" +
                "F:#####|#....|#....|####.|#....|#....|#....;" +
                "G:.###.|#...#|#....|#.###|#...#|#...#|.###.;" +
                "H:#...#|#...#|#...#|#####|#...#|#...#|#...#;" +
                "I:.###.|..#..|..#..|..#..|..#..|..#..|.###.;" +
                "J:..###|...#.|...#.|...#.|...#.|#..#.|.##..;" +
                "K:#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#;" +
                "L:#....|#....|#....|#....|#....|#....|#####;" +
                "M:#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#;" +
                "N:#...#|#...#|##..#|#.#.#|#..##|#...#|#...#;" +
                "Ñ:.##.#|#.##.|#...#|##..#|#.#.#|#..##|#...#;" +
                "O:.###.|#...#|#...#|#...#|#...#|#...#|.###.;" +
                "P:####.|#...#|#...#|####.|#....|#....|#....;" +
                "Q:.###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#;" +
                "R:####.|#...#|#...#|####.|#.#..|#..#.|#...#;" +
                "S:.####|#....|#....|.###.|....#|....#|####.;" +
                "T:#####|..#..|..#..|..#..|..#..|..#..|..#..;" +
                "U:#...#|#...#|#...#|#...#|#...#|#...#|.###.;" +
                "V:#...#|#...#|#...#|#...#|#...#|.#.#.|..#..;" +
                "W:#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.;" +
                "X:#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#;" +
                "Y:#...#|#...#|.#.#.|..#..|..#..|..#..|..#..;" +
                "Z:#####|....#|...#.|..#..|.#...|#....|#####;" +
                "0:.###.|#...#|#..##|#.#.#|##..#|#...#|.###.;" +
                "1:..#..|.##..|..#..|..#..|..#..|..#..|.###.;" +
                "2:.###.|#...#|....#|...#.|..#..|.#...|#####;" +
                "3:####.|....#|....#|.###.|....#|....#|####.;" +
                "4:...#.|..##.|.#.#.|#..#.|#####|...#.|...#.;" +
                "5:#####|#....|####.|....#|....#|#...#|.###.;" +
                "6:.###.|#....|#....|####.|#...#|#...#|.###.;" +
                "7:#####|....#|...#.|..#..|.#...|.#...|.#...;" +
                "8:.###.|#...#|#...#|.###.|#...#|#...#|.###.;" +
                "9:.###.|#...#|#...#|.####|....#|....#|.###.;" +
                "::.....|..#..|..#..|.....|..#..|..#..|.....;" +
                ".:.....|.....|.....|.....|.....|.##..|.##..;" +
                ",:.....|.....|.....|.....|..##.|..#..|.#...;" +
                "-:.....|.....|.....|.###.|.....|.....|.....;" +
                "!:..#..|..#..|..#..|..#..|..#..|.....|..#..;" +
                "?:.###.|#...#|....#|...#.|..#..|.....|..#..;" +
                "/:....#|....#|...#.|..#..|.#...|#....|#....;" +
                "<:.....|..#..|.#...|#####|.#...|..#..|.....;" +
                ">:.....|..#..|...#.|#####|...#.|..#..|.....";
            foreach (var entry in data.Split(';'))
            {
                if (entry.Length < 3) continue;
                char c = entry[0];
                font[c] = entry.Substring(2).Split('|');
            }
        }

        static char Normalize(char c)
        {
            c = char.ToUpperInvariant(c);
            switch (c)
            {
                case 'Á': return 'A';
                case 'É': return 'E';
                case 'Í': return 'I';
                case 'Ó': return 'O';
                case 'Ú': case 'Ü': return 'U';
                default: return c;
            }
        }

        /// <summary>
        /// Texto 3D construido con quads (iluminado y ocluido como cualquier otra superficie).
        /// "normal" es la dirección hacia la que mira el texto (hacia el lector).
        /// </summary>
        public static GameObject PixelText(Transform parent, string text, Vector3 center, Vector3 normal, float pixel, Material m, string name = "Texto")
        {
            if (font == null) InitFont();
            var lines = text.Split('\n');
            normal.Normalize();
            Vector3 up = Vector3.up;
            if (Mathf.Abs(normal.y) > 0.9f) up = Vector3.forward;
            Vector3 right = Vector3.Cross(up, -normal).normalized;
            Vector3 upv = Vector3.Cross(-normal, right).normalized;
            if (Vector3.Dot(upv, up) < 0) upv = -upv;

            var b = new Batch();
            float lineH = 9f * pixel;
            float totalH = lines.Length * lineH - 2f * pixel;
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                float width = line.Length * 6f * pixel - pixel;
                float x0 = -width * 0.5f;
                float yTop = totalH * 0.5f - li * lineH;
                for (int ci = 0; ci < line.Length; ci++)
                {
                    char ch = Normalize(line[ci]);
                    string[] g;
                    if (!font.TryGetValue(ch, out g)) continue;
                    for (int row = 0; row < 7; row++)
                    {
                        string r = g[row];
                        int col = 0;
                        while (col < 5)
                        {
                            if (col >= r.Length || r[col] != '#') { col++; continue; }
                            int start = col;
                            while (col < 5 && col < r.Length && r[col] == '#') col++;
                            int run = col - start;
                            float cx = x0 + (ci * 6 + start + run * 0.5f) * pixel;
                            float cy = yTop - (row + 0.5f) * pixel;
                            Vector3 pc = center + right * cx + upv * cy;
                            b.AddQuad(pc, normal, new Vector2(run * pixel, pixel), upv);
                        }
                    }
                }
            }
            var go = b.Build(parent, name, m, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}

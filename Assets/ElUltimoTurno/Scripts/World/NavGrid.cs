using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Rejilla de navegación propia (A*) generada a partir de los colliders del nivel.
    /// No depende del paquete AI Navigation, por lo que funciona en cualquier proyecto de Unity 6.
    /// </summary>
    public class NavGrid
    {
        public Vector3 origin;
        public float cell = 0.5f;
        public int w, h;
        bool[] walk;
        bool[] blocked;
        readonly List<Door> doors = new List<Door>();
        readonly List<List<int>> doorCells = new List<List<int>>();

        float[] gScore;
        int[] came;
        int[] stamp;
        byte[] closed;
        int curStamp;

        public void Bake(Vector3 min, Vector3 max, List<Door> doorList)
        {
            origin = new Vector3(min.x, 0f, min.z);
            w = Mathf.CeilToInt((max.x - min.x) / cell);
            h = Mathf.CeilToInt((max.z - min.z) / cell);
            int n = w * h;
            walk = new bool[n]; blocked = new bool[n];
            gScore = new float[n]; came = new int[n]; stamp = new int[n]; closed = new byte[n];

            foreach (var d in doorList) d.SetCollidersEnabled(false);
            Physics.SyncTransforms();
            Vector3 half = new Vector3(0.27f, 0.55f, 0.27f);
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    Vector3 c = CellCenter(x, z) + Vector3.up * 1.0f;
                    walk[z * w + x] = !Physics.CheckBox(c, half, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                }
            foreach (var d in doorList) d.SetCollidersEnabled(true);

            doors.Clear(); doorCells.Clear();
            foreach (var d in doorList)
            {
                var list = new List<int>();
                float hx = d.alongX ? d.width * 0.5f + 0.1f : 0.65f;
                float hz = d.alongX ? 0.65f : d.width * 0.5f + 0.1f;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                    {
                        Vector3 c = CellCenter(x, z);
                        if (Mathf.Abs(c.x - d.doorwayCenter.x) <= hx && Mathf.Abs(c.z - d.doorwayCenter.z) <= hz) list.Add(z * w + x);
                    }
                doors.Add(d); doorCells.Add(list);
            }
            RefreshDoors();
        }

        public void RefreshDoors()
        {
            if (blocked == null) return;
            for (int i = 0; i < blocked.Length; i++) blocked[i] = false;
            for (int k = 0; k < doors.Count; k++)
            {
                var d = doors[k];
                if (d == null || !d.locked) continue;
                foreach (var i in doorCells[k]) blocked[i] = true;
            }
        }

        public Vector3 CellCenter(int x, int z)
        {
            return new Vector3(origin.x + (x + 0.5f) * cell, 0f, origin.z + (z + 0.5f) * cell);
        }

        public bool ToCell(Vector3 p, out int x, out int z)
        {
            x = Mathf.FloorToInt((p.x - origin.x) / cell);
            z = Mathf.FloorToInt((p.z - origin.z) / cell);
            return x >= 0 && z >= 0 && x < w && z < h;
        }

        bool Ok(int x, int z)
        {
            if (x < 0 || z < 0 || x >= w || z >= h) return false;
            int i = z * w + x;
            return walk[i] && !blocked[i];
        }

        public bool IsWalkable(Vector3 p)
        {
            int x, z;
            return ToCell(p, out x, out z) && Ok(x, z);
        }

        public bool Inside(Vector3 p)
        {
            int x, z;
            return ToCell(p, out x, out z);
        }

        int NearestIndex(Vector3 p)
        {
            int x, z;
            ToCell(p, out x, out z);
            x = Mathf.Clamp(x, 0, w - 1); z = Mathf.Clamp(z, 0, h - 1);
            if (Ok(x, z)) return z * w + x;
            for (int r = 1; r < 12; r++)
            {
                int best = -1; float bd = float.MaxValue;
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                        int nx = x + dx, nz = z + dz;
                        if (!Ok(nx, nz)) continue;
                        float d = (CellCenter(nx, nz) - new Vector3(p.x, 0f, p.z)).sqrMagnitude;
                        if (d < bd) { bd = d; best = nz * w + nx; }
                    }
                if (best >= 0) return best;
            }
            return -1;
        }

        public Vector3 NearestWalkable(Vector3 p)
        {
            int i = NearestIndex(p);
            return i < 0 ? p : CellCenter(i % w, i / w);
        }

        public Vector3 RandomNear(Vector3 p, float radius)
        {
            for (int k = 0; k < 30; k++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                Vector3 c = new Vector3(p.x + r.x, 0f, p.z + r.y);
                if (IsWalkable(c)) return NearestWalkable(c);
            }
            return NearestWalkable(p);
        }

        public bool LineWalkable(Vector3 a, Vector3 b)
        {
            float d = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(d / 0.2f));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / steps);
                if (!IsWalkable(p)) return false;
            }
            return true;
        }

        // --- montículo binario mínimo
        readonly List<int> heap = new List<int>();
        float[] fScore;

        void HeapPush(int i)
        {
            heap.Add(i);
            int c = heap.Count - 1;
            while (c > 0)
            {
                int p = (c - 1) / 2;
                if (fScore[heap[p]] <= fScore[heap[c]]) break;
                int t = heap[p]; heap[p] = heap[c]; heap[c] = t; c = p;
            }
        }

        int HeapPop()
        {
            int top = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            int c = 0;
            while (true)
            {
                int l = c * 2 + 1, r = l + 1, m = c;
                if (l < heap.Count && fScore[heap[l]] < fScore[heap[m]]) m = l;
                if (r < heap.Count && fScore[heap[r]] < fScore[heap[m]]) m = r;
                if (m == c) break;
                int t = heap[m]; heap[m] = heap[c]; heap[c] = t; c = m;
            }
            return top;
        }

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public List<Vector3> FindPath(Vector3 from, Vector3 to)
        {
            if (walk == null) return null;
            int s = NearestIndex(from), g = NearestIndex(to);
            if (s < 0 || g < 0) return null;
            var result = new List<Vector3>();
            if (s == g) { result.Add(CellCenter(g % w, g / w)); return result; }
            if (fScore == null || fScore.Length != w * h) fScore = new float[w * h];

            curStamp++;
            heap.Clear();
            int gx = g % w, gz = g / w;
            gScore[s] = 0f; came[s] = -1; stamp[s] = curStamp; closed[s] = 0;
            fScore[s] = Heur(s % w, s / w, gx, gz);
            HeapPush(s);
            int iterations = 0;
            bool found = false;
            while (heap.Count > 0 && iterations < 20000)
            {
                iterations++;
                int cur = HeapPop();
                if (cur == g) { found = true; break; }
                if (closed[cur] == 1 && stamp[cur] == curStamp) continue;
                closed[cur] = 1;
                int cx = cur % w, cz = cur / w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (!Ok(nx, nz)) continue;
                    if (k >= 4 && (!Ok(cx + DX[k], cz) || !Ok(cx, cz + DZ[k]))) continue;
                    int ni = nz * w + nx;
                    float cost = gScore[cur] + (k >= 4 ? 1.4142f : 1f);
                    if (stamp[ni] != curStamp) { stamp[ni] = curStamp; gScore[ni] = float.MaxValue; closed[ni] = 0; }
                    if (closed[ni] == 1) continue;
                    if (cost < gScore[ni])
                    {
                        gScore[ni] = cost; came[ni] = cur;
                        fScore[ni] = cost + Heur(nx, nz, gx, gz);
                        HeapPush(ni);
                    }
                }
            }
            if (!found) return null;

            var cells = new List<Vector3>();
            int c2 = g;
            int guard = 0;
            while (c2 >= 0 && guard++ < 10000) { cells.Add(CellCenter(c2 % w, c2 / w)); if (c2 == s) break; c2 = came[c2]; }
            cells.Reverse();

            // suavizado por línea de visión sobre la rejilla
            int i0 = 0;
            result.Add(cells[0]);
            while (i0 < cells.Count - 1)
            {
                int j = cells.Count - 1;
                while (j > i0 + 1 && !LineWalkable(cells[i0], cells[j])) j--;
                result.Add(cells[j]);
                i0 = j;
            }
            return result;
        }

        static float Heur(int x, int z, int gx, int gz)
        {
            int dx = Mathf.Abs(x - gx), dz = Mathf.Abs(z - gz);
            return (dx + dz) + (1.4142f - 2f) * Mathf.Min(dx, dz);
        }
    }
}

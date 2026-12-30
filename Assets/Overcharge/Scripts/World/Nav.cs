using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Street graph path-finding (crossings are nodes). Used for pedestrians, enemies and quest routes.</summary>
    public static class Nav
    {
        static readonly int[] prev = new int[City.NX * City.NZ]; static readonly Queue<int> q = new Queue<int>();
        public static List<Vector3> Path(Vector3 a, Vector3 b)
        {
            int ai, aj, bi, bj; City.NearestCross(a, out ai, out aj); City.NearestCross(b, out bi, out bj); int s = ai * City.NZ + aj, e = bi * City.NZ + bj; for (int i = 0; i < prev.Length; i++) prev[i] = -2; q.Clear(); q.Enqueue(e); prev[e] = -1; while (q.Count > 0) { int c = q.Dequeue(); if (c == s) break; int x = c / City.NZ, z = c % City.NZ; Try(x + 1, z, c); Try(x - 1, z, c); Try(x, z + 1, c); Try(x, z - 1, c); }
            var o = new List<Vector3>(); for (int c = s, g = 0; c >= 0 && g++ < 200; c = prev[c]) o.Add(City.cross[c / City.NZ, c % City.NZ]); if (o.Count > 1 && Util.FlatDist(a, o[1]) < Util.FlatDist(o[0], o[1]) + 2) o.RemoveAt(0); o.Add(b); return o;
        }
        static void Try(int x, int z, int c) { if (x < 0 || z < 0 || x >= City.NX || z >= City.NZ) return; int k = x * City.NZ + z; if (prev[k] != -2) return; prev[k] = c; q.Enqueue(k); }
        public static Vector3 RandomNext(ref int i, ref int j, int pi, int pj) { for (int n = 0; n < 8; n++) { int d = Util.RandI(0, 4), x = i + (d == 0 ? 1 : d == 1 ? -1 : 0), z = j + (d == 2 ? 1 : d == 3 ? -1 : 0); if (x < 0 || z < 0 || x >= City.NX || z >= City.NZ || x == pi && z == pj && n < 5) continue; i = x; j = z; break; } return City.cross[i, j]; }
    }
}

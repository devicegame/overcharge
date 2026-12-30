using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public class Roof { public Vector3 c; public Vector3[] p; public float y, area; public bool flat; public int district; public int floors; }
    public class Cable
    {
        public Vector3[] p; public float[] s; public float len; public int district; public bool hv; public Bounds b;
        public Cable(List<Vector3> pts, bool hv)
        {
            p = pts.ToArray(); s = new float[p.Length]; b = new Bounds(p[0], Vector3.zero);
            for (int i = 1; i < p.Length; i++) { len += Vector3.Distance(p[i - 1], p[i]); s[i] = len; b.Encapsulate(p[i]); }
            b.Expand(5f); this.hv = hv; district = City.DistrictAt(p[p.Length / 2]);
        }
        public Vector3 At(float d, out Vector3 dir)
        {
            d = Mathf.Clamp(d, 0, len); int lo = 0, hi = s.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (s[m] <= d) lo = m; else hi = m; }
            float t = (d - s[lo]) / Mathf.Max(1e-4f, s[hi] - s[lo]); dir = (p[hi] - p[lo]).normalized; return Vector3.Lerp(p[lo], p[hi], t);
        }
        public float Nearest(Vector3 q, out float along)
        {
            float best = 1e9f; along = 0;
            for (int i = 0; i + 1 < p.Length; i++) { float t, d = Util.DistToSegment(q, p[i], p[i + 1], out t); if (d < best) { best = d; along = Mathf.Lerp(s[i], s[i + 1], t); } }
            return best;
        }
    }
    public class Spot { public Vector3 pos; public float yaw; public int district; public string tag; }

    /// <summary>Static knowledge about Sektör 01: terrain shape, districts, streets, roofs, cables.</summary>
    public static class City
    {
        public const int NX = 11, NZ = 17; public const float Step = 41f, X0 = 16f, Z0 = -328f, Quay = 2.2f;
        public static readonly string[] Names = { "Tersane", "Liman", "Kordon", "Beyaz Mahalle", "Santral", "Çarşı", "Kale", "Değirmentepe" };
        public static readonly string[] In = { "Tersane'de", "Liman'da", "Kordon'da", "Beyaz Mahalle'de", "Santral'de", "Çarşı'da", "Kale'de", "Değirmentepe'de" }, To = { "Tersane'ye", "Liman'a", "Kordon'a", "Beyaz Mahalle'ye", "Santral'e", "Çarşı'ya", "Kale'ye", "Değirmentepe'ye" }, Of = { "Tersane'nin", "Liman'ın", "Kordon'un", "Beyaz Mahalle'nin", "Santral'in", "Çarşı'nın", "Kale'nin", "Değirmentepe'nin" }, From = { "Tersane'den", "Liman'dan", "Kordon'dan", "Beyaz Mahalle'den", "Santral'den", "Çarşı'dan", "Kale'den", "Değirmentepe'den" };
        public static readonly string[] Desc = {
            "Kızaklar, vinçler ve pas kokusu. Kablo Çetesi'nin kalesi.", "Konteynerler, balıkçı tekneleri, kaçak kablo.", "Palmiyeli sahil yolu, kafeler ve apartmanlar.",
            "Badanalı evler, mavi panjurlar, begonviller.", "Ege Elektrik'in kalbi. Her şey burada patladı.", "Dar sokaklar, kepenkler, eski ustalar.", "Tepedeki taş kale; bütün şehri görür.", "Yel değirmenleri ve rüzgâr." };
        public static List<Roof> roofs; public static List<Cable> cables; public static List<PowerNode> nodes; public static List<Spot> camps, plazas; public static List<Vector3> lamps;
        public static Dictionary<string, Vector3> landmarks; public static Vector3[,] cross; public static float[] colW, rowW; public static Vector3 plant;
        public static readonly Vector3 Sun = new Vector3(-0.905f, 0.150f, -0.30f).normalized; // direction towards the sun

        public static void Clear()
        {
            roofs = new List<Roof>(); cables = new List<Cable>(); nodes = new List<PowerNode>(); camps = new List<Spot>(); plazas = new List<Spot>(); lamps = new List<Vector3>(); landmarks = new Dictionary<string, Vector3>();
            colW = new float[NX]; rowW = new float[NZ]; for (int i = 0; i < NX; i++) colW[i] = i == 0 ? 12f : i % 3 == 0 ? 9.5f : 5.6f; for (int j = 0; j < NZ; j++) rowW[j] = j % 4 == 0 ? 9.5f : 5.2f;
            cross = new Vector3[NX, NZ];
            for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++)
                {
                    float jx = i == 0 ? 0 : (Util.Hash(i, j, 3) - .5f) * 9f, jz = (Util.Hash(i, j, 5) - .5f) * (i == 0 ? 4f : 9f); if (i % 3 == 0 && i > 0) jx *= .35f; if (j % 4 == 0) jz *= .35f;
                    var p = new Vector3(X0 + i * Step + jx, 0, Z0 + j * Step + jz); p.y = H(p.x, p.z); cross[i, j] = p;
                }
        }
        static float Hill(float x, float z, float cx, float cz, float rx, float rz, float h) { float a = (x - cx) / rx, b = (z - cz) / rz; return h * Mathf.Exp(-(a * a + b * b)); }
        /// <summary>Terrain height. The harbour is flat; the town climbs like an amphitheatre towards the castle.</summary>
        public static float H(float x, float z)
        {
            float e = Util.Smooth(30, 430, x) * 20f;
            e += Hill(x, z, 318, 62, 74, 62, 25) + Hill(x, z, 322, 238, 78, 62, 20) + Hill(x, z, 168, 246, 82, 76, 19);
            e -= Hill(x, z, 290, -248, 105, 78, 8f) * Util.Smooth(60, 200, x);
            e *= Util.Smooth(20, 70, x); e += (Util.Fbm(x * .012f, z * .012f, 11, 3) - .5f) * 5f * Util.Smooth(60, 150, x);
            float outer = Util.Smooth(436, 640, x) * (55 + 60 * Util.Fbm(x * .006f, z * .006f, 23, 4)); float side = Util.Smooth(345, 520, Mathf.Abs(z)) * (26 + 70 * Util.Fbm(x * .007f + 9, z * .007f, 31, 4)) * Util.Smooth(-120, 90, x + 30 * Mathf.Sin(z * .02f));
            float y = Quay + e + outer + side; if (x < 0) y = Mathf.Lerp(y, -7f, Util.Smooth(0, -1.5f - 60 * Util.Smooth(345, 520, Mathf.Abs(z)), x)); return y;
        }
        public static int DistrictAt(Vector3 p) { return DistrictAt(p.x, p.z); }
        public static int DistrictAt(float x, float z)
        {
            int r = Mathf.Clamp(Mathf.FloorToInt((z - Z0) / (Step * 4)), 0, 3); return x < X0 + Step * 4 ? r : 4 + r;
        }
        public static Vector3 Center(int d) { float z = Z0 + Step * (4 * (d % 4) + 2), x = d < 4 ? X0 + Step * 2 : X0 + Step * 7; return new Vector3(x, H(x, z), z); }
        public static Vector3 Ground(Vector3 p)
        {
            RaycastHit h; if (Physics.Raycast(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, out h, 60f, Layers.World)) return h.point; p.y = H(p.x, p.z); return p;
        }
        /// <summary>A point on a street, never inside a building.</summary>
        public static Vector3 StreetPoint(int d, System.Random r)
        {
            int i0 = d < 4 ? 0 : 4, i1 = d < 4 ? 4 : 10, j0 = (d % 4) * 4, j1 = j0 + 4;
            int i = r.Next(i0, i1 + 1), j = r.Next(j0, j1 + 1); bool alongX = r.Next(2) == 0; int i2 = i, j2 = j; if (alongX) i2 = i < i1 ? i + 1 : i - 1; else j2 = j < j1 ? j + 1 : j - 1;
            var p = Vector3.Lerp(cross[i, j], cross[i2, j2], .15f + .7f * (float)r.NextDouble()); p.y = H(p.x, p.z) + .05f; return p;
        }
        public static Vector3 NearestStreet(Vector3 p)
        {
            float best = 1e9f; Vector3 q = p;
            for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) for (int k = 0; k < 2; k++)
                    {
                        int i2 = i + (k == 0 ? 1 : 0), j2 = j + (k == 1 ? 1 : 0); if (i2 >= NX || j2 >= NZ) continue; float t; Vector3 a = Util.Flat(cross[i, j]), b = Util.Flat(cross[i2, j2]);
                        float d = Util.DistToSegment(Util.Flat(p), a, b, out t); if (d < best) { best = d; q = Vector3.Lerp(a, b, t); }
                    }
            q.y = H(q.x, q.z) + .05f; return q;
        }
        public static void NearestCross(Vector3 p, out int bi, out int bj)
        {
            float best = 1e9f; bi = bj = 0; for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { float d = Util.FlatDist(p, cross[i, j]); if (d < best) { best = d; bi = i; bj = j; } }
        }
        public static Roof RoofNear(Vector3 p, float minArea, bool flat = true)
        {
            Roof b = null; float best = 1e9f; foreach (var r in roofs) { if (flat && !r.flat || r.area < minArea) continue; float d = Util.FlatDist(p, r.c); if (d < best) { best = d; b = r; } } return b;
        }
        public static Roof RandomRoof(int d, System.Random r, float minArea = 45)
        {
            var l = roofs.FindAll(x => x.flat && x.district == d && x.area > minArea); return l.Count == 0 ? RoofNear(Center(d), 30) : l[r.Next(l.Count)];
        }
    }

    public static class Layers
    {
        public const int WorldLayer = 0, CharLayer = 2; // Default / Ignore Raycast: no TagManager edits are needed
        public static readonly int World = 1 << WorldLayer;
    }
}

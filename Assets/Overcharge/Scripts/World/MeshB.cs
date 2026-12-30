using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public enum M { Plaster, PlasterWorn, Stone, Cobble, Paving, Roof, Wood, Asphalt, Concrete, Corrugated, Metal, Ground, Rock, Glass, Foliage, Signs, Graffiti, Glow, Cloth, COUNT }

    /// <summary>Growing vertex/index buffer for one material inside one city chunk.</summary>
    public class Buf
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public List<Vector4> t = new List<Vector4>();
        public List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
        public List<Color32> c = new List<Color32>();
        public List<int> i = new List<int>();
        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetColors(c); m.SetTriangles(i, 0);
            m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
    }

    public class ColBuf { public List<Vector3> v = new List<Vector3>(); public List<int> i = new List<int>(); }

    /// <summary>
    /// Geometry writer used by the whole city. Winding is clockwise (Unity front face). Everything goes into
    /// spatial chunks so that far detail can be culled cheaply.
    /// </summary>
    public class MeshB
    {
        public const float Chunk = 82f;
        public class Cell { public Buf[] main = new Buf[(int)M.COUNT], detail = new Buf[(int)M.COUNT]; public ColBuf col = new ColBuf(); public Vector3 center; }
        public readonly Dictionary<long, Cell> cells = new Dictionary<long, Cell>();
        Cell cur; public bool detail, solid = true; public int district; public float misc;
        public Color32 tint = new Color32(255, 255, 255, 255); public bool grad; public float gradK = .55f;

        public void At(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x + 1000) / Chunk), z = Mathf.FloorToInt((p.z + 1000) / Chunk); long k = ((long)x << 32) | (uint)z;
            if (!cells.TryGetValue(k, out cur)) { cur = new Cell { center = new Vector3((x + .5f) * Chunk - 1000, 0, (z + .5f) * Chunk - 1000) }; cells[k] = cur; }
        }
        Buf B(M m) { var a = detail ? cur.detail : cur.main; return a[(int)m] ?? (a[(int)m] = new Buf()); }
        public void Tint(Color c) { tint = c; }

        /// <summary>a bottom-left, b top-left, c top-right, d bottom-right as seen from the front.</summary>
        public void Quad(M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, bool collide = true)
        {
            Vector3 nrm = Vector3.Cross(b - a, c - a); if (nrm.sqrMagnitude < 1e-10f) nrm = Vector3.Cross(c - a, d - a); nrm.Normalize();
            QuadN(m, a, b, c, d, ua, ub, uc, ud, nrm, nrm, nrm, nrm);
            if (collide && solid) Col(a, b, c, d);
        }
        public void QuadN(M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            var o = B(m); int k = o.v.Count; Vector3 tg = d - a; if (tg.sqrMagnitude < 1e-8f) tg = c - b; tg.Normalize(); Vector4 t = new Vector4(tg.x, tg.y, tg.z, -1);
            o.v.Add(a); o.v.Add(b); o.v.Add(c); o.v.Add(d); o.n.Add(na); o.n.Add(nb); o.n.Add(nc); o.n.Add(nd); o.t.Add(t); o.t.Add(t); o.t.Add(t); o.t.Add(t);
            o.uv.Add(ua); o.uv.Add(ub); o.uv.Add(uc); o.uv.Add(ud); var u2 = new Vector2(district, misc); o.uv2.Add(u2); o.uv2.Add(u2); o.uv2.Add(u2); o.uv2.Add(u2);
            Color32 lo = grad ? new Color32((byte)(tint.r * gradK), (byte)(tint.g * gradK * .97f), (byte)(tint.b * gradK * .92f), tint.a) : tint;
            o.c.Add(lo); o.c.Add(tint); o.c.Add(tint); o.c.Add(lo);
            o.i.Add(k); o.i.Add(k + 1); o.i.Add(k + 2); o.i.Add(k); o.i.Add(k + 2); o.i.Add(k + 3);
        }
        public void Col(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var o = cur.col; int k = o.v.Count; o.v.Add(a); o.v.Add(b); o.v.Add(c); o.v.Add(d); o.i.Add(k); o.i.Add(k + 1); o.i.Add(k + 2); o.i.Add(k); o.i.Add(k + 2); o.i.Add(k + 3);
        }
        /// <summary>Quad textured in metres: u runs a→d, v runs a→b.</summary>
        public void Face(M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s = 1f, bool collide = true)
        {
            float w = Vector3.Distance(a, d), w2 = Vector3.Distance(b, c), h = Vector3.Distance(a, b); float u0 = Mathf.Abs(d.x - a.x) > Mathf.Abs(d.z - a.z) ? a.x : a.z, v0 = Mathf.Abs(b.y - a.y) > .3f * h ? a.y : 0;
            Quad(m, a, b, c, d, new Vector2(u0, v0) * s, new Vector2(u0, v0 + h) * s, new Vector2(u0 + w2, v0 + h) * s, new Vector2(u0 + w, v0) * s, collide);
        }
        /// <summary>Convex polygon (3 or 4 points, clockwise from the front) with planar UVs along u and v.</summary>
        public void Poly(M m, Vector3 u, Vector3 v, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s = 1f, bool collide = true)
        {
            Vector2 U(Vector3 p) { return new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) * s; }
            Quad(m, a, b, c, d, U(a), U(b), U(c), U(d), collide);
        }
        public void Wall(M m, Vector3 p0, Vector3 p1, float y0, float y1, float s = 1f, bool collide = true)
        {
            Face(m, new Vector3(p0.x, y0, p0.z), new Vector3(p0.x, y1, p0.z), new Vector3(p1.x, y1, p1.z), new Vector3(p1.x, y0, p1.z), s, collide);
        }
        /// <summary>Horizontal quad facing up; points counter-clockwise from above.</summary>
        public void Top(M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s = 1f, bool collide = true)
        {
            Quad(m, a, d, c, b, new Vector2(a.x, a.z) * s, new Vector2(d.x, d.z) * s, new Vector2(c.x, c.z) * s, new Vector2(b.x, b.z) * s, collide);
        }
        public void Box(M m, Vector3 c, Vector3 size, Quaternion r, float s = 1f, bool collide = true, int skip = 0)
        {
            Vector3 x = r * new Vector3(size.x * .5f, 0, 0), y = r * new Vector3(0, size.y * .5f, 0), z = r * new Vector3(0, 0, size.z * .5f);
            if ((skip & 1) == 0) Face(m, c - x - y - z, c - x + y - z, c + x + y - z, c + x - y - z, s, collide); // front (-z)
            if ((skip & 2) == 0) Face(m, c + x - y + z, c + x + y + z, c - x + y + z, c - x - y + z, s, collide); // back
            if ((skip & 4) == 0) Face(m, c - x - y + z, c - x + y + z, c - x + y - z, c - x - y - z, s, collide); // left
            if ((skip & 8) == 0) Face(m, c + x - y - z, c + x + y - z, c + x + y + z, c + x - y + z, s, collide); // right
            if ((skip & 16) == 0) Face(m, c - x + y - z, c - x + y + z, c + x + y + z, c + x + y - z, s, collide); // top
            if ((skip & 32) == 0) Face(m, c - x - y + z, c - x - y - z, c + x - y - z, c + x - y + z, s, collide); // bottom
        }
        public void Beam(M m, Vector3 a, Vector3 b, float w, float h, float s = 1f, bool collide = false)
        {
            Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) return; Vector3 up = Mathf.Abs(d.y / l) > .95f ? Vector3.forward : Vector3.up;
            Box(m, (a + b) * .5f, new Vector3(w, h, l), Quaternion.LookRotation(d, up), s, collide, 3);
        }
        public void Cyl(M m, Vector3 b, float r0, float r1, float h, int n, float s = 1f, bool cap = true, bool collide = true, Quaternion? rot = null)
        {
            Quaternion q = rot ?? Quaternion.identity; Vector3 up = q * Vector3.up;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n; Vector3 d0 = q * new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = q * new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                float u0 = a0 * r0 * s, u1 = a1 * r0 * s; Vector3 A = b + d1 * r0, Bb = b + d1 * r1 + up * h, C = b + d0 * r1 + up * h, D = b + d0 * r0; float sl = (r0 - r1) / Mathf.Max(.01f, h);
                Vector3 n1 = (d1 + up * sl).normalized, n0 = (d0 + up * sl).normalized;
                QuadN(m, D, C, Bb, A, new Vector2(u0, 0), new Vector2(u0, h * s), new Vector2(u1, h * s), new Vector2(u1, 0), n0, n0, n1, n1);
                if (collide && solid) Col(D, C, Bb, A);
                if (cap && r1 > .01f) { Vector3 o = b + up * h; Quad(m, o, o, Bb, C, Vector2.zero, Vector2.zero, new Vector2(d1.x, d1.z) * r1 * s, new Vector2(d0.x, d0.z) * r1 * s, collide); }
            }
        }
        public void Dome(M m, Vector3 c, float r, float h, int n, int rings, float s = 1f, bool collide = true)
        {
            for (int j = 0; j < rings; j++) for (int k = 0; k < n; k++)
                {
                    float p0 = j * Mathf.PI * .5f / rings, p1 = (j + 1) * Mathf.PI * .5f / rings, a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                    Vector3 V(float p, float a) { return new Vector3(Mathf.Cos(p) * Mathf.Cos(a) * r, Mathf.Sin(p) * h, Mathf.Cos(p) * Mathf.Sin(a) * r); }
                    Vector3 Nn(Vector3 v) { return new Vector3(v.x / (r * r), v.y / (h * h), v.z / (r * r)).normalized; }
                    Vector3 A = V(p0, a0), Bb = V(p1, a0), C = V(p1, a1), D = V(p0, a1);
                    QuadN(m, c + A, c + Bb, c + C, c + D, new Vector2(a0 * r, p0 * r) * s, new Vector2(a0 * r, p1 * r) * s, new Vector2(a1 * r, p1 * r) * s, new Vector2(a1 * r, p0 * r) * s, Nn(A), Nn(Bb), Nn(C), Nn(D));
                    if (collide && solid) Col(c + A, c + Bb, c + C, c + D);
                }
        }
        public void Tube(M m, IList<Vector3> p, float r, int n)
        {
            for (int k = 0; k + 1 < p.Count; k++)
            {
                Vector3 d = (p[k + 1] - p[k]).normalized, rt = Vector3.Cross(Vector3.up, d).normalized, up = Vector3.Cross(d, rt);
                for (int j = 0; j < n; j++)
                {
                    float a0 = j * Mathf.PI * 2 / n, a1 = (j + 1) * Mathf.PI * 2 / n; Vector3 o0 = rt * Mathf.Cos(a0) + up * Mathf.Sin(a0), o1 = rt * Mathf.Cos(a1) + up * Mathf.Sin(a1);
                    QuadN(m, p[k] + o1 * r, p[k + 1] + o1 * r, p[k + 1] + o0 * r, p[k] + o0 * r, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, o1, o1, o0, o0);
                }
            }
        }
        /// <summary>Alpha-cut card, two sided in the shader. Normals are bent for soft foliage shading.</summary>
        public void Card(M m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Vector3 nrm)
        {
            QuadN(m, a, b, c, d, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin), nrm, nrm, nrm, nrm);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Generates every static triangle of Sektör 01. Pure data work, so it runs on a worker thread.</summary>
    public partial class CityBuilder
    {
        public MeshB mb = new MeshB(); public volatile float progress;
        public class Mover { public string kind; public Vector3 pos; public float yaw, scale; public MeshB mesh; public int district; }
        public readonly List<Mover> movers = new List<Mover>();
        class Lot { public Vector3[] q; public bool[] f; }
        class Bld { public Vector3[] q; public float top; public int d; public Bounds b; }
        readonly List<Bld> blds = new List<Bld>(); Rng r;
        static readonly Color White = new Color(1, 1, 1), Metal = Util.Hex("7F868C"), Dark = Util.Hex("3A3F45"), Rust = Util.Hex("9A5B3C"), Yellow = Util.Hex("E6A92C");

        static readonly string[][] PlasterCols = {
            new[]{"C9BCA8","B9A992","A8A29A","C7A98C"}, new[]{"D8CBB4","C9A98A","B8B6AE","D3B48E"}, new[]{"F0DDBE","EBC9A6","E6D9C6","DDB69A","CFD6CF","F2E7D2","E9B9A0"},
            new[]{"FBF7EF","F7F3EA","FFFDF8","F3EDE2"}, new[]{"BEB8AE","A9A59D","C4B7A4"}, new[]{"E4B98C","D99A73","E9D3AE","C98C6C","DDBB92","B9C4B8","E7C2A6"},
            new[]{"DCC7A3","E3D2B4","CDAF8A"}, new[]{"FAF5EC","F5EFE4","EFE2CD"} };
        static readonly string[] Shut = { "2E6FA3", "3A8FB0", "2F6B57", "7A4B32", "40596B", "8A3B34", "4C7F7A" };

        public void Build()
        {
            City.Clear(); r = new Rng(20260); Streets(); progress = .12f; Outer(); progress = .18f;
            for (int i = 0; i < City.NX - 1; i++) { for (int j = 0; j < City.NZ - 1; j++) Block(i, j); progress = .18f + .5f * i / (City.NX - 1); }
            Waterfront(); progress = .74f; Lines(); progress = .84f; Nodes(); progress = .9f; StreetFurniture(); progress = .97f; Camps(); progress = 1f;
        }

        // ------------------------------------------------------------------ ground
        static Vector3 Y(Vector3 p, float o = 0) { p.y = City.H(p.x, p.z) + o; return p; }
        static Vector3 Corner(int i, int j, int sx, int sz) { var c = City.cross[i, j]; return new Vector3(c.x + sx * City.colW[i] * .5f, 0, c.z + sz * City.rowW[j] * .5f); }
        static Vector3 Bil(Vector3[] q, float u, float v) { return Vector3.Lerp(Vector3.Lerp(q[0], q[1], u), Vector3.Lerp(q[3], q[2], u), v); }
        void Patch(M m, Vector3[] q, int nu, int nv, float off, float s)
        {
            Vector3 c = (q[0] + q[2]) * .5f; mb.At(c); mb.district = City.DistrictAt(c);
            for (int a = 0; a < nu; a++) for (int b = 0; b < nv; b++)
                {
                    float u0 = a / (float)nu, u1 = (a + 1f) / nu, v0 = b / (float)nv, v1 = (b + 1f) / nv;
                    Vector3 A = Y(Bil(q, u0, v0), off), B = Y(Bil(q, u1, v0), off), C = Y(Bil(q, u1, v1), off), D = Y(Bil(q, u0, v1), off);
                    Vector3 na = Nrm(A), nb = Nrm(B), nc = Nrm(C), nd = Nrm(D);
                    mb.QuadN(m, A, D, C, B, new Vector2(A.x, A.z) * s, new Vector2(D.x, D.z) * s, new Vector2(C.x, C.z) * s, new Vector2(B.x, B.z) * s, na, nd, nc, nb); mb.Col(A, D, C, B);
                }
        }
        static Vector3 Nrm(Vector3 p) { return new Vector3(City.H(p.x - .7f, p.z) - City.H(p.x + .7f, p.z), 1.4f, City.H(p.x, p.z - .7f) - City.H(p.x, p.z + .7f)).normalized; }
        static M StreetMat(int d) { return d == 0 || d == 1 || d == 4 ? M.Asphalt : d == 2 ? M.Paving : M.Cobble; }
        void Streets()
        {
            const int n = 10;
            for (int i = 0; i < City.NX; i++) for (int j = 0; j < City.NZ; j++)
                {
                    Vector3 X(int sx, int sz) { return Corner(i, j, sx, sz); }
                    int d = City.DistrictAt(City.cross[i, j]); mb.Tint(Util.Hex("D9D2C8")); Patch(StreetMat(d), new[] { X(-1, -1), X(1, -1), X(1, 1), X(-1, 1) }, 3, 3, 0, .32f);
                    if (i + 1 < City.NX) { var q = new[] { X(1, -1), Corner(i + 1, j, -1, -1), Corner(i + 1, j, -1, 1), X(1, 1) }; Patch(StreetMat(City.DistrictAt((q[0] + q[2]) * .5f)), q, n, 3, 0, .32f); if (j % 4 == 0) Lane(q, true); }
                    if (j + 1 < City.NZ) { var q = new[] { X(-1, 1), X(1, 1), Corner(i, j + 1, 1, -1), Corner(i, j + 1, -1, -1) }; Patch(StreetMat(City.DistrictAt((q[0] + q[2]) * .5f)), q, 3, n, 0, .32f); if (i % 3 == 0) Lane(q, false); }
                }
        }
        void Lane(Vector3[] q, bool alongU)
        {
            mb.detail = true; mb.solid = false; mb.Tint(Util.Hex("EDE6D6"));
            for (int k = 0; k < 10; k++)
            {
                float a = (k + .25f) / 10, b = (k + .7f) / 10; Vector3 A = alongU ? Bil(q, a, .5f) : Bil(q, .5f, a), B = alongU ? Bil(q, b, .5f) : Bil(q, .5f, b), s = Vector3.Cross(Vector3.up, (B - A).normalized) * .07f;
                mb.Top(M.Plaster, Y(A - s, .025f), Y(A + s, .025f), Y(B + s, .025f), Y(B - s, .025f), .5f);
            }
            mb.detail = false; mb.solid = true;
        }
        void Outer()
        {
            // Hills around the town. Cells that belong to the street grid are skipped.
            float gx0 = City.X0 - 6, gx1 = City.X0 + (City.NX - 1) * City.Step + 4, gz0 = City.Z0 - 4, gz1 = City.Z0 + (City.NZ - 1) * City.Step + 4; mb.district = 0;
            var xs = new List<float>(); for (float x = -216; x < 1; x += 18) xs.Add(x); xs.Add(gx0); for (float x = gx0 + 26; x < gx1 - 10; x += 26) xs.Add(x); xs.Add(gx1); for (float x = gx1 + 14; x < 900; x += 14 + (x - gx1) * .08f) xs.Add(x);
            var zs = new List<float>(); for (float z = gz0 - 16; z > -760; z -= 16 + (gz0 - z) * .06f) zs.Insert(0, z); zs.Add(gz0); for (float z = gz0 + 22; z < gz1 - 9; z += 22) zs.Add(z); zs.Add(gz1); for (float z = gz1 + 16; z < 760; z += 16 + (z - gz1) * .06f) zs.Add(z);
            float K(float x, float z) { bool edge = x >= gx0 - .1f && x <= gx1 + .1f && z >= gz0 - .1f && z <= gz1 + .1f; return City.H(x, z) - (edge ? .12f : 0); }
            for (int a = 0; a + 1 < xs.Count; a++) for (int b = 0; b + 1 < zs.Count; b++)
                {
                    float x0 = xs[a], x1 = xs[a + 1], z0 = zs[b], z1 = zs[b + 1]; if (x0 >= gx0 - .1f && x1 <= gx1 + .1f && z0 >= gz0 - .1f && z1 <= gz1 + .1f) continue;
                    if (x1 <= gx0 + .1f && z0 >= gz0 - .1f && z1 <= gz1 + .1f) continue; Vector3 A = new Vector3(x0, K(x0, z0), z0), B = new Vector3(x1, K(x1, z0), z0), C = new Vector3(x1, K(x1, z1), z1), D = new Vector3(x0, K(x0, z1), z1);
                    if (Mathf.Max(A.y, B.y, C.y, D.y) < -4) continue; mb.At((A + C) * .5f); float st = 1 - Mathf.Min(Nrm(A).y, Nrm(C).y); bool rock = st > .16f || A.y < 3.2f && x0 < 0;
                    mb.Tint(rock ? Color.Lerp(Util.Hex("A6A684"), Util.Hex("C2B494"), Util.Hash(a, b, 9)) : Color.Lerp(Util.Hex("7E9656"), Util.Hex("A6A46A"), Util.Hash(a, b, 4))); float s = .11f;
                    mb.QuadN(rock ? M.Rock : M.Ground, A, D, C, B, new Vector2(A.x, A.z) * s, new Vector2(D.x, D.z) * s, new Vector2(C.x, C.z) * s, new Vector2(B.x, B.z) * s, Nrm(A), Nrm(D), Nrm(C), Nrm(B)); mb.Col(A, D, C, B);
                    if (x1 > -20 && !rock && A.y > 3) for (int k = 0; k < 3; k++) { var p = new Vector3(r.R(x0, x1), 0, r.R(z0, z1)); if (p.x > gx0 && p.x < gx1 && p.z > gz0 && p.z < gz1) continue; if (r.P(.55f)) Olive(Y(p, -.1f), r.R(.9f, 1.6f), false); else if (r.P(.4f)) Cypress(Y(p, -.1f), r.R(5, 10)); }
                    if (x0 > gx1 && x0 < gx1 + 70 && r.P(.35f)) { var c = (A + C) * .5f; float w = r.R(4, 7), dd = r.R(4, 6), ya = r.R(-.4f, .4f); var q = Quad4(c, w, dd, ya); Building(new Lot { q = q, f = new[] { true, true, true, true } }, 0, r.I(1, 3), 7); }
                }
            Verge(gx1, gz0, gz1);
        }
        /// <summary>Verge between the last street and the hills, on the north, east and south sides.</summary>
        void Verge(float gx1, float gz0, float gz1)
        {
            var e = new List<Vector3>(); int nx = City.NX - 1, nz = City.NZ - 1; for (int i = 0; i <= nx; i++) { e.Add(Corner(i, 0, -1, -1)); e.Add(Corner(i, 0, 1, -1)); } for (int j = 0; j <= nz; j++) { e.Add(Corner(nx, j, 1, -1)); e.Add(Corner(nx, j, 1, 1)); } for (int i = nx; i >= 0; i--) { e.Add(Corner(i, nz, 1, 1)); e.Add(Corner(i, nz, -1, 1)); }
            Vector3 Out(Vector3 p, float k) { if (p.x > City.cross[nx, 0].x) p.x = k < 0 ? p.x + k : Mathf.Lerp(p.x, Mathf.Max(gx1, p.x) + 3, k); if (p.z < City.cross[0, 0].z) p.z = k < 0 ? p.z - k : Mathf.Lerp(p.z, Mathf.Min(gz0, p.z) - 3, k); else if (p.z > City.cross[0, nz].z) p.z = k < 0 ? p.z + k : Mathf.Lerp(p.z, Mathf.Max(gz1, p.z) + 3, k); return p; }
            float[] ks = { -.7f, 0, .35f, .7f, 1 }, dy = { -.12f, -.02f, .02f, .02f, -.35f };
            for (int i = 0; i + 1 < e.Count; i++)
            {
                float len = Util.FlatDist(e[i], e[i + 1]); if (len < .05f) continue; int n = Mathf.Max(1, Mathf.CeilToInt(len / 4));
                for (int k = 0; k < n; k++) for (int q = 0; q + 1 < ks.Length; q++)
                    {
                        Vector3 a = Vector3.Lerp(e[i], e[i + 1], k / (float)n), b = Vector3.Lerp(e[i], e[i + 1], (k + 1f) / n), A = Y(Out(a, ks[q]), dy[q]), B = Y(Out(b, ks[q]), dy[q]), C = Y(Out(b, ks[q + 1]), dy[q + 1]), D = Y(Out(a, ks[q + 1]), dy[q + 1]); if ((A - C).sqrMagnitude < .01f || (B - D).sqrMagnitude < .01f) continue;
                        mb.At((A + C) * .5f); mb.Tint(Color.Lerp(Util.Hex("86985C"), Util.Hex("B0A878"), Util.Hash(i, k, 6) * .6f + (q == 0 ? .4f : 0))); const float s = .13f; Vector3 up = Vector3.Cross(D - A, B - A);
                        if (up.y > 0) { mb.QuadN(M.Ground, A, D, C, B, new Vector2(A.x, A.z) * s, new Vector2(D.x, D.z) * s, new Vector2(C.x, C.z) * s, new Vector2(B.x, B.z) * s, Nrm(A), Nrm(D), Nrm(C), Nrm(B)); mb.Col(A, D, C, B); } else { mb.QuadN(M.Ground, A, B, C, D, new Vector2(A.x, A.z) * s, new Vector2(B.x, B.z) * s, new Vector2(C.x, C.z) * s, new Vector2(D.x, D.z) * s, Nrm(A), Nrm(B), Nrm(C), Nrm(D)); mb.Col(A, B, C, D); }
                    }
            }
        }
        static Vector3[] Quad4(Vector3 c, float w, float d, float yaw)
        {
            Vector3 x = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)) * w * .5f, z = new Vector3(-Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * d * .5f; c.y = 0; return new[] { c - x - z, c + x - z, c + x + z, c - x + z };
        }

        // ------------------------------------------------------------------ blocks
        void Block(int i, int j)
        {
            var q = new[] { Corner(i, j, 1, 1), Corner(i + 1, j, -1, 1), Corner(i + 1, j + 1, -1, -1), Corner(i, j + 1, 1, -1) }; Vector3 c = (q[0] + q[1] + q[2] + q[3]) * .25f; int d = City.DistrictAt(c);
            // Pavement slab with kerb
            mb.Tint(Util.Hex(d == 3 || d == 7 ? "F3EEE4" : "D8D0C4")); Patch(d == 0 || d == 1 || d == 4 ? M.Concrete : M.Paving, q, 10, 10, .16f, .3f); mb.Tint(Util.Hex("C9C2B6"));
            for (int e = 0; e < 4; e++) for (int k = 0; k < 10; k++) { Vector3 a = Vector3.Lerp(q[e], q[(e + 1) & 3], k / 10f), b = Vector3.Lerp(q[e], q[(e + 1) & 3], (k + 1) / 10f); mb.At(c); mb.Quad(M.Concrete, Y(a, -.05f), Y(a, .16f), Y(b, .16f), Y(b, -.05f), new Vector2(0, 0), new Vector2(0, .1f), new Vector2(1, .1f), new Vector2(1, 0)); }
            if (Special(i, j, d, q, c)) return;
            float walk = d == 3 || d == 5 || d == 6 ? 1.1f : 1.9f; var inner = Inset(q, walk); var lots = new List<Lot>(); int style = StyleOf(d); int nx = 2, nz = 2; if (style == 3) { nx = 1; nz = r.P(.5f) ? 2 : 1; } else if (d == 5 || d == 3) { nx = r.P(.6f) ? 3 : 2; nz = 2; }
            float gap = r.P(.45f) && style != 3 ? r.R(2.2f, 3.4f) : 0; float cut = r.R(.42f, .58f);
            for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++)
                {
                    float u0 = a / (float)nx, u1 = (a + 1f) / nx, v0 = nz == 1 ? 0 : b == 0 ? 0 : cut, v1 = nz == 1 ? 1 : b == 0 ? cut : 1; float w = Vector3.Distance(inner[0], inner[1]), h = Vector3.Distance(inner[1], inner[2]); float gu = .02f + (a > 0 ? gap * .5f / w : 0), gu2 = .02f + (a < nx - 1 ? gap * .5f / w : 0), gv = b > 0 ? 1.2f / h : 0, gv2 = b < nz - 1 ? 1.2f / h : 0;
                    float j0 = r.R(0, .05f), j1 = r.R(0, .05f); u0 += gu; u1 -= gu2; v0 += gv + (b == 0 ? j0 : 0); v1 -= gv2 + (b == nz - 1 ? j1 : 0);
                    lots.Add(new Lot { q = new[] { Bil(inner, u0, v0), Bil(inner, u1, v0), Bil(inner, u1, v1), Bil(inner, u0, v1) }, f = new[] { b == 0, a == nx - 1, b == nz - 1, a == 0 } });
                }
            int skip = PylonLot(i, j) ? 0 : (r.P(d == 3 || d == 7 ? .3f : .16f) ? r.I(0, lots.Count) : -1);
            for (int k = 0; k < lots.Count; k++)
            {
                if (k == skip) { if (!PylonLot(i, j)) Garden(lots[k], d); else { var pc = (lots[k].q[0] + lots[k].q[2]) * .5f; pylons[Key(i, j)] = Pylon(Y(pc), 27 + r.R(0, 4), d); } continue; }
                int f = d == 2 ? (i == 0 ? r.I(4, 7) : r.I(3, 6)) : d == 5 ? r.I(2, 5) : d == 3 ? r.I(1, 4) : d == 6 ? r.I(1, 4) : d == 7 ? r.I(1, 3) : d == 4 ? r.I(2, 4) : 1; int st = style == 3 && (d == 1 && i > 1 || d == 4) && r.P(.55f) ? 2 : style; if (st == 2 && style == 3) f = r.I(2, 5);
                Building(lots[k], st, f, d);
            }
        }
        static int StyleOf(int d) { return d == 0 || d == 1 || d == 4 ? 3 : d == 2 ? 2 : d == 5 || d == 6 ? 1 : 0; }
        static Vector3[] Inset(Vector3[] q, float d)
        {
            var o = new Vector3[q.Length]; int n = q.Length;
            for (int k = 0; k < n; k++)
            {
                Vector3 e0 = (q[k] - q[(k + n - 1) % n]).normalized, e1 = (q[(k + 1) % n] - q[k]).normalized; Vector3 n0 = new Vector3(-e0.z, 0, e0.x), n1 = new Vector3(-e1.z, 0, e1.x); // inward for CCW
                Vector3 m = n0 + n1; float l = Mathf.Max(.35f, Vector3.Dot(m.normalized, n0)); o[k] = q[k] + m.normalized * (d / l);
            }
            return o;
        }
        static Vector3 H(Vector3 p, float y) { p.y = y; return p; }

        // ------------------------------------------------------------------ buildings
        /// <summary>style: 0 Aegean cube house, 1 old stone/bay-window house, 2 apartment block, 3 warehouse.</summary>
        void Building(Lot lot, int style, int floors, int d)
        {
            var q = lot.q; Vector3 c = (q[0] + q[1] + q[2] + q[3]) * .25f; float hi = -99, lo = 99; for (int k = 0; k < 4; k++) { float h = City.H(q[k].x, q[k].z); hi = Mathf.Max(hi, h); lo = Mathf.Min(lo, h); }
            float w0 = Vector3.Distance(q[0], q[1]), w1 = Vector3.Distance(q[1], q[2]); if (w0 < 3.5f || w1 < 3.5f) return; mb.At(c); mb.district = d; mb.misc = r.F();
            float yb = hi + .28f, fh = style == 2 ? 3.05f : style == 3 ? 7.5f : 2.95f, gh = style == 2 ? 3.7f : style == 3 ? r.R(6.5f, 10f) : 3.2f, yr = yb + gh + (style == 3 ? 0 : (floors - 1) * fh); var pc = PlasterCols[d];
            Color wall = Util.Hex(pc[r.I(0, pc.Length)]), shut = Util.Hex(d == 3 ? Shut[r.I(0, 2)] : Shut[r.I(0, Shut.Length)]); M wm = style == 3 ? (r.P(.5f) ? M.Corrugated : M.Concrete) : r.P(d == 3 ? .1f : .38f) ? M.PlasterWorn : M.Plaster; if (style == 3 && wm == M.Corrugated) wall = Util.Hex(new[] { "8FA0A6", "A6876D", "7D8F86", "B9A58A", "7F8790" }[r.I(0, 5)]);
            bool stoneGround = style == 1 && r.P(.75f); bool tile = style == 1 ? r.P(.62f) : style == 0 ? r.P(.12f) : false; int frame = style == 0 ? r.I(1, 3) : style == 2 ? (r.P(.5f) ? 0 : 4) : style == 3 ? 4 : r.I(0, 5) == 4 ? 0 : 3;
            // plinth
            mb.Tint(Util.Hex("CBBFA9")); for (int e = 0; e < 4; e++) mb.Wall(M.Stone, q[e], q[(e + 1) & 3], lo - 1.2f, yb, .33f);
            float par = tile || style == 3 ? 0 : style == 0 ? r.R(.45f, .95f) : r.R(.85f, 1.1f);
            for (int e = 0; e < 4; e++)
            {
                Vector3 a = q[e], b = q[(e + 1) & 3]; float s = style == 3 ? .3f : .28f; mb.Tint(wall); mb.grad = true; mb.gradK = .72f;
                if (stoneGround) { mb.Tint(Util.Hex("E2D2B4")); mb.Wall(M.Stone, a, b, yb, yb + gh, .33f); mb.grad = false; mb.Tint(wall); mb.Wall(wm, a, b, yb + gh, yr + par, s); }
                else { mb.Wall(wm, a, b, yb, Mathf.Min(yb + 3f, yr + par), s); mb.grad = false; mb.Wall(wm, a, b, Mathf.Min(yb + 3f, yr + par), yr + par, s); }
                mb.grad = false; Facade(a, b, yb, gh, fh, floors, style, lot.f[e], d, shut, frame, wall, wm, stoneGround);
            }
            var roof = new Roof { c = H(c, yr), y = yr, area = w0 * w1, flat = !tile && style != 3, district = d, floors = floors };
            if (tile) { HipRoof(q, yr, .5f, r.R(.42f, .58f)); roof.p = q; }
            else if (style == 3) { GableRoof(q, yr, wm, wall); roof.p = q; roof.flat = false; }
            else
            {
                var inn = Inset(q, .24f); roof.p = Inset(q, .6f); mb.Tint(style == 0 ? Util.Hex("EFE9DD") : r.P(.5f) ? Util.Hex("C9A588") : Util.Hex("BDB6AA")); mb.Top(style == 0 ? M.Plaster : M.Concrete, H(q[0], yr), H(q[1], yr), H(q[2], yr), H(q[3], yr), .3f);
                mb.Tint(Color.Lerp(wall, White, .25f));
                for (int e = 0; e < 4; e++)
                {
                    int g = (e + 1) & 3; mb.Wall(wm, inn[g], inn[e], yr, yr + par, .28f); mb.Quad(M.Plaster, H(q[e], yr + par), H(inn[e], yr + par), H(inn[g], yr + par), H(q[g], yr + par), Vector2.zero, Vector2.up * .2f, new Vector2(3, .2f), new Vector2(3, 0));
                    if (style != 0) { var o1 = Inset(q, -.16f); mb.Wall(M.Plaster, o1[e], o1[g], yr - .22f, yr + .02f, .4f, false); mb.Quad(M.Plaster, H(o1[e], yr + .02f), H(q[e], yr + .1f), H(q[g], yr + .1f), H(o1[g], yr + .02f), Vector2.zero, Vector2.up * .2f, new Vector2(3, .2f), new Vector2(3, 0), false); mb.Quad(M.Plaster, H(q[e], yr - .3f), H(o1[e], yr - .22f), H(o1[g], yr - .22f), H(q[g], yr - .3f), Vector2.zero, Vector2.up * .2f, new Vector2(3, .2f), new Vector2(3, 0), false); }
                }
                RoofProps(q, yr, style, d, wall, wm, w0 * w1); if (style == 0 && r.P(.14f) && Mathf.Min(w0, w1) > 6.5f) { mb.At(c); mb.Tint(Util.Hex("3C7FB4")); float rr = Mathf.Min(w0, w1) * .3f; mb.Tint(wall); mb.Cyl(M.Plaster, H(c, yr), rr, rr, 1.1f, 16, .3f, false); mb.Tint(Util.Hex("3F84BA")); mb.Dome(M.Plaster, H(c, yr + 1.1f), rr * 1.04f, rr * .92f, 16, 6, .3f); roof.area *= .4f; }
            }
            City.roofs.Add(roof); var bb = new Bounds(H(q[0], lo), Vector3.zero); for (int k = 1; k < 4; k++) bb.Encapsulate(H(q[k], yr + 1)); blds.Add(new Bld { q = q, top = yr + (tile ? 3 : 1), d = d, b = bb });
        }
        void HipRoof(Vector3[] q, float y, float over, float pitch)
        {
            var o = Inset(q, -over); float w0 = Vector3.Distance(o[0], o[1]), w1 = Vector3.Distance(o[1], o[2]); if (w0 < w1) { o = new[] { o[1], o[2], o[3], o[0] }; float t = w0; w0 = w1; w1 = t; }
            float h = w1 * .5f * pitch, ins = Mathf.Min(w1 * .5f, w0 * .48f); Vector3 m0 = (o[3] + o[0]) * .5f, m1 = (o[1] + o[2]) * .5f, ax = (m1 - m0).normalized; Vector3 r0 = H(m0 + ax * ins, y + h), r1 = H(m1 - ax * ins, y + h); mb.Tint(Color.Lerp(White, Util.Hex("E8C3A8"), r.F()));
            void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Vector3 u = (d - a).normalized, n = Vector3.Cross(b - a, d - a).normalized; Vector3 v = Vector3.Cross(u, n) * -1; if (v.y < 0) v = -v; mb.Poly(M.Roof, u, v, a, b, c, d, .36f); }
            for (int k = 0; k < 4; k++) o[k].y = y - .12f; F(o[0], r0, r1, o[1]); F(o[1], r1, r1, o[2]); F(o[2], r1, r0, o[3]); F(o[3], r0, r0, o[0]);
            mb.Tint(Util.Hex("8A6A50")); mb.Top(M.Wood, H(o[0], y - .13f), H(o[3], y - .13f), H(o[2], y - .13f), H(o[1], y - .13f), .4f, false); mb.Tint(Util.Hex("D08A66")); mb.Beam(M.Roof, r0 + Vector3.up * .05f, r1 + Vector3.up * .05f, .3f, .18f, .36f); for (int k = 0; k < 4; k++) mb.Beam(M.Roof, o[k] + Vector3.up * .05f, (k == 0 || k == 3 ? r0 : r1) + Vector3.up * .05f, .24f, .14f, .36f);
            if (r.P(.6f)) { Vector3 p = Vector3.Lerp(r0, r1, r.F()) + Vector3.up * -.6f; mb.Tint(Util.Hex("D8C6AC")); mb.Box(M.Plaster, p + Vector3.up * .9f, new Vector3(.7f, 1.8f, .7f), Quaternion.identity, .3f); mb.Tint(Util.Hex("A8674A")); mb.Box(M.Roof, p + Vector3.up * 1.88f, new Vector3(.9f, .14f, .9f), Quaternion.identity, .3f); }
        }
        void GableRoof(Vector3[] q, float y, M wm, Color wall)
        {
            float w0 = Vector3.Distance(q[0], q[1]), w1 = Vector3.Distance(q[1], q[2]); var o = q; if (w0 < w1) o = new[] { q[1], q[2], q[3], q[0] }; float wS = Mathf.Min(w0, w1), wL = Mathf.Max(w0, w1); int bays = wS > 22 ? 2 : 1; mb.Tint(Util.Hex(new[] { "9FA9AC", "A98E78", "8D9A93" }[r.I(0, 3)]));
            float h = wS / bays * .5f * .34f; Color roofC = mb.tint;
            for (int b = 0; b < bays; b++)
            {
                float t0 = b / (float)bays, t1 = (b + 1f) / bays, tm = (t0 + t1) * .5f; Vector3 A = H(Vector3.Lerp(o[0], o[3], t0), y), B = H(Vector3.Lerp(o[1], o[2], t0), y), C = H(Vector3.Lerp(o[1], o[2], t1), y), D = H(Vector3.Lerp(o[0], o[3], t1), y), R0 = H(Vector3.Lerp(o[0], o[3], tm), y + h), R1 = H(Vector3.Lerp(o[1], o[2], tm), y + h);
                Vector3 u = (B - A).normalized, v0 = (R0 - A).normalized, v1 = (R0 - D).normalized; mb.Tint(roofC); mb.Poly(M.Corrugated, u, v0, A, R0, R1, B, .3f); mb.Poly(M.Corrugated, u, v1, C, R1, R0, D, .3f);
                mb.Tint(wall); Vector3 z = (C - B).normalized; mb.Poly(wm, z, Vector3.up, D, R0, R0, A, .3f); mb.Poly(wm, z, Vector3.up, B, R1, R1, C, .3f);
                for (float t = 4; t < wL - 3; t += r.R(5, 9)) { Vector3 p = Vector3.Lerp(R0, R1, t / wL); if (r.P(.35f)) { mb.Tint(Metal); mb.Cyl(M.Metal, p - Vector3.up * .2f, .32f, .32f, .9f, 10, .5f, false); mb.Cyl(M.Metal, p + Vector3.up * .7f, .5f, .1f, .35f, 10, .5f); } }
            }
        }
        /// <summary>Openings are single quads; the window shader adds recess, frame, glass and a room behind it.</summary>
        void Win(Vector3 bl, Vector3 x, float w, float h, int frame, float kind)
        {
            Vector3 o = bl + Vector3.Cross(Vector3.up, x) * .035f; float seed = r.F(); var old = mb.tint; mb.tint = new Color32((byte)Mathf.Clamp(w * 25, 0, 255), (byte)Mathf.Clamp(h * 25, 0, 255), (byte)(frame * 20 + kind * 5), (byte)(seed * 255)); float m = mb.misc; mb.misc = seed;
            mb.Quad(M.Glass, o, o + Vector3.up * h, o + Vector3.up * h + x * w, o + x * w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, false); mb.tint = old; mb.misc = m;
        }
        void Facade(Vector3 a, Vector3 b, float yb, float gh, float fh, int floors, int style, bool street, int d, Color shut, int frame, Color wall, M wm, bool stone)
        {
            Vector3 x = b - a; float L = x.magnitude; x /= L; Vector3 n = new Vector3(x.z, 0, -x.x); var qx = Quaternion.LookRotation(-n, Vector3.up); Color trim = Color.Lerp(wall, White, .55f);
            if (style == 3) { Warehouse(a, x, n, qx, L, yb, gh, street, frame); return; }
            float uw = style == 2 ? r.R(2.9f, 3.6f) : r.R(2.5f, 3.3f); int nu = Mathf.Max(1, Mathf.FloorToInt((L - .8f) / uw)); float us = L / nu, ww = style == 2 ? 1.5f : style == 0 ? .95f : 1.02f, wh = style == 2 ? 1.65f : style == 0 ? 1.25f : 1.75f; bool shops = street && (style == 2 || d == 5 || d == 6 && r.P(.3f)) && L > 6; int door = street ? r.I(0, nu) : -1; bool bay = style == 1 && street && floors > 1 && L > 6.5f && r.P(.55f); int b0 = nu / 3, b1 = Mathf.Max(b0, nu - 1 - nu / 3);
            Vector3 P(float s, float y, float o = 0) { return new Vector3(a.x + x.x * s + n.x * o, y, a.z + x.z * s + n.z * o); }
            if (!street) { if (r.P(.35f)) return; }
            bool balc = style == 2 && street, plantRow = (d == 3 || d == 7) && street; mb.Tint(trim);
            if (street && floors > 1 && style != 0) { mb.detail = true; mb.Box(M.Plaster, P(L * .5f, yb + gh, .05f), new Vector3(L, .16f, .12f), qx, .4f, false); mb.detail = false; }
            for (int f = 0; f < floors; f++)
            {
                float y0 = f == 0 ? yb : yb + gh + (f - 1) * fh; bool g = f == 0;
                for (int u = 0; u < nu; u++)
                {
                    float s = (u + .5f) * us; if (!street && r.P(.55f)) continue;
                    if (g && street && u == door) { Door(P(s, y0), x, n, qx, style, shut, trim, stone); continue; }
                    if (g && shops) { Shop(a, x, n, qx, s, y0, us, gh, d, u, nu, trim); continue; }
                    if (bay && f == 1 && u >= b0 && u <= b1) { if (u == b0) Bay(a, x, n, qx, u * us, (b1 + 1) * us, y0, fh, floors - f, shut, frame, wall, wm); if (f == 1) continue; }
                    if (bay && f > 1 && u >= b0 && u <= b1) continue;
                    float w = ww, h = wh, sill = style == 2 ? .85f : .95f; bool bl = balc && !g && (u % 2 == 0 || nu < 4); if (bl) { h = 2.25f; sill = .05f; w = 1.9f; }
                    if (style == 0 && r.P(.12f)) continue; Win(P(s - w * .5f, y0 + sill), x, w, h, frame, bl ? 1 : 0); mb.detail = true;
                    if (style != 2 || !street) { mb.Tint(trim); mb.Box(M.Plaster, P(s, y0 + sill - .06f, .07f), new Vector3(w + .3f, .1f, .16f), qx, .5f, false); }
                    if (style == 1) { mb.Tint(trim); mb.Box(M.Plaster, P(s, y0 + sill + h + .1f, .05f), new Vector3(w + .34f, .2f, .12f), qx, .5f, false); mb.Box(M.Plaster, P(s - w * .5f - .08f, y0 + sill + h * .5f, .03f), new Vector3(.15f, h, .07f), qx, .5f, false); mb.Box(M.Plaster, P(s + w * .5f + .08f, y0 + sill + h * .5f, .03f), new Vector3(.15f, h, .07f), qx, .5f, false); }
                    if (style != 2 && r.P(.8f)) { mb.Tint(shut); bool closed = r.P(.12f); if (closed) mb.Box(M.Wood, P(s, y0 + sill + h * .5f, .06f), new Vector3(w, h, .05f), qx, .8f, false, 2); else { float o = w * .5f + .02f + w * .25f; for (int k = -1; k <= 1; k += 2) mb.Box(M.Wood, P(s + k * o, y0 + sill + h * .5f, .055f), new Vector3(w * .48f, h, .045f), qx * Quaternion.Euler(0, k * r.R(0, 14), 0), .8f, false, 2); } }
                    if (bl) Balcony(P(s, y0), x, n, qx, Mathf.Min(us - .1f, 3f), trim, shut, d);
                    else if (style == 2 && r.P(.16f)) Ac(P(s + w * .5f + .55f, y0 + .55f, .22f), qx);
                    else if (style == 0 && r.P(.18f)) Pot(P(s, y0 + sill - .02f, .16f), .5f);
                    mb.detail = false;
                }
            }
            if (plantRow && r.P(.5f)) Bougain(P(r.R(1, L - 1), yb - .3f, .15f), n, r.R(2.4f, 4.6f), r.R(1.2f, 2.2f));
            if (street && L > 5 && r.P(.2f)) { Vector3 pp = P(.55f, yb + 1.35f, .15f); if (pp.y - City.H(pp.x, pp.z) < 2.5f) panelSpots.Add(new Spot { pos = pp, yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg, district = d }); }
            if (street && L > 7 && r.P(.3f)) { mb.detail = true; mb.Tint(Dark); float s = L - .35f; mb.Cyl(M.Metal, P(s, yb - .2f, .1f), .055f, .055f, gh + (floors - 1) * fh, 6, .5f, false, false); mb.detail = false; }
        }
        void Door(Vector3 p, Vector3 x, Vector3 n, Quaternion q, int style, Color shut, Color trim, bool stone)
        {
            float w = style == 2 ? 1.5f : 1.15f, h = 2.35f; mb.detail = false; Win(p - x * w * .5f, x, w, h, style == 2 ? 4 : 3, 2); mb.detail = true; mb.Tint(shut); if (style != 2) mb.Box(M.Wood, p + Vector3.up * h * .5f + n * .05f, new Vector3(w * .96f, h, .05f), q, .7f, false, 2);
            mb.Tint(trim); for (int k = -1; k <= 1; k += 2) mb.Box(stone ? M.Stone : M.Plaster, p + x * k * (w * .5f + .1f) + Vector3.up * (h * .5f) + n * .05f, new Vector3(.2f, h, .14f), q, .5f, false); mb.Box(stone ? M.Stone : M.Plaster, p + Vector3.up * (h + .12f) + n * .06f, new Vector3(w + .5f, .26f, .18f), q, .5f, false);
            mb.Tint(Util.Hex("D5CCBC")); for (int k = 0; k < 4; k++) { float yy = City.H(p.x + n.x * k * .3f, p.z + n.z * k * .3f); float top = p.y - .02f - k * .16f; if (top < yy + .1f && k > 0) break; mb.Box(M.Stone, new Vector3(p.x, top - .6f, p.z) + n * (.2f + k * .3f), new Vector3(w + .7f, 1.2f, .42f), q, .4f, k == 0); }
            if (r.P(.4f)) Pot(p + x * (w * .5f + .5f) + n * .4f - Vector3.up * .25f, 1); mb.detail = false;
        }
        static readonly int[] ShopSigns = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        void Shop(Vector3 a, Vector3 x, Vector3 n, Quaternion q, float s, float y, float us, float gh, int d, int u, int nu, Color trim)
        {
            Vector3 p = new Vector3(a.x + x.x * s, y, a.z + x.z * s); bool shutdown = r.P(.22f); float w = us - .45f, h = gh - 1.15f; Win(p - x * w * .5f + Vector3.up * .12f, x, w, h, 4, shutdown ? 4 : 3); mb.detail = true; mb.Tint(trim);
            mb.Box(M.Plaster, p + x * (us * .5f) + Vector3.up * (gh * .5f) + n * .06f, new Vector3(.36f, gh, .16f), q, .5f, false);
            if (u % 2 == 0 || nu < 3)
            {
                int id = ShopSigns[r.I(0, ShopSigns.Length)]; Sign(p + Vector3.up * (gh - .55f) + n * .12f, x, Mathf.Min(us * 1.5f, 3.4f), .85f, id, q);
                if (r.P(.7f)) { mb.Tint(Util.Hex(new[] { "C4452F", "2F6F9E", "3D7F62", "D9A441", "E8E0D0" }[r.I(0, 5)])); Awning(p + Vector3.up * (gh - 1.05f) + n * .06f, x, n, us * .96f, r.R(1.1f, 1.7f), .5f); }
            }
            mb.detail = false;
        }
        void Sign(Vector3 c, Vector3 x, float w, float h, int id, Quaternion q)
        {
            float cx = (id % 4) / 4f, cy = 1 - (id / 4 + 1) / 4f; const float e = .004f; mb.Tint(White); Vector3 X = x * w * .5f, Y0 = Vector3.up * h * .5f; Vector3 n = new Vector3(x.z, 0, -x.x);
            mb.Quad(M.Signs, c - X - Y0 + n * .05f, c - X + Y0 + n * .05f, c + X + Y0 + n * .05f, c + X - Y0 + n * .05f, new Vector2(cx + e, cy + e), new Vector2(cx + e, cy + .25f - e), new Vector2(cx + .25f - e, cy + .25f - e), new Vector2(cx + .25f - e, cy + e), false); mb.Tint(Dark); mb.Box(M.Metal, c, new Vector3(w + .08f, h + .08f, .08f), q, .5f, false);
        }
        void Awning(Vector3 p, Vector3 x, Vector3 n, float w, float dep, float drop)
        {
            Vector3 X = x * w * .5f, o = p + n * dep - Vector3.up * drop; bool s = mb.solid; Vector2 u0 = new Vector2(0, 0), u1 = new Vector2(w * 2f, 0);
            mb.Quad(M.Cloth, o - X, p - X, p + X, o + X, u0, new Vector2(0, 1), new Vector2(w * 2f, 1), u1, true); mb.Quad(M.Cloth, o - X - Vector3.up * .25f, o - X, o + X, o + X - Vector3.up * .25f, u0, new Vector2(0, .2f), new Vector2(w * 2f, .2f), u1, false); mb.solid = s;
        }
        void Balcony(Vector3 p, Vector3 x, Vector3 n, Quaternion q, float w, Color trim, Color shut, int d)
        {
            const float dep = 1.15f; mb.detail = false; mb.Tint(trim); mb.Box(M.Concrete, p + n * dep * .5f - Vector3.up * .06f, new Vector3(w, .16f, dep), q, .4f); mb.detail = true; bool solid = mb.misc < .3f; Vector3 A = p - x * w * .5f + n * (dep - .05f), B = p + x * w * .5f + n * (dep - .05f), A0 = p - x * w * .5f + n * .05f, B0 = p + x * w * .5f + n * .05f, U = Vector3.up;
            if (solid) { mb.Tint(trim); mb.Box(M.Plaster, (A + B) * .5f + U * .5f, new Vector3(w, 1f, .1f), q, .4f, false); mb.Box(M.Plaster, (A + A0) * .5f + U * .5f, new Vector3(.1f, 1f, dep), q, .4f, false); mb.Box(M.Plaster, (B + B0) * .5f + U * .5f, new Vector3(.1f, 1f, dep), q, .4f, false); }
            else { mb.Tint(Dark); Rail(A, B); Rail(A0, A); Rail(B, B0); }
            if (r.P(.3f)) for (int k = 0; k < 3; k++) Pot(Vector3.Lerp(A, B, r.F()) + U * .75f - n * .12f, .55f); if (r.P(.25f)) { mb.Tint(Util.Hex(new[] { "E8DCC4", "C8523A", "3C7EA6" }[r.I(0, 3)])); Awning(p + U * 2.65f + n * .05f, x, n, w, 1.3f, .55f); } if (r.P(.2f)) Laundry(A + U * 1.3f, B + U * 1.3f);
        }
        void Rail(Vector3 a, Vector3 b)
        {
            Vector3 U = Vector3.up; mb.Beam(M.Metal, a + U * 1f, b + U * 1f, .05f, .05f, .5f); mb.Beam(M.Metal, a + U * .1f, b + U * .1f, .03f, .03f, .5f); float l = Vector3.Distance(a, b); int n = Mathf.Max(2, Mathf.RoundToInt(l / .17f)); Vector3 d = (b - a).normalized * .012f, z = Vector3.Cross(U, d);
            for (int k = 0; k <= n; k++) { Vector3 p = Vector3.Lerp(a, b, k / (float)n); Vector3 n0 = z.normalized; mb.QuadN(M.Metal, p - d + U * .1f, p - d + U, p + d + U, p + d + U * .1f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, -n0, -n0, -n0, -n0); mb.QuadN(M.Metal, p + d + U * .1f, p + d + U, p - d + U, p - d + U * .1f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, n0, n0, n0, n0); }
        }
        /// <summary>Overhanging bay window ("cumba"), the signature of old Aegean streets.</summary>
        void Bay(Vector3 a, Vector3 x, Vector3 n, Quaternion q, float s0, float s1, float y, float fh, int fl, Color shut, int frame, Color wall, M wm)
        {
            const float o = .85f; float w = s1 - s0 - .3f, H1 = fh * fl - .15f; Vector3 c = a + x * (s0 + s1) * .5f; c.y = y; mb.Tint(Color.Lerp(wall, White, .2f)); mb.Box(wm, c + n * o * .5f + Vector3.up * (H1 * .5f), new Vector3(w, H1, o), q, .3f, true, 2 | 16 | 32); mb.Tint(Util.Hex("8A6A50"));
            mb.Box(M.Wood, c + n * o * .5f - Vector3.up * .05f, new Vector3(w + .1f, .14f, o + .05f), q, .5f, true, 2); mb.Tint(Util.Hex("D99A78")); Vector3 A = c - x * (w * .5f + .2f) + n * (o + .3f) + Vector3.up * H1, B = c + x * (w * .5f + .2f) + n * (o + .3f) + Vector3.up * H1; mb.Poly(M.Roof, x, (Vector3.up * .5f - n).normalized, A, A - n * (o + .3f) + Vector3.up * .5f, B - n * (o + .3f) + Vector3.up * .5f, B, .36f);
            mb.detail = true; mb.Tint(Util.Hex("7A5B44")); for (int k = -1; k <= 1; k++) { Vector3 b = c + x * k * w * .4f; mb.Beam(M.Wood, b - Vector3.up * .95f + n * .02f, b + n * (o - .1f) - Vector3.up * .1f, .14f, .16f, .5f); } mb.detail = false;
            int nw = Mathf.Max(2, Mathf.RoundToInt(w / 1.35f)); for (int f = 0; f < fl; f++) for (int k = 0; k < nw; k++) { float s = -w * .5f + (k + .5f) * w / nw, ww = Mathf.Min(.95f, w / nw - .25f); Vector3 p = c + x * s + n * (o + .001f) + Vector3.up * (f * fh + .8f); Win(p - x * ww * .5f, x, ww, 1.75f, frame, 0); mb.detail = true; mb.Tint(shut); mb.Box(M.Wood, p + x * (ww * .5f + .09f) + Vector3.up * .87f + n * .03f, new Vector3(.12f, 1.95f, .06f), q, .8f, false); mb.Box(M.Wood, p - Vector3.up * .08f + n * .05f, new Vector3(w / nw, .1f, .12f), q, .8f, false); mb.detail = false; }
        }
        void Warehouse(Vector3 a, Vector3 x, Vector3 n, Quaternion q, float L, float yb, float gh, bool street, int frame)
        {
            Vector3 P(float s, float y, float o = 0) { return new Vector3(a.x + x.x * s + n.x * o, y, a.z + x.z * s + n.z * o); }
            mb.Tint(Util.Hex("A9A39A")); int np = Mathf.Max(2, Mathf.RoundToInt(L / 5.5f)); for (int k = 0; k <= np; k++) mb.Box(M.Concrete, P(Mathf.Clamp(L * k / np, .2f, L - .2f), yb + gh * .5f, .08f), new Vector3(.42f, gh, .3f), q, .4f, false); mb.Box(M.Concrete, P(L * .5f, yb + gh - .15f, .1f), new Vector3(L, .3f, .28f), q, .4f, false); int dr = street ? r.I(0, np) : -1;
            for (int k = 0; k < np; k++)
            {
                float s = L * (k + .5f) / np, w = L / np - .9f; Win(P(s - w * .5f, yb + gh - 2.2f), x, w, 1.4f, 4, 5); if (!street) continue;
                if (k == dr || r.P(.25f)) { float dw = Mathf.Min(w, 4.2f), dh = Mathf.Min(gh - 2.7f, 4.4f); mb.Tint(Util.Hex(new[] { "4C6E86", "8C4A38", "5E7565", "8A8375" }[r.I(0, 4)])); mb.Box(M.Corrugated, P(s, yb + dh * .5f - .1f, .06f), new Vector3(dw, dh + .2f, .1f), q, .5f, false); mb.Tint(Yellow); mb.detail = true; for (int e = -1; e <= 1; e += 2) mb.Box(M.Metal, P(s + e * (dw * .5f + .12f), yb + dh * .5f, .12f), new Vector3(.16f, dh, .16f), q, .5f, false); mb.detail = false; }
                else if (r.P(.3f)) { mb.Tint(White); Graf(P(s, yb + 1.5f, .04f), x, Mathf.Min(w, 3.4f), r.I(0, 4)); }
            }
            if (street && r.P(.5f)) { mb.detail = true; Sign(P(L * .5f, yb + gh * .62f, .3f), x, 4.2f, 1.05f, r.I(11, 16), q); mb.detail = false; }
        }
        public void Graf(Vector3 c, Vector3 x, float w, int id)
        {
            float u = (id % 2) * .5f, v = id / 2 == 0 ? .5f : 0; Vector3 X = x * w * .5f, Y0 = Vector3.up * w * .5f; bool dt = mb.detail; mb.detail = true; mb.Quad(M.Graffiti, c - X - Y0, c - X + Y0, c + X + Y0, c + X - Y0, new Vector2(u, v), new Vector2(u, v + .5f), new Vector2(u + .5f, v + .5f), new Vector2(u + .5f, v), false); mb.detail = dt;
        }
    }
}

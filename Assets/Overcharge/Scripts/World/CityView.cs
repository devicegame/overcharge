using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overcharge
{
    /// <summary>Turns generated buffers into scene objects, culls small detail and animates moving landmarks.</summary>
    public class CityView
    {
        class Mv { public CityBuilder.Mover m; public Transform t; public float ph; }
        class Dt { public GameObject go; public Vector3 c; public bool on = true; }
        readonly List<Mv> movers = new List<Mv>(); readonly List<Dt> details = new List<Dt>(); public Transform root; public float progress; public float detailDist = 150; float cullT; public Transform gullRoot;

        public IEnumerator Build(CityBuilder b)
        {
            root = new GameObject("Sektor01").transform; int n = 0, total = b.mb.cells.Count;
            foreach (var kv in b.mb.cells)
            {
                var c = kv.Value; var g = new GameObject("Blok " + n); g.transform.SetParent(root, false); g.isStatic = true; for (int m = 0; m < (int)M.COUNT; m++) if (c.main[m] != null && c.main[m].i.Count > 0) Obj(g.transform, c.main[m], (M)m, true);
                bool any = false; foreach (var x in c.detail) if (x != null && x.i.Count > 0) any = true;
                if (any) { var d = new GameObject("Detay"); d.transform.SetParent(g.transform, false); for (int m = 0; m < (int)M.COUNT; m++) if (c.detail[m] != null && c.detail[m].i.Count > 0) Obj(d.transform, c.detail[m], (M)m, false); details.Add(new Dt { go = d, c = c.center }); }
                Clean(c.col); if (c.col.i.Count > 0) { var cm = new Mesh { name = "col", indexFormat = c.col.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; cm.SetVertices(c.col.v); cm.SetTriangles(c.col.i, 0); var mc = g.AddComponent<MeshCollider>(); mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase; mc.sharedMesh = cm; }
                n++; progress = n / (float)total; if (n % 3 == 0) yield return null;
            }
            foreach (var kv in b.Prototypes()) { protos[kv.Key] = new List<KeyValuePair<Mesh, M>>(); foreach (var cell in kv.Value.cells.Values) for (int m = 0; m < (int)M.COUNT; m++) if (cell.main[m] != null && cell.main[m].i.Count > 0) protos[kv.Key].Add(new KeyValuePair<Mesh, M>(cell.main[m].ToMesh(kv.Key), (M)m)); }
            foreach (var m in b.movers) { if (m.kind == "beam" || m.kind == "hook") continue; var t = Spawn(m.kind); t.SetParent(root, false); t.position = m.pos; t.rotation = Quaternion.Euler(0, m.yaw, 0); t.localScale = Vector3.one * m.scale; movers.Add(new Mv { m = m, t = t, ph = Util.Hash((int)(m.pos.x * 10), (int)(m.pos.z * 10), 1) * 10 }); }
            b.mb = null; yield return null;
        }
        readonly Dictionary<string, List<KeyValuePair<Mesh, M>>> protos = new Dictionary<string, List<KeyValuePair<Mesh, M>>>();
        public Transform Spawn(string kind) { var g = new GameObject(kind); foreach (var p in protos[kind]) { var o = new GameObject(p.Value.ToString()); o.transform.SetParent(g.transform, false); o.AddComponent<MeshFilter>().sharedMesh = p.Key; o.AddComponent<MeshRenderer>().sharedMaterial = Res.City(p.Value); } return g.transform; }
        /// <summary>Zero-area triangles upset the physics cooker, so they are dropped here.</summary>
        static void Clean(ColBuf b) { int w = 0; for (int k = 0; k + 2 < b.i.Count; k += 3) { Vector3 p = b.v[b.i[k]]; if (Vector3.Cross(b.v[b.i[k + 1]] - p, b.v[b.i[k + 2]] - p).sqrMagnitude < 1e-8f) continue; b.i[w] = b.i[k]; b.i[w + 1] = b.i[k + 1]; b.i[w + 2] = b.i[k + 2]; w += 3; } b.i.RemoveRange(w, b.i.Count - w); }
        static void Obj(Transform parent, Buf b, M m, bool main)
        {
            var o = new GameObject(m.ToString()); o.transform.SetParent(parent, false); o.isStatic = true; o.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(m.ToString()); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Res.City(m); r.lightProbeUsage = LightProbeUsage.Off;
            r.shadowCastingMode = m == M.Glass || m == M.Graffiti || m == M.Signs || m == M.Glow || !main && m != M.Foliage && m != M.Cloth && m != M.Wood ? ShadowCastingMode.Off : m == M.Cloth || m == M.Foliage || m == M.Corrugated ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
        }
        public void Tick(Vector3 cam, float t, float dt)
        {
            cullT -= dt; if (cullT <= 0) { cullT = .25f; foreach (var d in details) { bool on = Util.FlatDist(d.c, cam) < detailDist + (d.on ? 12 : 0); if (on != d.on) { d.on = on; d.go.SetActive(on); } } }
            foreach (var m in movers)
            {
                if (m.m.kind == "mill") m.t.localRotation = Quaternion.Euler(0, m.m.yaw, 0) * Quaternion.Euler(0, 0, (t * 22 + m.ph * 36) * -1); else if (m.m.kind == "rotor") m.t.localRotation = Quaternion.Euler(0, m.m.yaw, 0) * Quaternion.Euler(0, 0, t * -46);
                else { float a = t * .9f + m.ph; m.t.position = m.m.pos + new Vector3(Mathf.Sin(a * .37f) * .12f, Mathf.Sin(a) * .11f + Mathf.Sin(a * 1.7f) * .04f, Mathf.Cos(a * .31f) * .12f); m.t.rotation = Quaternion.Euler(Mathf.Sin(a * .8f) * 1.6f, m.m.yaw + Mathf.Sin(a * .21f) * 2f, Mathf.Sin(a * 1.1f + 1) * 3.2f); }
            }
        }
    }
}

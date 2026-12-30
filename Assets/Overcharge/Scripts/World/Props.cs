using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Small quest props built from the city's own mesh writer: package, gang panel, antenna, breaker.</summary>
    public static class Props
    {
        static readonly Dictionary<string, List<KeyValuePair<Mesh, M>>> cache = new Dictionary<string, List<KeyValuePair<Mesh, M>>>();
        static List<KeyValuePair<Mesh, M>> Build(string k)
        {
            List<KeyValuePair<Mesh, M>> l; if (cache.TryGetValue(k, out l) && l[0].Key) return l; var m = new MeshB { solid = false }; m.At(Vector3.zero); Quaternion q = Quaternion.identity; Color dk = Util.Hex("262B30"), gr = Util.Hex("7C868C"), am = Util.Hex("E0A030");
            if (k == "paket") { m.Tint(Util.Hex("D8D2C2")); m.Box(M.Plaster, new Vector3(0, .2f, 0), new Vector3(.62f, .4f, .42f), q, 1); m.Tint(am); m.Box(M.Plaster, new Vector3(0, .2f, 0), new Vector3(.1f, .42f, .44f), q, 1); m.Box(M.Plaster, new Vector3(0, .2f, 0), new Vector3(.64f, .1f, .44f), q, 1); m.Tint(dk); m.Box(M.Metal, new Vector3(0, .44f, 0), new Vector3(.24f, .04f, .05f), q, 1); m.Tint(Util.Hex("5FD4FF")); m.misc = 3; m.Box(M.Glow, new Vector3(.2f, .3f, -.215f), new Vector3(.09f, .05f, .02f), q, 1); }
            else if (k == "pano") { m.Tint(Util.Hex("5A6066")); m.Box(M.Metal, new Vector3(0, .95f, 0), new Vector3(1.1f, 1.5f, .5f), q, .6f); m.Tint(dk); m.Box(M.Metal, new Vector3(0, .12f, 0), new Vector3(1.2f, .24f, .6f), q, .6f); m.Tint(Util.Hex("B03A28")); m.Box(M.Plaster, new Vector3(0, 1.45f, -.26f), new Vector3(.9f, .22f, .02f), q, 1); m.Tint(Util.Hex("FF4A2E")); m.misc = 5; for (int i = 0; i < 3; i++) m.Box(M.Glow, new Vector3(-.3f + i * .3f, 1.18f, -.26f), new Vector3(.12f, .12f, .03f), q, 1); m.Tint(Util.Hex("7A4030")); for (int i = 0; i < 3; i++) m.Cyl(M.Plaster, new Vector3(-.3f + i * .3f, 1.7f, 0), .08f, .05f, .34f, 10, 1); m.Tint(dk); for (int i = 0; i < 4; i++) m.Tube(M.Metal, new List<Vector3> { new Vector3(-.4f + i * .26f, .5f, -.26f), new Vector3(-.5f + i * .3f, .16f, -.55f), new Vector3(-.7f + i * .42f, .04f, -1.1f), new Vector3(-1.1f + i * .7f, .03f, -1.7f) }, .035f, 6); }
            else if (k == "anten") { m.Tint(gr); for (int i = 0; i < 3; i++) { float a = i * 2.094f; m.Beam(M.Metal, new Vector3(Mathf.Cos(a) * .5f, 0, Mathf.Sin(a) * .5f), new Vector3(0, 1.1f, 0), .04f, .04f, 1); } m.Beam(M.Metal, new Vector3(0, .9f, 0), new Vector3(0, 2.6f, 0), .045f, .045f, 1); for (int i = 0; i < 5; i++) m.Beam(M.Metal, new Vector3(-.5f + i * .07f, 1.5f + i * .24f, 0), new Vector3(.5f - i * .07f, 1.5f + i * .24f, 0), .025f, .025f, 1); m.Tint(dk); m.Box(M.Metal, new Vector3(0, .85f, 0), new Vector3(.36f, .3f, .26f), q, 1); m.Tint(Util.Hex("5FD4FF")); m.misc = 5; m.Box(M.Glow, new Vector3(0, 2.64f, 0), Vector3.one * .09f, q, 1); m.Box(M.Glow, new Vector3(0, .88f, -.14f), new Vector3(.2f, .09f, .02f), q, 1); }
            else { m.Tint(gr); m.Box(M.Metal, new Vector3(0, .5f, 0), new Vector3(.5f, 1, .5f), q, 1); }
            l = new List<KeyValuePair<Mesh, M>>(); foreach (var c in m.cells.Values) for (int i = 0; i < (int)M.COUNT; i++) if (c.main[i] != null) l.Add(new KeyValuePair<Mesh, M>(c.main[i].ToMesh(k), (M)i)); cache[k] = l; return l;
        }
        public static Transform Spawn(string k, Vector3 p, float yaw) { var g = new GameObject("Gorev " + k).transform; g.position = p; g.rotation = Quaternion.Euler(0, yaw, 0); foreach (var x in Build(k)) { var o = new GameObject("parca"); o.transform.SetParent(g, false); o.AddComponent<MeshFilter>().sharedMesh = x.Key; o.AddComponent<MeshRenderer>().sharedMaterial = Res.City(x.Value); } return g; }
    }
}

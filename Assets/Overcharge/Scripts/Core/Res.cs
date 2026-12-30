using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Central cache for everything that comes out of Resources, plus the material library.</summary>
    public static class Res
    {
        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static T Load<T>(string path) where T : Object
        {
            Object o; string k = typeof(T).Name + path; if (cache.TryGetValue(k, out o) && o) return (T)o; var r = Resources.Load<T>(path); if (!r) Debug.LogWarning("Overcharge: missing resource " + path); cache[k] = r; return r;
        }
        public static Texture2D Tex(string n) { return Load<Texture2D>("Tex/" + n); }
        public static Texture2D Spr(string n) { return Load<Texture2D>("Sprites/" + n); }
        public static byte[] Bytes(string path) { var t = Load<TextAsset>(path); return t ? t.bytes : null; }
        public static string Text(string path) { var t = Load<TextAsset>(path); return t ? t.text : ""; }
        public static Font Font(string n) { return Load<Font>("Fonts/" + n); }
        public static Shader Shader(string n) { var s = Load<Shader>("Shaders/" + n); return s ? s : UnityEngine.Shader.Find("Overcharge/" + n); }
        public static Material NewMat(string shader) { return new Material(Shader(shader)) { name = shader }; }

        static readonly string[] TexOf = { "plaster", "plaster_worn", "stone", "cobble", "paving", "roof", "wood", "asphalt", "concrete", "corrugated", "metal", "ground", "rock" };
        public static Material City(M m)
        {
            string k = "city" + m; Material r; if (mats.TryGetValue(k, out r) && r) return r;
            if (m == M.Glass) r = NewMat("Window");
            else if (m == M.Foliage) { r = NewMat("Foliage"); r.SetTexture("_BaseMap", Spr("foliage")); r.SetFloat("_Cutoff", .42f); r.SetFloat("_Wind", .05f); r.SetFloat("_Trans", .9f); }
            else if (m == M.Cloth) { r = NewMat("Foliage"); r.SetFloat("_Stripes", 1); r.SetFloat("_Wind", .09f); r.SetFloat("_Trans", .75f); }
            else if (m == M.Signs) { r = NewMat("Glow"); r.SetTexture("_BaseMap", Spr("signs")); r.SetFloat("_Mode", 1); }
            else if (m == M.Graffiti) { r = NewMat("Glow"); r.SetTexture("_BaseMap", Spr("graffiti")); r.SetFloat("_Mode", 2); r.SetFloat("_Cutoff", .35f); }
            else if (m == M.Glow) { r = NewMat("Glow"); r.SetFloat("_Mode", 0); }
            else
            {
                r = NewMat("City"); string t = TexOf[(int)m]; r.SetTexture("_BaseMap", Tex(t + "_C")); r.SetTexture("_BumpMap", Tex(t + "_N")); r.SetTexture("_MaskMap", Tex(t + "_M")); r.SetTexture("_NoiseMap", Tex("noise"));
                bool ground = m == M.Cobble || m == M.Paving || m == M.Asphalt || m == M.Concrete; r.SetFloat("_Wet", ground ? .85f : 0f); r.SetFloat("_Macro", m == M.Metal ? .15f : m == M.Ground || m == M.Rock ? .6f : .38f); r.SetFloat("_Bump", m == M.Cobble || m == M.Stone ? 1.25f : 1f); if (m == M.Roof) r.SetColor("_Tint", new Color(.93f, 1.08f, 1.16f)); else if (m == M.Cobble || m == M.Asphalt) r.SetColor("_Tint", new Color(1.2f, 1.2f, 1.2f));
            }
            r.name = "City " + m; mats[k] = r; return r;
        }
        /// <summary>Sprite effect material. blend 0: additive, 1: premultiplied alpha.</summary>
        public static Material Fx(string sprite, int blend, float soft = .6f, bool through = false, bool lit = false)
        {
            string k = "fx" + sprite + blend + soft + through + lit; Material r; if (mats.TryGetValue(k, out r) && r) return r; r = NewMat("Fx"); r.SetTexture("_BaseMap", Spr(sprite)); r.SetFloat("_Soft", soft); r.SetFloat("_Src", 1); r.SetFloat("_Dst", blend == 0 ? 1 : 10); r.SetFloat("_ZT", through ? 8 : 4); r.SetFloat("_Lit", lit ? 1 : 0); r.renderQueue = blend == 0 ? 3100 : 3000; r.name = k; mats[k] = r; return r;
        }
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Sprite Sprite(string n)
        {
            Sprite s; if (sprites.TryGetValue(n, out s) && s) return s; bool port = n.StartsWith("p:"); var t = port ? Load<Texture2D>("Portraits/" + n.Substring(2)) : Spr(n); if (!t) return null;
            float b = n == "ui_panel" || n == "ui_frame" ? 14 : n == "ui_pill" ? t.height * .48f : 0; s = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b)); sprites[n] = s; return s;
        }
    }
}

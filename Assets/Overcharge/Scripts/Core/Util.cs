using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Deterministic random generator so the city is identical on every machine.</summary>
    public class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)(seed * 747796405 + 1403630843); if (s == 0) s = 1; Next(); Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F() { return (Next() & 0xFFFFFF) / 16777216f; }
        public float R(float a, float b) { return a + (b - a) * F(); }
        public int I(int a, int bExclusive) { return bExclusive <= a ? a : a + (int)(Next() % (uint)(bExclusive - a)); }
        public bool P(float p) { return F() < p; }
        public T Pick<T>(IList<T> l) { return l[I(0, l.Count)]; }
        public float G() { return (F() + F() + F() + F() - 2f) * 0.86f; }
    }

    public static class Util
    {
        public static readonly System.Random Sys = new System.Random();
        public static float Rand(float a, float b) { return a + (b - a) * (float)Sys.NextDouble(); }
        public static int RandI(int a, int b) { return Sys.Next(a, Math.Max(a + 1, b)); }
        public static T Pick<T>(IList<T> l) { return l[Sys.Next(0, l.Count)]; }
        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t);
        }
        public static float Damp(float a, float b, float k, float dt) { return Mathf.Lerp(a, b, 1f - Mathf.Exp(-k * dt)); }
        public static Vector3 Damp(Vector3 a, Vector3 b, float k, float dt) { return Vector3.Lerp(a, b, 1f - Mathf.Exp(-k * dt)); }
        public static Quaternion Damp(Quaternion a, Quaternion b, float k, float dt) { return Quaternion.Slerp(a, b, 1f - Mathf.Exp(-k * dt)); }
        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public static float FlatDist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        public static Color Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }
        public static Color A(Color c, float a) { c.a = a; return c; }
        public static float Hash(int x, int y, int s)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216f;
        }
        public static float VNoise(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        public static float Fbm(float x, float y, int s, int oct)
        {
            float v = 0, a = 0.5f, n = 0;
            for (int i = 0; i < oct; i++) { v += a * VNoise(x, y, s + i * 17); n += a; a *= 0.5f; x = x * 2.03f + 13.7f; y = y * 2.03f + 7.1f; }
            return v / n;
        }
        public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) { return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t); }
        public static float DistToSegment(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            Vector3 d = b - a; float l = d.sqrMagnitude; t = l < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, d) / l);
            return Vector3.Distance(p, a + d * t);
        }
        public static string Clean(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Replace("**", "").Replace("  ", " ").Trim();
            if (s.Length > max) { int c = s.LastIndexOf(' ', max - 1); s = s.Substring(0, c > max / 2 ? c : max - 1).TrimEnd(',', '.', ' ') + "…"; }
            return s;
        }
    }

    /// <summary>The single source of colour for the whole game (art bible).</summary>
    public static class Palette
    {
        public static readonly Color SunKey = Util.Hex("FFB066"), SkyFill = Util.Hex("6E86B8"), Horizon = Util.Hex("FF9A5A");
        public static readonly Color Plaster = Util.Hex("F4EDE0"), Terracotta = Util.Hex("C8714A"), Aegean = Util.Hex("1F6FA8");
        public static readonly Color Volt = Util.Hex("5FD4FF"), VoltHot = Util.Hex("D6F6FF"), Rage = Util.Hex("FF4A2E"), RageHot = Util.Hex("FFD2B0");
        public static readonly Color Amber = Util.Hex("FFC53D"), Ink = Util.Hex("0C141C"), Slate = Util.Hex("16222E"), Bone = Util.Hex("F2ECDF");
        public static readonly Color Mist = Util.Hex("9FB3C4"), Good = Util.Hex("58C8FF"), Bad = Util.Hex("FF5A3C"), Gang = Util.Hex("E0382C"), Heal = Util.Hex("7BE3A1");
    }
}

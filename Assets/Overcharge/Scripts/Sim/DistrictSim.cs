using System;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Karma runs from -100 (destroyer) to +100 (rescuer).</summary>
    public static class Karma
    {
        public static float V; public static Action<float, string> Changed;
        static readonly string[] Up = { "Kararsız", "Fener", "Koruyucu", "Kurtarıcı" }, Down = { "Kararsız", "Başıbozuk", "Fırtına", "Yıkıcı" };
        public static int Tier { get { float a = Mathf.Abs(V); return a < 12 ? 0 : a < 40 ? 1 : a < 75 ? 2 : 3; } }
        public static string Title { get { return V >= 0 ? Up[Tier] : Down[Tier]; } }
        public static bool Good { get { return V >= 0; } }
        public static void Add(float d, string why) { if (Mathf.Abs(d) < .01f) return; V = Mathf.Clamp(V + d, -100, 100); if (Changed != null) Changed(d, why); }
        public static Color Col { get { return Color.Lerp(Palette.Volt, Palette.Rage, Mathf.Clamp01(-V / 55f)); } }
        public static Color Hot { get { return Color.Lerp(Palette.VoltHot, Palette.RageHot, Mathf.Clamp01(-V / 55f)); } }
    }

    /// <summary>Living balance of the eight districts: electricity, gang control and morale push on each other.</summary>
    public class DistrictSim
    {
        public static DistrictSim I; public readonly float[] power = new float[8], gang = new float[8], morale = new float[8]; readonly float[] powerT = new float[8]; float tick; public int hours;
        public Action<int, string, float> Shift; public Action<int> Blackout, Restored, Freed, Lost; readonly bool[] dark = new bool[8], free = new bool[8];
        static readonly int[][] Nb = { new[] { 1, 4 }, new[] { 0, 2, 5 }, new[] { 1, 3, 6 }, new[] { 2, 7 }, new[] { 0, 5 }, new[] { 1, 4, 6 }, new[] { 2, 5, 7 }, new[] { 3, 6 } };
        public DistrictSim() { I = this; Reset(); }
        public void Reset()
        {
            float[] p = { .30f, .48f, .74f, .66f, .36f, .52f, .60f, .70f }, g = { .92f, .70f, .34f, .28f, .74f, .56f, .40f, .22f }; for (int i = 0; i < 8; i++) { power[i] = powerT[i] = p[i]; gang[i] = g[i]; morale[i] = .5f; dark[i] = false; free[i] = false; }
        }
        public void Power(int d, float v, bool tell = true) { powerT[d] = Mathf.Clamp01(powerT[d] + v); if (tell && Mathf.Abs(v) >= .02f && Shift != null) Shift(d, "Elektrik", v); }
        public void Gang(int d, float v, bool tell = true) { gang[d] = Mathf.Clamp01(gang[d] + v); if (tell && Mathf.Abs(v) >= .02f && Shift != null) Shift(d, "Kablo Çetesi", v); Check(d); }
        public void Morale(int d, float v) { morale[d] = Mathf.Clamp01(morale[d] + v); }
        void Check(int d) { if (!free[d] && gang[d] < .1f) { free[d] = true; if (Freed != null) Freed(d); } else if (free[d] && gang[d] > .3f) { free[d] = false; if (Lost != null) Lost(d); } }
        public float AvgPower { get { float s = 0; foreach (float f in power) s += f; return s / 8; } }
        public float AvgGang { get { float s = 0; foreach (float f in gang) s += f; return s / 8; } }
        public int WorstGang(int not = -1) { int b = 0; float m = -1; for (int i = 0; i < 8; i++) if (i != not && gang[i] > m) { m = gang[i]; b = i; } return b; }
        public int Darkest(int not = -1) { int b = 0; float m = 2; for (int i = 0; i < 8; i++) if (i != not && power[i] < m) { m = power[i]; b = i; } return b; }
        public void Tick(float dt)
        {
            for (int i = 0; i < 8; i++) power[i] = Mathf.MoveTowards(power[i], powerT[i], dt * .22f); tick += dt; if (tick < 6) return; tick = 0; hours++;
            for (int i = 0; i < 8; i++)
            {
                float ng = 0, np = 0; foreach (int n in Nb[i]) { ng += gang[n]; np += powerT[n]; } ng /= Nb[i].Length; np /= Nb[i].Length;
                // the gang spreads from strong neighbours into dark, hopeless streets; light and hope push it back
                float push = (ng - gang[i]) * .010f + (.45f - powerT[i]) * .006f + (.5f - morale[i]) * .008f; if (free[i]) push = Mathf.Min(push, .001f); gang[i] = Mathf.Clamp01(gang[i] + push);
                float want = Mathf.Lerp(.95f, .18f, gang[i]) * .7f + np * .3f; powerT[i] = Mathf.Clamp01(Mathf.MoveTowards(powerT[i], want, .006f)); morale[i] = Mathf.Clamp01(morale[i] + (powerT[i] - .5f) * .006f - (gang[i] - .5f) * .006f + Karma.V * .00004f);
                if (!dark[i] && powerT[i] < .12f) { dark[i] = true; if (Blackout != null) Blackout(i); } else if (dark[i] && powerT[i] > .4f) { dark[i] = false; if (Restored != null) Restored(i); } Check(i);
            }
        }
        public string Describe(int d) { return City.Names[d] + ": elektrik %" + Mathf.RoundToInt(power[d] * 100) + ", çete kontrolü %" + Mathf.RoundToInt(gang[d] * 100) + ", halkın morali %" + Mathf.RoundToInt(morale[d] * 100); }
        public Json Save() { var o = Json.Obj(); Json a = Json.Arr(), b = Json.Arr(), c = Json.Arr(); for (int i = 0; i < 8; i++) { a.Add(powerT[i]); b.Add(gang[i]); c.Add(morale[i]); } return o.Set("p", a).Set("g", b).Set("m", c); }
        public void Load(Json j) { if (j["p"].Count != 8) return; for (int i = 0; i < 8; i++) { power[i] = powerT[i] = j["p"][i].Num(.5f); gang[i] = j["g"][i].Num(.5f); morale[i] = j["m"][i].Num(.5f); free[i] = gang[i] < .1f; dark[i] = powerT[i] < .12f; } }
    }
}

using System;
using System.IO;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Post-processing wishes of gameplay and cutscenes; read by Render/PostFx.</summary>
    public static class Look { public static float focus, aperture = 5, vignette, sat, exposure, chroma, bloom, grain; public static bool motionBlur = true; public static void Reset() { focus = 0; vignette = sat = exposure = chroma = bloom = grain = 0; } }

    public static class Settings
    {
        public static int Diff = 1, Quality = 2; public static string Url = "http://localhost:1234/v1", Model = ""; public static float Temp = .8f; public static bool LlmOn = true; public static Action Changed;
        public static void Load() { Diff = PlayerPrefs.GetInt("oc_diff", 1); Quality = PlayerPrefs.GetInt("oc_qual", 2); Url = PlayerPrefs.GetString("oc_url", Url); Model = PlayerPrefs.GetString("oc_model", ""); Temp = PlayerPrefs.GetFloat("oc_temp", .8f); LlmOn = PlayerPrefs.GetInt("oc_llm", 1) == 1; Sfx.VolMaster = PlayerPrefs.GetFloat("oc_v0", .9f); Sfx.VolMusic = PlayerPrefs.GetFloat("oc_v1", .7f); Sfx.VolSfx = PlayerPrefs.GetFloat("oc_v2", .9f); Sfx.VolVoice = PlayerPrefs.GetFloat("oc_v3", 1f); GameInput.MouseSens = PlayerPrefs.GetFloat("oc_sens", 1f); GameInput.InvertY = PlayerPrefs.GetInt("oc_inv", 0) == 1; }
        public static void Save() { PlayerPrefs.SetInt("oc_diff", Diff); PlayerPrefs.SetInt("oc_qual", Quality); PlayerPrefs.SetString("oc_url", Url); PlayerPrefs.SetString("oc_model", Model); PlayerPrefs.SetFloat("oc_temp", Temp); PlayerPrefs.SetInt("oc_llm", LlmOn ? 1 : 0); PlayerPrefs.SetFloat("oc_v0", Sfx.VolMaster); PlayerPrefs.SetFloat("oc_v1", Sfx.VolMusic); PlayerPrefs.SetFloat("oc_v2", Sfx.VolSfx); PlayerPrefs.SetFloat("oc_v3", Sfx.VolVoice); PlayerPrefs.SetFloat("oc_sens", GameInput.MouseSens); PlayerPrefs.SetInt("oc_inv", GameInput.InvertY ? 1 : 0); PlayerPrefs.Save(); }
        public static void Apply() { if (Changed != null) Changed(); }
    }

    /// <summary>One JSON save file in the user's persistent data folder.</summary>
    public static class SaveData
    {
        public static string File1 { get { return Path.Combine(Application.persistentDataPath, "overcharge_kayit.json"); } } public static bool Exists { get { try { return File.Exists(File1); } catch (Exception) { return false; } } }
        public static void Write()
        {
            try { var p = Game.P.t.position; var j = Json.Obj().Set("v", 1).Set("pos", Json.Arr().Add(p.x).Add(p.y).Add(p.z)).Set("yaw", Game.P.yaw).Set("karma", Karma.V).Set("energy", Game.P.energy).Set("stats", Stats.Save()).Set("city", DistrictSim.I.Save()).Set("npc", NpcMemory.Save()).Set("log", Game.I.Quests.SaveLog()).Set("story", Story.Save()); string tmp = File1 + ".tmp"; File.WriteAllText(tmp, j.ToString()); if (File.Exists(File1)) File.Delete(File1); File.Move(tmp, File1); } catch (Exception e) { Debug.LogWarning("Kayıt yazılamadı: " + e.Message); }
        }
        public static bool Read()
        {
            try { var j = Json.Parse(File.ReadAllText(File1)); if (!j.Has("stats")) return false; Stats.Load(j["stats"]); Karma.V = Mathf.Clamp(j["karma"].Num(), -100, 100); DistrictSim.I.Load(j["city"]); NpcMemory.Load(j["npc"]); Game.I.Quests.LoadLog(j["log"]); Story.Load(j["story"]); Game.P.Teleport(new Vector3(j["pos"][0].Num(), j["pos"][1].Num() + .1f, j["pos"][2].Num()), j["yaw"].Num()); Game.P.hp = Stats.MaxHp; Game.P.energy = j["energy"].Num(60); return true; } catch (Exception e) { Debug.LogWarning("Kayıt okunamadı: " + e.Message); return false; }
        }
        public static void Delete() { try { if (File.Exists(File1)) File.Delete(File1); } catch (Exception) { } }
    }
}

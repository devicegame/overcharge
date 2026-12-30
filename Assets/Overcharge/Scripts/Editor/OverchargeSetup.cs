using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overcharge.EditorTools
{
    /// <summary>Import rules for everything in Overcharge/Resources, so no asset needs hand-made import settings.</summary>
    public class OverchargeImporter : AssetPostprocessor
    {
        const string Root = "Assets/Overcharge/Resources/";
        public override uint GetVersion() { return 3; }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return; var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath), dir = assetPath.Substring(Root.Length); bool sprite = dir.StartsWith("Sprites/"), port = dir.StartsWith("Portraits/"), normal = n.EndsWith("_N"), data = n.EndsWith("_M") || n.EndsWith("_S") || n.EndsWith("_E") || n == "noise";
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !normal && !data; t.isReadable = false; t.maxTextureSize = 2048; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = !port && !(sprite && (n.StartsWith("ui_") || n == "logo")); t.wrapMode = sprite || port ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.filterMode = dir.StartsWith("Tex/") ? FilterMode.Trilinear : FilterMode.Bilinear; t.anisoLevel = dir.StartsWith("Tex/") ? 8 : dir.StartsWith("CharTex/") ? 4 : 1;
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = sprite && !n.StartsWith("fx_"); if (n == "foliage" || n == "graffiti" || n.Contains("opacity")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; } t.textureCompression = sprite && (n.StartsWith("ui_") || n == "logo") ? TextureImporterCompression.Uncompressed : dir.StartsWith("CharTex/") || port ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return; var a = (AudioImporter)assetImporter; string dir = assetPath.Substring(Root.Length); bool music = dir.StartsWith("Music/"), voice = dir.StartsWith("Voice/"), amb = dir.StartsWith("Sfx/amb_"); a.forceToMono = voice || dir.StartsWith("Sfx/") && !amb; a.loadInBackground = music || voice; var s = a.defaultSampleSettings; s.loadType = music ? AudioClipLoadType.Streaming : voice || amb ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .7f : .8f; s.preloadAudioData = !music; a.defaultSampleSettings = s;
        }
    }

    /// <summary>Opens the game scene on first launch and offers play, build and check commands in the Overcharge menu.</summary>
    public static class OverchargeMenu
    {
        const string ScenePath = "Assets/Overcharge/Overcharge.unity";
        [InitializeOnLoadMethod] static void FirstOpen() { EditorApplication.delayCall += () => { if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return; var s = EditorSceneManager.GetActiveScene(); if (string.IsNullOrEmpty(s.path) && !s.isDirty && File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath); }; }

        [MenuItem("Overcharge/Oyna _F5", false, 0)] static void Play() { if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; } if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ScenePath); EditorApplication.isPlaying = true; }

        [MenuItem("Overcharge/Bu bilgisayar için derle", false, 20)]
        public static void Build()
        {
            var target = Application.platform == RuntimePlatform.OSXEditor ? BuildTarget.StandaloneOSX : Application.platform == RuntimePlatform.LinuxEditor ? BuildTarget.StandaloneLinux64 : BuildTarget.StandaloneWindows64; string ext = target == BuildTarget.StandaloneOSX ? ".app" : target == BuildTarget.StandaloneLinux64 ? ".x86_64" : ".exe", dir = Path.GetFullPath("Build"); Directory.CreateDirectory(dir);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = Path.Combine(dir, "ProjectOvercharge" + ext), target = target, options = BuildOptions.None }); bool ok = r.summary.result == BuildResult.Succeeded; if (ok) Debug.Log("Derleme hazır: " + r.summary.outputPath); else Debug.LogError("Derleme başarısız, hata sayısı: " + r.summary.totalErrors); if (!Application.isBatchMode && ok) EditorUtility.RevealInFinder(r.summary.outputPath);
        }

        [MenuItem("Overcharge/Kurulumu denetle", false, 40)]
        static void Check()
        {
            var sb = new System.Text.StringBuilder(); int bad = 0; void Row(bool ok, string s) { sb.AppendLine((ok ? "[tamam]  " : "[SORUN]  ") + s); if (!ok) bad++; }
            Row(GraphicsSettings.currentRenderPipeline != null, "Universal Render Pipeline etkin"); Row(PlayerSettings.colorSpace == ColorSpace.Linear, "Linear renk uzayı"); Row(File.Exists(ScenePath), "Oyun sahnesi yerinde");
            foreach (string s in new[] { "City", "Window", "Foliage", "Glow", "Character", "Sky", "Water", "Fx", "GodRays" }) { var sh = Resources.Load<Shader>("Shaders/" + s); Row(sh != null && sh.isSupported && !ShaderUtil.ShaderHasError(sh), "Shader: " + s); }
            foreach (string s in new[] { "Chars/murdoc", "Anims/run", "Data/voice_lines" }) Row(Resources.Load<TextAsset>(s) != null, "Veri: " + s); Row(Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold") != null, "Yazı tipleri"); Row(Resources.Load<AudioClip>("Voice/in_1") != null, "Seslendirme");
            if (bad == 0) Debug.Log("Overcharge kurulumu sağlam.\n" + sb); else Debug.LogError("Overcharge: " + bad + " sorun bulundu.\n" + sb); EditorUtility.DisplayDialog("Overcharge", (bad == 0 ? "Her şey hazır. Oyna'ya basabilirsin.\n\n" : bad + " sorun bulundu.\n\n") + sb, "Tamam");
        }
        [MenuItem("Overcharge/Kayıt klasörünü aç", false, 41)] static void Saves() { EditorUtility.RevealInFinder(Application.persistentDataPath + "/"); }
    }
}

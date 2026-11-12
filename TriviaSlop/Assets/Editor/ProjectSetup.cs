using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TriviaSlop.EditorTools
{
    /// <summary>One-time project setup, re-runnable from the menu: Trivia Slop/Setup Project.</summary>
    public static class ProjectSetup
    {
        const string FontsOut = "Assets/Resources/Fonts";

        [MenuItem("Trivia Slop/1. Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                Debug.Log("[Setup] TMP Essentials already present.");
                return;
            }
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.Log("[Setup] TMP Essentials import started.");
        }

        [MenuItem("Trivia Slop/2. Setup Project")]
        public static void Setup()
        {
            CreateFont("Assets/Fonts/LilitaOne-Regular.ttf", "LilitaOne SDF");
            CreateFont("Assets/Fonts/Fredoka.ttf", "Fredoka SDF");
            CreateFont("Assets/Fonts/Fredoka-Bold.ttf", "FredokaBold SDF");

            PlayerSettings.companyName = "Kennon Lejeune";
            PlayerSettings.productName = "Trivia Slop";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;

            // the game builds its UI at runtime; the scene only needs a camera in the stage color
            var scene = EditorSceneManager.GetActiveScene();
            var cam = Camera.main;
            if (cam)
            {
                cam.backgroundColor = Palette.Stage;
                cam.clearFlags = CameraClearFlags.SolidColor;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Done. Scene: {scene.path}");
        }

        /// <summary>Development build for Windows (Steam target) into Builds/Windows.</summary>
        [MenuItem("Trivia Slop/3. Build Windows (Development)")]
        public static void BuildWindowsDev()
        {
            var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            if (scenes.Length == 0) scenes = new[] { EditorSceneManager.GetActiveScene().path };
            var report = UnityEditor.BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Windows/TriviaSlop.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });
            Debug.Log($"[Build] {report.summary.result} in {report.summary.totalTime.TotalSeconds:F0}s, {report.summary.totalErrors} errors → {report.summary.outputPath}");
        }

        static void CreateFont(string ttfPath, string assetName)
        {
            Directory.CreateDirectory(FontsOut);
            string outPath = $"{FontsOut}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath))
            {
                Debug.Log($"[Setup] {outPath} exists.");
                return;
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (!font)
            {
                Debug.LogError($"[Setup] Missing font file {ttfPath}");
                return;
            }
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = assetName;
            var sdf = Shader.Find("TextMeshPro/Distance Field");
            if (sdf) fa.material.shader = sdf;
            AssetDatabase.CreateAsset(fa, outPath);
            fa.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            if (TMP_Settings.defaultFontAsset)
                fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Created {outPath}");
        }
    }
}

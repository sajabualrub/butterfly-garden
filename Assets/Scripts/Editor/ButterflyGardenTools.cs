using System.IO;
using System.Text;
using ButterflyGarden.Core;
using ButterflyGarden.Game;
using ButterflyGarden.Game.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ButterflyGarden.EditorTools
{
    public static class ButterflyGardenTools
    {
        const string ArtDir = "Assets/Resources/Art";

        [MenuItem("Butterfly Garden/Bake Art")]
        public static void BakeArt()
        {
            Directory.CreateDirectory(ArtDir);
            int i = 0;
            var specs = ArtCatalog.All;
            try
            {
                foreach (var spec in specs)
                {
                    EditorUtility.DisplayProgressBar("Butterfly Garden", "Painting " + spec.Name, i++ / (float)specs.Count);
                    var p = new Painter(spec.W, spec.H);
                    spec.Draw(p);
                    var tex = p.ToTexture(spec.Name);
                    File.WriteAllBytes(Path.Combine(ArtDir, spec.Name + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.Refresh();
            foreach (var spec in specs)
            {
                string path = ArtDir + "/" + spec.Name + ".png";
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.spritePixelsPerUnit = spec.Ppu > 0 ? spec.Ppu : spec.W;
                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = spec.Pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = spec.Border;
                imp.SetTextureSettings(settings);
                // Phones: ASTC 4x4 keeps the soft gradients clean at about a quarter of the memory.
                imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "Android",
                    overridden = true,
                    format = TextureImporterFormat.ASTC_4x4,
                    maxTextureSize = 2048,
                    compressionQuality = 100,
                });
                imp.SaveAndReimport();
            }
            Debug.Log("Butterfly Garden: baked " + specs.Count + " sprites into " + ArtDir);
        }

        [MenuItem("Butterfly Garden/Write Level Report (1-200)")]
        public static void LevelReport()
        {
            var provider = new LevelProvider();
            var sb = new StringBuilder();
            sb.AppendLine("level,name,size,template,butterflies,flowers,colors,stones,breezes,vines,initialLegal,chain,edges,bloomMoves,randomFail,avgLegal,solverNodes,difficulty,target,verified,fallback,challenge,recovery,seed");
            int bad = 0;
            for (int i = 1; i <= 200; i++)
            {
                var d = provider.GetLevel(i);
                var m = d.metrics;
                var spec = Progression.SpecFor(i);
                if (!m.verified) bad++;
                sb.AppendLine(string.Join(",", i, d.name, d.width + "x" + d.height, d.templateId, m.butterflies, m.flowers, m.colors, m.stones, m.breezes, m.vines,
                    m.initialLegalMoves, m.maxChainDepth, m.dependencyEdges, m.bloomPassMoves, m.randomFailRate.ToString("0.00"), m.avgLegalMoves.ToString("0.0"),
                    m.solverNodes, m.difficulty.ToString("0.00"), spec.targetDifficulty.ToString("0.00"), m.verified, d.isFallback, d.isChallenge, d.isRecovery, d.seed));
            }
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/level_report.csv", sb.ToString());
            Debug.Log("Level report written to Docs/level_report.csv. Unverified: " + bad);
        }

        [MenuItem("Butterfly Garden/Setup Scene")]
        public static void SetupScene()
        {
            var root = Object.FindFirstObjectByType<GameRoot>();
            if (root == null)
            {
                var go = new GameObject("GameRoot");
                go.AddComponent<GameRoot>();
            }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.backgroundColor = new Color(0.75f, 0.88f, 0.95f);
            }
            PlayerSettings.productName = "Butterfly Garden";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Butterfly Garden scene set up.");
        }

        /// <summary>Selects (adding if needed) a fixed Game view resolution, for UI testing at phone sizes.</summary>
        public static void SetGameViewSize(int w, int h, string label)
        {
            var asm = typeof(EditorWindow).Assembly;
            var gvType = asm.GetType("UnityEditor.GameView");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instance = single.GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
            var gt = group.GetType();
            int count = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
            int idx = -1;
            for (int i = 0; i < count; i++)
            {
                var s = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                if ((string)s.GetType().GetProperty("baseText").GetValue(s) == label) idx = i;
            }
            if (idx < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
                gt.GetMethod("AddCustomSize").Invoke(group, new[] { ctor.Invoke(new object[] { System.Enum.ToObject(enumType, 1), w, h, label }) });
                idx = count;
            }
            var gv = EditorWindow.GetWindow(gvType);
            gvType.GetMethod("SizeSelectionCallback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .Invoke(gv, new object[] { idx, null });
        }

        [MenuItem("Butterfly Garden/Delete Local Save")]
        public static void DeleteSave()
        {
            string path = GameRoot.SavePath;
            foreach (var p in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
            Debug.Log("Deleted save at " + path);
        }
    }
}

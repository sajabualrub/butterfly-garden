using System;
using System.IO;
using System.Linq;
using System.Text;
using ButterflyGarden.Game.Art;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ButterflyGarden.EditorTools
{
    /// <summary>Android configuration, app icon and APK build for Butterfly Garden.</summary>
    public static class AndroidBuildTools
    {
        public const string PackageId = "com.butterflygarden.puzzle";
        public const string ApkPath = "Builds/Android/ButterflyGarden.apk";
        const string IconPath = "Assets/Art/AppIcon/app_icon.png";
        const string IconFgPath = "Assets/Art/AppIcon/app_icon_foreground.png";
        const string IconBgPath = "Assets/Art/AppIcon/app_icon_background.png";

        [MenuItem("Butterfly Garden/Android/Configure Player Settings")]
        public static void Configure()
        {
            var t = NamedBuildTarget.Android;
            PlayerSettings.productName = "Butterfly Garden";
            PlayerSettings.SetApplicationIdentifier(t, PackageId);
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            // Android 7.1 (API 25, the lowest Unity 6.3 supports) and newer; targets API 35 as currently required by Google Play.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;

            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // No permissions are needed: no network, storage outside the app sandbox, camera or vibration.
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;   // UI insets itself with Screen.safeArea
            PlayerSettings.Android.startInFullscreen = true;

            EditorUserBuildSettings.buildAppBundle = false;
            CreateIcons();
            ConfigureSplash();
            AssetDatabase.SaveAssets();
            Debug.Log("Butterfly Garden: Android player settings configured.\n" + Describe());
        }

        public static string Describe()
        {
            var t = NamedBuildTarget.Android;
            return $"id={PlayerSettings.GetApplicationIdentifier(t)} name={PlayerSettings.productName} version={PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}) " +
                   $"minSdk={PlayerSettings.Android.minSdkVersion} targetSdk={PlayerSettings.Android.targetSdkVersion} backend={PlayerSettings.GetScriptingBackend(t)} " +
                   $"arch={PlayerSettings.Android.targetArchitectures} orientation={PlayerSettings.defaultInterfaceOrientation} " +
                   $"forceInternet={PlayerSettings.Android.forceInternetPermission} forceSDCard={PlayerSettings.Android.forceSDCardPermission} " +
                   $"graphics={string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android))} activeTarget={EditorUserBuildSettings.activeBuildTarget}";
        }

        /// <summary>Paints an original app icon: a butterfly over a flower on a sky-to-meadow badge.</summary>
        static void CreateIcons()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, PaintIcon(1024, true, true));
            File.WriteAllBytes(IconFgPath, PaintIcon(432, false, true));
            File.WriteAllBytes(IconBgPath, PaintIcon(432, true, false));
            AssetDatabase.Refresh();
            foreach (var p in new[] { IconPath, IconFgPath, IconBgPath })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.isReadable = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFgPath);
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBgPath);

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var t = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var i in adaptive) i.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(t, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
        }

        /// <summary>Shows the Butterfly Garden logo on a soft sky background during startup.</summary>
        static void ConfigureSplash()
        {
            var logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoMaker.SplashPath);
            if (logo == null) LogoMaker.Make();
            logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoMaker.SplashPath);
            if (logo == null) return;
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.backgroundColor = Pal.Hex("#cdeaf7");
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2.2f, logo) };
        }

        static byte[] PaintIcon(int size, bool background, bool foreground)
        {
            var p = new Painter(size, size);
            if (background)
            {
                p.Fill((x, y) => -1f, (x, y) => Color.Lerp(Pal.Hex("#5fb85a"), Pal.Hex("#8fd4f2"), Mathf.Clamp01((y - 0.25f) * 1.6f)));
                p.Fill((x, y) => y - (0.3f + 0.05f * Mathf.Sin(x * 6f)), Pal.Hex("#4a9e4c"));
                p.FillCircle(0.78f, 0.8f, 0.09f, Pal.Hex("#fff6c9", 0.9f), 0.12f);
            }
            if (foreground)
            {
                // Motif in a unit square; the adaptive foreground shrinks it into the 66% safe zone.
                float s = background ? 0.92f : 0.6f, o = (1f - s) / 2f;
                float X(float u) => o + u * s;
                Color rose = ArtLibrary.PuzzleColor(0), sun = ArtLibrary.PuzzleColor(1);

                // Flower: lower center. PetalShape draws a bloom of radius ~0.45 around (0.5, 0.5).
                float fx = X(0.5f), fy = X(0.3f), fr = 0.26f * s;
                Painter.Sdf flower = (x, y) => ArtCatalog.PetalShape(0, 0.5f + (x - fx) / fr * 0.45f, 0.5f + (y - fy) / fr * 0.45f) * fr / 0.45f;
                p.Fill((x, y) => flower(x, y) - 0.01f * s, Pal.Hex("#8a5d10"));
                p.Fill(flower, (x, y) => Color.Lerp(sun, Color.white, 0.25f * Mathf.Clamp01(1f - Sd.Len(x - fx, y - fy) / fr)));
                p.FillCircle(fx, fy, fr * 0.3f, Pal.Hex("#e39a2d"));
                p.FillCircle(fx - fr * 0.08f, fy + fr * 0.08f, fr * 0.1f, Pal.Hex("#fbe1a0", 0.8f));

                // Butterfly: upper center, wings mirrored around the body.
                float bx = X(0.5f), by = X(0.62f), ws = 0.36f * s;
                foreach (int side in new[] { -1, 1 })
                {
                    int sd = side;
                    Painter.Sdf wing = (x, y) => ArtCatalog.Wing((x - bx) * sd / ws + 0.04f, (y - by) / ws + 0.5f) * ws;
                    p.Fill((x, y) => wing(x, y) - 0.014f * s, Pal.Hex("#5a1f33"));
                    p.Fill(wing, (x, y) => Color.Lerp(rose, Color.white, 0.3f * Mathf.Clamp01((y - by) / ws + 0.3f)));
                    p.FillCircle(bx + sd * ws * 0.72f, by + ws * 0.25f, ws * 0.06f, Color.white);
                }
                p.Fill((x, y) => Sd.Ellipse(x, y, bx, by - ws * 0.02f, s * 0.028f, s * 0.13f), Pal.Hex("#2a1a33"));
                p.Fill((x, y) => Mathf.Min(Sd.Segment(x, y, bx - s * 0.01f, by + s * 0.11f, bx - s * 0.07f, by + s * 0.2f, s * 0.008f),
                    Sd.Segment(x, y, bx + s * 0.01f, by + s * 0.11f, bx + s * 0.07f, by + s * 0.2f, s * 0.008f)), Pal.Hex("#2a1a33"));
            }
            var tex = p.ToTexture("icon");
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return bytes;
        }

        [MenuItem("Butterfly Garden/Android/Build APK")]
        public static void BuildApk()
        {
            Configure();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var started = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            var sb = new StringBuilder();
            sb.AppendLine("Butterfly Garden Android build");
            sb.AppendLine("Result: " + s.result);
            sb.AppendLine("Output: " + Path.GetFullPath(ApkPath));
            sb.AppendLine("Size: " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB");
            sb.AppendLine("Duration: " + (DateTime.Now - started).TotalSeconds.ToString("0") + " s");
            sb.AppendLine("Errors: " + s.totalErrors + ", warnings: " + s.totalWarnings);
            sb.AppendLine("Settings: " + Describe());
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("ERROR [" + step.name + "]: " + m.content);
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/android_build_report.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}

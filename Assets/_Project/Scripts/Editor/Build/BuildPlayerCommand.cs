using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

namespace Game.Editor.Build
{
    public static class BuildPlayerCommand
    {
        static readonly string[] ReleaseScenes =
        {
            "Assets/_Project/Scenes/Menus/Title.unity",
            "Assets/_Project/Scenes/Levels/Level_01.unity",
            "Assets/_Project/Scenes/Menus/End.unity"
        };

        [MenuItem("Tools/Necrosword/Build/Mac Apple Silicon")]
        public static void BuildMacFromMenu()
        {
            Build(BuildTarget.StandaloneOSX, DefaultOutput("mac"));
        }

        [MenuItem("Tools/Necrosword/Build/WebGL itch.io")]
        public static void BuildWebGLFromMenu()
        {
            Build(BuildTarget.WebGL, DefaultOutput("webgl"));
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                var targetName = Argument("-game305BuildTarget");
                var output = Argument("-game305BuildOutput");
                var target = targetName switch
                {
                    "mac" => BuildTarget.StandaloneOSX,
                    "webgl" => BuildTarget.WebGL,
                    "windows" => BuildTarget.StandaloneWindows64,
                    _ => throw new ArgumentException("Hedef mac, webgl veya windows olmalı.")
                };

                if (string.IsNullOrWhiteSpace(output))
                    throw new ArgumentException("Build çıktı yolu verilmedi.");

                Build(target, output);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        static string DefaultOutput(string platform)
        {
            var date = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            return Path.Combine("/private/tmp/game305-build", $"{platform}-{date}");
        }

        static void SetMacArchitecture(string architecture)
        {
            var settingsType = Type.GetType(
                "UnityEditor.OSXStandalone.UserBuildSettings, UnityEditor.OSXStandalone.Extensions",
                true);
            var property = settingsType.GetProperty("architecture");
            var value = Enum.Parse(property.PropertyType, architecture);
            property.SetValue(null, value);
        }

        static void Build(BuildTarget target, string output)
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && ReleaseScenes.Contains(scene.path))
                .Select(scene => scene.path)
                .ToArray();
            if (!scenes.SequenceEqual(ReleaseScenes))
                throw new InvalidOperationException(
                    "Build Settings sırası Title, Level_01, End olmalı ve üç sahne etkin olmalı.");

            if (target == BuildTarget.StandaloneOSX)
                SetMacArchitecture("x64ARM64");
            if (target == BuildTarget.WebGL)
            {
                // itch.io .gz dosyalarina Content-Encoding basligi koymaz; tarayici icinde acilsin.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
            }

            var fullOutput = Path.GetFullPath(output);
            if (target == BuildTarget.StandaloneOSX && !fullOutput.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                fullOutput += ".app";
            if (target == BuildTarget.StandaloneWindows64)
                fullOutput = Path.Combine(fullOutput, "Necrosword.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutput) ?? fullOutput);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutput,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log(
                $"BUILD_REPORT target={target} result={summary.result} " +
                $"sizeBytes={summary.totalSize} durationSeconds={summary.totalTime.TotalSeconds:F1} " +
                $"output={fullOutput} errors={summary.totalErrors} warnings={summary.totalWarnings}");

            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    $"{target} build başarısız: {summary.result}; hata={summary.totalErrors}.");
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Build WebGL offline (D-018). Chỉ kiểm cấu hình, không ghi ProjectSettings (xem ProjectSetup.ApplyBuildSettings).
    public static class WebGLBuild
    {
        public const int Width = 1280; // 16:9 cố định; CanvasScaler tham chiếu 1920×1080 nên UI không đổi
        public const int Height = 720;
        public const string Template = "PROJECT:BunDauPeoWeb"; // Assets/WebGLTemplates/BunDauPeoWeb: bản sao mẫu Default, chỉ bật autoSyncPersistentDataPath (L-067)
        public const string DefaultDevOutput = "../../bdp_BunDauPeo/web/dev"; // so với thư mục project
        public const string DefaultReleaseOutput = "../../bdp_BunDauPeo/web/release";

        private const string SceneFolder = "Assets/_Project/_Scenes/";

        public sealed class Config
        {
            public WebGLCompressionFormat Compression;
            public bool DecompressionFallback;
            public string Template;
            public int Width, Height;
            public string[] Scenes; // scene đang bật trong Build Settings, theo thứ tự
        }

        public static Config Current() => new Config
        {
            Compression = PlayerSettings.WebGL.compressionFormat,
            DecompressionFallback = PlayerSettings.WebGL.decompressionFallback,
            Template = PlayerSettings.WebGL.template,
            Width = PlayerSettings.defaultWebScreenWidth,
            Height = PlayerSettings.defaultWebScreenHeight,
            Scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
        };

        public static List<string> Problems(Config c)
        {
            var p = new List<string>();
            var addressables = BuildChecks.AddressablesProblem();
            if (addressables != null) p.Add(addressables);
            if (c.Compression != WebGLCompressionFormat.Gzip)
                p.Add($"Nén là {c.Compression}, phải là Gzip.");
            if (!c.DecompressionFallback)
                p.Add("Chưa bật Decompression Fallback.");
            if (c.Template != Template)
                p.Add($"Mẫu trang là '{c.Template}', phải là '{Template}' (không thì save không vào IndexedDB).");
            if (c.Width * 9 != c.Height * 16)
                p.Add($"Khung {c.Width}x{c.Height} không phải 16:9.");
            if (c.Scenes.Length == 0)
            {
                p.Add("Danh sách scene trong Build Settings rỗng.");
                return p;
            }
            if (c.Scenes[0] != ProjectSetup.BootScenePath)
                p.Add($"Scene đầu tiên là '{c.Scenes[0]}', phải là '{ProjectSetup.BootScenePath}'.");
            foreach (var s in c.Scenes)
            {
                if (!s.StartsWith(SceneFolder)) p.Add($"Scene ngoài {SceneFolder}: {s}");
                if (!File.Exists(s)) p.Add($"Scene không có file: {s}");
            }
            return p;
        }

        public static string OutputPath(string[] args, string fallback)
        {
            var i = System.Array.IndexOf(args, "-buildOutput");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        // Điểm vào cho -executeMethod. Không có mục menu: build trong Editor đang mở sẽ đổi target trước mặt user.
        public static void Build() => Run(true, DefaultDevOutput);

        // Chỉ để đo dung lượng nén (Development Build không nén).
        public static void BuildRelease() => Run(false, DefaultReleaseOutput);

        private static void Run(bool development, string fallback)
        {
            var name = development ? "BuildWebGL" : "BuildWebGLRelease";
            var c = Current();
            var problems = Problems(c);
            if (problems.Count > 0)
            {
                Debug.LogError($"{name} FAILED: cấu hình sai\n" + string.Join("\n", problems));
                Finish(1);
                return;
            }

            var path = OutputPath(System.Environment.GetCommandLineArgs(), fallback);
            Directory.CreateDirectory(path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = c.Scenes,
                locationPathName = path,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });

            var s = report.summary;
            if (s.result != BuildResult.Succeeded || !File.Exists(Path.Combine(path, "index.html")))
            {
                Debug.LogError($"{name} FAILED: {s.result}, {s.totalErrors} lỗi");
                Finish(1);
                return;
            }
            Debug.Log($"{name} OK {Path.GetFullPath(path)} {SizeReport(path)} {s.totalTime.TotalMinutes:0.0} phút");
            Finish(0);
        }

        // Tổng dung lượng thư mục (MB) và từng file lớn nhất; Release thì tổng riêng các file nén (.gz hoặc .unityweb khi bật fallback).
        public static string SizeReport(string dir)
        {
            var files = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories);
            var gz = files.Where(f => f.Extension == ".gz" || f.Extension == ".unityweb").Sum(f => f.Length);
            var parts = files.Where(f => f.Length > 100 * 1024).OrderByDescending(f => f.Length)
                .Select(f => $"{f.Name}={f.Length / 1048576.0:0.00}MB");
            return $"total={files.Sum(f => f.Length) / 1048576.0:0.0}MB gz={gz / 1048576.0:0.0}MB [{string.Join(" ", parts)}]";
        }

        // Không tắt Editor của user khi lỡ gọi từ eval.
        private static void Finish(int code)
        {
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}

using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.UI;
using NUnit.Framework;
using Unity.Profiling;
using System;
using Object = UnityEngine.Object;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BunDauPeo.PlayModeTests
{
    // Đo hiệu năng quán (batch, SetPass, GC/khung, ms) ở Lv1/10/20 và tách phần Canvas/SpriteRenderer; ghi D:/bdp_BunDauPeo/perf-restaurant.txt (Phiên 5d).
    public class PerfRestaurantTests
    {
        private const string OutFile = "D:/bdp_BunDauPeo/perf-restaurant.txt";

        private static IEnumerator Measure(StringBuilder sb, string label)
        {
            yield return new WaitForSecondsRealtime(1f);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var rb = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            using var rs = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var rd = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            yield return null;
            long gcTotal = 0, gcWorst = 0, batches = 0, setPass = 0, draws = 0;
            const int frames = 120;
            var start = Time.realtimeSinceStartup;
            for (var i = 0; i < frames; i++)
            {
                yield return null;
                gcTotal += gc.LastValue;
                if (gc.LastValue > gcWorst) gcWorst = gc.LastValue;
                batches += rb.LastValue; draws += rd.LastValue;
                setPass += rs.LastValue;
                
            }
            var fd = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditorInternal.FrameDebuggerUtility");
            var bf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var guid = fd?.GetMethod("GetRemotePlayerGUID", bf)?.Invoke(null, null);
            var setEnabled = fd?.GetMethod("SetEnabled", bf);
            long events = -1;
            if (setEnabled != null)
            {
                setEnabled.Invoke(null, new[] { true, guid });
                yield return null; yield return null; yield return null;
                events = Convert.ToInt64(fd.GetProperty("count", bf).GetValue(null));
                setEnabled.Invoke(null, new[] { false, guid });
                yield return null;
            }
            var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
            var active = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(r => r.enabled);
            sb.AppendLine($"{label}: batches {batches / frames}, setPass {setPass / frames}, draws {draws / frames}, GC mean {gcTotal / (double)frames:F0} B worst {gcWorst} B, frame {ms:F1} ms, activeSpriteRenderers {active}, frameDebuggerEvents {events}");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Measure_Restaurant()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BDP_PERF"))) Assert.Ignore("đặt BDP_PERF=1 để đo hiệu năng (ghi D:/bdp_BunDauPeo/perf-restaurant.txt)");
            var sb = new StringBuilder();
            SceneManager.LoadScene("Boot");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == TitleView.TitleScene);
            yield return null;
            yield return TitleDriver.TapToEnter(15f);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Restaurant");
            yield return null;
            var service = ServiceLocator.Get<BunDauPeo.Restaurant.RestaurantService>();
            service.Simulation.ArrivalHook = null;
            var player = ServiceLocator.Get<PlayerLevelService>();
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            foreach (var target in new[] { 1, 10, 20 })
            {
                for (var i = 0; i < 400 && player.Level < target; i++)
                {
                    server.State.PlayerExp += player.ExpToNext;
                    session.ApplyServerState(server.State);
                }

                yield return null;
                yield return Measure(sb, $"Restaurant Lv{player.Level} (main {service.Furniture.MainSize}, yard {service.Furniture.YardDepth})");
                if (target == 20)
                {
                    var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToList();
                    foreach (var c in canvases) c.enabled = false;
                    yield return Measure(sb, "  world only (all root canvases off)");
                    foreach (var c in canvases) c.enabled = true;
                    var sprites = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).ToList();
                    foreach (var r in sprites) r.enabled = false;
                    yield return Measure(sb, "  UI only (all SpriteRenderers off)");
                    foreach (var r in sprites) r.enabled = true;
                    foreach (var g in sprites.GroupBy(r => r.sprite != null ? r.sprite.name : "(null)").OrderByDescending(g => g.Count()).Take(12))
                        sb.AppendLine($"    sprite {g.Key}: {g.Count()}");
                }
            }
            File.AppendAllText(OutFile, sb.ToString() + "\n");
            Assert.Pass(sb.ToString());
        }

        // Byte cấp phát mỗi lần gọi từng bước của RestaurantService.Update (đo bằng GC.GetAllocatedBytesForCurrentThread, tách khỏi nền Editor).
        [UnityTest, Timeout(300000)]
        public IEnumerator Measure_ServiceUpdate_Allocations()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BDP_PERF"))) Assert.Ignore("đặt BDP_PERF=1 để đo hiệu năng (ghi D:/bdp_BunDauPeo/perf-restaurant.txt)");
            var sb = new StringBuilder();
            SceneManager.LoadScene("Boot");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == TitleView.TitleScene);
            yield return null;
            yield return TitleDriver.TapToEnter(15f);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Restaurant");
            yield return new WaitForSecondsRealtime(1f);
            var s = ServiceLocator.Get<BunDauPeo.Restaurant.RestaurantService>();
            s.Simulation.ArrivalHook = null;
            void Probe(string name, System.Action step)
            {
                for (var i = 0; i < 20; i++) step();
                var before = System.GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 100; i++) step();
                sb.AppendLine($"{name}: {(System.GC.GetAllocatedBytesForCurrentThread() - before) / 100.0:F1} B/call");
            }
            const float dt = 0.016f;
            Probe("Weather.Update", () => s.Weather.Update(dt));
            Probe("Quality.Effect", () => { var e = s.Quality.Effect; });
            Probe("Simulation.Tick", () => s.Simulation.Tick(dt));
            Probe("Hygiene.Tick", () => s.Hygiene.Tick(dt, 0.0));
            Probe("Iconic.Tick", () => s.Iconic?.Tick(dt, s.IsWatching));
            Probe("Events.Tick", () => s.Events?.Tick(dt, s.IsWatching));
            Probe("IsWatching", () => { var w = s.IsWatching; });
            Probe("Quality.RecordPresence", () => s.Quality.RecordPresence(dt));
            Probe("Service.Update (all)", () => s.Update(dt));
            File.AppendAllText(OutFile, sb.ToString() + "\n");
            Assert.Pass(sb.ToString());
        }

        // Gọi tay Update/LateUpdate của mọi MonoBehaviour BunDauPeo đang bật và đo byte cấp phát mỗi lần gọi (tách khỏi nền Editor/test runner).
        [UnityTest, Timeout(300000)]
        public IEnumerator Measure_AllUpdates_Allocations()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BDP_PERF"))) Assert.Ignore("đặt BDP_PERF=1 để đo hiệu năng (ghi D:/bdp_BunDauPeo/perf-restaurant.txt)");
            var sb = new StringBuilder();
            SceneManager.LoadScene("Boot");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == TitleView.TitleScene);
            yield return null;
            yield return TitleDriver.TapToEnter(15f);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Restaurant");
            yield return new WaitForSecondsRealtime(2f);
            ServiceLocator.Get<BunDauPeo.Restaurant.RestaurantService>().Simulation.ArrivalHook = null;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (mb == null || !mb.enabled || mb.GetType().Namespace == null || !mb.GetType().Namespace.StartsWith("BunDauPeo")) continue;
                foreach (var name in new[] { "Update", "LateUpdate" })
                {
                    var m = mb.GetType().GetMethod(name, flags, null, System.Type.EmptyTypes, null);
                    if (m == null) continue;
                    for (var i = 0; i < 10; i++) m.Invoke(mb, null);
                    var before = System.GC.GetAllocatedBytesForCurrentThread();
                    for (var i = 0; i < 100; i++) m.Invoke(mb, null);
                    var per = (System.GC.GetAllocatedBytesForCurrentThread() - before) / 100.0;
                    sb.AppendLine($"{mb.GetType().Name}.{name} ({mb.name}): {per:F0} B/call (includes ~100 B reflection Invoke overhead)");
                }
            }

            File.AppendAllText(OutFile, sb.ToString() + "\n");
            Assert.Pass(sb.ToString());
        }
    }
}

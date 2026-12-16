using System;
using System.Collections;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Như tắt mở app: bỏ bootstrap và các overlay DontDestroyOnLoad rồi chạy lại Boot. Save, server và tài khoản giả giữ nguyên.
    internal static class TitleRelaunch
    {
        public static IEnumerator Run()
        {
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("TitleRelaunch" + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(game);
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay", "WaitOverlay", "AccountBoxes" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            SceneManager.LoadScene("Boot");
            var deadline = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != TitleView.TitleScene)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("30s chờ Tiêu đề sau khi mở lại");
                yield return null;
            }

            // Hai khung: Update của TitleView bật/tắt nút góc, Canvas dựng xong mới bấm được.
            yield return null;
            yield return null;
        }
    }
}

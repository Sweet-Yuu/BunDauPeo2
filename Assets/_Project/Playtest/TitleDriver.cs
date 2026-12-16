using System;
using System.Collections;
using UnityEngine;

namespace BunDauPeo.Playtest
{
    // Đi qua Tiêu đề bằng nút thật (spec 2026-12-16): chạm màn; máy mới thì hộp lần đầu hiện ra, bấm Khách.
    // Không chờ scene: người gọi tự chờ Restaurant.
    public static class TitleDriver
    {
        public const string AccountCorner = "TitleAccountBtn_PH_220x110";
        private const string Guest = "FirstRunGuestBtn_PH_480x90";

        public static IEnumerator TapToEnter(float timeoutSeconds)
        {
            var wait = Click("TapArea", timeoutSeconds);
            while (wait.MoveNext()) yield return wait.Current;
            // Hộp vừa bật cần một lượt dựng Canvas mới nhận raycast.
            yield return null;
            yield return null;
            if (UiDriver.FindButtons(Guest).Count == 0) yield break;
            wait = Click(Guest, timeoutSeconds);
            while (wait.MoveNext()) yield return wait.Current;
            yield return null;
        }

        // Scene hay hộp vừa bật thì Canvas chưa dựng xong: raycast chưa trúng, chờ rồi bấm lại.
        private static IEnumerator Click(string name, float timeoutSeconds)
        {
            var wait = UiDriver.WaitForButton(name, timeoutSeconds);
            while (wait.MoveNext()) yield return wait.Current;
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            var result = UiDriver.Click(name);
            while (result.Status == ClickStatus.Blocked && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                result = UiDriver.Click(name);
            }

            if (result.Status != ClickStatus.Clicked) throw new InvalidOperationException(result.ToString());
        }
    }
}

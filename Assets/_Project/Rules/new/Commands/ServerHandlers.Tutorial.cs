#nullable disable
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Lệnh của bộ hướng dẫn (spec hành trình 5.1, 7.1). Quà và dấu "đã nhận" ghi cùng một lần, nên tắt game giữa chừng không mất cũng không nhân đôi.
    public static partial class ServerHandlers
    {
        public const string FirstPullMark = "first_pull";

        // Không tung gì: không tốn Gem, không đụng bảo hiểm SSR. Vẫn vào lịch sử nên nhiệm vụ "quay lần đầu" tính.
        public static HandlerOutcome TutorialPull(ServerState s, GameData data, ServerContext ctx)
        {
            var id = data.NewGame.FirstPullCharacterId;
            var banner = data.Banners.Find(b => b.Id == data.NewGame.FirstPullBannerId);
            if (banner == null || data.Characters.Find(c => c.Id == id) == null) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!FeatureRules.IsOpen(data, s, FeatureRules.Gacha)) return HandlerOutcome.Reject(CommandCode.Locked);
            if (s.TutorialsDone.Contains(FirstPullMark)) return HandlerOutcome.Reject(CommandCode.AlreadyClaimed);

            s.TutorialsDone.Add(FirstPullMark);
            var payload = new GachaPullPayload();
            payload.Pulls.Add(Grant(s, data, ctx, banner, id, GachaRules.RarityOf(data, id)));
            AppendHistory(s, banner.Id, new List<string> { id }, ctx.NowUtc.Ticks);
            MissionRules.RollDay(s.Missions, ctx.NowUtc);
            AddDailyPulls(s, data, 1);
            return HandlerOutcome.Ok(s, payload);
        }

        // Báo lại bài đã xong vẫn Ok: máy có thể gửi lần nữa sau khi mất mạng.
        public static HandlerOutcome FinishTutorial(ServerState s, GameData data, string id)
        {
            if (string.IsNullOrEmpty(id) || !data.TutorialIds.Contains(id)) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!s.TutorialsDone.Contains(id)) s.TutorialsDone.Add(id);
            return HandlerOutcome.Ok(s);
        }
    }
}

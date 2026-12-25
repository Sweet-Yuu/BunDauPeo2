using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Boot
{
    public sealed class GameSession
    {
        private readonly SaveService _saveService;

        public PlayerSave Save { get; }
        public Wallet Wallet { get; }
        public Inventory Inventory { get; }
        public Roster Roster { get; }
        public bool IsNewGame { get; private set; }

        // Mỗi lần state server vừa chép vào save (dịch vụ suy cấp, EXP nghe để báo view).
        public event Action StateApplied;

        // Trạng thái chạy ngoài PlayerSave (D-005) nối vào đây để xoá theo.
        public event Action ResetCompleted;

        // Có lần Reset mất trả lời: server có thể đã xoá, nên save cũ không được đẩy lên tới khi một lần Reset xong hẳn.
        private bool _resetUnconfirmed;

        // Đọc bản đệm trên máy: test hiện có và công cụ Editor.
        public GameSession(SaveService saveService, CharacterCatalog catalog, NewGameConfig newGame)
            : this(saveService, catalog, newGame, saveService?.Load(), writeCache: false) { }

        // Server là bản chính (spec 5.3): fromServer null = server chưa có save nên là game mới, không đọc bản đệm;
        // có thì ghi đè bản đệm bằng nó.
        // data: danh mục Item và trần kho cho Inventory; null (test không đụng Item) = không có Item nào.
        public GameSession(SaveService cache, CharacterCatalog catalog, NewGameConfig newGame, PlayerSave fromServer, GameData data = null)
            : this(cache, catalog, newGame, fromServer, writeCache: true, data) { }

        private GameSession(SaveService saveService, CharacterCatalog catalog, NewGameConfig newGame, PlayerSave loaded, bool writeCache, GameData data = null)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (newGame == null) throw new ArgumentNullException(nameof(newGame));
            data ??= new GameData();

            IsNewGame = loaded == null;
            Save = loaded ?? new PlayerSave();
            Wallet = new Wallet(Save);
            Inventory = new Inventory(Save, id => InventoryRules.Find(data, id) is { } item ? (ItemGroup)item.Group : (ItemGroup?)null, data.IngredientCap);
            Roster = new Roster(Save, catalog);
            if (data.Items.Count > 0)
                Roster.FragmentItemOf = id => data.Items.Find(i => i.Group == (int)ItemGroup.Fragment && i.CharacterId == id)?.Id;

            // Game mới lưu ngay để mở lại không bị coi là mới; Coin, Gem, nhân vật khởi đầu do server cấp (ServerState.NewGame).
            if (IsNewGame || writeCache) Persist();
        }

        // Bắn sau khi ghi bản đệm thành công; CloudSync nghe để đánh dấu khoá save bẩn.
        public event Action Persisted;

        public bool Persist()
        {
            if (!_saveService.Save(Save)) return false;
            Persisted.SafeInvoke();
            return true;
        }

        // Lưu thất bại thì trả Save về như cũ và giữ GameLanguage.Current, để bộ nhớ và đĩa không lệch nhau.
        public bool SetLanguage(Language language)
        {
            var previous = Save.Language;
            Save.Language = GameLanguage.Code(language);
            if (!Persist())
            {
                Save.Language = previous;
                return false;
            }

            GameLanguage.Current = language;
            return true;
        }

        public void ApplyLanguage() => GameLanguage.Current = GameLanguage.Resolve(Save.Language);

        public int NameDaysLeft(long nowUtcTicks) => NameChangeRule.DaysLeft(Save.NameChangedUtcTicks, nowUtcTicks);

        // Đổi tên có luật 30 ngày. Lưu lỗi vẫn giữ giá trị mới trong bộ nhớ (như SetPlayerName) nhưng báo SaveFailed.
        public RenameResult RenamePlayer(string name, long nowUtcTicks)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return RenameResult.Empty;
            if (name == Save.PlayerName) return RenameResult.Ok;
            if (!NameChangeRule.CanChange(Save.NameChangedUtcTicks, nowUtcTicks)) return RenameResult.Locked;
            Save.PlayerName = name;
            Save.NameChangedUtcTicks = nowUtcTicks;
            return Persist() ? RenameResult.Ok : RenameResult.SaveFailed;
        }

        // KHÔNG áp luật đổi tên: chỉ cho test và seed. UI dùng RenamePlayer.
        // Hồ sơ cũng là cờ giao diện: lưu lỗi vẫn giữ giá trị mới trong bộ nhớ.
        public bool SetPlayerName(string name)
        {
            Save.PlayerName = name ?? "";
            return Persist();
        }

        public bool SetAvatar(string id)
        {
            Save.AvatarCharacterId = id ?? "";
            return Persist();
        }

        // Đưa MỌI thứ đã lưu về như game mới: xoá cả file sao lưu, rồi ghi đè cả PlayerSave thay vì xoá từng field,
        // nên field thêm về sau tự được reset mà không ai phải nhớ. Chỉ gọi sau khi người chơi đã xác nhận.
        public bool ResetToDefaults()
        {
            // Xoá file thất bại thì giữ nguyên bộ nhớ, để bộ nhớ và đĩa không lệch nhau.
            if (!_saveService.DeleteAll()) return false;
            ResetMemory();
            return Persist();
        }

        private void ResetMemory()
        {
            // Wallet và Roster giữ tham chiếu tới cùng object Save nên phải ghi đè tại chỗ.
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), Save);
            IsNewGame = true;
            Wallet.ClearPendingCoin();
            // Reset trong game ghi lại save ngay, nên dấu này cho Tiêu đề biết vẫn phải hiện hộp lần đầu (spec 5.7).
            Save.ShowFirstRunBox = true;
            Wallet.NotifyChanged();
            Inventory.NotifyChanged();
            Roster.NotifyChanged();
            StateApplied.SafeInvoke();
            // Save.Language vừa về "" nên quay về tiếng Anh (D-005 luật 3); làm trước ResetCompleted để view nạp lại thấy ngôn ngữ mới.
            ApplyLanguage();
            ResetCompleted.SafeInvoke();
        }

        // Vào game từ Tiêu đề xong thì tắt dấu hộp lần đầu; đang tắt thì không ghi file.
        public bool ClearFirstRunBox()
        {
            if (!Save.ShowFirstRunBox) return true;
            Save.ShowFirstRunBox = false;
            return Persist();
        }

        // Reset online (spec 5.8, D-005): server xoá trước, rồi mới xoá máy. Server lỗi thì không xoá gì, đẩy save chạy lại.
        // Server xong mà xoá/ghi bản đệm lỗi: bộ nhớ và server vẫn cùng là game mới, chỉ trả lỗi để người chơi biết.
        // Gem, nhân vật, thể lực… của game mới là của server (state mới trả về), không phải của máy.
        // coins: hàng chờ Coin quán, ngừng trước khi server xoá và chỉ chạy lại khi biết chắc dữ liệu là cũ hay mới.
        public async System.Threading.Tasks.Task<OnlineStatus> ResetToDefaultsAsync(IGameServer server, CloudSync sync, RestaurantCoinQueue coins = null,
            DishSaleQueue sales = null)
        {
            if (server == null) throw new ArgumentNullException(nameof(server));
            if (sync == null) throw new ArgumentNullException(nameof(sync));
            await sync.StopAsync();
            if (coins != null) await coins.SuspendAsync();
            if (sales != null) await sales.SuspendAsync();
            var result = await server.ResetPlayerAsync();
            if (!result.Ok)
            {
                // Mất mạng thì server có thể đã xoá mà trả lời mất: đẩy lại save cũ lúc này sẽ dựng lại dữ liệu vừa Reset (D-005).
                // Hộp Mất kết nối bắt Thử lại Reset; lần đó xong thì mới đẩy tiếp. Chưa chắc Cloud Save thật đối xử thế nào với lượt đẩy này.
                // Coin chờ cũng vậy: gửi tiếp là cộng Coin cũ vào dữ liệu có thể vừa Reset.
                if (result.Status == OnlineStatus.NetworkError) _resetUnconfirmed = true;
                if (!_resetUnconfirmed)
                {
                    sync.Resume();
                    coins?.Resume();
                    sales?.Resume();
                }
                else
                {
                    coins?.Clear();
                    sales?.Clear();
                }

                // Lần trước mất trả lời mà lần này server lỗi: vẫn chưa biết đã xoá chưa, nên vẫn phải Thử lại.
                return _resetUnconfirmed && result.Status == OnlineStatus.ServerError ? OnlineStatus.NetworkError : result.Status;
            }

            _resetUnconfirmed = false;
            coins?.Clear();
            sales?.Clear();
            // Server đã xoá thì bộ nhớ cũng phải về game mới, kể cả khi bản đệm xoá lỗi: giữ save cũ là đẩy nó ngược lên server.
            // Bản đệm cũ còn sót thì lần mở sau bị save server ghi đè (OnlineStartup).
            var deleted = _saveService.DeleteAll();
            ResetMemory();
            var saved = result.Value != null ? ApplyServerState(result.Value) : Persist();
            sync.Resume();
            coins?.Resume();
            sales?.Resume();
            sync.MarkDirty();
            await sync.FlushAsync();
            // Còn dữ liệu cũ trên máy thì báo người chơi, không coi như xong.
            return deleted && saved ? OnlineStatus.Ok : OnlineStatus.ServerError;
        }

        // Server là bản chính của mọi field nó giữ (spec con 4.3, spec Item 8.1): chép vào save, lưu bản đệm, báo view.
        public bool ApplyServerState(ServerState state)
        {
            ServerStateApplier.Apply(Save, state);
            var saved = Persist();
            Wallet.NotifyChanged();
            Inventory.NotifyChanged();
            Roster.NotifyChanged();
            StateApplied.SafeInvoke();
            return saved;
        }
    }
}

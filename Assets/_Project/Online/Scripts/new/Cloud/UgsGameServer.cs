using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using PlayerLoadOptions = Unity.Services.CloudSave.Models.Data.Player.LoadOptions;
using PlayerSaveOptions = Unity.Services.CloudSave.Models.Data.Player.SaveOptions;
using ProtectedRead = Unity.Services.CloudSave.Models.Data.Player.ProtectedReadAccessClassOptions;

namespace BunDauPeo.Online
{
    // Server thật: Authentication ẩn danh, Cloud Save (khoá save, lớp Default), module Cloud Code BunDauPeoServer.
    // Không ném ra ngoài: mọi ngoại lệ đổi thành OnlineStatus qua UgsErrors.
    public sealed class UgsGameServer : IGameServer
    {
        private const string Log = "[Online]";

        // Write lock của khoá save lần đọc/ghi gần nhất; null = chưa có khoá trên server.
        private string _writeLock;

        // Mã phiên Bootstrap cấp; mọi lệnh gửi kèm để server biết máy nào đang giữ phiên.
        private string _sessionId = "";

        public UgsGameServer(string environment) =>
            Environment = string.IsNullOrEmpty(environment) ? throw new ArgumentException("environment is required", nameof(environment)) : environment;

        public string Environment { get; }

        public string PlayerId =>
            UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn
                ? AuthenticationService.Instance.PlayerId ?? ""
                : "";

        // Dùng chung với UgsAccountService: Tiêu đề đăng nhập bằng tài khoản trước khi có phiên ẩn danh nào.
        public static async Task EnsureInitializedAsync(string environment)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(environment));
        }

        public Task<OnlineStatus> SignInAsync() => Run("sign in", async () =>
        {
            await EnsureInitializedAsync(Environment);
            // SDK tự dùng token phiên đã cất trong PlayerPrefs (spec 5.4), nên cùng máy là cùng người chơi.
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"{Log} signed in as {PlayerId} ({Environment})");
        });

        public Task<OnlineResult<BootstrapResponse>> BootstrapAsync() => Run("bootstrap", async () =>
        {
            var response = await CloudCodeService.Instance.CallModuleEndpointAsync<BootstrapResponse>(
                ServerProtocol.Module, ServerProtocol.Bootstrap, new Dictionary<string, object> { { "protocolVersion", ServerProtocol.Version } });
            if (response == null) throw new InvalidOperationException("Bootstrap returned no body");
            _sessionId = response.SessionId;
            Debug.Log($"{Log} bootstrap ok, server UTC {new DateTime(response.ServerUtcTicks, DateTimeKind.Utc):O}");
            return response;
        });

        public Task<OnlineResult<string>> LoadSaveAsync() => Run("load save", async () =>
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { ServerProtocol.SaveKey }, new PlayerLoadOptions());
            if (!items.TryGetValue(ServerProtocol.SaveKey, out var item))
            {
                _writeLock = null;
                Debug.Log($"{Log} load save: no save on server");
                return null;
            }

            _writeLock = item.WriteLock;
            Debug.Log($"{Log} load save ok");
            return item.Value.GetAsString();
        });

        public Task<OnlineStatus> UploadSaveAsync(string json) => Run("upload save", async () =>
        {
            var locks = await CloudSaveService.Instance.Data.Player.SaveAsync(
                new Dictionary<string, SaveItem> { { ServerProtocol.SaveKey, new SaveItem(json, _writeLock) } },
                new PlayerSaveOptions());
            _writeLock = locks[ServerProtocol.SaveKey];
            Debug.Log($"{Log} upload save ok");
        });

        // Khoá state lớp Protected: người chơi đọc được, chỉ module ghi được.
        public Task<OnlineResult<string>> LoadActiveSessionIdAsync() => Run("load session id", async () =>
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { ServerProtocol.StateKey }, new PlayerLoadOptions(new ProtectedRead()));
            if (!items.TryGetValue(ServerProtocol.StateKey, out var item)) return null;
            return JsonUtility.FromJson<ServerState>(item.Value.GetAsString()).ActiveSessionId;
        });

        public async Task<OnlineResult<ServerState>> ResetPlayerAsync()
        {
            var result = await Run("reset player", () => CallResetAsync(true));
            if (!result.Ok) return OnlineResult<ServerState>.Fail(result.Status);
            return OnlineResult<ServerState>.Success(result.Value.State);
        }

        public Task<OnlineStatus> DeleteAccountAsync() => Run("delete account", async () =>
        {
            await CallResetAsync(false);
            await AuthenticationService.Instance.DeleteAccountAsync();
            // Xoá token phiên để lần mở sau là người chơi mới (spec 5.4).
            AuthenticationService.Instance.SignOut(true);
            Debug.Log($"{Log} delete account ok");
        });

        // Server từ chối (OtherDevice…) thì ném để Run đổi thành OnlineStatus; không xoá tài khoản khi chưa xoá được dữ liệu.
        private async Task<CommandResponse> CallResetAsync(bool recreate)
        {
            var response = await CloudCodeService.Instance.CallModuleEndpointAsync<CommandResponse>(
                ServerProtocol.Module, ServerProtocol.ResetPlayer, Args(null, ("recreate", recreate)));
            if (response == null) throw new InvalidOperationException("ResetPlayer returned no body");
            if (response.Code == (int)CommandCode.OtherDevice) throw new OtherDeviceException();
            _writeLock = null;
            Debug.Log($"{Log} reset player ok");
            return response;
        }

        public Task<OnlineResult<CommandResponse>> GachaPullAsync(string requestId, string bannerId, int count) =>
            Command(ServerProtocol.GachaPull, requestId, ("bannerId", bannerId), ("count", count));

        public Task<OnlineResult<CommandResponse>> EnterStageAsync(string requestId, string stageId, IReadOnlyList<ChessPlacement> team, string dataMark) =>
            Command(ServerProtocol.EnterStage, requestId, ("stageId", stageId), ("team", team), ("dataMark", dataMark));

        public Task<OnlineResult<CommandResponse>> CompleteStageAsync(string requestId, string ticket, IReadOnlyList<ChessMove> moves) =>
            Command(ServerProtocol.CompleteStage, requestId, ("ticket", ticket), ("moves", moves));

        public Task<OnlineResult<CommandResponse>> SweepStageAsync(string requestId, string stageId) =>
            Command(ServerProtocol.SweepStage, requestId, ("stageId", stageId));

        public Task<OnlineResult<CommandResponse>> CompleteStoryAsync(string requestId, string stageId) =>
            Command(ServerProtocol.CompleteStory, requestId, ("stageId", stageId));

        public Task<OnlineResult<CommandResponse>> StarUpAsync(string requestId, string characterId) =>
            Command(ServerProtocol.StarUp, requestId, ("characterId", characterId));

        public Task<OnlineResult<CommandResponse>> DevAddGemAsync(string requestId, long amount) =>
            Command(ServerProtocol.DevAddGem, requestId, ("amount", amount));

        public Task<OnlineResult<CommandResponse>> DevRefillStaminaAsync(string requestId) =>
            Command(ServerProtocol.DevRefillStamina, requestId);

        public Task<OnlineResult<CommandResponse>> ClaimMissionAsync(string requestId, string missionId, IReadOnlyList<string> clientDone) =>
            Command(ServerProtocol.ClaimMission, requestId, ("missionId", missionId), ("clientDone", new List<string>(clientDone ?? new List<string>())));

        public Task<OnlineResult<CommandResponse>> ClaimAllMissionsAsync(string requestId, int tab, IReadOnlyList<string> clientDone) =>
            Command(ServerProtocol.ClaimAllMissions, requestId, ("tab", tab), ("clientDone", new List<string>(clientDone ?? new List<string>())));

        public Task<OnlineResult<CommandResponse>> GachaFreePullAsync(string requestId, string bannerId) =>
            Command(ServerProtocol.GachaFreePull, requestId, ("bannerId", bannerId));

        public Task<OnlineResult<CommandResponse>> TutorialPullAsync(string requestId) =>
            Command(ServerProtocol.TutorialPull, requestId);

        public Task<OnlineResult<CommandResponse>> FinishTutorialAsync(string requestId, string id) =>
            Command(ServerProtocol.FinishTutorial, requestId, ("id", id));

        public Task<OnlineResult<CommandResponse>> DevResetMissionsAsync(string requestId) =>
            Command(ServerProtocol.DevResetMissions, requestId);

        public Task<OnlineResult<CommandResponse>> DevAddStaminaAsync(string requestId, int amount) =>
            Command(ServerProtocol.DevAddStamina, requestId, ("amount", amount));

        public Task<OnlineResult<CommandResponse>> ListGiftsAsync(string lang) =>
            Command(ServerProtocol.ListGifts, null, ("lang", lang ?? "vi"));

        public Task<OnlineResult<CommandResponse>> ClaimGiftAsync(string requestId, string giftId) =>
            Command(ServerProtocol.ClaimGift, requestId, ("giftId", giftId));

        public Task<OnlineResult<CommandResponse>> ClaimAllGiftsAsync(string requestId) =>
            Command(ServerProtocol.ClaimAllGifts, requestId);

        public Task<OnlineResult<CommandResponse>> LevelUpCharacterAsync(string requestId, string characterId, IReadOnlyList<ItemCount> potions) =>
            Command(ServerProtocol.LevelUpCharacter, requestId, ("characterId", characterId), ("potions", potions));

        public Task<OnlineResult<CommandResponse>> AscendCharacterAsync(string requestId, string characterId) =>
            Command(ServerProtocol.AscendCharacter, requestId, ("characterId", characterId));

        public Task<OnlineResult<CommandResponse>> BuyFurnitureAsync(string requestId, string furnitureId) =>
            Command(ServerProtocol.BuyFurniture, requestId, ("furnitureId", furnitureId));

        public Task<OnlineResult<CommandResponse>> ClaimRewardMailAsync(string requestId, string mailId) =>
            Command(ServerProtocol.ClaimRewardMail, requestId, ("mailId", mailId));

        public Task<OnlineResult<CommandResponse>> ClaimAllRewardMailsAsync(string requestId) =>
            Command(ServerProtocol.ClaimAllRewardMails, requestId);

        public Task<OnlineResult<CommandResponse>> ReportRestaurantCoinAsync(string requestId, long amount) =>
            Command(ServerProtocol.ReportRestaurantCoin, requestId, ("amount", amount));

        public Task<OnlineResult<CommandResponse>> DevAddCoinAsync(string requestId, long amount) =>
            Command(ServerProtocol.DevAddCoin, requestId, ("amount", amount));

        public Task<OnlineResult<CommandResponse>> DevGrantItemAsync(string requestId, string itemId, long count) =>
            Command(ServerProtocol.DevGrantItem, requestId, ("itemId", itemId), ("count", count));

        public Task<OnlineResult<CommandResponse>> BuildBuildingAsync(string requestId, string id) =>
            Command(ServerProtocol.BuildBuilding, requestId, ("id", id));

        public Task<OnlineResult<CommandResponse>> UpgradeBuildingAsync(string requestId, string id, int targetLevel) =>
            Command(ServerProtocol.UpgradeBuilding, requestId, ("id", id), ("targetLevel", targetLevel));

        public Task<OnlineResult<CommandResponse>> SpeedUpBuildingAsync(string requestId, string id, long confirmedGem) =>
            Command(ServerProtocol.SpeedUpBuilding, requestId, ("id", id), ("confirmedGem", confirmedGem));

        public Task<OnlineResult<CommandResponse>> CollectBuildingAsync(string requestId, string id) =>
            Command(ServerProtocol.CollectBuilding, requestId, ("id", id));

        public Task<OnlineResult<CommandResponse>> CookDishAsync(string requestId, int slot, string dishId, int count) =>
            Command(ServerProtocol.CookDish, requestId, ("slot", slot), ("dishId", dishId), ("count", count));

        public Task<OnlineResult<CommandResponse>> SellDishesAsync(string requestId, IReadOnlyList<ItemCount> sold) =>
            Command(ServerProtocol.SellDishes, requestId, ("sold", sold));

        public Task<OnlineResult<CommandResponse>> FishStartAsync(string requestId) =>
            Command(ServerProtocol.FishStart, requestId);

        public Task<OnlineResult<CommandResponse>> FishFinishAsync(string requestId, string ticket, bool caught) =>
            Command(ServerProtocol.FishFinish, requestId, ("ticket", ticket), ("caught", caught));

        public Task<OnlineResult<CommandResponse>> SellFishAsync(string requestId, string itemId, long count) =>
            Command(ServerProtocol.SellFish, requestId, ("itemId", itemId), ("count", count));

        public Task<OnlineResult<CommandResponse>> DeliverQuestAsync(string requestId, string guestId, int questIndex) =>
            Command(ServerProtocol.DeliverQuest, requestId, ("guestId", guestId), ("questIndex", questIndex));

        public Task<OnlineResult<CommandResponse>> UnlockFloorAsync(string requestId, int floor) =>
            Command(ServerProtocol.UnlockFloor, requestId, ("floor", floor));

        public Task<OnlineResult<CommandResponse>> DevSkipCafeTimeAsync(string requestId, int seconds) =>
            Command(ServerProtocol.DevSkipCafeTime, requestId, ("seconds", seconds));

        public Task<OnlineResult<CommandResponse>> DevAddPlayerLevelsAsync(string requestId, int levels) =>
            Command(ServerProtocol.DevAddPlayerLevels, requestId, ("levels", levels));

        private Task<OnlineResult<CommandResponse>> Command(string name, string requestId, params (string key, object value)[] args) =>
            Run(name, async () =>
            {
                var response = await CloudCodeService.Instance.CallModuleEndpointAsync<CommandResponse>(
                    ServerProtocol.Module, name, Args(requestId, args));
                return response ?? throw new InvalidOperationException($"{name} returned no body");
            });

        private Dictionary<string, object> Args(string requestId, params (string key, object value)[] extra)
        {
            var args = new Dictionary<string, object>
            {
                { "protocolVersion", ServerProtocol.Version },
                { "sessionId", _sessionId },
            };
            if (requestId != null) args["requestId"] = requestId;
            foreach (var (key, value) in extra) args[key] = value;
            return args;
        }

        private sealed class OtherDeviceException : Exception { }

        private static async Task<OnlineStatus> Run(string step, Func<Task> action)
        {
            try
            {
                await action();
                return OnlineStatus.Ok;
            }
            catch (Exception e)
            {
                return Fail(step, e);
            }
        }

        private static async Task<OnlineResult<T>> Run<T>(string step, Func<Task<T>> action)
        {
            try
            {
                return OnlineResult<T>.Success(await action());
            }
            catch (Exception e)
            {
                return OnlineResult<T>.Fail(Fail(step, e));
            }
        }

        private static OnlineStatus Fail(string step, Exception e)
        {
            var status = e is OtherDeviceException ? OnlineStatus.OtherDevice : UgsErrors.Map(e);
            Debug.LogWarning($"{Log} {step} failed ({status}): {e.GetType().Name} {e.Message}");
            return status;
        }
    }
}

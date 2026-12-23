# Spec Kattery v2 phần 1: Item + Inventory + tài nguyên trên server

> **Trạng thái:** **user duyệt 2026-12-23** ("Duyệt", cả spec lẫn kế hoạch). 🎨 Nội dung game v2 · Spec Item + Inventory, 2026-12-23.
> **Dựa trên:** spec tổng [2026-12-23-kattery-v2-core-design](2026-12-23-kattery-v2-core-design.md) (user duyệt 2026-12-23) mục 3.1–3.3, 7, 7.1, 7.2 hàng 1, 8; [D-024](../../decisions/decisions.md), [D-005](../../decisions/decisions.md). Spec Online gốc: [2026-11-13-online-design](2026-11-13-online-design.md).
> **Kế hoạch:** [2026-12-23-kattery-item-inventory](../plans/2026-12-23-kattery-item-inventory.md). **Ảnh mô phỏng (user duyệt 2026-12-23):** [2026-12-23-kattery-inventory-mockup.html](2026-12-23-kattery-inventory-mockup.html).
> Ghi "(user chốt)" là lời user; "(đề xuất 🎨)" là phần Designer điền, user sửa được; "(spec tổng)" là điều đã chốt ở spec tổng.

## 1. Mục đích

Làm nền chung cho Trận cờ và Quán v2: mọi vật phẩm là **Item** định nghĩa bằng dữ liệu, nằm trong một **Inventory** có trần trên server; server giữ **Coin, Gem, thể lực, Inventory, cấp người chơi, cấp nhân vật** (spec tổng 3.3). Sau phần này, spec Trận và spec Quán chỉ cần "trao Item / trừ Item / trừ Coin" qua lệnh server, không ai sửa được từ máy.

Lý do (lời user): "thêm vật phẩm dễ dàng hơn, quản lý tốt hơn cũng như thay đổi nhanh hơn"; "kiểm soát được toàn bộ tài nguyên cũng như bảo mật chúng".

**Mục tiêu**
1. Thêm một Item = thêm một mục dữ liệu (+ chữ Localization + icon), xuất dữ liệu server, deploy module. **Không sửa code.**
2. Coin, Gem, Item, EXP người chơi, cấp nhân vật chỉ đổi qua lệnh server; máy chỉ hiển thị bản chép.
3. Bỏ Material và thuốc EXP; cấp nhân vật chỉ tốn Coin (spec tổng).
4. Mảnh nhân vật thành Item; thưởng trận, nhiệm vụ, Hộp quà trao Item.
5. Màn xem Inventory (Kho đồ) theo ảnh mô phỏng đã duyệt.

**Ngoài phạm vi:** bán/đổi Item; Trận cờ, quét ải, vé quét dùng thế nào; Quán v2, farm, bếp, quầy, công trình, bản thiết kế dùng thế nào; Shop gộp; thăng cấp mốc 20→30; danh sách nguyên liệu/món thật. Bước 0 (xoá save cũ trên server + máy) là việc riêng do 👑 điều phối, **phải xong trước khi deploy server của phần này**.

**Thất bại dù chạy được (anti-goals):** còn một đường cộng/trừ Coin hay Item trên máy không qua server (trừ lệnh tạm quán cũ ở 7.6, có trần); thưởng bị mất khi kho đầy; thêm Item phải sửa code; Reset Save Data sót dữ liệu mới.

## 2. Điều đã chốt trong kênh này (2026-12-23)

| # | Câu hỏi | Chốt |
|---|---|---|
| 1 | Trần Inventory tính thế nào, đầy thì sao | **Trần = tổng số nguyên liệu (farm + hiếm)**; đồ quan trọng (bản thiết kế, NL thăng cấp, vé, mảnh) không tính trần. Đầy: farm ngừng thu; **thưởng vượt trần vào Hộp quà**, chờ tới khi có chỗ (user chốt: "Đầy thì thưởng vào Hộp quà") |
| 2 | Quán cũ còn sinh Coin trong lúc chờ Quán v2 | **Báo server qua lệnh tạm, server chặn theo trần Coin/phút**; bỏ lệnh tạm khi Quán v2 chạy; AFK bỏ ngay trong phần này (user chốt: "Báo server, có trần") |
| 3 | Cách dựng trên server | **Mở rộng khoá `state` hiện có** (user chốt, mục 3) |
| 4 | Ảnh mô phỏng Kho đồ | User duyệt, kèm: "hãy cho inventory từ chỗ menu ra bên restaurant thành icon ấn vào đi" → lối vào là icon ở màn quán (mục 9.1), bỏ nút trong Menu hub |

## 3. Các cách đã cân nhắc

| Cách | Được | Mất | Chọn |
|---|---|---|---|
| **Mở rộng `ServerState` (khoá `state`)** + danh mục Item là ScriptableObject xuất vào `GameData.json` | Dùng lại khung lệnh (`CommandRunner`: kiểm phiên bản, phiên máy, chống gửi trùng `RequestId`), `LocalGameServer` cho test offline, `DataHash`. Mỗi lệnh ghi một khoá nên "trừ A + cộng B" luôn nguyên tử | Thêm Item cần xuất dữ liệu + deploy module (không sửa code); khoá `state` lớn dần | ✅ user chọn |
| UGS Economy (Inventory/Currency của Unity) | Có sẵn, cấu hình Dashboard | Hai nguồn sự thật với Gem/nhân vật đang ở `state`; giao dịch nhiều bước không nguyên tử; khó test offline; thêm package | |
| Khoá Cloud Save riêng `inv` | Khoá nhỏ | Thưởng trận/nấu ghi hai khoá → mất nguyên tử, tự xử lý lỗi giữa chừng | |

## 4. Hiện trạng liên quan (tra 2026-12-23, commit `7dd09a5`)

- Server giữ trong `ServerState` (`Rules/new/Data/ServerState.cs`): Gem, nhân vật, `Fragments`, `StarUps`, pity, lịch sử gacha, thể lực, màn đã qua, nhiệm vụ, quà đã nhận, `StageStars`. Lệnh trong `Rules/new/Commands/ServerHandlers.*.cs`, chạy qua `CommandRunner`, dùng chung cho module Cloud Code (`ServerModule/BunDauPeoServer/ServerModule.cs`) và `LocalGameServer` (`Core/Scripts/new/Session/LocalGameServer.cs`).
- Máy giữ trong `PlayerSave` (`Core/Scripts/new/Save/PlayerSave.cs`): Coin/Material/thuốc EXP (`Balances`, `CurrencyType`), `PlayerExp`, `CharacterLevels`, `Afk`, `AfkCollected`, `AfkPotionRemainderCoin`, `Upgrades`, nội thất.
- Dữ liệu server: ScriptableObject → `GameDataBuilder` + `ServerDataExport` (menu `Tools/BunDauPeo/Export Server Data`) → `ServerModule/BunDauPeoServer/GameData.json` nhúng vào module; `DataHash` để hai bên so.
- Thưởng màn (`RewardData`: Gem, Material, ExpPotion), quà Dashboard (`GiftReward.Type` = "Gem"/"Coin"/"Material"), thưởng nhiệm vụ (Gem, thể lực). Material/thuốc/Coin của thưởng do **máy** cộng vào ví.
- Cộng/trừ Coin trên máy: quán cũ (`RestaurantService`), AFK (`AfkService`), khách iconic (`IconicDirector`), mua nội thất (`FurnitureService.Buy`), lên cấp nhân vật (`CharacterLevelService`), thưởng lên cấp người chơi (`PlayerLevelService`), quà (`GiftService`).
- Panel "Kho đồ" cũ (`UI/Scripts/new/Inventory/*`, prefab `Resources/new/InventoryPanel` dựng bằng `InventoryPrefabBuilder`) có 5 ô cố định, mở từ Menu hub (`MenuView.OpenInventory`).
- `ServerProtocol.Version = 4`, `MinProtocolVersion = 3`.

## 5. Dữ liệu Item

### 5.1 Một Item

ScriptableObject `ItemDefinition` (mỗi Item một asset), gom trong `ItemCatalog` (danh sách tham chiếu), cùng kiểu với `CharacterCatalog` (đề xuất 🎨).

| Field | Kiểu | Ghi chú |
|---|---|---|
| `Id` | string | `item_<tên>`, chữ thường/số/gạch dưới, duy nhất, **không đổi sau khi phát hành** (server và save dùng) |
| `Group` | enum `ItemGroup` | `FarmIngredient`, `RareIngredient`, `Dish`, `Blueprint`, `AscensionMaterial`, `SweepTicket`, `Fragment`. Số ghim, chỉ thêm ở cuối (như `CurrencyType`) |
| `NameKey`, `DescKey`, `SourceKey` | string | Khoá Localization: tên, mô tả ngắn, dòng "Nhận từ" |
| `Icon` | Sprite | Chỉ máy dùng; chưa có hình thì dùng ảnh tạm `<Id>_PH_96x96` |
| `CharacterId` | string | Chỉ nhóm `Fragment`: nhân vật mà mảnh thuộc về |

Luật suy từ nhóm (code, không phải field, đề xuất 🎨): **tính trần** = `FarmIngredient`, `RareIngredient`; **nằm trong Inventory** = mọi nhóm trừ `Dish` (món nằm trên Quầy, spec Quán). Spec Quán/Trận thêm field riêng khi cần (vd bản thiết kế thuộc công trình nào, cấp mấy), không làm sẵn ở đây.

### 5.2 Xuất cho server

`GameData` thêm (đề xuất 🎨):
- `Items`: danh sách `{Id, Group, CharacterId}` (server không cần tên/icon).
- `Inventory.IngredientCap` (int): trần nguyên liệu. **Số tạm 50** để chạy và test; spec Quán chốt số thật (spec tổng 5 "Còn mở").
- `NewGame.StartingCoin` (lấy đúng số Coin game mới đang cấp hôm nay) và `NewGame.StartingItems` (rỗng ở phần này; spec Quán thêm nguyên liệu cho hướng dẫn nấu đầu tiên).
- `Leveling`: `MaxPlayerLevel` 20, `ExpBase`, `ExpPerLevel`, `LevelUpRewardCoinPerLevel` (chuyển nguyên số từ `LevelConfig`), `CharacterLevelCap` **20** (spec tổng 7.1, không còn gắn cấp người chơi), `CoinPerTargetLevel` (số tạm = số `LevelConfig` đang có; spec Thăng cấp chốt).
- `FurniturePrices`: `{Id, CoinCost}` từ catalog nội thất.
- `RestaurantCoinPerMinuteCap` (long, lệnh tạm 7.6).
- `RewardData` (thưởng màn) và `MissionData`: thay `Material`/`ExpPotion` bằng `Coin` + `Items: List<ItemCount>`; `MissionData` thêm `RewardCoin` + `RewardItems`.

`GameDataBuilder.Validate` thêm lỗi khi: `Id` trùng hoặc sai mẫu; khoá Localization thiếu ở `vi` hoặc `en`; Item `Fragment` thiếu `CharacterId` hoặc trỏ nhân vật không có; **mỗi nhân vật trong banner phải có đúng 1 mảnh**; thưởng màn/nhiệm vụ/vật phẩm khởi đầu trỏ Item không có trong danh mục; thưởng màn/nhiệm vụ có Item nhóm `Dish` (món chỉ ra từ bếp); `IngredientCap < 1`.

### 5.3 Thêm Item mới (quy trình, ghi vào `docs/guides/asset-setup-manual.md`)

1. Tạo `ItemDefinition` trong `Assets/_Project/Items/Data/new/Items/`, kéo vào `ItemCatalog`.
2. Thêm 3 khoá Localization (`vi`, `en`), icon (hoặc ảnh tạm `_PH`).
3. Chạy `Tools/BunDauPeo/Export Server Data` (validate chặn lỗi), test `CommittedJson_*` xanh.
4. Deploy module server (user/👑). Bản game cũ chưa có Item mới vẫn chạy: máy gặp Id lạ thì hiện tên Id + icon xám, không lỗi (mục 8.2).

### 5.4 Danh mục phần này tạo

- **Mảnh:** 1 Item mỗi nhân vật trong banner hiện có (`item_frag_<charId bỏ "char_">`), nhóm `Fragment`.
- Nhóm khác để trống: spec Quán thêm nguyên liệu farm, món, bản thiết kế; spec Trận thêm nguyên liệu hiếm, NL thăng cấp, vé quét (spec tổng 7.1 bảng danh mục). Test dùng danh mục giả dựng trong test.
- Thử tay trên máy dev: nút dev `DevGrantItem` (mục 7.7) và một catalog thử `ItemCatalog_Dev_PH` **chỉ dùng trong Editor/dev**, không xuất ra server production (đề xuất 🎨). shortcut: catalog thử có sẵn 1 Item mỗi nhóm để xem màn Kho đồ trước khi Quán/Trận có nội dung; xoá khi spec Quán thêm Item thật.

## 6. State server v2

### 6.1 `ServerState` (khoá `state`, `Version = 2`)

Thêm (giữ thứ tự field cố định như hiện nay, `Clone()` chép sâu mọi List mới):
- `long Coin`
- `List<ItemCount> Items` (`{string Id; long Count}`), không có mục `Count = 0`
- `long PlayerExp`
- `List<CharacterLevelEntry> CharacterLevels` (kiểu đã có)
- `List<RewardMail> RewardMails` (`{string Id; string SourceKey; string SourceArg; long CreatedUtcTicks; List<ItemCount> Items}`)
- `long RestaurantCoinAnchorUtcTicks` (lệnh tạm 7.6)
- `List<ItemCount> FurnitureBought` (tổng số từng món nội thất đã mua, 7.3)

Bỏ: `Fragments` (thành Item nhóm `Fragment`). `NewGame` cấp `Coin = StartingCoin`, `Items = StartingItems`.

Save v2: **không đọc save cũ, không viết migration** (spec tổng 7). `ServerProtocol.Version = 5`, `MinProtocolVersion = 5`: bản cũ gặp hộp "Cần cập nhật" như hiện có.

### 6.2 Luật Inventory (`InventoryRules`, tĩnh, không phụ thuộc Unity, dùng chung hai phía)

- `Count(state, id)`, `IngredientsUsed(state, data)` = tổng `Count` các Item tính trần.
- `Grant(state, data, items, source, now, newId)`: với mỗi dòng
  - Id không có trong `data.Items` → cả lệnh bị từ chối `UnknownItem` (không cộng gì).
  - Item không tính trần → cộng hết.
  - Item tính trần → cộng tới khi `IngredientsUsed == IngredientCap`; phần dư gom vào **một** `RewardMail` mới cho lần trao này (Id = `newId()`, `SourceKey`/`SourceArg` = nguồn, vd `mail.source.stage` + `"1-3"`).
  - Trả về phần đã vào kho và phần vào thư (để payload báo máy).
- `TryRemove(state, id, n)`: đủ thì trừ, xoá mục về 0; thiếu thì `false`, không đổi gì.
- Trần mỗi dòng `Count ≤ 1 000 000 000` (chặn tràn số); vượt thì cắt ở trần (đề xuất 🎨).
- **Farm ngừng thu khi đầy** là luật của lệnh thu farm ở spec Quán: lệnh đó **không** gọi phần "vào thư" mà chỉ thu tới trần. Spec này chỉ cung cấp `IngredientsUsed` và trần.

### 6.3 Thư thưởng vượt trần (Hộp quà)

- Hiện trong Hộp quà cùng quà Dashboard, tiêu đề "Kho đầy: thưởng còn giữ" + nguồn (mockup C).
- Nhận một thư: cộng Item **tới trần**, phần chưa vào được ở lại thư; thư hết Item thì xoá. Không vào được Item nào → `InventoryFull`. Thư **không hết hạn** (đề xuất 🎨).
- "Nhận tất cả" trong Hộp quà nhận cả quà Dashboard lẫn thư theo thứ tự cũ → mới.
- shortcut: không đặt trần số thư; đo kích thước `state` ở Task kiểm cuối, thêm trần/gộp thư nếu vượt 64 KB.

## 7. Lệnh server

Mọi lệnh chạy qua `CommandRunner` (kiểm phiên bản, phiên máy, `RequestId`), dùng chung `LocalGameServer`. Mã lỗi mới thêm **ở cuối** `CommandCode`: `NotEnoughCoin`, `MaxLevel`, `InventoryFull`, `UnknownItem`, `NotEnoughItems`.

### 7.1 Sửa lệnh có sẵn

| Lệnh | Đổi |
|---|---|
| `Bootstrap`, `ResetPlayer` | Trả/tạo state v2. `ResetPlayer` xoá sạch Coin, Item, thư, EXP, cấp (D-005 luật 6) |
| `EnterStage` | Cộng `PlayerExp += StaminaCost` (spec tổng 2 khâu 7); lên cấp thì cộng `LevelUpRewardCoinPerLevel × cấp mới` mỗi cấp, dừng ở `MaxPlayerLevel` (EXP vẫn cộng, không thưởng thêm). Payload thêm `PlayerLevelsGained`, `LevelUpCoin` |
| `CompleteStage` | Thưởng = `Gem` + `Coin` + `Items` qua `InventoryRules.Grant`; payload báo Item vào kho, Item vào thư |
| `CompleteStory` | Như `CompleteStage` nếu màn truyện có thưởng |
| `ClaimMission`, `ClaimAllMissions` | Thêm `RewardCoin`, `RewardItems` (qua `Grant`) |
| `ClaimGift`, `ClaimAllGifts` | `GiftReward.Type` = `"Gem"`, `"Coin"` hoặc **Id Item**; Item qua `Grant`. `GiftRules` bỏ `"Material"`; quà có Type lạ → bỏ qua dòng đó khi liệt kê, ghi log server (quà Dashboard do người nhập tay) |
| `GachaPull`, `GachaFreePull` | Trùng nhân vật → cộng Item mảnh (không tính trần) |
| `StarUp` | Trừ Item mảnh (`TryRemove`), thiếu → `NotEnoughFragments` (giữ mã cũ) |

### 7.2 `LevelUpCharacter(characterId)`

Phải sở hữu (`NotOwned`); cấp hiện tại < `CharacterLevelCap` (`MaxLevel`); trừ `CoinPerTargetLevel × cấp đích` (`NotEnoughCoin`); +1 cấp. Một lần một cấp, như nút hiện nay.

### 7.3 `BuyFurniture(furnitureId)`

Giá lấy từ `FurniturePrices` (Id lạ → `Invalid`); trừ Coin (`NotEnoughCoin`). Cùng lần ghi đó cộng 1 vào `ServerState.FurnitureBought[furnitureId]`.

**Server giữ danh sách món đã mua (user chốt 2026-12-23, thay cách cũ "máy nhận `Ok` rồi tự thêm món"):** mất phản hồi hoặc tắt app sau khi mua thì mở lại vẫn có món, Coin chỉ trừ một lần.

- Máy nhớ `PlayerSave.Furniture.BoughtReceived` = số món mua đã nhận. Mỗi lần áp state, máy cộng vào `Owned` phần chênh `FurnitureBought − BoughtReceived`, nên áp lại cùng state không cộng thêm. Hai danh sách nằm cùng khoá save nên save cũ hơn luôn lùi cả hai về cùng nhau.
- Món được tặng (`StoryGift`) và vị trí đặt vẫn do máy giữ.
- `MaxOwned`: máy chặn trước khi gửi; server không chặn. Món đã trả tiền luôn được nhận, kể cả khi cộng với món tặng thì vượt trần.
- Sửa save để có nội thất miễn phí vẫn là rủi ro chấp nhận vì chỉ trang trí.

### 7.4 `ClaimRewardMail(mailId)`, `ClaimAllRewardMails()`

Theo 6.3. Thư không có → `Invalid`; không còn chỗ → `InventoryFull`.

### 7.5 Lệnh chỉ đọc

Không thêm: máy đã có Coin/Item/thư trong state trả về mỗi lệnh.

### 7.6 `ReportRestaurantCoin(amount)` — **lệnh tạm, bỏ khi Quán v2 chạy**

- Máy gom Coin quán cũ (khách thường + khách iconic) và gửi mỗi 30 giây khi có Coin chờ, và khi rời scene Quán / tạm dừng app (đề xuất 🎨).
- Server: `allowed = min(amount, RestaurantCoinPerMinuteCap × phút từ RestaurantCoinAnchorUtcTicks, RestaurantCoinPerMinuteCap × 10)`; cộng `allowed`, anchor tiến đúng khoảng thời gian đã dùng (sửa 2026-12-23 sau review I-b: đặt thẳng về bây giờ thì khoản thưởng to đến ngay sau một lượt báo nhỏ bị cắt oan; trần mỗi phút và trần 10 phút không đổi). `amount ≤ 0` → `Invalid`. Payload trả `Accepted`.
- `RestaurantCoinPerMinuteCap` = **2 × Coin/phút cao nhất quán cũ đạt được** (khách tối đa/phút × giá cao nhất × hệ số cao nhất theo `RestaurantConfig` hiện có); 🔨 tính từ config, ghi công thức + số vào báo cáo.
- HUD quán hiện Coin = Coin server + Coin đang chờ gửi (để số không đứng yên 30 giây); gửi lỗi mạng thì giữ lại gửi lần sau; khi server chặn bớt, phần bị chặn bỏ (đề xuất 🎨).
- Code nằm trong file riêng `ServerHandlers.RestaurantLegacy.cs` + một dòng `// shortcut: lệnh tạm Coin quán cũ, xoá khi Quán v2 chạy (spec Item 7.6)` để spec Quán gỡ một chỗ.

### 7.7 Lệnh dev (chỉ môi trường không phải production, như `DevAddGem`)

`DevAddCoin(amount)`, `DevGrantItem(itemId, count)` (qua `Grant`, vượt trần vào thư như thật). Nút trong `DevOverlay` thay nút cộng Material.

## 8. Máy (client)

### 8.1 Bản chép và ví

- `ServerStateApplier.Apply` chép Coin, Gem, Items, thư, `PlayerExp`, `CharacterLevels` từ state; `ToUploadJson` bỏ mọi field server (test hiện có `UploadJson_HasNoServerFields` mở rộng).
- `Wallet`: **Coin như Gem**: chỉ đổi khi áp state; `Add`/`TrySpend` với Coin ném `ArgumentException`. `CurrencyType` còn `Coin = 0`, `Gem = 1`; bỏ `Material`, `ExpPotion` (save v2, không cần giữ số).
- Lớp mới `Inventory` (Core, đọc-thôi): `Count(id)`, `All()`, `IngredientsUsed`, `IngredientCap`, `IsFull`, `RewardMails`, sự kiện `Changed`; cập nhật trong `ServerStateApplier`. Đăng ký `ServiceLocator` như `Wallet`.
- `PlayerSave` v2 (`Version = 2`): bỏ `Balances` Coin/Material/thuốc (Gem/Coin lấy từ state), `Fragments`, `PlayerExp`, `CharacterLevels`, `Afk`, `AfkCollected`, `AfkPotionRemainderCoin`; các field còn lại giữ.
- **Reset Save Data (D-005):** `ResetToDefaultsAsync` không đổi luồng (server trước, máy sau); thêm test: sau reset `Inventory` rỗng, Coin = `StartingCoin`, không còn thư, cấp 1. Lớp `Inventory` nghe reset như `Wallet`.

### 8.2 Hiển thị Id lạ

Máy gặp Id Item không có trong `ItemCatalog` (server mới hơn bản game): hiện thẻ tên = Id, icon xám, nhóm "Khác"; không ném lỗi.

### 8.3 Dịch vụ đổi theo server

| Dịch vụ | Đổi |
|---|---|
| `CharacterLevelService` | Nút lên cấp gọi `LevelUpCharacter`; giá = Coin; trần `CharacterLevelCap`; bỏ thuốc |
| `PlayerLevelService` | Cấp suy từ `PlayerExp` của state; thưởng Coin do server cộng (máy chỉ hiện popup Lên cấp từ payload `PlayerLevelsGained`) |
| `StageProgressService` | Đọc payload mới (Coin, Item vào kho, Item vào thư); màn kết quả hiện Item (icon + ×N) và dòng "N vật phẩm vào Hộp quà vì kho đầy" khi có |
| `GiftService`, `GiftFormat` | Dòng quà Item; thư vượt trần (6.3) |
| `FurnitureService.Buy` | Gọi `BuyFurniture`, `Ok` mới thêm món |
| `RestaurantService`, `IconicDirector` | Coin → hàng chờ `ReportRestaurantCoin` (7.6); bỏ 3% thuốc, bỏ thưởng Material/thuốc của khách iconic |
| `AfkService`, popup Thu AFK, `MissionData new_afk` | Bỏ (code vào `old/`, mục 10); nhiệm vụ "Thu AFK lần đầu", "Mua nâng cấp quán đầu tiên" đặt `Locked = true` trong dữ liệu (spec Quán thay) |
| 6 nâng cấp quán (Coin + Material) | Ẩn nút mở bảng nâng cấp; giữ cấp hiện có = 0 với save v2; code vào `old/` ở spec Quán (spec tổng 8) |
| `ResourceBarView` | Bỏ ô Material; còn Coin, Gem, thể lực |

## 9. Màn Kho đồ (theo ảnh mô phỏng đã duyệt)

### 9.1 Lối vào (user chốt)

Icon **Kho đồ** ở cột nút phải màn quán, slot 1 (`RestaurantSceneBuilder.ColumnPos(1)`), thay chỗ nút Thu AFK: `InventoryButton_PH_110x110`. Kho đầy (`Inventory.IsFull`) thì có chấm đỏ `InventoryFullDot_PH_24x24` (đề xuất 🎨). **Bỏ nút Kho đồ trong Menu hub** (`MenuView._inventoryButton`).

### 9.2 Popup

Theo mockup A, B, D: `InventoryPopup_PH_1500x860` nền mờ, tiêu đề "KHO ĐỒ".
- 5 tab `InventoryTab_PH_180x56`: **Tất cả**, **Nguyên liệu** (farm + hiếm), **Nâng cấp** (bản thiết kế + NL thăng cấp), **Mảnh**, **Khác** (vé quét + Id lạ). Mặc định "Tất cả".
- Lưới 6 cột cuộn dọc, thẻ `ItemCard_PH_150x170`: icon `ItemIcon_PH_96x96`, tên, ×N, nhãn nhóm nhỏ (nguyên liệu / quan trọng). Chỉ Item `Count > 0`. Thứ tự: theo nhóm (thứ tự enum) rồi thứ tự trong `ItemCatalog`.
- Bấm thẻ → khung phải `ItemInfo_PH_420x640`: icon lớn `ItemInfoIcon_PH_200x200`, tên, nhóm + "tính/không tính trần kho", mô tả, "Có: ×N", "Nhận từ:" (`SourceKey`). Mặc định chọn thẻ đầu; tab trống thì "Chưa có vật phẩm" và ẩn khung phải.
- Đáy: `CapCounter_PH_420x56` "Nguyên liệu x/trần" (đỏ khi đầy) + dòng "Kho đầy: farm ngừng thu, thưởng mới vào Hộp quà" khi đầy; nút `CloseButton_PH_300x80`.
- Không có nút Bán/Dùng, không sắp xếp, không hiện Coin/Gem (thanh tài nguyên HUD đã có).
- Mở lúc state đổi (vd vừa nhận thư) → vẽ lại theo `Inventory.Changed`.
- Hình tạm: hình có sẵn của Unity, component `Image`, tên `_PH_<w>x<h>`; không sinh hình lúc chạy. Dựng bằng builder (`InventoryPrefabBuilder` viết lại), prefab `Resources/new/InventoryPanel`.

### 9.3 Chữ

Khoá mới `inventory.*` (tiêu đề, 5 tab, nhãn nhóm, "Có", "Nhận từ", "Chưa có vật phẩm", đếm, kho đầy), `mail.overflow.*`, `item.<id>.name/.desc/.source` cho mảnh; đủ `vi` + `en` (bảng Localization hiện có).

## 10. Code cũ vào `old/`

Theo spec tổng 7 và [structure](../../project/structure.md): khi bản mới chạy, chuyển kèm `.meta` vào `old/` cùng tính năng: `AfkService` + popup Thu AFK + test của chúng; panel Kho đồ cũ (`InventoryItemKind`, `InventoryItemView`, `InventoryPanelView` cũ) nếu không dùng lại được; phần thuốc/Material trong UI. Cập nhật mọi đường dẫn hard-code.

**Đề xuất 🎨 cần 👑 xác nhận (luật toàn dự án):** đây là lần đầu code C# vào `old/`. Unity vẫn biên dịch file `.cs` trong `old/`, mà code cũ tham chiếu field đã bỏ (`PlayerSave.Afk`…) sẽ làm hỏng biên dịch. Đề xuất: mỗi `Scripts/old/` có `.asmdef` riêng `BunDauPeo.<Tính năng>.Old` với `defineConstraints: ["BDP_OLD"]` (Unity bỏ qua assembly khi không định nghĩa ký hiệu), test cũ tương tự. 🧭 hỏi 👑 trước Task 8 của kế hoạch; 👑 không đồng ý thì phương án dự phòng là sửa tối thiểu cho code cũ biên dịch được.

## 11. Sơ đồ và đồ thị (luật Graphify + Archify)

- `docs/diagrams/bundaupeo-architecture.html` (Archify): thêm khối Item/Inventory (ItemCatalog → GameData → server `InventoryRules` → state → `ServerStateApplier` → `Inventory`/`Wallet` → Kho đồ), luồng thưởng vượt trần → Hộp quà, lệnh tạm Coin quán cũ (ghi "tạm"); bỏ AFK, Material, thuốc.
- `docs/diagrams/bundaupeo-folder-map.html`: thư mục `Items/` mới, `old/` có code.
- `graphify update .` sau mỗi phiên 🔨 có đổi code.

## 12. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Deploy module trước Bước 0 → state v1 của người cũ bị đọc như v2 | Kế hoạch chặn: deploy chỉ sau khi 👑 báo Bước 0 xong; `Bootstrap` gặp state `Version < 2` thì coi như chưa có state và tạo state v2 game mới, như với người chơi mới (đề xuất 🎨, phòng sót) |
| Mất mạng giữa trận/quán | Như hiện nay: lệnh lỗi thì hộp mạng, gửi lại cùng `RequestId`; Coin quán cũ giữ hàng chờ |
| Khoá `state` lớn | Đo ở kiểm cuối; ngưỡng 64 KB (6.3) |
| Quà Dashboard nhập sai Type | Bỏ qua dòng lạ + log, không làm hỏng cả thư |
| Lệnh tạm quán cũ quên xoá | Một file riêng + `shortcut:`; spec Quán ghi việc gỡ |
| Code vào `old/` không biên dịch | Mục 10 |

## 13. Ước số test

| Loại | Ước | Nội dung chính |
|---|---|---|
| EditMode mới | ~70 | `ItemCatalog`/validate (~10), `InventoryRules` (~14: trần, dư vào thư, không tính trần, Id lạ, trừ, tràn số), state v2 + `Clone` + JSON hai phía (~6), lệnh sửa/mới (~25), applier/`Wallet`/`Inventory`/reset (~8), view Kho đồ + icon quán (~7) |
| EditMode bỏ/chuyển | test AFK, Material, thuốc, panel cũ | Ghi số chính xác ở Task 1 kế hoạch |
| PlayMode mới | ~3 | Mở Kho đồ từ icon quán; nhận thư vượt trần trong Hộp quà; Lên cấp nhân vật bằng Coin |
| dotnet (`ServerModule.Tests`) mới | ~8 | Endpoint mới gọi đúng handler, `GameData.json` có `Items`, chặn bản cũ (protocol 5) |

## 14. Để lại cho spec sau

- Spec Trận: nguyên liệu hiếm, NL thăng cấp, vé quét (Item + nguồn), thưởng ải dùng `Grant`.
- Spec Quán: nguyên liệu farm, món, bản thiết kế; số `IngredientCap` thật; lệnh thu farm (dừng ở trần), nấu, bán; gỡ `ReportRestaurantCoin`; kho nội thất có gộp Inventory không; `StartingItems`.
- Spec Thăng cấp: số Coin mỗi cấp, mốc 20→30.
- Spec Shop: mua bằng Coin/Gem qua server (nội thất đã có `BuyFurniture`).

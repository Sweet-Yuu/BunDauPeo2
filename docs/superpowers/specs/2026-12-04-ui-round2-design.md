# Spec: sửa UI đợt 2 (HUD quán, Kho, zoom, danh sách nhân vật, chấm đỏ, Gacha Total)

> **Đọc khi:** làm 7 ý kiến user nêu sau khi thử APK có đợt sửa [staff-removal-alerts-list-gacha](2026-12-04-staff-removal-alerts-list-gacha-design.md) (2026-12-04). **Cập nhật khi:** user duyệt mô phỏng hoặc đổi luật.
> Mô phỏng (user duyệt 2026-12-04, giữ nút `+`): [2026-12-04-ui-round2-mockup.html](2026-12-04-ui-round2-mockup.html). Kế hoạch: [plans/2026-12-04-ui-round2.md](../plans/2026-12-04-ui-round2.md).
> Đã chốt bằng lời user (2026-12-04): 7 ý kiến bên dưới, cộng 3 câu trả lời: Gacha Total **Huỷ trái / Quay tiếp phải**; thanh chất lượng xoá cả dòng chữ, chỉ còn sao và **nằm dưới thanh Lv**; chấm đỏ nâng sao ở **thẻ và tab nav**. **User duyệt mô phỏng và các số (zoom 3,3, Home −2,5, zoom-out ×1,2, lưới 4×3 cao 230, icon + số) ngày 2026-12-04, chỉ chỉnh một điểm: GIỮ nút `+` ở ô tài nguyên.** Mọi "đề xuất" dưới đây đã thành luật chốt.

Không đổi hướng so với [vision](../../vision/vision.md). Đợt này chỉ đổi giao diện và một cỡ camera; không đổi luật chơi, save, server.

## Ý kiến của user (nguyên văn tóm tắt)

1. Nút mắt ẩn HUD đặt phía **trên-phải**, cạnh nút Alerts (hôm nay ở góc dưới-trái).
2. Kho của chế độ Xây dựng: **không** hiện vật phẩm chưa có.
3. Quán vẫn trông nhỏ: tăng scale chung.
4. Danh sách nhân vật: mỗi hàng đúng 4 icon, icon kéo rộng ngang cho lấp hàng.
5. HUD quán: thanh level người chơi cạnh avatar; Coin, Gem… hiện **icon + số lượng**; thanh chất lượng nhà hàng ở dưới hiện bằng **sao**, bỏ phần phục vụ và bỏ về.
6. Chấm đỏ chỉ khi có nhân vật **cần nâng sao**; nâng level không hiện đỏ.
7. Gacha Total: đổi vị trí hai nút Pull again / Cancel.
8. (user thêm 2026-12-04) Game tự ẩn thanh trạng thái và thanh vuốt thông báo của điện thoại (giờ, pin, sóng): toàn màn immersive trên Android.

Ảnh chụp thật của user (Xiaomi, APK `981e418`, ngoài repo: `side-session-notes/…/user-phone-restaurant-981e418.jpg`) xác nhận: (a) thanh trạng thái đen ~9% chiều cao vẫn hiện trên cùng; (b) sàn quán nhỏ, chỉ chiếm ~60% bề ngang màn; (c) thanh chất lượng đúng như bản mô tả ("Phục vụ 46 · Bỏ về 1 · Chất lượng 55/100", "Bỏ về" = số khách bỏ về); (d) vùng game đo được 1908×~784 (tỉ lệ ~2,43) vì thanh trạng thái ăn chiều cao, **rộng hơn 20:9**.
## Việc 1. HUD quán (ý 1 + ý 5)

Hiện tại: avatar (trái trên), `ResourceBar_PH_1120x76` 4 ô chữ ở (180,−20), `InfoBar` 800×68 ở (180,−108) chứa 5 sao, cảnh báo, thu nhập, và bộ đếm "Phục vụ N · Bỏ về M · Chất lượng X/100"; nút mắt `HudToggleButton_PH_90x90` ở dưới-trái; Alerts `NotifyBtn_PH_110x100` ở trên-phải (cạnh phải 20 px).

### 1a. Bố cục mới (canvas tham chiếu 1920×1080, neo như hiện có)
| Phần | Vị trí / kích thước | Ghi chú |
|---|---|---|
| Avatar | giữ nguyên | |
| Thanh Lv | `PlayerLevelBar_PH_260x76` ở (180,−20) | dùng lại `PlayerLevelBarView` (đã có ở màn Nhân vật: chữ `Lv N`, chữ `EXP a/b`, nền fill). Chữ co theo ô (`FitText`) |
| Tài nguyên | 4 ô **icon + số + nút `+`**, mỗi ô **175 rộng** × 76 cao, bắt đầu x=460 (ra x=1160) | Thể lực, Coin, Vật liệu, Gem (Vật liệu không có `+` như cũ). Ô = icon tạm 36×36 + số (co chữ) + `ResPlus_PH_44x44` (nhỏ từ 56); Thể lực giữ dòng nhỏ "+1 sau m:ss" dưới số. Mất nhãn chữ "Coin", "Gem"… ; thay bằng icon |
| Thanh chất lượng | `InfoBar` **460×68 ở (180,−108)** (ngay dưới thanh Lv) | còn **5 sao + cảnh báo + chữ thu nhập**; **xoá `CounterText`** (không còn Phục vụ / Bỏ về / Chất lượng X/100). Bấm thanh vẫn mở `QualityPopup` (popup vẫn giữ các số đó) |
| Nút mắt | `HudToggleButton_PH_90x90` neo **trên-phải**, x = −(ColumnEdge + Alerts.x + ColumnGap) = **−150**, y = −20, ngay **trái Alerts** | vẫn ngoài `roots` bị ẩn; mờ 60% khi HUD ẩn; tắt khi Xây dựng/popup (luật 1e cũ giữ) |
| Cột phải | Alerts, Build, Thu AFK như cũ | không đổi |
| Thông báo AFK, thẻ mưa | giữ y như hôm nay (−186, −252) | thanh chất lượng không đổi chiều cao nên không dịch |

Quyết định nhỏ (🔨 làm theo, user không phản đối khi duyệt mô phỏng thì thành luật):
- **Icon tạm** (hình có sẵn của Unity, thay được qua Inspector, đặt tên có `_PH`): Thể lực `ResIcon_Stamina_PH_36x36` (tròn, xanh lá), Coin `ResIcon_Coin_PH_36x36` (tròn, vàng), Vật liệu `ResIcon_Material_PH_36x36` (vuông, nâu), Gem `ResIcon_Gem_PH_36x36` (vuông xoay 45° hoặc tam giác, xanh dương).
- **Nút "+" GIỮ** (user duyệt 2026-12-04, giữ nút `+`): chạm `+` để mua như cũ, không đổi hành vi; chỉ thu nhỏ 56 → 44 và thanh Lv co 300 → 260 để ô đủ chỗ. Chạm vào icon/số không làm gì.
- Thanh tài nguyên là component dùng chung cho các tab hub (bố cục Lobby neo trái cạnh avatar; `ResourceBarView` đổi bố cục theo tab): icon + số áp **cho mọi bố cục** để nhất quán; vị trí các tab khác giữ nguyên, chỉ ô co lại. 🔨 chụp lại các tab Nhân vật, Gacha, Chiến đấu để chắc không vỡ.
- Số lớn (≥ 1.000.000) co chữ (`FitText`); không tràn ô ở 4 tỉ lệ.

### 1b. Tiêu chí nghiệm thu
1. Test `RectTransform` ở 4 tỉ lệ (16:10, 16:9, 20:9, 4:3): các nhóm **Avatar, Lv, Tài nguyên, Thanh chất lượng, Mắt, Alerts, Build, AFK** đôi một không chồng; nút mắt nằm trong vùng an toàn; **khoảng hở giữa ô tài nguyên cuối và nút mắt ≥ 20 px ở 4:3** (đề xuất cho 40 px; ở 16:9 là 520 px).
2. `CounterText` không còn trong scene; `RestaurantHud` không còn ghi "Phục vụ/Bỏ về/Chất lượng X/100" lên HUD; `QualityPopup` vẫn hiện các số đó (test cũ giữ).
3. Thanh Lv đổi đúng khi lên cấp (cùng test `PlayerLevelBarView`); sao hiện đúng số (test `RestaurantHud` sao cũ giữ).
4. Mắt: bấm ẩn → mọi `roots` HUD tắt (nay thêm thanh Lv); bấm lại hiện đủ; các điều kiện 1e cũ (tắt khi Xây dựng, "!" vẫn bấm được, không lưu) vẫn đạt.
5. Ô tài nguyên: icon đúng loại, số đúng, nút `+` (Thể lực, Coin, Gem) làm đúng việc cũ; chữ không tràn khi số ≥ 1.000.000 (co chữ, không đè `+`).
6. Ảnh chụp thật 4 tỉ lệ, không chồng.

### 1c. Chỗ đụng
`Editor/RestaurantSceneBuilder.cs` (`BuildHud`, `BuildHudToggle`, `roots`), `Editor/NavBarBuilder.cs` (`BuildResourceBar`), `UI/Scripts/ResourceBarView.cs`, `UI/Scripts/PlayerLevelBarView.cs` (nếu cần gắn lên quán), `UI/Scripts/RestaurantHud.cs` (bỏ ghi bộ đếm), `UI/Scripts/PlayerLevelBarView` + `Text/UiText.*` (khoá không dùng), `Tests/LobbySceneTests.cs`, `PlaceControllerTests.cs`, `RestaurantSceneTests.cs`, `ResourceBarViewTests` (nếu có), `PlayMode/SmokeLoopTests.cs`.

## Việc 2. Kho: chỉ món đã có (ý 2)

- **Hôm nay:** `FurniturePopupBase.Refresh` dùng chung cho Cửa hàng và Kho, nạp `FurnitureViewText.DecorItems(catalog)` = **mọi** món trang trí, nên Kho liệt kê cả món chưa mua (số 0, nút Đặt xám).
- **Mới:** Kho (`FurnitureStoragePanel`) chỉ giữ món có `Furniture.OwnedCount(id) > 0` (kể cả món đã đặt hết: số kho ×0, nút Đặt xám). Không đổi Cửa hàng. Lọc trong hàm thuần `FurnitureViewText.StorageItems(catalog, ownedCount)` để test. Danh sách rỗng thì hiện dòng "Kho trống, mua ở Cửa hàng" (khoá `UiText` vi + en) và toàn bộ thẻ tắt.
- **Tiêu chí:** (1) test hàm thuần: không sở hữu → rỗng; sở hữu một món → chỉ món đó; đã đặt hết → vẫn hiện; thứ tự giữ theo catalog; (2) test `RestaurantSceneTests`: mở Kho khi chưa có món → dòng trống hiện, không thẻ nào bật; (3) Cửa hàng vẫn đủ món; (4) bấm Đặt từ Kho vẫn hoạt động.
- **Chỗ đụng:** `UI/Scripts/FurniturePopupBase.cs` (cho lớp con quyết định nguồn Items), `FurnitureStoragePanel.cs`, `FurnitureViewText.cs`, `Text/UiText.Furniture.cs`, `Editor/RestaurantSceneBuilder.cs` (dòng trống trong hộp Kho), `Tests/FurnitureViewTextTests.cs` (hoặc test hiện có), `RestaurantSceneTests.cs`.

## Việc 3. Zoom quán (ý 3)

- **Số liệu hiện có:** `RestaurantConfig._cameraSize = 3.9` (asset `Restaurant/Data/RestaurantConfig.asset`; builder cũng có hằng `CameraSize = 3.9`), `Home = (0, −2.1)`, `PanLimit = 3`. `RestaurantCamera.ClampZoom` kẹp trong `[mặc định × 0,5 ; mặc định]`, tức mặc định đang là mức **thu nhỏ tối đa**. Sàn 10×10 là thoi **10 rộng × 5 cao** (`GridMath`). Ở 4:3, cỡ 3,9 cho thấy 10,4 đơn vị bề ngang, vừa đúng sàn; ở 16:9 thấy 13,9 nên sàn chỉ chiếm 72% bề ngang, đây là chỗ user thấy "nhỏ".
- **Chốt (user duyệt ảnh B 2026-12-04):**
  - Cỡ camera mặc định = `max(3,3 ; 5,2 ÷ tỉ lệ)` tính lúc vào màn (và khi xoay/đổi tỉ lệ): 4:3 = 3,9 (không đổi, sàn đã kín bề ngang), 16:10 = 3,3, 16:9 và 20:9 = 3,3. Tức vật to hơn **18%** ở các màn rộng; sàn 16:9 từ 1385 px lên 1636 px bề ngang.
  - `Home` = **(0, −2,5)** (giữa sàn) thay vì (0, −2,1): ở cỡ 3,3 đỉnh dưới của sàn còn nằm trên thanh nav (y = 949 < 960); với (0, −2,1) nó sẽ chui sau nav. Đổi lại tường sau bị cắt ở khung mặc định; kéo ngón (pan tới 3) vẫn thấy.
  - Giới hạn zoom: zoom-in vẫn `mặc định × 0,5`; **zoom-out cho phép tới `mặc định × 1,2`** (≈ cỡ cũ), để người chơi vẫn xem được cả quán.
  - Hai hằng `3,3` và `5,2` đưa vào `RestaurantConfig` (`MinCameraSize`, `FloorFitWidth`) thay vì giữ trong code, đổi bằng Inspector. `_cameraSize` cũ bỏ hoặc đổi nghĩa (🔨 chọn cách ít đụng và ghi vào báo cáo; asset đổi qua Unity).
- **Tiêu chí:** (1) test hàm thuần `RestaurantCamera.DefaultSize(aspect, config)` cho 4 tỉ lệ ra 3,9 / 3,3 / 3,3 / 3,3; (2) `ClampZoom` test: dưới `×0,5` kẹp lên, trên `×1,2` kẹp xuống, khoảng giữa giữ; (3) ở 4 tỉ lệ khung mặc định: đỉnh dưới sàn nằm trên nav, mọi góc sàn trong màn trừ đỉnh trên (kiểm bằng toạ độ màn từ `Camera.WorldToScreenPoint`); (4) tay thật: chụm tay vẫn zoom, kéo vẫn pan, đặt nội thất vẫn đúng ô (toạ độ thế giới không đổi); (5) ảnh chụp 4 tỉ lệ trước/sau gửi user.
- **Chỗ đụng:** `UI/Scripts/RestaurantCamera.cs`, `Restaurant/Scripts/RestaurantConfig.cs` (+ asset), `Editor/RestaurantSceneBuilder.cs` (`CameraSize`), `Tests/PlaceControllerTests.cs`, `RestaurantSceneTests.cs`, `Tests/PlayMode/SmokeLoopTests.cs` (nếu chốt cỡ camera).

## Việc 4. Danh sách nhân vật: 4 icon một hàng (ý 4)

- **Hôm nay:** `CharactersSceneBuilder`: 12 thẻ cố định 280×300, 6 cột, khoảng 24/20, mỗi hàng đặt toạ độ tay (không lấp hết hàng ở mọi tỉ lệ).
- **Mới:** lưới **4 cột × 3 hàng** (vẫn 12 ô), mỗi thẻ **rộng = (rộng vùng chứa − 3 × 24) ÷ 4** (442 px ở vùng 1840, 322 px ở 4:3), **cao 230**, khoảng 24 ngang / 14 dọc, nên mọi hàng luôn kín và đúng 4 thẻ. Dùng `GridLayoutGroup` có `constraint = FixedColumnCount (4)` hoặc neo tương đối; không dựa vào số tay. Bố cục bên trong thẻ giữ: viền độ hiếm, chữ đáy trên dải `LabelBar_PH`, chấm đỏ góc.
- **Quá 12 nhân vật?** Hôm nay catalog có 6 nhân vật và danh sách đã giới hạn 12 ô; **không đổi giới hạn này** (không có cuộn/trang trong đợt này). Việc cuộn/trang khi catalog > 12 ghi vào [ideas](../../design/ideas.md) "Để sau".
- **Tiêu chí:** (1) test dựng scene ở 4 tỉ lệ: ô thứ 0..3 cùng một hàng (cùng y), ô 4 xuống hàng dưới, hàng đầy: ô cuối chạm mép phải vùng chứa (sai số 1 px); (2) không thẻ nào ra ngoài `CharactersListFrame` và hàng 3 không chui sau thanh nav; (3) chữ thẻ không tràn; (4) chọn thẻ, chấm đỏ, lọc, sắp xếp vẫn chạy như cũ (test hiện có xanh); (5) ảnh chụp 4 tỉ lệ.
- **Chỗ đụng:** `Editor/CharactersSceneBuilder.cs` (`Columns`, `cardW/H`, vị trí), `UI/Scripts/CharacterCardView.cs` (chỉ nếu chữ phụ thuộc rộng), `Tests/LobbyPagesTests.cs`/`LobbySceneTests.cs`.

## Việc 5. Chấm đỏ chỉ nâng sao (ý 6)

Đảo một phần Việc 2 của đợt trước: "nâng cấp được" = đủ mảnh nâng sao **hoặc** nâng level; nay chỉ **đủ mảnh nâng sao** (`CanStarUp`).

- **Chấm trên thẻ:** `CharacterCardView._upgradeDot` theo `row.CanStarUp`; `CanLevelUp` vẫn tính (dùng cho nút Nâng level) nhưng **không** đưa chấm.
- **Chấm trên tab Nhân vật (thanh nav):** hiện khi **có ít nhất một nhân vật sở hữu có `CanStarUp`** (user chốt 2026-12-04). Nút tab có chấm tạm `TabDot_PH_22x22` góc trên-phải (🔨 kiểm `HubNav` đã có cơ chế chấm cho tab chưa, như `Alerts`; chưa có thì thêm nhỏ nhất). Cập nhật khi nhận mảnh, nâng sao, hoặc đổi tab; không allocation trong `Update` (L-044).
- **Lọc/sắp xếp:** khoá "Nâng cấp được" (`CharacterSortKey.Upgradable`, ô "Chỉ nâng cấp được") **đổi nghĩa thành "Nâng sao được"** (cùng điều kiện với chấm) và đổi nhãn vi + en; **không đổi giá trị enum** trong `CharacterListPrefs` (save cũ vẫn đọc được). `CharacterListRow.CanUpgrade` bỏ hoặc đổi thành `CanStarUp` (🔨 chọn cách ít sửa; test đổi theo).
- **Tiêu chí:** (1) `CharacterListRowsTests`: nhân vật đủ mảnh → chấm; đủ thuốc nhưng không đủ mảnh → **không** chấm; tối đa sao → không chấm; sắp xếp/lọc "Nâng sao được" theo `CanStarUp`; (2) test `HubNav`/`LobbySceneTests`: tab Nhân vật có chấm khi có ≥1 nhân vật nâng sao được, hết thì tắt; (3) `SaveCompatibilityTests` không đổi (enum giữ); (4) nhãn `UiTextTests` vi + en khớp.
- **Chỗ đụng:** `UI/Scripts/CharacterListRows.cs`, `CharacterCardView.cs`, `CharactersView.cs`, `CharactersViewText.cs`, `HubNav.cs`/`HubNavState.cs`, `Editor/CharactersSceneBuilder.cs` (`FilterChip`), `Editor/NavBarBuilder.cs` (chấm tab), `Text/UiText.*`, `Tests/CharacterListRowsTests.cs`, `HubNavTests.cs`, `LobbySceneTests.cs`.
- **Cập nhật docs theo:** game-design mục "Danh sách nhân vật" (đã sửa ở đợt này, xem dưới).

## Việc 6. Gacha Total: Huỷ trái, Quay tiếp phải (ý 7)

- **Phát hiện:** luật user chốt 2026-12-03 ở [game-design](../../design/game-design.md) mục Quay tiếp ghi sẵn "Cancel (**trái**) và Pull again (**phải**)", nhưng `GachaSceneBuilder` đặt `TotalCancelButton` ở x = **+250** (phải) và `TotalPullAgainButton` ở x = **−250** (trái) quanh `BottomCenter`: **code ngược luật** (đã ghi lesson L-056). User xác nhận lại 2026-12-04: **Huỷ TRÁI, Quay tiếp PHẢI**.
- **Mới:** `TotalCancelButton` x = −250, `TotalPullAgainButton` x = +250 (cùng hàng đáy, cùng cỡ 420×`TotalButtonHeight`, cách đáy `TotalButtonMargin`). Không đổi gì khác (khung co, dòng thiếu Gem, tiêu chí tràn của đợt trước giữ).
- **Tiêu chí:** test `GachaSceneTests` (4 tỉ lệ): `Cancel.rect.center.x < PullAgain.rect.center.x` (theo toạ độ thế giới/màn), hai nút không chồng và trong vùng an toàn; bấm mỗi nút vẫn đúng việc (Cancel về trang roll, Pull again quay lại cùng số lượt kèm giá).
- **Chỗ đụng:** `Editor/GachaSceneBuilder.cs` (dòng 150–152), `Tests/GachaSceneTests.cs`.

## Việc 7. Toàn màn immersive trên Android (ý 8)

- **Hiện trạng:** `ProjectSettings` đã có `androidStartInFullscreen: 1` nhưng ảnh máy thật vẫn hiện thanh trạng thái (giờ, pin, sóng). `ProjectSetup.ApplyAndroidSafeArea` cố ý đặt `renderOutsideSafeArea = false` để **không vẽ vào vùng tai thỏ** (Xiaomi): **giữ nguyên**, không bật lại.
- **Mới:** ẩn thanh trạng thái và thanh điều hướng hệ thống kiểu **immersive sticky**: vuốt từ mép mới hiện tạm rồi tự ẩn lại. Áp lúc mở app, khi app lấy lại focus (`OnApplicationFocus`) và sau khi đóng bàn phím/popup hệ thống. 🔨 tra nguyên nhân vì sao `androidStartInFullscreen` không đủ (Unity 6: `Screen.fullScreen`/`Screen.fullScreenMode`, hoặc `WindowInsetsController` qua `AndroidJavaObject` nếu cần; **tra `unity_docs`/docs, không đoán API**) và chọn cách ít code nhất, ghi vào báo cáo.
- **Hệ quả bố cục:** vùng game cao thêm ~9%, tỉ lệ thật quay về ~20:9 (2,22) thay vì ~2,43; canvas và camera đã co theo `Screen` nên không cần đổi số, nhưng **tai thỏ và vùng an toàn vẫn không được che HUD**: bố cục HUD (việc 1) phải đạt không-chồng ở cả hai tỉ lệ 2,22 và 2,43 (thêm tỉ lệ **21,9:9 ≈ 2,43** vào bộ ảnh chụp/test của phiên 1 nếu rẻ; tối thiểu kiểm bằng tay trên máy).
- **Tiêu chí nghiệm thu:** (1) **thử trên máy thật** (Editor không thử được): thanh trạng thái ẩn lúc mở app, sau khi tắt/mở lại màn hình, sau khi quay lại từ app khác, sau thông báo kéo xuống; vuốt từ mép hiện tạm rồi ẩn lại; (2) tai thỏ không che HUD hay nút nào, không có dải đen mới ở cạnh tai thỏ; (3) bản Editor/test không vỡ (đổi chỉ chạy khi `UNITY_ANDROID && !UNITY_EDITOR`); (4) ảnh chụp trên máy user (Xiaomi) gửi 🧭 làm bằng chứng.
- **Chỗ đụng:** `ProjectSettings/ProjectSettings.asset` (qua Unity/`ProjectSetup`, không sửa tay), `Boot/Scripts/GameBootstrap.cs` hoặc một component nhỏ `ImmersiveMode.cs` (Boot), `Editor/ProjectSetup.cs` (nếu đổi qua code), test thuần nếu có logic. Cần build APK để thử (xin khoá + build theo `unity-workflow.md`).

## Chỗ tạm (_PH)
`ResIcon_Stamina_PH_36x36`, `ResIcon_Coin_PH_36x36`, `ResIcon_Material_PH_36x36`, `ResIcon_Gem_PH_36x36` (hình tròn/vuông/tam giác có sẵn của Unity), `PlayerLevelBar_PH_260x76` (đã có tên tương tự ở màn Nhân vật, cỡ khác), `HudToggleButton_PH_90x90` (giữ, đổi chỗ), `TabDot_PH_22x22`. Không sinh hình lúc chạy; tất cả là object trong scene thay được qua Inspector.

## Câu hỏi đã trả lời (user duyệt 2026-12-04)
1. Con số zoom: mặc định 3,3 / sàn 5,2 / Home y −2,5 / zoom-out tối đa × 1,2 (ảnh B). Muốn **to hơn nữa** thì giảm 3,3 (hệ quả: đỉnh dưới sàn chui sau nav ở mặc định, phải kéo).
2. ~~Bỏ nút `+`~~ → **user duyệt 2026-12-04: giữ nút `+`** (đã áp vào bảng Việc 1).
3. Icon + số áp cho **thanh tài nguyên ở mọi tab**, không chỉ màn quán.

## Rủi ro
- Cả 6 việc đụng chung `Restaurant.unity`/`Characters`/`Gacha` qua builder và `UiText`; làm **tuần tự**, khoá Unity, `use_worktree: false`.
- Việc 1 chạm component dùng chung (`ResourceBarView`): dễ vỡ các tab khác; bắt buộc ảnh chụp lại 4 tab ở 4 tỉ lệ.
- Việc 7 chỉ kiểm được trên máy thật; nếu cách đầu không ẩn được trên Xiaomi thì thử cách `WindowInsetsController`, không làm tới lần thứ ba mà không báo 🧭.
- Việc 3 đổi cỡ camera mặc định: test cũ đã dựa 3,9 (`PlaceControllerTests`, `SmokeLoopTests`) phải đổi theo, không nới sai số.

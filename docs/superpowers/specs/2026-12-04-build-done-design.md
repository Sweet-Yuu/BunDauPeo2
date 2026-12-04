# Xây dựng: Xong của món và Xong của thanh Build (NHÁP, chờ user duyệt)

> **Đọc khi:** làm nút Xong trong chế độ Xây dựng. **Cập nhật khi:** user duyệt hoặc đổi.
> Ảnh mô phỏng: [2026-12-04-build-done-mockup.html](2026-12-04-build-done-mockup.html) (4 tỉ lệ; **chưa duyệt**). Kế hoạch: [plans/2026-12-04-build-done.md](../plans/2026-12-04-build-done.md).
> Luật cũ chưa đổi trong `game-design.md`/`screen-flow.md` cho tới khi user duyệt; chỉ có dòng trỏ về spec này.

> **Cập nhật 2026-12-05:** hàng dưới sẽ chỉ còn Cửa hàng · Kho · Xong (Xếp nhân vật và Nâng cấp chuyển vào nút Menu quán), xem [spec Menu quán](2026-12-05-restaurant-menu-floor-design.md). Các bảng dưới giữ "Cửa hàng · Kho · Nâng cấp · Xong" là hiện trạng; làm theo kế hoạch 2026-12-05 (Task 4).

Lời user (2026-12-04): "phần xong ở trong build thì hãy để cả ở đồ vật nội thất nữa, xong của build sẽ là chốt cuối để thoát build".

## 1. Hiện trạng (đúng như code)

- Ba nút nổi `PlaceControls_PH` (Xoay, Cất kho, Xong) neo trên món đang chọn ([PlaceController.cs](../../../Assets/_Project/UI/Scripts/PlaceController.cs)). **Xong nổi và `PlaceDoneButton` ở hàng dưới cùng gọi một hàm `Exit()`** → bấm Xong ở món cũng thoát cả chế độ Xây dựng.
- Không có bước xác nhận từng món: kéo thả, chạm ô trống, Xoay, Cất đều gọi `FurnitureService.Move/Rotate/Store` và **lưu ngay** (`_persist()`); chỗ không hợp lệ (ô đỏ) thì không đổi gì. Thoát chế độ không lưu thêm gì.
- Chưa chọn món thì không có thanh nổi; chỉ có hàng dưới (Cửa hàng, Kho, Nâng cấp, Xong).
- Vậy lời user lệch hiện trạng ở một điểm: **hai nút Xong đang làm cùng một việc (thoát)**; user muốn tách: Xong ở món = xong món này, Xong ở hàng dưới = thoát.

## 2. Cách hiểu và phương án

**A (đề xuất).** Xong nổi = *bỏ chọn món* (thanh nổi và ô vàng biến mất, vẫn ở chế độ Xây dựng, chọn món khác tiếp). Không đổi dữ liệu vì mọi thao tác đã lưu ngay. Xong hàng dưới = thoát chế độ Xây dựng (nếu đang chọn món thì bỏ chọn rồi thoát; dữ liệu đã lưu sẵn). Ít code nhất, không đụng `FurnitureService`.

**B.** Món chỉ *nháp* tới khi bấm Xong nổi (kéo/xoay thử được); thêm nút **Huỷ** (hoàn về chỗ cũ), Xong hàng dưới tự chốt món đang nháp rồi thoát. Cần trạng thái nháp trong `PlaceMode`, sửa luồng lưu, thêm nút và test; làm lại phần `Move/Rotate` đã chạy ổn.

**Câu hỏi cho user (một câu):** Xong ở món chỉ cần là "xong món này, bỏ chọn" (A, mọi thay đổi vẫn lưu ngay như bây giờ), hay muốn kéo thử rồi Xong mới lưu và có nút Huỷ (B)?

Phần dưới viết theo **A**; B chỉ thêm nút Huỷ + trạng thái nháp, sẽ viết lại nếu user chọn.

## 3. Hành vi (A)

| Tình huống | Thanh nổi cạnh món | Hàng dưới |
|---|---|---|
| Chưa chọn món | ẩn | Cửa hàng · Kho · Nâng cấp · **Xong** |
| Chọn một món | hiện: **Xoay · Cất kho · Xong** | giữ nguyên |
| Bấm **Xong nổi** | ẩn, bỏ chọn, ở lại Xây dựng | giữ nguyên |
| Bấm **Xong hàng dưới** | (nếu có thì ẩn) | thoát Xây dựng: hiện lại HUD, người, khách; lưu một lần cho chắc |
| Món khoá chức năng (bàn, bếp, thu ngân) | Xoay · Xong (không Cất kho, như cũ) | giữ nguyên |

- Xong nổi không bao giờ thoát chế độ; Xong hàng dưới luôn thoát. Lấy nhãn: nổi **"Xong"** (khoá `furniture.done`), hàng dưới **"Xong"** như cũ; ảnh mô phỏng đánh dấu hai nút bằng màu khác để phân biệt (nổi: xanh lá nhạt tròn; hàng dưới: xanh lá đậm chữ nhật).
- Chạm ô trống khi đang chọn vẫn chuyển món tới đó (hành vi cũ); chạm món khác vẫn đổi chọn.
- Thanh nổi nằm trên món (cách 0,45 đơn vị như cũ). Nếu đỉnh thanh chạm HUD trên (y < 176 px của canvas 1080) thì lật xuống **dưới** món. Không đè lên hàng dưới (y > 850): lật lên.
- Nút nổi 120×90 canvas, cách nhau 12, chữ + icon; ba nút rộng 384.
- Không đụng kinh tế, save, `FurnitureService`.

## 4. Chỗ đụng

| File | Việc |
|---|---|
| `PlaceMode.cs` | thêm `Deselect()` công khai (đã có private); `Exit()` giữ |
| `PlaceController.cs` | `_doneButton` (nổi) → `_mode.Deselect()`; thêm `_exitButton` (hàng dưới) → `Exit()`; lật thanh nổi khi chạm HUD/hàng dưới |
| `RestaurantSceneBuilder.cs` (~900) | tách tham chiếu: `PlaceFloatDoneButton_PH_120x90` trong `PlaceControls_PH`, `PlaceDoneButton` ở hàng dưới như cũ |
| `FurnitureUiRig.cs`, `PlaceControllerTests.cs` | cập nhật rig và test |
| `docs/design/screen-flow.md` (dòng "Hàng nút Xây dựng", "Chế độ đặt nội thất"), `game-design.md` (mục Nội thất) | sửa sau khi user duyệt |

## 5. Test

- Chọn món → Xong nổi: `_mode.Active` vẫn true, `HasSelection` false, layout không đổi, thanh nổi ẩn.
- Chọn món → Xong hàng dưới: `Active` false, `HasSelection` false, HUD/người/khách trở lại, sự cố hết bị chặn.
- Không chọn món → Xong hàng dưới: thoát.
- Test cũ "Store keeps place mode, Done leaves it" (`PlaceControllerTests.cs:490`) đổi sang Xong hàng dưới.
- Ảnh chụp 4 tỉ lệ (16:9, 16:10, 4:3, 20:9): thanh nổi trong khung, không đè HUD/hàng dưới.

## 6. Hình tạm

| Chỗ | Tên | Cỡ |
|---|---|---|
| Xong nổi | `PlaceFloatDoneButton_PH_120x90` | 120×90, `Image` vuông có sẵn |
| Xoay, Cất kho nổi | giữ tên cũ trong `PlaceControls_PH` | đổi cỡ về 120×90 nếu lệch |

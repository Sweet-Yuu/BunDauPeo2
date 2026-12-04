# Kế hoạch: nháp + Xong/Huỷ ở món, Xong ở thanh Build (phương án B)

> **Đọc khi:** nhận việc này (user đã duyệt ảnh mô phỏng 2026-12-05). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-04-build-done-design.md](../specs/2026-12-04-build-done-design.md). User chốt phương án B 2026-12-05.
> **Đứng SAU** [plans/2026-12-05-restaurant-menu-floor.md](2026-12-05-restaurant-menu-floor.md) (Task 1–3 xong: gỡ giữ nội thất, sàn liền, Menu + hàng Build 3 ô); đó là Task 4 của kế hoạch ấy. Không chạy song song vì cùng chạm `Restaurant.unity` và `PlaceController`.

## Trước khi bắt đầu
- Xin 👑 CEO khoá Unity (`use_worktree: false`, đường dẫn tuyệt đối). Không commit; báo 📋 và 🧭 khi xong.
- Lesson: `Grep "#ui" docs/lessons/lesson.md -A 4`, `#scene-prefab`, `#physics`; dựng lại scene bằng `RestaurantSceneBuilder` trước khi chạy test.
- Một phiên 🔨, 3 task tuần tự (cùng chạm `PlaceController`/`PlaceMode`).

## Task 1. Nháp trong PlaceMode (code + test, chưa đụng scene)
- [ ] Test đỏ theo spec §4: chạm món khác khi đang chọn không đổi chọn, nháp chèn, `Confirm` khoá khi sai, `Confirm` lưu một lần, `Cancel` hoàn nguyên, Xoay/Cất kho/kéo/chạm chính món/chạm ngoài sàn, `Exit` với nháp hợp lệ (lưu rồi thoát) và nháp đỏ (chặn, vẫn `Active`).
- [ ] `PlaceMode`: thêm nháp (`DraftCell/DraftRotation/DraftValid`), `Confirm`, `Cancel`; `Tap`, `EndDrag`, `Rotate` chỉ đổi nháp; `Exit` xử lý nháp; `Store` giữ nguyên (lưu ngay). Sửa test cũ ở `PlaceControllerTests.cs` (Store/Done, chạm món khác).

## Task 2. PlaceController: nút, bay, lật thanh
- [ ] `PlaceController`: nút nổi Huỷ/Xong → `Cancel/Confirm`, Xong `interactable` theo `DraftValid`; nút hàng dưới → `Exit`, xám khoá khi nháp đỏ; `FurnitureUiRig` thêm hai nút mới.
- [ ] `SyncWorld`: vẽ món ở ô nháp và trượt ~0,15 giây (transform có sẵn, không sinh hình); Huỷ trượt về; thanh nổi bám ô nháp, lật khi chạm HUD/hàng dưới.

## Task 3. Scene + ảnh chụp + docs
- [ ] `RestaurantSceneBuilder`: `PlaceCancelButton_PH_120x90`, `PlaceFloatDoneButton_PH_120x90` trong `PlaceControls_PH`; dựng lại scene.
- [ ] Chụp 4 tỉ lệ (chọn món, nháp hợp lệ, nháp chèn Xong xám, chưa chọn) so với ảnh mô phỏng; báo chỗ lệch.
- [ ] Sửa `docs/design/screen-flow.md` (Hàng nút Xây dựng, Chế độ đặt nội thất) và `game-design.md` (mục Nội thất) cho khớp; thêm lesson nếu sai.

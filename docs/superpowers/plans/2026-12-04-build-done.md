# Kế hoạch: Xong ở món và Xong ở thanh Build

> **Đọc khi:** nhận việc này (chỉ sau khi user duyệt ảnh mô phỏng và chọn phương án A hay B). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-04-build-done-design.md](../specs/2026-12-04-build-done-design.md). Kế hoạch viết theo phương án **A**.

## Trước khi bắt đầu
- Xin 👑 CEO khoá Unity (`use_worktree: false`, đường dẫn tuyệt đối). Không commit; báo 📋 và 🧭 khi xong.
- Lesson: `Grep "#ui" docs/lessons/lesson.md -A 4`, `#scene-prefab`; dựng lại scene bằng `RestaurantSceneBuilder` trước khi chạy test.
- Một phiên 🔨, 3 task, tuần tự (cùng chạm `PlaceController`).

## Task 1. Tách hai nút Xong (code + test)
- [ ] Test đỏ: chọn món → Xong nổi: `Active` true, `HasSelection` false, layout nguyên; chọn món → Xong hàng dưới: `Active` false, HUD/người/khách trở lại, sự cố hết chặn; không chọn → Xong hàng dưới vẫn thoát.
- [ ] `PlaceMode`: `Deselect()` công khai.
- [ ] `PlaceController`: `_doneButton` (nổi) → `Deselect`; thêm `_exitButton` → `Exit`; `FurnitureUiRig` thêm nút mới; sửa test cũ ở `PlaceControllerTests.cs:490`.

## Task 2. Thanh nổi lật khi chạm HUD/hàng dưới
- [ ] Test: món sát đỉnh khung → thanh nằm dưới món; món sát đáy → nằm trên; ở cả 4 tỉ lệ thanh không ra ngoài khung.
- [ ] `PlaceController.LateUpdate`/`Refresh`: kẹp vị trí thanh vào vùng y 176..850 của canvas và lật theo spec §3.

## Task 3. Scene + ảnh chụp + docs
- [ ] `RestaurantSceneBuilder` (~dòng 900): `PlaceFloatDoneButton_PH_120x90` trong `PlaceControls_PH`, nối `_exitButton` với `PlaceDoneButton`; dựng lại scene.
- [ ] Chụp 4 tỉ lệ (có chọn món / không chọn) so với ảnh mô phỏng; báo chỗ lệch.
- [ ] Sửa `docs/design/screen-flow.md` (dòng Hàng nút Xây dựng, Chế độ đặt nội thất) và `game-design.md` (mục Nội thất) cho khớp; thêm lesson nếu sai.

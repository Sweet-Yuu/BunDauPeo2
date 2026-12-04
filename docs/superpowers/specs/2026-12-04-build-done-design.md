# Xây dựng: nháp + Xong/Huỷ ở món, Xong ở thanh Build (phương án B, user duyệt ảnh 2026-12-05)

> **Đọc khi:** làm nút Xong/Huỷ trong chế độ Xây dựng. **Cập nhật khi:** user duyệt hoặc đổi.
> Ảnh mô phỏng: [2026-12-04-build-done-mockup.html](2026-12-04-build-done-mockup.html) (4 tỉ lệ + luồng chạm; **user duyệt 2026-12-05**). Kế hoạch: [plans/2026-12-04-build-done.md](../plans/2026-12-04-build-done.md).
> **Làm SAU** [spec Menu quán/Build gọn/sàn liền](2026-12-05-restaurant-menu-floor-design.md) (đã duyệt, 🔨 đang làm): cùng chạm `Restaurant.unity` và `PlaceController`. Hàng dưới khi đó là Cửa hàng · Kho · Xong.
> **Đã duyệt 2026-12-05** (phương án B, chạm-khi-đang-chọn, Xong thanh Build chặn khi đỏ). 🔨 làm xong thì sửa `game-design.md`/`screen-flow.md` (Task 3).

Lời user: (2026-12-04) "phần xong ở trong build thì hãy để cả ở đồ vật nội thất nữa, xong của build sẽ là chốt cuối để thoát build". **User chốt 2026-12-05: phương án B** (có nháp + Huỷ), kèm: "lúc đang chọn 1 món và ấn vào món khác thì món đã chọn cũng phải bay vào vị trí đấy dù biết bị chèn, tránh việc chọn 1 món xong ấn vào món khác thì chuyển sang món đó".

## 1. Hiện trạng (đúng như code)

- Ba nút nổi `PlaceControls_PH` (Xoay, Cất kho, Xong) neo trên món đang chọn ([PlaceController.cs](../../../Assets/_Project/UI/Scripts/PlaceController.cs)). **Xong nổi và `PlaceDoneButton` ở hàng dưới cùng gọi `Exit()`**: bấm Xong ở món là thoát cả Xây dựng.
- Không có nháp: kéo thả (`EndDrag`), chạm ô trống khi đang chọn (`Tap`), `Rotate`, `Store` đều gọi `FurnitureService.Move/Rotate/Store` và **lưu ngay**; ô đỏ thì không đổi gì.
- Đang chọn một món mà chạm **món khác** thì chọn sang món đó (`Tap` → `Select`). User muốn bỏ hành vi này.

## 2. Hành vi (B)

**Nháp.** Chọn một món = bắt đầu một *nháp* của món đó: `DraftCell`, `DraftRotation`, `DraftValid` (kiểm bằng `FurnitureLayout.CanPlace` bỏ qua chính món). Kéo, chạm chỗ khác, Xoay chỉ đổi nháp, **không lưu**, không gọi `FurnitureService`. Chỉ **Xong** (nháp hợp lệ) mới gọi `Move`/`Rotate` lưu một lần; **Huỷ** vứt nháp và món bay về chỗ cũ.

| Tình huống | Kết quả |
|---|---|
| Chưa chọn món, chạm món | chọn món (nháp = chỗ hiện tại); thanh nổi hiện |
| Đang chọn, chạm **món khác** | **không đổi chọn**; món đang chọn *bay* tới ô chạm (neo giữa món theo ô chạm, kẹp trong sàn như `ClampAnchor`) dù chèn lên món kia |
| Đang chọn, chạm ô trống trong sàn | như trên: món bay tới đó |
| Nháp **hợp lệ** (không chèn) | ô xanh; **Xong sáng** |
| Nháp **chèn / sai** | ô đỏ, món vẫn hiện ở ô đó; **Xong xám, khoá** (bấm không làm gì); Huỷ vẫn bấm được |
| Bấm **Xong** (hợp lệ) | lưu vị trí + hướng, bỏ chọn, thanh nổi ẩn, ở lại Xây dựng; giờ mới chọn được món khác |
| Bấm **Huỷ** | món bay về chỗ + hướng cũ, bỏ chọn, ở lại Xây dựng |
| Bấm **Xoay** | xoay nháp quanh neo hiện tại; không vừa sàn hoặc chèn thì đỏ + Xong khoá (không lưu) |
| Bấm **Cất kho** | như cũ, lưu ngay: món vào kho, bỏ nháp, bỏ chọn (hành vi huỷ hẳn nháp) |
| **Xong hàng dưới** | nháp hợp lệ → lưu rồi thoát; **nháp đang chèn (đỏ) → CHẶN, không thoát** (user chốt 2026-12-05): phải Huỷ hoặc dời món cho hết đỏ; Xong hàng dưới xám khoá như Xong nổi; chưa chọn món → thoát |

Đề xuất cho chỗ user chưa nói (đều đổi được):
- Chạm **chính món đang chọn** (hoặc ô thuộc dấu chân nó): không làm gì.
- Chạm **ngoài sàn**: không làm gì, giữ chọn và nháp (như hiện nay).
- Kéo (BeginDrag/Drag/EndDrag) vẫn dùng được: chỉ đổi nháp, thả không lưu.
- Món vừa Mua và đặt / Đặt từ Kho đã có chỗ lưu sẵn (`Place`): Huỷ về ô khởi đầu đó, không cất lại kho.
- Thoát app, `RuntimeReset` hay Reset save khi đang nháp: nháp bị bỏ, dữ liệu là bản đã lưu lần Xong trước.

**Đã chốt (user 2026-12-05):** Xong ở thanh Build lúc món đang đỏ thì chặn, không thoát. Không còn câu hỏi mở.

### 2.1 Hiệu ứng bay
- Món bay (trượt mượt, ~0,15 giây, dùng transform của món có sẵn trong `World`, không sinh hình mới) từ ô cũ tới ô nháp mỗi lần nháp đổi; Huỷ bay ngược về chỗ cũ. Ô xanh/đỏ và viền vàng (`PlaceGhost`) đi theo tức thì, chỉ món bay.
- Hiệu ứng không đổi luật: trạng thái nháp đổi ngay lập tức, bay chỉ là hình.

### 2.2 Thanh nổi
- 4 nút: **Xoay · Cất kho · Huỷ · Xong**, 120×90, cách 12 (rộng 516); Xong xanh lá sáng/xám khoá, Huỷ xám đậm. Món khoá chức năng (bàn, bếp, thu ngân): bỏ Cất kho (như cũ).
- Thanh nằm trên món (cách 0,45 đơn vị như cũ); đỉnh chạm HUD trên (y < 176) thì lật xuống dưới, chạm hàng dưới (y > 850) thì lật lên. Thanh đi theo **vị trí nháp**.
- Xong nổi **không bao giờ thoát** Xây dựng; Xong hàng dưới luôn thoát.

## 3. Chỗ đụng

| File | Việc |
|---|---|
| `PlaceMode.cs` | thêm nháp (`DraftCell/DraftRotation/DraftValid`), `Confirm()` (Xong), `Cancel()` (Huỷ); `Tap/EndDrag/Rotate` chỉ đổi nháp; `Tap` không `Select` món khác khi đang chọn; `Exit()` chỉ chạy khi không có nháp sai (nháp hợp lệ thì lưu rồi thoát; nháp sai thì `Exit()` không làm gì) |
| `PlaceController.cs` | nút nổi Huỷ/Xong gọi `Cancel/Confirm`, Xong `interactable = DraftValid`; nút hàng dưới → `Exit`, `interactable = !HasSelection || DraftValid`; `SyncWorld` vẽ món ở ô nháp + bay; thanh nổi lật |
| `RestaurantSceneBuilder.cs` | `PlaceControls_PH` thêm `PlaceCancelButton_PH_120x90`, `PlaceFloatDoneButton_PH_120x90`; hàng dưới giữ `PlaceDoneButton` |
| `FurnitureUiRig.cs`, `PlaceControllerTests.cs` | cập nhật rig và test |
| `docs/design/screen-flow.md`, `game-design.md` (mục Nội thất) | sửa sau khi user duyệt |

## 4. Test (EditMode, trên `PlaceMode`)

- Chọn món A rồi chạm món B: vẫn chọn A, nháp A ở ô chạm, `DraftValid` false, layout đã lưu **không đổi**; `Confirm()` không làm gì khi false.
- Chạm ô trống: nháp hợp lệ; `Confirm()` lưu đúng một lần (`Saved`), bỏ chọn; chọn món khác lúc này được.
- `Cancel()`: layout và hướng như trước khi chọn, bỏ chọn, vẫn `Active`.
- Xoay không vừa: nháp đỏ, lưu không đổi; Cất kho lúc nháp: món vào kho, nháp mất.
- `Exit()` với nháp hợp lệ: lưu, `Active` false, HUD/người/khách trở lại, sự cố hết chặn; với nháp đỏ: **không thoát** (`Active` vẫn true, layout đã lưu không đổi); sau Huỷ hoặc dời hết đỏ thì thoát được.
- Chạm chính món và chạm ngoài sàn: không đổi gì.
- Test cũ "Store keeps place mode, Done leaves it" (`PlaceControllerTests.cs`) đổi sang Xong hàng dưới; test chạm-món-khác-thì-chọn-món-đó đổi theo luật mới.
- Ảnh chụp 4 tỉ lệ: thanh nổi 4 nút trong khung, không đè HUD/hàng dưới; chụp trạng thái chèn (Xong xám).

## 5. Hình tạm

| Chỗ | Tên | Cỡ |
|---|---|---|
| Xong nổi | `PlaceFloatDoneButton_PH_120x90` | 120×90, `Image` vuông có sẵn |
| Huỷ nổi | `PlaceCancelButton_PH_120x90` | 120×90 |
| Xoay, Cất kho nổi | giữ tên cũ trong `PlaceControls_PH` | đổi cỡ về 120×90 nếu lệch |

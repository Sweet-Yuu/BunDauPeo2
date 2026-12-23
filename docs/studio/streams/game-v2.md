# 🍲 Luồng Nội dung game v2 (Kattery)

> **Đọc khi:** mở 🧭 Leader Nội dung game v2 hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, 📋 commit. Chỉ Leader Nội dung game v2 ghi (file do 🎨 Spec tổng tạo theo brief, vì Leader chưa có nhánh docs).

## Bây giờ

- **Việc:** tái thiết lõi game thành **Kattery** (mèo, drama, trend, quán ăn): Trận cờ 6×6 + Quán thoi 8×8 với farm. User chọn cách B (2026-12-23): spec tổng → spike Trận bằng trang web → spec chi tiết từng phần.
- **Spec tổng:** [2026-12-23-kattery-v2-core-design](../../superpowers/specs/2026-12-23-kattery-v2-core-design.md) (🎨 Spec tổng Kattery, nhánh `claude/docs-kattery-v2-spec-dc4d1b` cắt từ `user/temp`). **User duyệt 2026-12-23** ("Duyệt spec"); `vision.md` + D-024 đã sửa.
- **Thứ tự spec chi tiết:** Bước 0 xoá hết save cũ (xin user xác nhận lúc xoá) → Item + Inventory + tài nguyên server (user chốt làm trước) → Trận cờ (sau spike web) → Quán + farm → Shop gộp → Menu mặt tiền + chuyển cảnh → Thăng cấp nhân vật. Đổi tên Kattery: liên luồng, 👑 nắm.
- **Khoá Unity:** chưa cần (chỉ docs + spike web).
- **Không đụng:** Combat 2 (tạm dừng, bị Trận cờ thay); không deploy `96f1ff1`.

## Nhật ký

- 2026-12-23 — Mở kênh, đọc vision, game-design (Quán, Chiến đấu), combat-2 stream, D-022/D-023. Bắt đầu brainstorm với user (lấy ý tưởng Quán + Trận v2). Group "🍲 BunDauPeo · Nội dung game v2" chưa tồn tại; kênh đang lồng dưới 👑 → nhờ 👑 tách + xếp.
- 2026-12-23 — User chọn cách B. Mở 🎨 Spec tổng Kattery (local_2bdb9f46-ea30-4e13-b0d6-ac0422a10201, worktree từ user/temp) và 🎨 Spike Trận cờ web (local_aac299ca-8066-4257-b545-fac02d99bd8d). Báo 👑 khi spec tổng được duyệt.
- 2026-12-23 — 🎨 Spec tổng: user trả lời 4 câu mở + chọn cách dựng (bỏ Material, mọi vật phẩm là Item trong Inventory; cốt truyện gác lại; đổi tên hiển thị + mã gói; server giữ mọi tài nguyên; lõi mới cạnh cũ). Spec tổng viết xong, chờ user duyệt.
- 2026-12-23 — User bổ sung (qua 🧭): core loop là vòng tròn "quán sinh tiền → tiền nâng nhân vật → nhân vật combat → lên cấp user → mở khoá công trình → nâng công trình để quán phục vụ khách → quán sinh tiền". 🎨 vẽ lại sơ đồ mục 2 spec tổng theo vòng này.
- 2026-12-23 — User: bỏ thuốc EXP (cấp nhân vật chỉ tốn Coin); làm Item + Inventory trước; khoanh vùng bản đầu (🎨 thêm mục 7.1 spec tổng); xoá hết save cũ trước khi code (bước 0). Spec tổng vẫn chờ duyệt.
- 2026-12-23 — User chơi spike Trận (qua 🧭): "ý đồ đang giống như đã bàn"; chốt thêm: địch không bắt buộc 6 quân, mỗi màn level design riêng để người cùng cấp thắng được; xếp quân trước trận trong 2 hàng đầu; lúc xếp thấy vị trí địch. 🎨 ghi vào mục 4 spec tổng.
- 2026-12-23 — User duyệt spec tổng ("Duyệt spec"). 🎨 sửa `vision.md` + thêm D-024; gửi báo cáo cuối kênh cho 📋 và 🧭.
- 2026-12-23 — 🎨 Spec Item + Inventory: user duyệt spec + kế hoạch ("Duyệt"; [spec](../../superpowers/specs/2026-12-23-kattery-item-inventory-design.md), [kế hoạch](../../superpowers/plans/2026-12-23-kattery-item-inventory.md), mockup Kho đồ duyệt). Chốt: trần = tổng nguyên liệu, đầy thì thưởng vào Hộp quà; quán cũ báo Coin lên server có trần (lệnh tạm); mở rộng `state`; Kho đồ mở từ icon màn quán. Treo: 👑 xác nhận asmdef `old/` trước Task 8; deploy chỉ sau Bước 0.

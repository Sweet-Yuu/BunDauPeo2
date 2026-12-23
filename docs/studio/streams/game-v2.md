# 🍲 Luồng Nội dung game v2 (Kattery)

> **Đọc khi:** mở 🧭 Leader Nội dung game v2 hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, 📋 commit. Chỉ Leader Nội dung game v2 ghi (file do 🎨 Spec tổng tạo theo brief, vì Leader chưa có nhánh docs).

## Bây giờ

- **Việc:** tái thiết lõi game thành **Kattery** (mèo, drama, trend, quán ăn): Trận cờ 6×6 + Quán thoi 8×8 với farm. User chọn cách B (2026-12-23): spec tổng → spike Trận bằng trang web → spec chi tiết từng phần.
- **Spec tổng:** [2026-12-23-kattery-v2-core-design](../../superpowers/specs/2026-12-23-kattery-v2-core-design.md) (🎨 Spec tổng Kattery, nhánh `claude/docs-kattery-v2-spec-dc4d1b` cắt từ `user/temp`). **User duyệt 2026-12-23** ("Duyệt spec"); `vision.md` + D-024 đã sửa.
- **Thứ tự spec chi tiết:** Bước 0 xoá hết save cũ (xin user xác nhận lúc xoá) → Item + Inventory + tài nguyên server (user chốt làm trước) → Trận cờ (sau spike web) → Quán + farm → Shop gộp → Menu mặt tiền + chuyển cảnh → Thăng cấp nhân vật. Đổi tên Kattery: liên luồng, 👑 nắm.
- **Khoá Unity:** 👑 cấp cho 🧭 Nội dung game v2 #1 (2026-12-23, sau 🔨 Font `ef66a66`); Leader cấp tiếp cho 🔨 I-a → I-d, trả 👑 khi xong hoặc dừng. Gốc test: EditMode 2122 (2114 đạt/8 bỏ qua), PlayMode 133 (121/12 bỏ qua), 0 đỏ.
- **Kế hoạch đang làm:** [Item + Inventory](../../superpowers/plans/2026-12-23-kattery-item-inventory.md), 12 task, 4 phiên 🔨 (I-a 1–5, I-b 6–8, I-c 9–10 dừng playtest, I-d 11–12). Trước Task 8 nhắn 👑 hỏi user asmdef `old/` + `BDP_OLD`; deploy chỉ sau Bước 0.
- **Đầu vào cho spec Quán (user chốt 2026-12-23, sau spec tổng):** quán **16×16**, sân **32×32** (mở rộng tính sau), **một lưới chung** (ô quán = ô sân); hình dựng 3 lớp: nền vuông to (trang trí) → nền thoi cùng màu = sân → quán; **bỏ ô đất cố định**: công trình + trang trí sân đặt tự do, không sát quán (vành cấm, số ô chỉnh được); bàn ghế **1×2 ô**; **cầu thang 3×3 cố định**; mở rộng quán bằng **thêm tầng** kiểu Princess Connect, từ tầng 2 là phòng trống sắp xếp tự do. Spec Quán phải sửa các dòng "thoi 8×8", "ô đất cố định" của spec tổng.
- **Đầu vào cho spec Trận:** spike web (user: "Về gameplay cơ bản thì đã ổn"), ghi chú + 5 đề xuất chờ chốt ở thư mục notes chung `spike-tran-co.md`.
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
- 2026-12-23 — 📋 gộp spec Item vào `user/temp` (`a0a2b6c`, user "Đồng ý gộp"). Spike Trận xong. User chốt đầu vào spec Quán (mục "Bây giờ"). 👑 cấp khoá Unity; Leader đề xuất thẻ 🔨 I-a.
- 2026-12-23 — 🔨 I-a xong (Task 1–5, `2dd42cd`): EditMode 2202 (2194 đạt/8 bỏ qua), dotnet 51/51, 0 đỏ; PlayMode chưa chạy (SmokeLoop W4 dự kiến đỏ, sửa ở Task 7). Review xhigh: 2 lỗi đã sửa, nguy cơ trừ Coin hai lần khi gửi nền ghi vào Task 7. Leader nhận ngoại lệ khoá chữ `item.<id>.name` (đúng spec đã duyệt). Màn chưa có thưởng Coin/Item: để spec Trận thiết kế. Kế: 🔨 I-b (Task 6–8); user đã chốt cách cất code cũ ("Tắt biên dịch", kênh 👑): asmdef `.Old` + `BDP_OLD`, đã ghi vào Task 8.

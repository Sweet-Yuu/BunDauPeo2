# Quyết định kỹ thuật

> **Đọc khi:** sắp đổi hướng kỹ thuật, hoặc cần biết "tại sao dự án làm thế này".
> **Cập nhật khi:** chốt một lựa chọn có đánh đổi (package, kiến trúc, setting). Thêm mục mới ở **đầu** danh sách; không xoá mục cũ — nếu bị thay thế thì đánh dấu `Superseded by`.

## Mẫu

```
### D-NNN — Tiêu đề (YYYY-MM-DD)
- Bối cảnh:
- Quyết định:
- Lý do / đánh đổi:
- Trạng thái: Accepted | Superseded by D-xxx
```

## Danh sách

### D-026 — Đường đi tới hết demo: 35 màn, mở dần theo cấp, lọ EXP, có hướng dẫn chơi (2026-12-26)
- Bối cảnh: user chơi thử quán lần 1 rồi muốn vạch đường đi từ lúc bắt đầu tới hết demo và có hướng dẫn chơi; demo đủ chơi ít nhất một tháng.
- Quyết định: (1) demo hết ở màn **3-10**: 3 chương × 10 màn thường + 5 màn Khó (mở sau 2-10), không có thẻ báo hết demo; (2) trần cấp người chơi **30**, cấp mở dần tính năng nhưng không khoá màn đánh hay cấp mèo; (3) mèo lên cấp bằng **lọ EXP (ba cỡ) + Coin**, thăng cấp 20 → 30 → 40; (4) người mới bắt đầu với Cát (Vua) + nữ chính (Mã), mèo Vua cũ bỏ khỏi gacha demo; (5) hướng dẫn tối nền, sáng một chỗ, mèo dẫn đường; (6) mỗi màn có mẩu truyện chạy trước trận ở lần đầu, cốt truyện mới do user viết.
- Lý do / đánh đổi: người chơi học từng thứ một và luôn có mục tiêu kế tiếp; sức địch là bức tường thay cho khoá cấp. Đổi lại: phải cân 35 màn bằng bot, viết 12 bài hướng dẫn; Quán Q-c trở đi chờ phiên H-a. Nhịp ngày là số mô phỏng, chưa có người chơi thật kiểm.
- Trạng thái: Accepted (user duyệt spec "Duyệt" và "Duyệt kế hoạch", kênh 🎨). Thay điểm dừng demo ở D-020 (cấp 20, 2 × 10 màn; phần Chững vẫn giữ), ý (3) của D-024 về thuốc EXP, và 5 mèo khởi đầu ở spec tổng 7.1. Spec: [2026-12-26-kattery-demo-journey](../superpowers/specs/2026-12-26-kattery-demo-journey-design.md).

### D-025 — Code C# trong `old/` tắt biên dịch bằng `BDP_OLD` (2026-12-23)
- Bối cảnh: luật 2026-12-22 chuyển code không dùng vào `old/`, không xoá. Unity vẫn biên dịch `.cs` ở đó; code cũ (AFK, Kho đồ cũ…) gọi dữ liệu Kattery v2 đã bỏ nên làm hỏng biên dịch cả dự án.
- Quyết định: thư mục `old/` có code thì có `.asmdef` riêng `BunDauPeo.<Tính năng>.Old` + `defineConstraints: ["BDP_OLD"]`, ký hiệu này không bật ở đâu cả. Luật đầy đủ: [architecture](../guides/architecture.md) mục 2.1.
- Lý do / đánh đổi: giữ nguyên bản gốc, không vào build, không tốn công sửa theo code mới. Đổi lại: khôi phục phải chuyển về `new/` và sửa cho khớp; prefab cũ báo thiếu script.
- Trạng thái: Accepted (user, kênh 👑: "Tắt biên dịch"). Áp lần đầu ở Task 8 kế hoạch Item + Inventory.

### D-024 — Kattery v2: tái thiết lõi Quán + Trận, server giữ mọi tài nguyên (2026-12-23)
- Bối cảnh: user tái thiết lõi game và đổi tên BunDauPeo → Kattery (mèo, drama, trend, quán ăn), brainstorm với 🧭 Nội dung game v2 ngày 2026-12-23. Quán cũ tự chạy + AFK, trận cũ theo tốc độ + AUTO ít quyết định.
- Quyết định: (1) Trận cờ 6×6 thay chiến đấu cũ và Combat 2 (không deploy `96f1ff1`); (2) Quán thoi 8×8 cố định + farm theo giờ thật + bếp + thực đơn 3 món hot/ngày, bỏ AFK, chất lượng, 6 nâng cấp; (3) bỏ Material và thuốc EXP (cấp nhân vật chỉ tốn Coin; đổi bởi D-026: lọ EXP + Coin); mọi vật phẩm là Item trong một Inventory; (4) server giữ toàn bộ tài nguyên (Coin, Gem, Inventory, thể lực, cấp); (5) đổi tên hiển thị + mã gói Android sang Kattery trước CH Play công khai, giữ namespace/server/repo; (6) dựng lõi mới cạnh lõi cũ, code bị thay vào `old/` khi bản mới chạy, save v2 mới không chuyển save cũ, và xoá hết save cũ (server + máy) trước khi code v2; (7) làm Item + Inventory trước, phạm vi bản đầu ở spec mục 7.1.
- Lý do / đánh đổi: vòng chơi tròn, Quán và Trận cần nhau; nhiều quyết định hơn cho người chơi; thêm vật phẩm bằng dữ liệu; chống gian lận toàn bộ. Đổi lại: Coin, quán, cấp chuyển từ máy lên server (thêm việc server, mọi thao tác quán cần mạng); bỏ code Combat 2 đã làm; save cũ mất.
- Sửa 2026-12-24: quán 16×16 cố định giữa sân 48×48 (user duyệt bản bố cục 2026-12-23) thay "8×8" ở ý (2); công trình đặt tự do trên sân. Chi tiết: [spec Quán](../superpowers/specs/2026-12-24-kattery-restaurant-farm-design.md).
- Sửa 2026-12-24 (sau chơi thử 1, user duyệt ở kênh 🎨: "Duyệt cả ba"): trận cờ **có nút Auto**, thay hướng "không có AUTO". Auto mặc định tắt, có ở mọi màn, nhớ cho trận sau, dùng AI cỡ Khó để đánh hộ người chơi; địch **không** dùng cỡ Khó. Đánh đổi: Auto qua được gần hết chương 1 nên trận bớt quyết định; xem lại ở chơi thử 2, nếu mất vui thì chỉ mở ở màn đã thắng. Chi tiết: [spec Trận cờ](../superpowers/specs/2026-12-24-kattery-chess-battle-design.md) 5.3, 6.3.
- Trạng thái: Accepted (user duyệt spec 2026-12-23: "Duyệt spec"). Spec: [2026-12-23-kattery-v2-core-design](../superpowers/specs/2026-12-23-kattery-v2-core-design.md). Thay một phần D-016 (cấp tính trên máy) và D-019/D-020 (demo, xét lại).

### D-023 — Sắp xếp Hierarchy: mỗi màn lớn thành prefab riêng (2026-12-17)
- Bối cảnh: user thấy Hierarchy quá loạn, khó chỉnh (2026-12-17, kênh 👑). 👑 đo: `Restaurant.unity` 2991 object, `Canvas` 62 con nằm phẳng lẫn HUD/trang/popup/mini game; mỗi màn tách 2 object (`XRoot` chứa hình, `X` chứa script); chỉ 2 prefab instance. Code tìm object theo tên: ~39 chỗ lúc chạy, 5 file builder Editor, ~205 chỗ trong test.
- Quyết định (user chọn "Tách mỗi màn ra prefab"): `Canvas` chia nhóm (HUD, Trang, Popup, MiniGame, Xây dựng, Lớp phủ); mỗi trang/popup/mini game lớn thành prefab riêng, sửa trong Prefab Mode; gộp cặp `XRoot`/`X`; tên thống nhất. Giữ thứ tự vẽ. Áp cho Restaurant trước, Battle sau khi Combat 2 Task 6 xong.
- Thời điểm: ban đầu user chọn sau Combat 2; cùng ngày đổi thành **làm trước** (deploy Combat 2 Task 8 kẹt lỗi mạng đăng nhập Unity; user: "làm sắp xếp trước đi"). Combat 2 tạm dừng, luồng riêng, cần spec + kế hoạch user duyệt trước khi làm.
- Giữ việc của user: phần user chỉnh thanh điều hướng trong Unity (`Restaurant.unity`, `UiPalette.asset`, ảnh `Scenes/Button|Icon|Component/`) user chọn "Commit giữ lại" trước khi bắt đầu.
- Lý do / đánh đổi: gọn nhất về lâu dài, mỗi màn mở riêng; đổi lại việc lớn, đụng builder Editor và nhiều test tìm theo đường dẫn.
- Bổ sung (user duyệt spec 2026-12-18, kênh 🎨; [spec](../superpowers/specs/2026-12-17-restaurant-hierarchy-design.md), [kế hoạch](../superpowers/plans/2026-12-17-restaurant-hierarchy.md) 14 task): **gộp hiệu ứng theo màn (`FxSpot`)**: hiệu ứng là con của màn, chỉ chạy trong màn của nó. Người chơi **có** thấy khác: mưa chỉ ở Quán, dưới các nút HUD; xu bay và khách đặc biệt bị bảng che. **Gỡ menu `Rebuild Restaurant Scene`** (như Rebuild Title ở D-022); sửa giao diện Quán từ nay bằng scene + prefab trong Unity.
- Nguyên tắc user nêu 2026-12-18 ("Code quyết định LÚC NÀO, Unity quyết định CÁI GÌ"): lần này chỉ áp cho hiệu ứng Quán; áp cho âm thanh, hiệu ứng Trận, rung, hình theo tên chỉ khi user yêu cầu (spec mục 10).
- Trạng thái: Accepted. Code xong Task 1–14 (2026-12-23): H-a `bb0346a`, H-b `c845309`, H-c `b5fa6fc` (user playtest hiệu ứng "Đã xem, ổn"), sửa sau commit `8be3186` của user ở `c1f98d6`, H-d `635b804`. EditMode 2120 / PlayMode 133, 0 đỏ; 8 test [Ignore] chờ user chỉnh HUD mới (BannerGacha che vùng kéo quán ở 640×480). GC Quán 993 B/khung, sát ngưỡng 1 KB. Review cuối nhánh xong; sửa thêm chặn dựng lại đè scene Quán (`233a77f`). **Luồng đóng 2026-12-23.** Hoãn chờ spec Kattery v2 (D-024, Quán làm lại): test đo opt-in treo, `Group()` chạy lại, cạnh FxSpot/Lên cấp, nguồn GC 993 B/khung. User tự chỉnh HUD (BannerGacha 640×480, nút Nhiệm vụ 20:9) rồi bật lại 8 test [Ignore]. Phần Battle: chờ Trận cờ (D-024).

### D-022 — Localization, DOTween, không hard code, hộp chọn lần đầu ở Tiêu đề (2026-12-16)
- Bối cảnh: user chốt 2026-12-16 (kênh 👑) sau khi tự làm thử Tiêu đề trên nhánh `user/temp` (commit `4f00853`: DOTween, ảnh/nhạc/animation Tiêu đề, bản test `TitleView.Enter` tắt kết nối).
- Quyết định:
  - **Localization:** thêm package Unity Localization, chuyển **hết một lần** ~529 dòng chữ `UiText.*.cs` và tên hiển thị trong ScriptableObject sang String Table; xoá bảng chữ trong code. Làm **đầu tiên**.
  - **DOTween** (user thêm): **thay hết** hiệu ứng UI viết tay (rung, nhấp nháy, popup hiện/ẩn, số bay…); thông số (thời gian, độ mạnh, easing) nằm trong ScriptableObject chỉnh qua Inspector.
  - **Không hard code thứ có thể thay đổi** (chữ, số cân bằng, màu, kích thước, thời gian, hiệu ứng): 👑 rà toàn bộ code, báo user danh sách theo mức ưu tiên, user duyệt luật trong `code-style.md` rồi mới sửa.
  - **Tiêu đề (chỉ Android, web giữ D-021):** máy **lần đầu mở game** chạm sẽ hiện hộp "Đăng nhập bằng tài khoản / Chơi dưới dạng khách"; từ lần sau vào thẳng, nút **Liên kết tài khoản** nằm góc trên phải cạnh nút tắt tiếng. Cần ảnh mô phỏng user duyệt trước khi dựng.
  - **Nhánh:** mọi việc trên làm tiếp trên `user/temp`; bản test `TitleView` của user được thay bằng tính năng thật. Xong hết thì merge vào `feature/restaurant-tilemap` rồi xoá `user/temp` (khi user bảo).
- Thứ tự: Localization → hộp Tiêu đề (+ DOTween) → sửa hard code theo danh sách đã duyệt.
- Đã làm bước 1 (Localization, 2026-12-16, [spec](../superpowers/specs/2026-12-16-localization-design.md)): thêm `com.unity.localization` 1.5.14 và `com.unity.addressables` 2.9.1; bảng chữ trong code và ô chữ trong SO đã xoá. Bước 2–4 chưa làm.
- Đã thêm package (2026-12-16): `com.unity.localization` 1.5.14, kéo theo `com.unity.addressables` 2.9.1 (user đồng ý Addressables).
- Trạng thái: Accepted. Bước 1 Localization xong code ([kế hoạch](../superpowers/plans/2026-12-16-localization.md); `f3a0377`, `5e07786`, sửa review `a48ddb5`; font web `17d3183`). Bước 2 hộp lần đầu ở Tiêu đề + nút Tài khoản xong code (`08e06e2`, `c5e8cf4`; EditMode 2034 / PlayMode 113, 0 đỏ theo 🔨). Sửa sau review bước 2 `103b81d`. User test xong bước 1+2 (2026-12-17) và chốt: "không cần đăng demo lên vội nữa, cứ làm xong tất cả task tính năng đi" — đăng lại demo itch.io hoãn. Bước 3 (DOTween) + bước 4 (hard code) gộp một spec ([spec](../superpowers/specs/2026-12-17-ui-tween-hardcode-design.md), [kế hoạch](../superpowers/plans/2026-12-17-ui-tween-hardcode.md), user duyệt 2026-12-17). **Xong code 2026-12-17:** U-a Task 1–4 `87e2599` (`UiTuning`, `UiTween`, hiệu ứng trận/rung/Gacha/"+Coin"/trượt/dáng đi), U-b Task 5–7 `39cf948` (`PopupMotion` cho 17 hộp ở Quán, `OnlineOverlay`/`WaitOverlay` thành prefab, bỏ menu Rebuild Title Scene, sửa bố cục StageInfo), U-c Task 8–10 (`UiPalette` cho 34 file kể cả `DevOverlay` — user chốt "Giữ code, màu vào bảng" —, chữ Anh `Skill`/`Ultimate`/`OK!`/tên tiền tệ vào bảng `UI` + `HardcodedTextTests` bắt chữ Anh, đo hiệu năng, WebGL Release 32,7 MB). Còn: review cuối + user playtest; demo itch.io vẫn hoãn.

### D-021 — Bản web: bấm là vào chơi; giữ dữ liệu bằng tài khoản itch.io (tuỳ chọn), bỏ tên + mật khẩu trên web (2026-12-11)
- Bối cảnh: user chốt 2026-12-11 (kênh 👑): "vào game trên web sẽ ấn phát vào luôn, dữ liệu sẽ là từ tài khoản itch.io mà họ chơi"; "nếu tài khoản itch.io của họ chưa login thì cứ là chơi ẩn danh không lưu dữ liệu". itch.io không tự báo game HTML5 biết ai đang chơi; có OAuth (implicit flow, scope `profile:me`, người chơi bấm và cho phép một lần ở trang itch.io). UGS không có sẵn nhà cung cấp itch.io.
- Quyết định: bản web bấm một lần là vào chơi bằng tài khoản ẩn danh. Có nút **Đăng nhập itch.io** (tuỳ chọn) để dữ liệu gắn với tài khoản itch.io, giữ khi đổi máy/trình duyệt. Không đăng nhập itch.io = chơi ẩn danh, không cam kết lưu dữ liệu. Bỏ liên kết tên đăng nhập + mật khẩu trên web (điện thoại giữ tên + mật khẩu và Google).
- Lý do / đánh đổi: không chặn người chơi thử; ai muốn giữ tiến trình dùng tài khoản itch.io sẵn có. Đổi lại: cần thêm đợt server (xác minh token itch.io ở Cloud Code, gắn với người chơi UGS) và đăng ký OAuth app trên itch.io (việc user). Chi tiết "ẩn danh không lưu dữ liệu" (có giữ khi F5 hay không) chờ 🎨 đề xuất, user chốt.
- Trạng thái: Accepted, chưa làm. Thay phần "Web hiện lại liên kết tên đăng nhập + mật khẩu" của D-020. Spec `2026-12-11-web-itch-login-design` user duyệt 2026-12-11: OAuth code + PKCE (theo tài liệu itch.io, không implicit), tab mới, UGS Custom ID qua service account trong Secret Manager (user tạo khoá), trang trung gian trên GitHub Pages, có Đăng xuất itch.io, itch.io đã có tiến độ thì chỉ Chuyển/Huỷ; ẩn danh giữ trong trình duyệt khi F5 ("không lưu" = không cam kết giữ khi xoá dữ liệu trình duyệt/đổi máy). Rà bảo mật 2026-12-11: callback gửi mã về `html-classic.itch.zone` (có thể chung mọi game HTML5 trên itch.io) nên game itch.io khác có thể lừa người chơi để chiếm tài khoản game; **user chấp nhận rủi ro cho demo** ("bản demo cũng không đụng chạm gì đến vấn đề tiền bạc"), sửa hẳn (game ở origin riêng) trước bản có tiền thật. **User chốt 2026-12-11 (cuối ngày): bản demo đăng KHÔNG bật đăng nhập itch.io, mọi người chơi ẩn danh** ("bỏ login đi để đăng nhập ẩn danh hết"): giữ `ItchConfig.ClientId` rỗng nên nút itch.io tự ẩn; code itch.io giữ nguyên để bật sau.

### D-020 — Mọi bản build đều online; bản demo itch.io có điểm dừng, chững chứ không khoá game (2026-12-10)
- Bối cảnh: user chốt 2026-12-10 (kênh 👑) sau D-019. Online hiện chỉ để giữ tiến trình khi đổi máy, chưa có chế độ chú trọng online.
- Quyết định:
  - **Online:** nếu online không cản trở việc hiện tại thì mọi bản (web demo và điện thoại) đều online theo D-014. Bản web chuyển từ `LocalGameServer` (D-018) sang UGS sau khi kiểm UGS trên WebGL đạt; kiểm không đạt thì báo user, không tự giữ offline.
  - **Điểm dừng demo** (đổi bởi D-026: hết ở màn 3-10, trần cấp 30)**:** quán dừng ở **cấp người chơi 20**. Trận: **mỗi chương 10 màn, cả 10 đều đánh quái** (bỏ màn truyện); đánh xong mỗi màn mở 1 chapter cốt truyện, hiện popup báo cốt truyện mở, hỏi Xem hay Huỷ. Demo có **2 chương = 20 màn** (user chốt cùng ngày).
  - **Chững:** tới điểm dừng người chơi vẫn chơi, vẫn nhận Coin và vật phẩm; chỉ khoá lên cấp, nâng cấp mới và màn mới. Nhân vật gacha, khách quen, cốt truyện: demo có bao nhiêu thì dừng ở đúng số đó.
  - **Đổi quán:** lên cấp 15 sàn mở rộng từ 10×10 thành **10×15, phần thêm nằm bên phải**.
  - **Cốt truyện:** sẽ thay hoàn toàn; giờ dùng cốt truyện ngắn tạm. Khi tính năng game hoàn thiện thì hỏi user để đưa cốt truyện mới vào.
  - **Bản điện thoại** phát hành sau, mở rộng và cập nhật theo từng phiên bản.
  - **Dữ liệu demo tách hẳn bản chính thức** (user chốt cùng ngày): ai chơi demo cũng bắt đầu từ đầu; bản điện thoại chính thức cũng bắt đầu từ đầu, không chuyển dữ liệu demo sang. Demo không dùng môi trường `production`. Web online chấp nhận đánh đổi: phải có mạng; tài khoản ẩn danh mất khi xoá dữ liệu trình duyệt. ~~Web hiện lại liên kết tên đăng nhập + mật khẩu~~ (đổi bởi D-021: web dùng itch.io tuỳ chọn) và nút Xoá tài khoản (Google vẫn ẩn).
  - **Môi trường UGS riêng `demo`** cho bản demo web (user chốt cùng ngày, đề xuất 🧭 Online): `development` mở lệnh thử (DevAddGem…) và bị deploy/xoá thử liên tục. User tự tạo `demo` trên Dashboard (bật Anonymous + Username/Password, Cloud Save, Cloud Code); deploy lên `demo` cần user cho phép riêng như `production`. Mỗi lần đổi server phải deploy đủ các môi trường đang dùng.
  - **Bản web Development nối `development`** (2026-12-25, `4d2028e`, `ServerChoice`): để chơi thử module mới khi `demo` còn module cũ. Bản web Release (bản đăng itch.io) vẫn nối `demo`.
- Lý do / đánh đổi: demo cho người chơi thử trọn hai lối chơi chính mà không lộ phần sau; giữ một kiểu server cho mọi bản. Đổi lại: bản web cần mạng và cần deploy server trước khi đăng; UGS trên WebGL chưa thử.
- Trạng thái: Accepted. Thay phần "demo offline" của D-019. Lượt thử UGS trên WebGL **đạt 2026-12-11** (`development`, Auth ẩn danh, Cloud Save, Cloud Code, F5; Bootstrap lần đầu ~19 s, sau ~0,35 s; chưa thử Chrome thật, iframe itch.io, Username/Password): web chuyển online khi làm xong code đổi sang `demo`, nên D-018 hết hiệu lực từ lúc đó. Code đã đổi ở nhánh `feature/web-online` (2026-12-11): `ServerChoice.Demo`, cờ `WebDemo.AccountUiVisible` bỏ, chữ `online.demo_ended_*` bỏ (ClientTooOld dùng chữ Cần cập nhật chung); Username/Password trên WebGL chưa thử.

### D-019 — Thứ tự phát hành: demo itch.io đầy đủ trước, bản online điện thoại là bản chỉnh sau góp ý demo (2026-12-10)
- Bối cảnh: bản web test (D-018) user test xong và merge vào `feature/restaurant-tilemap` (`b9d4b62`). User chốt 2026-12-10 (kênh 👑) bước kế là làm tiếp nội dung game và nói rõ thứ tự phát hành.
- Quyết định: bản demo đăng itch.io phải **đủ hình, âm thanh và nội dung theo Chỉ tiêu demo** (spec web test, `6c5f50f`); bản web test hiện tại (hình `_PH`, chưa âm thanh) không đăng. Bản online trên điện thoại (Android, UGS theo D-014) là **các tinh chỉnh sau khi người chơi test bản demo** và báo lại cho user; user quyết yêu cầu chỉnh sửa. ~~Bản demo itch.io vẫn chạy offline theo D-018.~~ Đổi bởi D-020: mọi bản online.
- Lý do / đánh đổi: lấy góp ý thật trên một bản chơi trọn trước khi đầu tư bản điện thoại. Đổi lại: online (merge PR #27, deploy `development`/`production`), Combat 2-S và CH Play thử kín đi sau bản demo đầy đủ; ngày cụ thể chưa chốt.
- Trạng thái: Accepted. Bổ sung D-018 (thời điểm chuyển online).

### D-018 — Bản web test chạy offline bằng `LocalGameServer`, chưa nối UGS (2026-12-10)
- Bối cảnh: user chốt 2026-12-10 (kênh 👑, đề nghị qua 🧭 Nội dung game #1) test trên web itch.io thay cho APK; chỉ khi bản web đạt đủ chỉ tiêu demo mới chuyển dần sang bản online. [D-014](#d-014--online-bằng-unity-gaming-services-phải-có-mạng-mới-chơi-2026-11-13) bắt bản build luôn dùng UGS.
- Quyết định: bản build WebGL dùng `LocalGameServer` (cùng `ServerHandlers` với server thật, save trong bộ nhớ trình duyệt qua `persistentDataPath`), không đăng nhập, không Cloud Save/Cloud Code. Android giữ D-014. Chuyển sang online (UGS `development` rồi `production`) chỉ sau khi bản web đạt chỉ tiêu và user chơi thử duyệt.
- Lý do / đánh đổi: test sớm toàn bộ lối chơi không cần merge PR #27, không deploy server, tránh rủi ro UGS trên WebGL chưa thử. Đổi lại: người chơi sửa được save và đồng hồ máy (chấp nhận cho bản test); chưa kiểm được UGS trên web cho tới bước online; save trong trình duyệt có thể mất khi xoá dữ liệu trang.
- Trạng thái: Accepted. Ngoại lệ của D-014 chỉ cho bản web.

### D-017 — Sàn quán đổi từ hình thoi isometric sang hình bình hành đáy ngang (2026-12-09)
- Bối cảnh: spec [tilemap + nội thất](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md) mục 6 chọn sàn **hình thoi** dựng bằng Tilemap `Grid` Isometric (user sửa 2026-11-21). Khi duyệt [thiết kế lại quán](../superpowers/specs/2026-12-09-restaurant-redesign-design.md) (mục 5.5), user chốt 2026-12-09 (qua 🧭 Nội dung game #1) đổi sang sàn bình hành theo ảnh `ReferenceImages/restaurant-layout-*-en.webp`.
- Quyết định: sàn là **hình bình hành đáy ngang**, ô `(c, r)` → `x = c·CellWidth − r·Shear`, `y = −r·CellHeight`, `CellWidth = 1`, `CellHeight = 0,5`, `Shear = 0,25` (xiên dx/dy = 0,5). Tường kiểu garden, khu ngoài trời garden là object `_PH`. Mọi phép đổi ô ↔ thế giới vẫn chỉ qua `GridMath`. Lưới Build bỏ Tilemap `Grid` Isometric (không biểu diễn được bình hành xiên), thay bằng ô `IsoShapes.Face` hiện/ẩn theo chế độ Xây dựng.
- Lý do / đánh đổi: user chọn theo ảnh tham khảo. Mất Tilemap của Unity cho lưới (tối đa 256 object, gom một mesh nếu đo performance không đạt); viết lại test `GridMath`, vẽ lại sàn, tường, hộp nội thất, spot và camera (🔨 Phiên 2b). Hình sàn thoi cũ cất `_Old/` bằng Unity.
- Trạng thái: Accepted. Thay hình sàn ở mục 6 spec tilemap 2026-11-23 (phần lưới, nội thất, kho giữ nguyên).

### D-016 — Cấp nhân vật, EXP người chơi và thuốc EXP lưu phía máy cho bản 31/12; chuyển lên server là việc bắt buộc sau 31/12 (2026-11-21)
- Bối cảnh: user chốt 2026-11-21 đưa cấp nhân vật vào bản 31/12. Spec: [character-level-design](../superpowers/specs/2026-11-21-character-level-design.md), kế hoạch: [character-level](../superpowers/plans/2026-11-21-character-level.md).
- Quyết định: `PlayerExp`, `CharacterLevels`, thuốc EXP (dòng ví `ExpPotion`) và `AfkPotionRemainderCoin` nằm trong `PlayerSave` qua `PlayerLevelService`/`CharacterLevelService`; trần cấp nhân vật = cấp người chơi, EXP người chơi = thể lực đã trừ khi vào trận. Server chỉ thêm trường `ExpPotion` vào thưởng màn (như Material); không nâng `ProtocolVersion` (giữ 3), nhưng **nâng `MinProtocolVersion` từ 2 lên 3 (user chốt 2026-11-25)**: bản đợt 2 tải save Cloud, `JsonUtility` bỏ các trường cấp rồi đẩy lại sẽ làm mất cấp/EXP đã mua, nên bị chặn bằng hộp "Cần cập nhật". Sau 31/12 **phải** chuyển cấp, EXP và thuốc lên server trước khi có xếp hạng, đấu người chơi hay gói bán liên quan cấp.
- Lý do / đánh đổi: nhanh cho hạn 31/12 và không đổi lệnh server; đổi lại save sửa tay là lên cấp không tốn gì (chấp nhận vì Coin và quán vốn đã vậy) và có hai nguồn sự thật (server giữ nhân vật, máy giữ cấp), xử lý bằng dọn cấp mồ côi và cấp hiệu lực bị chặn bởi cấp người chơi. Số cân bằng chỉ là khởi điểm, tính lại cuối tháng 12.
- Trạng thái: Accepted (user duyệt spec 2026-11-21)

### D-015 — Phát hành CH Play bằng AAB ký khoá upload, target API 36, khoá ngoài repo (2026-11-16)
- Bối cảnh: user chốt 2026-11-16 itch.io 31/12, thử kín CH Play khoảng 12–13/12, công khai đầu T1/2027. Spec: [release-prep-design](../superpowers/specs/2026-11-16-release-prep-design.md), kế hoạch: [release-prep](../superpowers/plans/2026-11-16-release-prep.md).
- Quyết định: bản phát hành là AAB (`AndroidBuild.BuildRelease`, `BuildKind.ReleaseAab`), `targetSdk 36`, không Development, kèm symbols, `versionCode` tăng 1 mỗi lần upload (hằng `AndroidBuild.VersionCode`). Ký bằng 4 biến môi trường `BDP_KEYSTORE_PATH`, `BDP_KEYSTORE_PASS`, `BDP_KEY_ALIAS`, `BDP_KEY_PASS` (`AndroidSigning`): gán trong bộ nhớ lúc build rồi trả lại, không ghi vào `ProjectSettings`, log hay repo; keystore phải nằm ngoài thư mục project. Play App Signing bật, khoá của mình chỉ là khoá upload. APK debug của D-011 giữ nguyên (`BuildKind.DebugApk`). Deploy `production` và tạo khoá thật là việc của user ([checklist](../release/production-deploy.md)).
- Lý do / đánh đổi: Google Play bắt AAB và target mới cho app mới; biến môi trường tránh bí mật lọt vào repo. Mất khoá upload thì phải xin Google đặt lại.
- Trạng thái: Proposed (chuyển Accepted khi user duyệt spec)

### D-014 — Online bằng Unity Gaming Services, phải có mạng mới chơi (2026-11-13)
- Bối cảnh: game công khai trên CH Play ngày 31/12/2026 cho người dùng thật; save cục bộ và gacha trên máy ([D-003](#d-003--offline-mobile-màn-ngang-không-nạp-tiền-thật-2026-10-30)) dễ bị sửa. User duyệt [spec Online](../superpowers/specs/2026-11-13-online-design.md) 2026-11-13. (Kế hoạch đợt 1 gọi là "D-013"; số đó đã dùng cho cấu hình môi trường, nên quyết định này là D-014.)
- Quyết định: dịch vụ server là UGS (Authentication, Cloud Save, Cloud Code). Mở app phải đăng nhập được (đợt 1 ẩn danh) mới vào game; mất mạng thì hộp chặn có Thử lại. Server là bản chính của save (khoá `save`); file trên máy chỉ là bản đệm, không bao giờ đẩy đè lên server khi mở game. Chống gian lận mức 2: giờ server; từ đợt 2 Gem và mọi thứ sinh ra Gem hay nhân vật do server tính. Logic server viết bằng C# trong module Cloud Code kiểu `.ccmr` (`ServerModule/`, .NET 8) vì dự án giữ Unity 6000.3; giao thức dùng chung qua assembly `BunDauPeo.Rules` (C# thuần). Hai môi trường: `development` (Editor, build Development) và `production` (bản phát hành).
- Lý do / đánh đổi: UGS nối sẵn với project Unity, gói miễn phí đủ cho bản đầu, không phải tự dựng backend. Đổi lại: không chơi offline được; lần đẩy save cuối trước khi hệ điều hành giết app có thể mất ~5 giây thay đổi Coin/quán; trận đánh vẫn chạy trên máy nên thắng thua không kiểm được (chấp nhận ở mức 2). Test luôn dùng `LocalGameServer`, không chạm mạng.
- Trạng thái: Accepted

### D-013 — Commit cấu hình môi trường UGS của Editor: mặc định `development` (2026-11-15)
- Bối cảnh: Online đợt 1 (O1-a) chọn môi trường Unity Gaming Services trong Editor, làm Unity sinh `ProjectSettings/Packages/com.unity.services.core/Settings.json` (`EnvironmentName`, `EnvironmentId`). File chỉ có tên và ID môi trường, không có khoá bí mật.
- Quyết định: commit file này (user chốt 2026-11-15), nên Editor trên mọi máy mặc định gọi môi trường `development`.
- Lý do / đánh đổi: máy mới clone về chạy được ngay, không phải chọn lại môi trường; ai muốn thử môi trường khác phải đổi trong Editor và không commit thay đổi đó. Bản phát hành chọn môi trường `production` ở bước build (việc của kênh chuẩn bị phát hành CH Play), không dựa vào file này.
- Trạng thái: Accepted

### D-012 — Song ngữ bằng bảng C# tự viết, ngôn ngữ lưu trong `PlayerSave` (2026-11-08)
- Bối cảnh: master plan yêu cầu mọi chữ trong game có tiếng Việt và tiếng Anh. Game dùng uGUI `Text`, chưa có TextMeshPro, offline, chỉ hai ngôn ngữ.
- Quyết định: bảng `UiText` (mỗi khu một file `partial`, key `khu.tên`) cộng `LocalizedText` cho nhãn cố định do builder dựng; ScriptableObject có thêm `_displayNameEn`, `DisplayName` qua `GameLanguage.Pick`. Ngôn ngữ lưu ở `PlayerSave.Language` (`"vi"`/`"en"`, `""` = chưa chọn, mặc định tiếng Anh, không theo máy: user chốt 2026-11-11, đợt B thay "theo máy" ban đầu), đổi ở panel Cài đặt DEV và ở Menu của hub qua `LanguageSwitcher`, rồi nạp lại scene (trừ Battle). Reset Save Data xoá lựa chọn, game quay về tiếng Anh ([D-005](#d-005--reset-save-data-xoá-toàn-bộ-dữ-liệu-đã-lưu-luôn-hỏi-xác-nhận-2026-10-31)).
- Ba phương án đã cân: (1) package Unity Localization: bảng riêng, locale và asset, nặng cho hai ngôn ngữ và cần TextMeshPro hoặc font theo locale; (2) file JSON ngoài: thêm bước nạp và lỗi chạy, không có compiler bắt key thiếu; (3) bảng C# tự viết (chọn): test bắt key thiếu, thiếu `{n}` hay `
`, và chữ viết cứng.
- Lý do / đánh đổi: ít code, không thêm package, chữ đổi cùng commit với code dùng nó. Thêm ngôn ngữ thứ ba hay cần dịch ngoài (người không đụng code) thì chuyển sang package; khi đó `UiText.Get` là điểm duy nhất phải đổi. Bản tiếng Anh dịch nháp, user duyệt.
- Trạng thái: Superseded by [D-022](#d-022--localization-dotween-không-hard-code-hộp-chọn-lần-đầu-ở-tiêu-đề-2026-12-16) (Localization)

### D-011 — Build Android thử: APK debug, IL2CPP ARM64, package `com.sweetyuu.bundaupeo` (2026-11-07)
- Bối cảnh: roadmap có mục "Build Android thử sớm" để bắt lỗi riêng của nền tảng trước hạn 31/12/2026. Spec: [build-android-design](../superpowers/specs/2026-11-07-build-android-design.md).
- Quyết định: APK (không AAB), IL2CPP, ARM64, min API 25, chỉ màn ngang, ký debug, `BuildOptions.Development`, Boot là scene đầu, bỏ `SampleScene` khỏi build. Build chỉ kiểm cấu hình (`AndroidBuild.Problems`), không ghi `ProjectSettings`; cấu hình ghi một lần qua `ProjectSetup.ApplyBuildSettings`. Editor ở lại target Android sau khi build.
- Lý do / đánh đổi: package không đổi được sau khi lên Play; `productName`/`companyName` giữ nguyên vì quyết định thư mục save. IL2CPP build chậm (~7 phút lần đầu). Bản phát hành (AAB, không Development) xem [D-015](#d-015--phát-hành-ch-play-bằng-aab-ký-khoá-upload-target-api-36-khoá-ngoài-repo-2026-11-16).
- Trạng thái: Accepted

### D-010 — Điều khiển Editor bằng MCP for Unity của CoplayDev, gỡ MCP cũ (2026-11-06)
- Bối cảnh: MCP cũ (`com.unity.ai.assistant`, tool `Unity_RunCommand`) rớt cổng mỗi lần compile hoặc vào Play và chỉ chạy được lệnh C#. User yêu cầu đổi sang CoplayDev để có tool riêng cho scene, GameObject, console, camera.
- Quyết định: thêm `com.coplaydev.unity-mcp` từ `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0` (khớp server `mcpforunityserver==10.3.0`), gỡ `com.unity.ai.assistant`. Không package nào khác phụ thuộc nó (kiểm `packages-lock.json`). CLI `unity` (`com.unity.pipeline`) vẫn là công cụ chính.
- Lý do / đánh đổi: tool có kiểu rõ hơn. Đánh đổi: package git cần mạng khi cài; cầu nối phải bật lại sau khi Editor mở; `run_tests` PlayMode của MCP không chạy được ở đây. Nâng bản thì đổi tag và `mcpforunityserver` cùng lúc.
- Trạng thái: Accepted

### D-009 — Công cụ thử tự động: seam save, hai assembly mới, chỉ vòng Combat (2026-11-04)
- Bối cảnh: mỗi lần playtest tay phải nhớ nhiều bẫy (save thật bị ghi, `runInBackground` lọt vào `ProjectSettings`, ảnh 16:9 méo, bấm xuyên popup). Roadmap chốt làm công cụ ngay sau Combat; spec và kế hoạch user duyệt 2026-11-03.
- Quyết định: (1) `GameBootstrap.SavePathOverride` là chỗ duy nhất trong mã game cho phép đổi nơi lưu (null = đường dẫn thật; người đặt phải tự trả null). (2) Hai assembly mới: `BunDauPeo.PlaytestKit` (`Playtest/`, `UiDriver` và `ScreenCapture1080`, không tham chiếu assembly game, `defineConstraints` `UNITY_EDITOR || DEVELOPMENT_BUILD` nên bản phát hành không chứa nó) và `BunDauPeo.PlayModeTests` (tách khỏi `Tests` vì Test Framework chỉ coi assembly Editor-only là EditMode). (3) Công cụ chỉ mượn `PlayerSettings.runInBackground` rồi trả (giá trị gốc nằm trong `SessionState`, trả khi về Edit Mode); không đổi `ProjectSettings`. (4) `BootScenePlayMode` đặt `playModeStartScene = null` khi có `-runTests` (L-023). (5) Smoke test chỉ phủ vòng Combat, không phủ Gacha, Restaurant, AFK, Reset Save Data.
- Ngoại lệ với [D-005](#d-005--reset-save-data-xoá-toàn-bộ-dữ-liệu-đã-lưu-luôn-hỏi-xác-nhận-2026-10-31) (user chốt 2026-11-06): Reset Save Data (menu Editor và panel DEV) **giữ** thư mục `playtest-backup/`. Nó là lưới an toàn của người thử, không phải dữ liệu của người chơi; `Restore Save` sau Reset hồi lại save cũ, đó là chủ ý. Có test `ResetDeleteAll_KeepsPlaytestBackup`.
- Lý do / đánh đổi: seam là cách nhỏ nhất để test không chạm save thật, kiểm bằng băm save thật ở TearDown. Đánh đổi: static `SavePathOverride` sống qua lần Play khi tắt domain reload; `DevOverlay` không có trong test PlayMode nên cú bấm nút DEV chưa được phủ (L-024); smoke test phụ thuộc thứ tự màn trong catalog. Thoát hẳn Play rồi mở lại để kiểm save vẫn là việc của người thử. Chi tiết: [spec](../superpowers/specs/2026-11-03-playtest-tools-design.md).
- Trạng thái: Accepted

### D-008 — Thể lực trừ ngay khi vào trận, tối đa 100, không hoàn (2026-11-03)
- Bối cảnh: spec Combat duyệt 2026-11-02 đặt thể lực tối đa 60, boss 15 và **chỉ trừ khi thắng** (thua, bỏ cuộc, tắt app không mất). Ngày 2026-11-03 user đối chiếu master plan (mục 20.7: stamina 100, hồi 1 mỗi 5 phút kể cả lúc đóng, 10 mỗi màn chiến đấu, "trừ một lần lúc bắt đầu hợp lệ; không hoàn khi thua/rút/tắt; truyện 0") và chốt theo đó. Việc này chưa chạm code: Task 1–2 mới có số mặc định 60 và 15 trong config và asset mẫu, Task 11 trở đi chưa làm.
- Quyết định: tối đa **100**; hồi 1 điểm mỗi 5 phút theo giờ server (Online đợt 2: server trừ và hồi, máy chỉ hiện; trước đó theo giờ máy), kể cả khi tắt game; mỗi màn đánh tốn **10**, kể cả boss; màn cốt truyện tốn 0. Trừ **một lần ngay khi vào trận hợp lệ** và lưu ngay; thua, bỏ cuộc, tắt app giữa trận đều không hoàn; "Thử lại" là lần vào mới, trừ lại. Không mua bằng Gem (giữ như cũ). Thưởng và mọi luật khác của spec giữ nguyên. Cài đặt: mọi trận thật vào qua `CombatService.EnterStage` (kiểm hết, rồi trừ và lưu một lần; lưu thất bại thì hoàn đúng như cũ và không cho vào); dải DEV "Chiến đấu thử" dùng `StartBattle`, không trừ, không thưởng; `CompleteBattle` chỉ trao thưởng cho trận đã trả thể lực.
- Lý do / đánh đổi: nếu chỉ trừ khi thắng thì người chơi thoát ra khi sắp thua để giữ thể lực, mà trận không khôi phục được nên không có cách chặn khác. Trừ lúc vào thì thể lực là giá một lần thử và khớp master plan. (Chưa quyết, thuộc D-007: có bán hay thưởng thể lực hay không; luật hiện hành là không mua bằng Gem.) Đánh đổi: (1) thua là mất 10 thể lực, đội yếu bị phạt nặng hơn; (2) mọi màn cùng giá nên màn 1-5 luôn là chỗ cày tốt nhất, tối đa khoảng 2.880 Gem và 2.880 Material mỗi ngày, cao hơn ước lượng cũ (khoảng 1.900), cần xem ở playtest 3 (spec mục 9); (3) thêm một lần ghi save lúc vào trận; (4) không lưu được thì không chơi được, thay vì cho chơi mà thể lực có thể quay lại; (5) phải sửa số mặc định đã làm và chuyển asset mẫu cũ (kế hoạch Task 11).
- Trạng thái: Accepted. Nguồn: master plan mục 20.7; [spec Combat](../superpowers/specs/2026-11-02-combat-design.md) mục 4.5 và 4.7.
- **Sửa đổi 2026-11-24 (Online đợt 3, user duyệt):** 100 vẫn là mức **hồi tự nhiên**; thể lực nhận từ thưởng (Nhiệm vụ khung giờ) được **vượt trần tới 999**, mỗi ngày nhận thêm tối đa 200. Đang trên 100 thì không hồi thêm và không bị kéo về 100: từ 250 vào trận (−10) còn 240, `Settle` giữ nguyên; xuống dưới 100 thì hồi lại như cũ. Phần nhận quá 999 bị mất, máy hỏi xác nhận trước (hộp "Thể lực sắp vượt giới hạn"). Hệ quả cân bằng: người nhận đủ thưởng có thể vào nhiều trận liền hơn mà không chờ hồi; theo dõi ở playtest. Nguồn: [spec đợt 3](../superpowers/specs/2026-11-21-online-3-design.md) mục 5.4 và 8.5.

### D-007 — Android trước, tải miễn phí, có mua trong game và quảng cáo thưởng (2026-11-02)
- Bối cảnh: [D-003](#d-003--offline-mobile-màn-ngang-không-nạp-tiền-thật-2026-10-30) chọn offline và không IAP. User duyệt đổi hướng kiếm tiền khi cập nhật master plan.
- Quyết định: Android là nền tảng đầu tiên; game tải miễn phí; nguồn thu là gói Gem, thẻ tháng, gói tân thủ, gói nhân vật khởi đầu và quảng cáo thưởng. Quán, chiến đấu và gacha vẫn chạy offline; mua và xem quảng cáo cần mạng. Màn ngang và save cục bộ giữ nguyên.
- Lý do / đánh đổi: có doanh thu để duy trì dự án. Theo D-003, phải xét lại `Wallet`, gacha và save khi làm spec: cách trao Gem sau khi mua (chống mất/nhận trùng), Reset Save Data với quyền lợi đã mua, chống sửa save. Chưa quyết, ghi `TODO(user)` ở [game-design.md](../design/game-design.md#kiếm-tiền).
- Cập nhật 2026-11-13: quán, chiến đấu, gacha không còn chạy offline ([D-014](#d-014--online-bằng-unity-gaming-services-phải-có-mạng-mới-chơi-2026-11-13)); nạp tiền và quảng cáo làm sau 31/12.
- Trạng thái: Accepted (hướng; chi tiết chờ spec)

### D-006 — Chưa dùng CI chạy test Unity (2026-10-31)
- Bối cảnh: cân nhắc GitHub Actions chạy test EditMode. Image Unity 6000.3.15f1 của game-ci có sẵn, nhưng máy user dùng license Personal kiểu mới (không có `Unity_lic.ulf`), mà kích hoạt thủ công cho Personal đã bị Unity bỏ.
- Quyết định: không làm CI (user chốt). Test chạy trên máy trước mỗi commit/push như hiện nay.
- Lý do / đánh đổi: dự án nhỏ, một người làm; CI cần runner tự host hoặc tài khoản Unity riêng (vùng xám điều khoản). Mất khả năng bắt lỗi "thiếu file chưa commit" trên bản clone sạch. Xét lại khi có nhiều người hoặc nhiều session làm song song; hướng đã tra: runner tự host dùng `unity test`, hoặc `RageAgainstThePixel/activate-unity-license` với tài khoản CI riêng.
- Trạng thái: Accepted

### D-005 — Reset Save Data xoá toàn bộ dữ liệu đã lưu, luôn hỏi xác nhận (2026-10-31)
- Bối cảnh: user muốn đưa game về mặc định bằng một nút thay vì xoá file tay, và nút phải có hiệu lực với **mọi thứ đã lưu**, kể cả dữ liệu các tính năng thêm về sau.
- Quyết định: menu Editor `Tools/BunDauPeo/Reset Save Data...` (`ResetSaveData.Run`) và lõi `GameSession.ResetToDefaults()` cho nút trong game (làm ở UI hub). Chưa xác nhận thì không xoá gì. Reset xoá mọi file `save.json.*` (`.bak`, `.tmp`, `.corrupt`) rồi file chính, ghi đè cả `PlayerSave` bằng `new PlayerSave()`, cấp lại đồ game mới, lưu, rồi báo `Wallet.Changed` và `Roster.Changed`.
- Luật cho code về sau (**bắt buộc**):
  1. Dữ liệu cần lưu chỉ nằm trong `PlayerSave` (và từ đợt 2 Online, `ServerState` do server ghi) và đi qua `SaveService`. Không dùng `PlayerPrefs` hay file riêng; nếu bắt buộc thì phải thêm vào đường reset và có test. Ngoại lệ: token phiên mà SDK Authentication của UGS tự cất trong `PlayerPrefs` (dữ liệu của SDK, không phải của người chơi; Reset giữ nó để giữ ID, Xoá tài khoản xoá nó).
  2. Field mới của `PlayerSave` phải có giá trị khởi tạo đúng cho game mới, vì reset ghi đè bằng bản mặc định.
  3. Trạng thái chạy nằm ngoài `PlayerSave` (ví dụ simulation của quán, bộ đếm AFK trong bộ nhớ) phải tự reset khi `ResetToDefaults()` chạy; thêm cách nghe sự kiện reset khi các tính năng đó ra đời.
  4. Đang Play thì phải reset qua session đang chạy, không xoá file ngầm, nếu không `OnApplicationQuit` ghi lại dữ liệu cũ.
  5. (Online, [D-014](#d-014--online-bằng-unity-gaming-services-phải-có-mạng-mới-chơi-2026-11-13)) Reset gọi `ResetPlayer` trên server **trước** (`GameSession.ResetToDefaultsAsync`); server lỗi thì không xoá gì trên máy, đẩy save chạy lại. Server xong mới xoá máy rồi đẩy save game mới; ID người chơi giữ nguyên. Server xong mà xoá bản lưu trên máy lỗi thì bộ nhớ vẫn về game mới và đẩy bản mới lên, **không bao giờ đẩy save cũ**, đồng thời báo lỗi cho người chơi (user chốt 2026-12-24 "Sửa cả hai"). Đã có lần Reset mất trả lời thì chưa đẩy gì cho tới khi một lần Reset xong hẳn, kể cả lần Thử lại gặp server lỗi. Xoá tài khoản là đường riêng (`AccountDeleter`): xoá trên server rồi tài khoản, xoá bản đệm, về Tiêu đề.
  6. (Online đợt 2) `ResetPlayer` xoá cả khoá `state` (Protected, phần server giữ: Gem, nhân vật, mảnh, sao, thể lực, màn đã qua) lẫn khoá `save`, rồi tạo lại `ServerState` game mới và **giữ mã phiên** của máy đang chơi. Gem chỉ đổi qua `ServerStateApplier` khi áp state server trả về: `Wallet.Add`/`TrySpend` với Gem ném `ArgumentException`.
- Lý do / đánh đổi: phải xoá `.bak`, nếu không `Load` hồi sinh dữ liệu cũ; xoá luôn `.corrupt` nên mất bản cứu hộ cuối, hộp xác nhận nói rõ điều này. File chính xoá sau cùng để lỗi giữa chừng không để lại `.bak` mà mất file chính; xoá thất bại thì bộ nhớ giữ nguyên (chỉ khi reset không qua server; qua server thì theo luật 5).
- Ngoại lệ (user chốt 2026-11-06, [D-009](#d-009--công-cụ-thử-tự-động-seam-save-hai-assembly-mới-chỉ-vòng-combat-2026-11-04)): thư mục `playtest-backup/` của công cụ thử (Editor) không bị reset xoá. Chỉ áp dụng cho thư mục đó, nằm ngoài `PlayerSave`; không mở rộng cho file riêng của tính năng.
- Trạng thái: Accepted

### D-004 — Company `Sweet-Yuu`, product `BunDauPeo` (2026-10-30)
- Bối cảnh: template đặt `DefaultCompany` / `My project (1)`; `Application.persistentDataPath` (nơi lưu `save.json`) suy ra từ hai tên này.
- Quyết định: `companyName = Sweet-Yuu`, `productName = BunDauPeo`. Save nằm ở `%USERPROFILE%\AppData\LocalLow\Sweet-Yuu\BunDauPeo\` trên Windows. Không đổi Bundle Identifier.
- Lý do / đánh đổi: đổi sau khi có save thật thì save cũ bị bỏ lại ở thư mục cũ, nên chốt trước khi có người chơi. `Setup Project` đặt lại hai giá trị này mỗi lần chạy.
- Trạng thái: Accepted

### D-003 — Offline, mobile màn ngang, không nạp tiền thật (2026-10-30)
- Bối cảnh: game gacha thường cần server để chống gian lận; template đang cho phép xoay cả màn dọc.
- Quyết định: chơi offline, save JSON cục bộ, roll gacha trên máy, không IAP. Player Settings chỉ cho phép màn ngang.
- Lý do / đánh đổi: không cần server và backend. Người chơi có thể sửa save hoặc chỉnh đồng hồ để gian lận, chấp nhận được vì không có tiền thật. Nếu thêm IAP phải xét lại `Wallet`, gacha và save.
- Trạng thái: Superseded by D-007 và D-014 (D-007: phần "không IAP"; D-014: "offline", "save JSON cục bộ", "roll gacha trên máy"; màn ngang vẫn giữ)

### D-002 — Folder theo tính năng, asmdef riêng, không event bus (2026-10-30)
- Bối cảnh: game gồm nhiều hệ thống làm lần lượt, cần giữ chúng không dính nhau.
- Quyết định: mỗi tính năng một folder và một assembly, chỉ phụ thuộc `Core` và `Characters`. Dùng `event` C# trên service, `ServiceLocator` cho view, không DI container, không event bus chung.
- Lý do / đánh đổi: compiler chặn phụ thuộc chéo. Sau khi đặt `StageDefinition` vào Combat và `UpgradeDefinition` vào Restaurant, không tính năng nào cần nghe tính năng ngang hàng, nên event bus là thừa. Thêm event bus khi xuất hiện nhu cầu thật. Chi tiết: [spec](../superpowers/specs/2026-10-30-foundation-architecture-design.md).
- Trạng thái: Accepted

### D-001 — Dùng Unity 6 + URP 2D + Input System (2026-10-30)
- Bối cảnh: khởi tạo dự án từ template 2D (URP).
- Quyết định: giữ Unity 6000.3.15f1, URP Renderer2D, Input System mới.
- Lý do / đánh đổi: là mặc định của template; không có lý do đổi khi chưa có code.
- Trạng thái: Accepted

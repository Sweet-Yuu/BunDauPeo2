# Bảng điều hành

> **Đọc khi:** mở kênh 👑 CEO, hoặc cần biết ai đang giữ khoá Unity.
> **Cập nhật khi:** mở/đóng luồng hay Leader, cấp/nhả khoá Unity, user chốt việc giữa các luồng. Chỉ 👑 CEO ghi. Giữ ngắn: chi tiết nằm trong file luồng.

_Cập nhật 2026-11-30 bởi 👑 CEO #1._

## Nền

`main` ở `54dd0be` (PR #22 Online đợt 2 merge 2026-11-21, user playtest đạt; trước đó PR #20 mô hình studio mới): Foundation, Gacha, Restaurant, Combat, công cụ thử, layout theo ảnh tham khảo, Build Android thử, Song ngữ, Nâng sao, UI hub 3 đợt, Online đợt 1 (PR #18), Release prep R1 (PR #19). Test: 944 EditMode + 41 PlayMode + `dotnet test` 3/3.

**Bản web test (user chốt 2026-12-10):** test trên web thay APK; bản web chạy **offline** bằng `LocalGameServer` ([D-018](../decisions/decisions.md)), chưa nối UGS. Bản test được dùng hình `_PH`, chưa có âm thanh; bản demo công khai vẫn phải đủ hình, âm thanh, hiệu ứng. Chỉ tiêu demo (nháp 👑, chờ user duyệt cùng spec): chạy Chrome/Edge PC không lỗi đỏ, ≤ 50 MB nén, ≥ 30 khung/giây; vòng chính bằng chuột; quán đủ (9 mục chất lượng, nâng cấp, sàn/sân theo cấp, khách quen + thân thiết + sự kiện, 3 mini game, Cốt truyện); chiến đấu (chương/màn, đội, tự động, nâng sao, cấp); nhiệm vụ, hộp thư, quà, Reset; ẩn đúng mục tài khoản. Sau khi đạt và user duyệt mới chuyển online (merge #27, deploy `development`, Combat 2-S). **Spec web test offline user duyệt 2026-12-10** (`6c5f50f` trên `claude/web-demo-spec-dfa77e`, gồm Chỉ tiêu demo 6 nhóm, khung 1280×720). Bước kế: 🧭 Nội dung game nhường khoá Unity sau phiên 🔨 đang chạy (nếu có) → 🧭 Phát hành giao 1 phiên 🔨 build thử web trên `feature/web-demo` cắt từ `feature/restaurant-tilemap` mới nhất → trả khoá cho 🧭 Nội dung game.

**Bản web itch.io (user chốt 2026-12-04):** là **bản demo, không cập nhật**, chủ yếu để người chơi thử tính năng; **phải chơi được bằng chuột máy tính** (lăn chuột cuộn danh sách và zoom quán, kéo, giữ chuột thay giữ tay…); phần nào không cần trên web thì **báo user trước** khi bỏ/ẩn. User chọn 2026-12-04: **ẩn trên web** dòng Liên kết tài khoản (kể cả thư nhắc liên kết) và nút Xoá tài khoản; **giữ** nút "Sắp có", đổi tên, Reset Save Data; hộp "Cần cập nhật" trên web đổi chữ thành "Bản demo đã kết thúc" (server nâng `MinProtocolVersion` tự do, không giữ tương thích cho demo). Trạng thái 2026-12-04: chưa build lần nào, chưa có kênh; nén WebGL đang Brotli mặc định (chưa hợp itch.io); UGS trên WebGL chưa thử; cần `production` deploy + PR #27 và Vẽ lại quán merge trước bản demo. **LUẬT BUILD WEB (user chốt 2026-12-04, thay "mở khi rảnh khoá"): chỉ build lên web khi game đã đủ tính năng cần thiết ban đầu, chạy được, có đủ hình, âm thanh và hiệu ứng yêu cầu** (bản web là bản test lấy dữ liệu trước CH Play); **trừ khi user yêu cầu build**, không build kể cả build thử. 🧭 Phát hành chỉ giữ spec/kế hoạch (docs), không giao 🔨, không giữ khoá. Spec + kế hoạch build thử web (6 task, 1 phiên 🔨) xong 2026-12-04 trên `claude/web-demo-spec-dfa77e`, có khối "Điều kiện bắt đầu build"; **user chưa duyệt spec** (chữ "Bản demo đã kết thúc" còn sửa được). User chọn thêm (kênh 🎨): **ẩn cả nút «Đăng nhập» ở màn Tiêu đề trên web**. Nén chốt **Gzip + Decompression Fallback**; bản demo cuối phải thử upload thật lên itch.io. ~~User 2026-12-04: mở khi rảnh khoá~~ → 🧭 Phát hành mở ngay (chỉ docs: kế hoạch build thử web); 🔨 build thử web (1 phiên ngắn, server `development`) nhận khoá **ngay sau phiên 🔨 Vẽ lại quán đang chạy**, trước Combat 2-S.

**Lịch** (user chốt 2026-11-16): itch.io giữa T12, đủ tính năng ~~31/12~~ **lùi, ngày mới chưa chốt** (user chọn 2026-11-30 để làm cả Vẽ lại quán lẫn Combat Ẩm Chiến); CH Play thử kín ~~12–13/12 (hạn cứng 15/12)~~ và công khai ~~đầu T1/2027~~ **lùi theo, ngày chưa chốt** (user 2026-11-30; đường găng vẫn là 12 người opt-in → 14 ngày thử kín trước công khai). Thứ tự cắt khi trễ: Hộp quà → Nhiệm vụ ngày → dời ngày công khai.

## Khoá Unity

**Mở lại 2026-12-02 (user chọn Vẽ lại quán trước).** Đang giữ khoá: **🧭 Phát hành · 🔨 build thử web** (cấp 2026-12-10 sau `cbce856`, nhánh `feature/web-demo`; xong trả 🧭 Nội dung game). Trước đó: **🧭 Nội dung game** (trả lại 2026-12-04 sau khi user dừng build web; 4 phiên 🔨 sửa UI sau test APK; **2026-12-09 user chốt thiết kế lại quán** ([spec](../superpowers/specs/2026-12-09-restaurant-redesign-design.md) bản 2 `1bbb135`): sàn bình hành thay sàn thoi ([D-017](../decisions/decisions.md)), bỏ hệ số chất lượng AFK (cố định 0,3), bỏ nút Thu AFK, bỏ "!" và Xử lý sự cố, khách iconic + mini game (Lật hình, Nối cặp bằng hình, Wordle tiếng Anh), cấp 21–40 để sau 31/12; 🔨 Phiên 2b đổi sàn rồi các phiên khác lần lượt, giữ một khoá; Combat 2-S chờ sau). **Kiểm UI chỉ ở 16:9** (user 2026-12-09, luật ở [unity-workflow](../guides/unity-workflow.md)). Trước đó: **🧭 Nội dung game · 🔨 Vẽ lại quán** (D xong `de1af0f`/`b965eb4`, APK đã cài máy user) (cấp 2026-11-30, phiên 1 mở 2026-12-02; kế hoạch đã sửa `fb16b90` trên `docs/tilemap-noi-that-spec`; cắt `feature/restaurant-tilemap` từ `origin/feature/chapters` mới nhất nếu #27 chưa merge, đã merge thì từ `main`). PR #27 Nhiều chương (`feature/chapters`; playtest ca 3, 5, 6, 7 + UGS chưa chạy) chờ user merge. Thời tiết merge (PR #26), Online đợt 4 merge (PR #25). Sau Vẽ lại quán: **🔨 Combat 2-S** (server, Task 8, 1 phiên: sao ở server, `ProtocolVersion` 3→4, `MinProtocolVersion` giữ 3) → **🔨 Combat 2** (client, Task 1–7). Đủ điều kiện 2026-12-01: nhánh `docs/combat-aura-spec` (từ `main` `37bca23`, `0f5210c`), 🧭 Online đã đọc, user duyệt ảnh hàng ngang + Chọn Lõi + sửa game-design/vision. Deploy module chỉ sau khi PR #27 + Vẽ lại quán merge (dựng từ `main` đủ), trước khi phát client mới; development cần user cho phép trong kênh 🔨, production riêng. Merge có thể xung đột nhỏ `game-design.md`/`roadmap.md` với PR #27. **Mùa 1 = chỉ Chương 1, chia nhỏ thành chapter** (user 2026-11-30). **Playtest Vẽ lại quán 2026-12-03:** nhánh thêm Gacha/Hồ sơ/Căn khung + 3 phiên 🔨 nhỏ (Gacha đổi chỗ nút, Alerts cuộn, Mail/Nhiệm vụ/Shop toàn màn) + phần C (nút Xây dựng ra ngoài) → PR Vẽ lại quán lớn hơn, vẫn sau #27. **Phần D ĐỔI LUẬT (user 2026-12-03):** nhân viên ≤5, vai tự động, trạm trống tốc độ gốc, có nhân viên thì sự cố tự giải quyết; **bỏ loại trừ đội/quán** (nhân vật vừa đánh vừa làm quán); quán to hơn (lưới + scale). Spec `docs/build-mode-staff-spec`; chờ user duyệt chữ vision.md:12/:50 + cân bằng thu nhập trước khi giao 🔨. Cốt truyện comedy chờ user chốt chapter, chưa vào hàng khoá. Mốc đủ tính năng, thử kín CH Play, công khai: lùi, chưa có ngày.

## Luồng

| Luồng | File | Leader | Bước kế |
|---|---|---|---|
| 🌐 Online | [streams/online.md](streams/online.md) | 🧭 Online #1 `local_ced3c354-9202-4fa5-a75d-2a562249beef` | Đợt 4 Hộp quà merge (PR #25, `8ab0757`, 2026-11-28; đợt 3 PR #23). Còn: kiểm tay mục 5 (hai máy), 9 (JSON sai trên Dashboard), tắt mạng thật; nội dung quà thật cho 31/12; minor review 3, 5–9, 11–13; deploy production cần user cho phép |
| 🚀 Phát hành | [streams/release.md](streams/release.md) | chưa mở | R2 khi có khoá upload + icon |
| 🍜 Nội dung game | [streams/content.md](streams/content.md) | 🧭 Nội dung game #1 `local_95aae363-67d6-40fa-8849-673dbe1f854c` (mở 2026-11-21) | Ba spec user duyệt, 🔨 xếp hàng khoá Unity sau Cấp nhân vật, làm lần lượt vì chung PlayerSave/ProjectSetup/RestaurantSceneBuilder: (1) Thời tiết (`docs/thoi-tiet-spec`, 4 task, 2 phiên); (2) Cốt truyện: **tạm dừng** (user đổi cốt truyện 2026-11-26, tóm tắt `docs/design/story-core.md`; hệ thống hội thoại spec cũ mục 3–6 còn dùng; chờ user chia chương rồi 🎨 viết lại); (3) Vẽ lại quán tilemap + Nội thất 8×8 (`31f8ba4` trên `docs/tilemap-noi-that-spec`, 4 task tối thiểu + 2 đầy đủ, 3 phiên; cảnh cũ cất vào `Restaurant/Prefabs/_Old/`). Shipper: chưa spec; user chốt 2026-11-23 chờ O3 xong, CEO ước lượng tốc độ rồi mới quyết mở spec; cắt trước nếu trễ |
| 🧩 Nhân vật | [streams/characters.md](streams/characters.md) | 🧭 Nhân vật #1 `local_6be8b17d-59b0-47a3-bdcd-45aeda92edc8` (mở 2026-11-21) | Cấp nhân vật merge (PR #24, `4cea38c`, 2026-11-26). Chưa thử: tiếng Việt, Reset Save, tab Sao, thua trận, Android thật. Trang bị sau 31/12 |
| 💰 Kiếm tiền | chưa có | chưa mở | sau 31/12 |

## Kênh đứng lâu

- 👑 CEO #1: `local_f5d6363f-7bba-4fa7-8094-160219c34ff2`.
- 📋 Thư ký #2: mở 2026-11-16 dưới CEO (id trong group `👑 BunDauPeo · CEO`). Thư ký #1 (`local_44aa4230-…`) nghỉ.
- 🎨 Nội dung game · Ý tưởng (trước là 🎨 Game designer): `local_e53e2e08-d782-488d-bfd6-efd6c42a0b13`, sửa `docs/design/*` cho mọi luồng tới khi luồng có designer riêng. Nằm lồng dưới 🎯 Điều phối #2 trong group `🗄️ … Cũ`; agent không tách được, user tách tay (chuột phải → Detach) nếu muốn.
- 📐 Online đợt 2 (`local_c1f2182d-…`): giữ worktree `online-2-plan`, đừng archive trước khi nhánh đó merge.

## Chờ user (giữa các luồng)

- Xem ngưỡng dung lượng/hiệu năng CEO đề xuất ở [performance.md](performance.md); chưa đo lần nào. Đề xuất đo nền trong Editor ngay sau Online O2-a.
- Phát hành: U3 khoá upload, U5 deploy production, U7 icon PNG, U9 thử save trên điện thoại, D-015 → Accepted, tài khoản Play Console (trước 30/11), email hỗ trợ.
- Ảnh `ReferenceImages/hub-missions.jpg`, `ReferenceImages/hub-presents-popup.jpg` trước spec Online đợt 3/4.
- Online đợt 3 (`bc7b187`, chưa PR), user trả lời trong kênh 🧭 Online: cho phép deploy `development` (Task 5), plugin Google Play Games + Play Console/OAuth (Task 10, dính tài khoản Play Console trước 30/11), xem lại D-008, bật đăng nhập tên + mật khẩu trên Dashboard UGS.
- Đăng nhập Google (O3-c Task 10): user chốt 2026-11-24 dời sang sau, không vá gradle, không lên Unity 6.5 (plugin cần 6.5+). Cần trước CH Play công khai; itch.io 31/12 không cần.
- APK Development 54,3 MB, +18% so với 2026-11-07 (vượt ngưỡng 10%; gồm Online đợt 1–3, chưa tách nguyên nhân): kiểm ở 🚀 Phát hành trước thử kín.
- Thứ tự khoá Unity sau PR #22 (user chốt 2026-11-21): Online O3-a → O3-b → O3-c → Cấp nhân vật #1 → #2 → Thời tiết → Cốt truyện → Vẽ lại quán. Cấp nhân vật cắt nhánh từ nhánh O3 (hoặc `main` sau khi O3 merge) vì sửa cùng `CompleteStage`/`GameData`. Tab Thành tựu: luồng Online, sau 31/12 (user chốt 2026-11-21).
- Cốt truyện (2026-11-30): user đổi sang **comedy thuần**, bỏ hướng bi kịch/hồi ức/tha thứ–căm thù; nháp mới ở Google Doc thẻ "Cốt truyện comedy" (🎨), chờ user chọn rồi chốt từng chapter. Khi chốt: sửa `vision.md` dòng Cốt truyện Ch1, xem lại tên/tone nhân vật gacha và quái (đụng Gacha/Nhân vật). Hệ thống hội thoại (spec cũ mục 3–6) và Combat nhiều chương không đổi. Tên vương quốc gần thương hiệu giữ nguyên (comedy).
- Giá nâng cấp (quán bằng Material, nhân vật bằng Coin) mới nằm ở `ideas.md`, chưa xếp roadmap.

## Lưu ý vận hành

- `unity run` (Rebuild/Setup) hay bị chặn quyền; user duyệt trong kênh 🔨.
- Turn do kênh khác bắt đầu thì chỉ đề xuất thẻ phiên, không tự mở kênh.
- Group `🗄️ BunDauPeo · Cũ (chờ archive)` chứa ~55 phiên cũ; archive dần khi user đồng ý.
- Worktree cũ `.claude/worktrees/jolly-tharp-ad3076` (nhánh `docs/release-prep`, đã merge) có thể dọn.

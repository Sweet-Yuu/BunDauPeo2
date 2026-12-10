# Kế hoạch: bản web test offline (WebGL)

> **Đọc khi:** nhận việc này (🔨 Kỹ thuật, luồng Phát hành). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-04-web-demo-trial-design.md](../specs/2026-12-04-web-demo-trial-design.md). Viết lại 2026-12-10 theo [D-018](../../decisions/decisions.md) (offline bằng `LocalGameServer`). **Chỉ giao 🔨 sau khi user duyệt spec** (gồm mục 3 "Chỉ tiêu demo"). Điều kiện build cũ ("chỉ khi đủ tính năng") đã bị thay: user yêu cầu build bản test.

## Trước khi bắt đầu
- **Một phiên 🔨**, `use_worktree: false`, cần **khoá Unity**: 🧭 xin 👑 sau khi user duyệt spec (🧭 Nội dung game đang giữ, sẽ nhường một phiên).
- **Nhánh code:** `feature/web-demo`, cắt từ `feature/restaurant-tilemap` mới nhất (PR #27 chưa merge; web không chờ nó). Đã merge vào `main` thì cắt từ `main`. Kiểm `git log origin/main` trước. Tên file/class trong spec đã kiểm lại ở db12129; Grep lại ở nhánh gốc của bạn.
- Lesson: `Grep "#build" docs/lessons/lesson.md -A 4` (L-040 setter ghi rác vào `ProjectSettings.asset`, L-046), `#ui` (L-045 lăn chuột, L-054), `#input`, `#script`.
- Model: **Sonnet 5.5 high** cả phiên. Task 1 (chọn `LocalGameServer` thay UGS) **không** đụng luật save/server, chỉ đổi chỗ chọn máy chủ. **Nếu Task 4 buộc sửa save hoặc server thì dừng và báo, không sửa** (user giao sau thì Opus 5.5 high).
- Chạy lệnh dài (build) ở nền; build WebGL IL2CPP lần đầu có thể mất vài chục phút.
- Không build lại bằng tay trong Editor đang mở (đổi target trước mặt user); chỉ qua `unity build`.
- Không có subagent song song (cùng một Unity).
- **Không làm:** deploy server, đụng `production`, đăng công khai (tải lên itch.io chỉ khi user bảo, để riêng tư), sửa luật chơi, thêm package, ẩn thêm ngoài danh sách trong spec mục 2, tối ưu batch/quán, sửa lăn chuột/save ngoài báo cáo.

## Tasks (tuần tự, mỗi bước test xanh)
- [ ] **1. Máy chủ Local trên web + ẩn theo `UNITY_WEBGL` + khoá chữ** (spec mục 6). Test đỏ trước: `ServerChoiceTests` thêm ca `isWeb` (trả `null`), hàm chọn hiện/ẩn nhận `bool isWeb` kiểm cả hai giá trị; `UiTextTests` cho `online.demo_ended_title/body` VI+EN; `HardcodedTextTests` xanh. Sửa: `ServerChoice.Create` (+ comment đầu file), `ProfilePopup.RefreshAccount`, `OnlineStartup` (không đưa `LinkAccountMailSource` khi web), `MenuView.OnEnable` (`_deleteAccountButton`), `TitleView` (`_accountButton`), `OnlineOverlay.ShowTooOld` + khoá mới ở `UiText.Online.cs`. Cờ dùng chung một chỗ (`Core/Scripts`). Android/Editor không đổi hành vi (UGS vẫn dùng ở Android). Chạy EditMode đủ bộ.
- [ ] **2. Cấu hình nén, 16:9 + script build WebGL** (spec mục 4, 5, 7). `ProjectSetup.ApplyBuildSettings`: Gzip, Decompression Fallback bật, 1280×720; **`git diff ProjectSettings` chỉ đổi đúng các dòng định đổi** (L-040), rác thì trả bằng `SerializedObject`. `Assets/_Project/Editor/WebGLBuild.cs` theo mẫu `AndroidBuild`: `Problems(Config)`, `Build()` (Development), `BuildRelease()` (không Development), mã thoát, ghi dung lượng thư mục. Test `WebGLBuildTests` kiểu `AndroidBuildTests` (cấu hình đúng thì `Problems` rỗng, từng lỗi bị bắt).
- [ ] **3. Build Development WebGL và chạy local.** `unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.Build --output-path ../../bdp_BunDauPeo/web/dev --log-file ../../bdp_BunDauPeo/web/build-dev.log` (kiểm cờ bằng `unity build -h`, đừng đoán). Thành công khi mã thoát 0, log có dòng `OK`, thư mục ra có `index.html`. Chạy `python -m http.server <cổng> --directory ../../bdp_BunDauPeo/web/dev` ở nền.
- [ ] **4. Kiểm trong trình duyệt** (bảng mục 7). Chrome (Edge nếu có), đọc console, ghi từng dòng đạt/không: vào game offline, save qua F5 và đóng tab, Reset xoá sạch, AFK sau khi tab ở nền, lăn chuột/zoom/kéo/giữ chuột, ẩn đúng, lỗi console. Đo khung hình bằng bộ đếm `requestAnimationFrame` hoặc DevTools Performance (Lobby, quán, trận, Gacha), ghi số. **WebGL không khởi động hoặc crash thì dừng, ghi lỗi nguyên văn, báo user và 🧭, không tự vá.** Lệch lăn chuột: ghi con số, không chỉnh.
- [ ] **5. Đo dung lượng và cập nhật docs.** Build **Release** WebGL (`WebGLBuild.BuildRelease`, ra `.../web/release`) chỉ để đo, không chạy: ghi tổng và từng file `.data.gz`, `.wasm.gz`, `.framework.js.gz` (≤ 50 MB nén). Thêm hàng vào Sổ đo ở [performance.md](../../studio/performance.md) (dung lượng, fps đã đo, số batch quán đã biết, ghi "chưa đo" cho phần chưa đo). Thêm lệnh build WebGL vào [unity-workflow.md](../../guides/unity-workflow.md) cạnh bảng lệnh Android kèm dòng "WebGL thành công khi…". Ghi lesson nếu có bẫy (`UNITY_WEBGL` và test, IndexedDB, header nén). Sửa dòng "Bản web test" ở board nếu `UNITY_WEBGL`/D-018 có chi tiết cần thêm (🧭 ghi board; 🔨 chỉ báo).
- [ ] **6. Báo cáo cuối kênh** (mẫu [brief.md](../../studio/brief.md)): **chạy hay không chạy trên web**, từng dòng bảng mục 7 đạt/không, bảng chỉ tiêu demo mục 3 (đạt/chưa/chưa đo), dung lượng Release, fps, độ nhạy chuột, hộp "Bản demo đã kết thúc" chưa kiểm hiển thị (không kích được offline), việc còn lại (mục 8 spec). Gửi 📋 và kênh mở mình.

## Chia phiên
Một phiên 🔨 đủ (6 task, build chiếm phần lớn thời gian). Nếu Task 4 dừng (không khởi động), phiên kết thúc ở báo cáo với phần đã có; **không** mở phiên sửa trước khi user quyết.

## Review Focus
Web dùng `LocalGameServer` và Android vẫn UGS (D-014); ẩn đúng bằng `#if UNITY_WEBGL` (Android/Editor không đổi hành vi, test hiện có xanh); `ProjectSettings` chỉ đổi đúng dòng định đổi; không thêm package; không deploy, không đăng công khai; chữ "Cần cập nhật" ở Android vẫn nguyên; Reset trên web xoá sạch (D-005).

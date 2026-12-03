# Kế hoạch: build thử web (WebGL)

> **Đọc khi:** nhận việc này (🔨 Kỹ thuật, luồng Phát hành). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-04-web-demo-trial-design.md](../specs/2026-12-04-web-demo-trial-design.md). Cần user duyệt spec và đủ "Điều kiện bắt đầu build" trước khi giao.

> **ĐIỀU KIỆN BẮT ĐẦU BUILD (user chốt 2026-12-04, qua 👑):** chỉ giao 🔨 khi game đã đủ tính năng cần thiết ban đầu, chạy được, có đủ hình ảnh, âm thanh, hiệu ứng yêu cầu (bản web là bản test để có dữ liệu trước CH Play), hoặc khi user yêu cầu build. Chưa tới lúc đó thì để nguyên, không xin khoá Unity.

## Trước khi bắt đầu
- **Một phiên 🔨**, `use_worktree: false`, cần **khoá Unity** (CEO cấp khi đủ điều kiện bắt đầu build ở trên).
- **Nhánh code:** `feature/web-demo`. Cắt từ `feature/restaurant-tilemap` nếu PR #27 và Vẽ lại quán chưa merge; đã merge thì cắt từ `main`. Kiểm `git log origin/main` trước. Các dòng/class trong spec lấy ở `feature/restaurant-tilemap`: chạy lại `Grep` ở nhánh gốc của bạn.
- Lesson: `Grep "#build" docs/lessons/lesson.md -A 4` (L-040 setter ghi rác vào `ProjectSettings.asset`, L-046), `#ui` (L-045 lăn chuột, L-054), `#online`.
- Model: **Sonnet 5.5 high** cả phiên. Task 2 chỉ đụng cài đặt build, không đụng save/server nên không cần Opus; **nếu Task 4 buộc sửa save/server hoặc lệnh Cloud Code thì dừng và báo, không sửa** (nếu user giao sau thì dùng Opus 5.5 high).
- Chạy lệnh dài (build) ở nền; build WebGL IL2CPP lần đầu có thể mất vài chục phút.
- Subagent song song: Task 1 và Task 2 độc lập (khác file) nhưng cùng Unity nên **chạy tuần tự**; không có song song.

## Tasks (tuần tự, mỗi bước test xanh)
- [ ] **1. Ẩn theo `UNITY_WEBGL` + chữ "Bản demo đã kết thúc"** (spec mục 5 và 6). Test đỏ trước: hàm chọn hiện/ẩn nhận `bool isWeb`; `UiTextTests` cho `online.demo_ended_title/body` VI+EN; `HardcodedTextTests` xanh. Sửa: `ProfilePopup.RefreshAccount`, `OnlineStartup` (không đưa `LinkAccountMailSource` khi web), `MenuView.OnEnable` (`_deleteAccountButton`), `TitleView` (`_accountButton`), `OnlineOverlay.ShowTooOld` + khoá mới ở `UiText.Online.cs`. Cờ dùng chung một chỗ (`Core/Scripts`). Chạy EditMode đủ bộ (số test ghi vào báo cáo).
- [ ] **2. Cấu hình nén + script build WebGL** (spec mục 4 và 7). `ProjectSetup.ApplyBuildSettings`: `PlayerSettings.WebGL.compressionFormat = Gzip`, `decompressionFallback = true`; **`git diff ProjectSettings` chỉ được hai dòng đổi** (L-040), nếu có rác thì trả bằng `SerializedObject`. `Assets/_Project/Editor/WebGLBuild.cs` theo mẫu `AndroidBuild`: `Problems(Config)` (scene đầu là Boot, scene trong `Assets/_Project/Scenes/`, nén Gzip, fallback bật), `Build()` (Development, ra `../../bdp_BunDauPeo/web/`, mã thoát, ghi dung lượng thư mục) và `BuildRelease()` (không Development, cho Task 5). Test `WebGLBuildTests` kiểu `AndroidBuildTests` (cấu hình đúng thì `Problems` rỗng, từng lỗi bị bắt).
- [ ] **3. Build Development WebGL và chạy local.** `unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.Build --output-path ../../bdp_BunDauPeo/web/dev --log-file ../../bdp_BunDauPeo/web/build-dev.log` (kiểm cờ bằng `unity build -h`, đừng đoán). Build thành công khi mã thoát 0, log có dòng `OK`, thư mục ra có `index.html`. Chạy `python -m http.server <cổng> --directory ../../bdp_BunDauPeo/web/dev` ở nền.
- [ ] **4. Kiểm trong trình duyệt** (bảng mục 7 của spec). Mở bằng trình duyệt trong app hoặc Chrome, đọc console, ghi từng dòng đạt/không. Chụp một ảnh Lobby và một ảnh hồ sơ (không dán vào repo, chỉ nói trong báo cáo). **UGS hỏng ở đâu thì dừng, ghi lỗi nguyên văn, báo user và 🧭, không tự vá.** Lăn chuột/zoom lệch: ghi con số quan sát (nấc lăn → mức zoom), không chỉnh trong phiên này trừ khi sửa một dòng hiển nhiên.
- [ ] **5. Đo dung lượng và cập nhật docs.** Build **Release** WebGL (`WebGLBuild.BuildRelease`, ra `.../web/release`) chỉ để đo, không chạy, không tải lên: ghi tổng và từng file `.data.gz`, `.wasm.gz`, `.framework.js.gz` (tổng nén ≤ 50 MB). Thêm hàng vào Sổ đo ở [performance.md](../../studio/performance.md) (ngày, nhánh, dung lượng; chữ "chưa đo" cho khung/GC). Thêm hai dòng lệnh build WebGL vào [unity-workflow.md](../../guides/unity-workflow.md) cạnh bảng lệnh Android và một dòng "WebGL thành công khi…". Ghi lesson nếu phát hiện bẫy (vd. `UNITY_WEBGL` và test, header nén).
- [ ] **6. Báo cáo cuối kênh** (mẫu [brief.md](../../studio/brief.md)): nêu rõ **chạy hay không chạy trên web**, lỗi UGS nếu có, dung lượng, độ nhạy chuột, những gì còn phải làm cho bản demo cuối (spec mục 8). Hiệu năng: dung lượng Release; khung/GC chưa đo. Gửi 📋 và kênh mở mình.

## Chia phiên
Một phiên 🔨 đủ (6 task, build chiếm phần lớn thời gian). Nếu Task 4 dừng vì UGS, phiên kết thúc ở báo cáo (Task 6 viết phần đã có) — **không** mở phiên sửa trước khi user quyết.

## Review Focus
Ẩn đúng bằng `#if UNITY_WEBGL` (bản Android/Editor không đổi hành vi, test hiện có xanh); nén và fallback khớp spec và `ProjectSettings` chỉ đổi đúng hai dòng; không thêm package; không tải gì lên itch.io hay `production`; hộp "Cần cập nhật" ở Android vẫn nguyên chữ cũ.

## Không làm
Sửa luật chơi, thêm package, ẩn thêm tính năng ngoài danh sách, deploy `production`, tải lên itch.io, build bản demo cuối, sửa lăn chuột/save/server ngoài báo cáo.

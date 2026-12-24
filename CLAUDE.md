# BunDauPeo

> **BẮT BUỘC ĐỌC ĐẦU TIÊN — trước khi phân tích, đề xuất hoặc sửa bất cứ gì:** đọc và áp dụng [docs/guides/architecture.md](docs/guides/architecture.md) (kiến trúc, SOLID/Component/pattern vừa đủ, quy trình sửa code và làm việc với Unity). Sau đó mới dùng [docs/README.md](docs/README.md) để mở đúng tài liệu task cần.
>
> Tóm tắt luật cứng từ file đó: thay đổi nhỏ, tương thích ngược; giữ đúng assembly/namespace hiện có; **không sửa tay `.meta`, `.unity`, `.prefab`, `.asset`** — sửa builder/Editor script rồi chạy `unity`; kiểm tra `unity status` trước khi chọn lệnh; không over-engineering; test liên quan phải xanh; chưa được phép thì không commit/push.

Game Unity 6 (2D, URP). Mọi thông tin chi tiết nằm trong `docs/` — file này chỉ là cổng vào.

## Cách làm việc với tài liệu

1. Bắt đầu từ [docs/README.md](docs/README.md) (bảng điều hướng: task nào → đọc file nào).
2. **Chỉ đọc file mà task cần.** Không đọc toàn bộ `docs/`.
3. Trước khi sửa code: tìm bài học liên quan, ví dụ `Grep "#physics" docs/lessons/lesson.md -A 4` (tag liệt kê ở đầu file; thiếu `-A` chỉ ra dòng tiêu đề). Luật code đã chốt nằm ở [docs/guides/code-style.md](docs/guides/code-style.md).
4. Khi agent làm sai hoặc user sửa lại: ghi 1 mục vào [docs/lessons/lesson.md](docs/lessons/lesson.md) **ngay trong task đó**.
5. Khi task làm thay đổi sự thật đã ghi trong docs: sửa đúng file đó (xem [docs/guides/doc-maintenance.md](docs/guides/doc-maintenance.md)).
6. Khi gọi subagent: chọn model và effort theo [docs/studio/agent-routing.md](docs/studio/agent-routing.md).
7. **Mọi luật vận hành agent nằm trong [docs/studio/](docs/studio/README.md)**: kênh 👑 CEO, 🧭 Leader, 🎨 Designer, 🔨 Kỹ thuật, 📋 Thư ký (skill `/ceo`, `/leader`, `/designer`, `/engineer`, `/secretary`). Mỗi kênh đọc README đó, file vai trong `roles/` và file luồng trong `streams/`, không đọc thêm.

## Công cụ (luôn áp dụng)

- Làm việc với Unity bằng **Unity CLI (`unity`)** là chính; chưa chắc lệnh thì đọc `unity -h` và `unity <lệnh> -h`, không đoán cờ. Bảng lệnh và quy tắc: [docs/guides/unity-workflow.md](docs/guides/unity-workflow.md).
- Việc có skill trong plugin Unity (Editor, UI, sprite, package…) thì nạp skill đó và làm theo; bảng chọn skill ở cùng file. Khi skill mâu thuẫn với docs dự án thì docs thắng, và báo user.
- Thứ tự ưu tiên khi chỉ dẫn chồng nhau: user > docs dự án > skill `superpowers:*` (quy trình spec → kế hoạch → TDD → review) > plugin phong cách (ponytail…). Ví dụ: "làm ít nhất" không được bỏ bước test hay review mà kế hoạch yêu cầu.
- Làm màn hình hoặc layout UI: tra ảnh tham khảo qua [docs/references/ui-screens.md](docs/references/ui-screens.md). Thiếu ảnh thì nói rõ cần ảnh gì để user gửi; ảnh mới để trong `ReferenceImages/`, đặt tên theo quy tắc ở file đó.
- **Graphify + Archify song song với thiết kế game (luật user 2026-12-22):** mọi thay đổi luồng/màn hình/kiến trúc/code phải cập nhật đồng thời sơ đồ Archify trong `docs/diagrams/` và knowledge graph Graphify (`graphify update .`), không để cuối dự án mới làm. Sơ đồ bám code thật; popup/hộp nhỏ chỉ mô tả ngắn trong card/nhãn. Chi tiết: [docs/guides/architecture.md](docs/guides/architecture.md) mục 2.2.

## Luật cứng (luôn áp dụng)

- Không sửa/xoá tay file `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, và thư mục riêng của user `_Scratch/` (không đọc, không tìm trong đó trừ khi user yêu cầu). Một phần luật này đã chặn cứng trong [.claude/settings.json](.claude/settings.json); bị chặn thì đừng tìm đường vòng.
- Không tự đổi hướng game so với [docs/vision/vision.md](docs/vision/vision.md); muốn đổi thì hỏi user trước.
- Tài liệu viết tiếng Việt; tên class/biến/file code viết tiếng Anh.
- Nút Reset Save Data phải xoá **toàn bộ** dữ liệu đã lưu và luôn hỏi xác nhận. Dữ liệu lưu mới chỉ đi qua `PlayerSave`/`SaveService`; luật đầy đủ ở [D-005](docs/decisions/decisions.md).
- UI và hình tạm dùng hình có sẵn của Unity hoặc file ảnh tạm (PNG) agent tự thêm khi cần cho hình nét (user cho phép 2026-12-09); user thay ảnh chính thì ảnh tạm cũ xoá sau. Hình, âm thanh, hiệu ứng tạm phải là object/asset trong Unity thay được qua Inspector, đặt tên có `_PH` (hình kèm kích thước), không sinh bằng code lúc chạy. Việc liên quan đến Canvas thì dùng component `Image`; chi tiết ở [docs/guides/unity-workflow.md](docs/guides/unity-workflow.md).
- Chỉ kênh 📋 Thư ký commit và **push** (user chốt 2026-11-06): kênh khác và subagent không commit; xong việc thì gửi báo cáo cho 📋 và Leader, 📋 commit + push rồi hỏi user làm tiếp. Không force push. Kênh 👑 CEO chỉ commit/push khi user yêu cầu. Vai của session ghi ở dòng đầu prompt (mẫu: [docs/studio/brief.md](docs/studio/brief.md)); không ghi thì coi là 👑 CEO. Chi tiết: mục Git trong [docs/guides/unity-workflow.md](docs/guides/unity-workflow.md).
- **Tổ chức folder code/asset (user chốt 2026-12-22):** chia theo tính năng (không ném chung script cùng loại vào folder phẳng); mọi thư mục nội dung có `new/` (đang dùng) và `old/` (không dùng nhưng giữ lại). Code/ảnh không dùng chuyển vào `old/` kèm `.meta` (giữ GUID), không xoá; khi chuyển phải cập nhật mọi đường dẫn hard-code. Ngoại lệ engine: `_Scenes/`, `Settings/`, `Localization/`, `AddressableAssetsData/`, `Assets/Plugins/`, `__Vux/`, `_Scratch/`. Chi tiết: [docs/project/structure.md](docs/project/structure.md) + [docs/guides/architecture.md](docs/guides/architecture.md) mục 2.1.

## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

Rules:
- When graphify-out/graph.json exists, use the graph before your first grep, search or source-file read for a codebase question, and put this rule in every subagent prompt that explores code. For a precise structural lookup, run a terse `file:line` command — `graphify def NAME`, `graphify callers NAME` / `graphify callees NAME` (add `--depth 3` for callers of callers), `graphify chain FROM TO`, `graphify importers FILE`, `graphify tests NAME`, or `graphify outline FILE`; `callers` already cross-checks with rg, so do not grep again to confirm. Use `graphify query "<question>"` for a broad question about how a feature spans files. Read raw files only for the lines these commands point to. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. When the answer is under a Markdown heading, `graphify section "<heading>"` prints that section's text, so the .md need not be opened. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code or folder structure, run `graphify update .` to keep the graph current (AST-only, no API cost); update the related Archify diagram in `docs/diagrams/` in the same task whenever screens, flows or architecture change.
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn or suggest skipping the graph rebuild or its hooks.

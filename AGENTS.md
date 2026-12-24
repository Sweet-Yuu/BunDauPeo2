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
- Hỏi về code/dự án khi có `graphify-out/graph.json`: tra knowledge graph trước khi grep/đọc file (quy tắc và lệnh ở mục `graphify` trong [CLAUDE.md](CLAUDE.md)); sau khi sửa code chạy `graphify update .`.
- **Graphify + Archify song song với thiết kế game (luật user 2026-12-22):** mọi thay đổi luồng/màn hình/kiến trúc/code phải cập nhật đồng thời sơ đồ Archify trong `docs/diagrams/` và knowledge graph Graphify (`graphify update .`), không để cuối dự án mới làm. Sơ đồ bám code thật; popup/hộp nhỏ chỉ mô tả ngắn trong card/nhãn. Chi tiết: [docs/guides/architecture.md](docs/guides/architecture.md) mục 2.2.

## Luật cứng (luôn áp dụng)

- Không sửa/xoá tay file `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, và thư mục riêng của user `_Scratch/` (không đọc, không tìm trong đó trừ khi user yêu cầu). Một phần luật này đã chặn cứng trong [.claude/settings.json](.claude/settings.json); bị chặn thì đừng tìm đường vòng.
- Không tự đổi hướng game so với [docs/vision/vision.md](docs/vision/vision.md); muốn đổi thì hỏi user trước.
- Tài liệu viết tiếng Việt; tên class/biến/file code viết tiếng Anh.
- Nút Reset Save Data phải xoá **toàn bộ** dữ liệu đã lưu và luôn hỏi xác nhận. Dữ liệu lưu mới chỉ đi qua `PlayerSave`/`SaveService`; luật đầy đủ ở [D-005](docs/decisions/decisions.md).
- UI và hình tạm chỉ dùng hình có sẵn của Unity (vuông, tròn, tam giác…), không tự thêm file ảnh (file user gửi và cho phép dùng thì được). Việc liên quan đến Canvas thì dùng component `Image`; chi tiết ở [docs/guides/unity-workflow.md](docs/guides/unity-workflow.md).
- Chỉ kênh 📋 Thư ký commit và **push** (user chốt 2026-11-06): kênh khác và subagent không commit; xong việc thì gửi báo cáo cho 📋 và Leader, 📋 commit + push rồi hỏi user làm tiếp. Không force push. Kênh 👑 CEO chỉ commit/push khi user yêu cầu. Vai của session ghi ở dòng đầu prompt (mẫu: [docs/studio/brief.md](docs/studio/brief.md)); không ghi thì coi là 👑 CEO. Chi tiết: mục Git trong [docs/guides/unity-workflow.md](docs/guides/unity-workflow.md).
- **Tổ chức folder code/asset (user chốt 2026-12-22):** chia theo tính năng (không ném chung script cùng loại vào folder phẳng); mọi thư mục nội dung có `new/` (đang dùng) và `old/` (không dùng nhưng giữ lại). Code/ảnh không dùng chuyển vào `old/` kèm `.meta` (giữ GUID), không xoá; khi chuyển phải cập nhật mọi đường dẫn hard-code. Ngoại lệ engine: `_Scenes/`, `Settings/`, `Localization/`, `AddressableAssetsData/`, `Assets/Plugins/`, `__Vux/`, `_Scratch/`. Chi tiết: [docs/project/structure.md](docs/project/structure.md) + [docs/guides/architecture.md](docs/guides/architecture.md) mục 2.1.

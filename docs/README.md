# Docs — bản đồ điều hướng

Tài liệu được chia nhỏ để agent chỉ nạp đúng thứ cần cho từng task. **Đừng đọc hết.**

## Task nào → đọc file nào

| Task | Đọc (theo thứ tự) |
|---|---|
| Hiểu dự án là gì, đi về đâu | [vision/vision.md](vision/vision.md) |
| Làm / sửa gameplay, tính năng mới | vision → [design/game-design.md](design/game-design.md) → [roadmap.md](roadmap.md) → [project/structure.md](project/structure.md) → [guides/code-style.md](guides/code-style.md) |
| Cân bằng số liệu, hỏi luật chơi | [design/game-design.md](design/game-design.md) |
| Luồng màn (Lobby đi đâu, nút nào, quay về ra sao), sổ ý tưởng | [design/screen-flow.md](design/screen-flow.md), [design/ideas.md](design/ideas.md) |
| Triển khai theo spec / kế hoạch | `superpowers/specs/`, `superpowers/plans/` (xem link trong [roadmap.md](roadmap.md)) |
| Đo dung lượng build, Profiler, ngưỡng hiệu năng | [studio/performance.md](studio/performance.md) |
| Chọn model, effort, subagent hay native | [studio/agent-routing.md](studio/agent-routing.md) |
| Mở kênh, chia luồng, vai các kênh chat, ai đọc/ghi gì | [studio/README.md](studio/README.md) → `studio/roles/<vai>.md` → `studio/streams/<luồng>.md` |
| Các luồng đang ở đâu, ai giữ khoá Unity | [studio/board.md](studio/board.md) |
| Viết prompt mở kênh con, báo cáo cuối kênh | [studio/brief.md](studio/brief.md) |
| Viết hoặc sửa script C# | [guides/code-style.md](guides/code-style.md) → [project/structure.md](project/structure.md) |
| Chạy Unity: test, build, mở/đóng Editor, lệnh CLI | [guides/unity-workflow.md](guides/unity-workflow.md) (Unity CLI) |
| Sửa scene / prefab / asset / ProjectSettings, chọn skill của plugin Unity | [guides/unity-workflow.md](guides/unity-workflow.md) |
| Thêm package, đổi render pipeline, đổi input | [project/tech-stack.md](project/tech-stack.md) → [decisions/decisions.md](decisions/decisions.md) |
| Thay hình/âm thanh/chữ truyện thật vào Unity (hướng dẫn cho user, danh sách cần gì) | [guides/asset-setup-manual.md](guides/asset-setup-manual.md) |
| Làm màn hình, layout UI, viết spec có màn hình | [references/ui-screens.md](references/ui-screens.md) (mục lục ảnh trong `ReferenceImages/`) |
| Tra tài liệu / link bên ngoài (API, art, âm thanh…) | [references/README.md](references/README.md) |
| Đăng/cập nhật bản web demo, chỉ ẩn danh (đường ngắn) | [release/web-quick-publish.md](release/web-quick-publish.md) |
| Đăng bản web lên itch.io (OAuth itch.io, GitHub Pages, môi trường `demo`, build, danh sách thử) | [release/web-publish-manual.md](release/web-publish-manual.md) (checklist ngắn: [release/demo-deploy.md](release/demo-deploy.md)) |
| Chọn hướng làm, hỏi "sao lại làm vậy?" | [decisions/decisions.md](decisions/decisions.md) |
| Chuyện gì đang làm / làm tiếp gì | [roadmap.md](roadmap.md) |
| Agent vừa làm sai / user vừa sửa | **ghi vào** [lessons/lesson.md](lessons/lesson.md) |
| Không chắc phải cập nhật doc nào | [guides/doc-maintenance.md](guides/doc-maintenance.md) |

## Cấu trúc

```
CLAUDE.md                  cổng vào, luật cứng (ngắn)
.claude/settings.json      quyền: lệnh tự chạy và luật chặn cứng (.meta, Library/, force push…)
.claude/skills/            /ceo, /leader, /designer, /engineer, /secretary: con trỏ tới docs/studio/roles/
docs/
  README.md                file này
  roadmap.md               việc đang làm / sắp làm / đã xong
  studio/                  MỌI luật vận hành agent: README (vai, quyền), roles/, streams/, board, brief, agent-routing
  studio/history.md        lịch sử điều phối trước 2026-11-16 (lưu trữ)
  vision/vision.md         ý tưởng, mục tiêu, phạm vi dự án
  design/game-design.md    luật chơi: tiền tệ, nhân vật, quán, AFK, chiến đấu, gacha
  superpowers/             spec và kế hoạch triển khai theo từng đợt
  project/
    tech-stack.md          engine, package, pipeline (sự thật kỹ thuật)
    structure.md           cấu trúc thư mục Assets/, quy ước đặt tên
  guides/
    code-style.md          quy ước viết C#
    unity-workflow.md      Unity CLI, skills plugin Unity, thao tác an toàn với file Unity
    doc-maintenance.md     khi nào đọc / sửa doc nào
  decisions/decisions.md   quyết định kỹ thuật + lý do (ADR gọn)
  references/README.md     mục lục nguồn tham khảo ngoài
  references/ui-screens.md mục lục ảnh tham khảo UI trong ReferenceImages/
  lessons/lesson.md        sổ bài học: lỗi agent đã mắc, đừng lặp lại
```

## Nguyên tắc

- Mỗi file có dòng **Đọc khi / Cập nhật khi** ở đầu — nhìn là biết có cần mở không.
- Một sự thật chỉ ghi ở **một** nơi; chỗ khác chỉ link.
- Mục nào chưa biết ghi `TODO(user)` thay vì đoán.

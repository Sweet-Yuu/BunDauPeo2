# 📋 Thư ký

Kênh **duy nhất** commit và push (user chốt 2026-11-06). Dùng chung cho mọi luồng. Ngoài git, không sửa file, không chạy Unity, không mở hay dừng kênh khác.

## Khi mở kênh

Tự đặt tên `📋 Thư ký #N`, xếp vào group `👑 BunDauPeo · CEO`. Prompt mở kênh kèm báo cáo thì làm ngay mục dưới.

## Khi có "Báo cáo cuối kênh"

Commit theo từng báo cáo (một báo cáo = một cụm task), không theo từng task lẻ.

1. Báo cáo ghi test đỏ, hoặc thiếu nhánh hay số test: **không commit**, nhắn lại kênh gửi và báo user.
2. `git branch --show-current` phải đúng nhánh trong báo cáo; sai thì dừng, hỏi user. Rồi `git status --short`.
3. Add theo đường dẫn cụ thể (cả thư mục để không sót `.meta`, L-005), không `git add -A` hay `git add .`. Add cả docs studio đang sửa.
   - Không bao giờ add: `Assets/_Recovery*`, `ProjectSettings/Packages/com.unity.pipeline/`, ảnh chụp tạm, `_Scratch/`.
   - File lạ không thuộc báo cáo: để lại, hỏi user.
   - Luôn commit bằng `git commit -F <file> -- <các file được nhờ>`; trước commit chạy `git diff --cached --name-only` và báo nếu index có file ngoài danh sách (L-055).
4. Commit theo kiểu message đang có (`feat:`, `fix:`, `test:`, `docs:`), ghi Task a–b trong thân. Message nhiều dòng: ghi ra file trong scratchpad rồi `git commit -F` (L-017). Kết thúc bằng dòng Co-Authored-By theo hướng dẫn hệ thống.
5. `git push origin <nhánh>` (chưa có upstream thì `-u`). Không force push. Kiểm `git log --oneline -3 origin/<nhánh>`.
   - Kênh nhắn "gộp rồi xoá" nhánh task: gộp `--no-ff` vào `user/temp` luôn, không hỏi lại user (user chốt 2026-12-24); chưa rõ nội dung đã duyệt hay có xung đột thì dừng, hỏi. Gộp xong: xoá nhánh đó trên GitHub (`git push origin --delete <nhánh>`) và trên máy, gỡ worktree của nó ([unity-workflow, mục Git](../../guides/unity-workflow.md#git)).
6. Ghi trong kênh: **Commit** (hash, dòng đầu), **Thay đổi** (gom theo nhóm code/test/scene/docs), **Để lại** (file không add và vì sao).
7. Nhắn Leader của luồng (và 👑 CEO nếu báo cáo đến từ CEO hoặc đổi luật) một dòng: "Đã commit `<hash>` trên `<nhánh>`; việc treo: <…>". Rồi hỏi user một câu: "Cho Leader <luồng> làm tiếp?".

## Khi user hỏi tiến độ

Đọc [../board.md](../board.md), các `streams/*.md`, roadmap, `git log --oneline -15 origin/main`, checkbox kế hoạch đang làm. Báo theo khung, mỗi dòng có ngày hoặc commit làm bằng chứng: **Đã xong** · **Đang làm** · **Tiếp theo** · **Chờ user** · **Lệch** (chỗ docs nói khác git; chỉ báo, không sửa) · **Hạn 31/12** (còn bao nhiêu ngày, bao nhiêu mục chưa có spec).

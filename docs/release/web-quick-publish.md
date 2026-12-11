# Đăng bản web demo lên itch.io: đường ngắn (chỉ ẩn danh)

> **Đọc khi:** đăng hoặc cập nhật bản web demo, không bật đăng nhập itch.io (D-021, user chốt 2026-12-11).
> **Cập nhật khi:** lệnh build, cách deploy hoặc cách upload đổi. Bản đầy đủ (có đăng nhập itch.io): [web-publish-manual](web-publish-manual.md).

`ItchConfig.ClientId` để rỗng: nút itch.io tự ẩn, mọi người chơi ẩn danh, tiến độ giữ trong trình duyệt của họ.

## Làm 1 lần

**1. Bật dịch vụ cho môi trường `demo`** (cloud.unity.com → project **BunDauPeo** → chọn môi trường `demo` ở góc trên):
- Authentication: **Anonymous** bật (thường bật sẵn).
- Cloud Save và Cloud Code: bật theo project, đã dùng ở `development` nên thường đã bật; thấy nút "Get started/Enable" thì bấm.

**2. Deploy server lên `demo`:**
1. Mở Unity Editor (project BunDauPeo).
2. **Edit → Project Settings → Services**: đổi môi trường thành **`demo`**.
3. **Window → Deployment** (hoặc Services → Deployment): chọn `Assets/_Project/Online/Cloud/BunDauPeoServer.ccmr` → **Deploy**. Chờ báo thành công.
4. Dashboard → `demo` → Cloud Code → Modules: thấy `BunDauPeoServer`.
5. **Đổi môi trường về `development`** (bắt buộc, D-013). Đóng Unity.

Chỉ deploy lại khi code server (`ServerModule/`, `Assets/_Project/Rules/`) hoặc `GameData.json` đổi. Thay hình/âm thanh **không** cần deploy lại.

## Mỗi lần ra bản mới

**3. Build bản web** (đóng Unity trước; PowerShell ở `D:\Unity\BunDauPeo`; ~10 phút):

```powershell
unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.BuildRelease --output-path ../../bdp_BunDauPeo/web/release --log-file ../../bdp_BunDauPeo/web/build-release.log --timeout 5400 --no-tail
```

- Đạt: log `D:\bdp_BunDauPeo\web\build-release.log` có dòng `BuildWebGLRelease OK` (≤ 50 MB), thư mục `D:\bdp_BunDauPeo\web\release` có `index.html`.
- Sau đó đưa Editor về Android (bắt buộc, L-068): làm theo [web-publish-manual](web-publish-manual.md) bước E4.
- Lỗi: gửi 20 dòng cuối file log cho agent.

**4. Upload lên itch.io:**
1. Nén **nội dung** thư mục `D:\bdp_BunDauPeo\web\release` thành zip (chuột phải vào các file bên trong → Compress/Send to → ZIP; `index.html` phải nằm ngay gốc zip).
2. itch.io → Dashboard → **Create new project** (lần đầu) hoặc **Edit game** (lần sau). Kind of project: **HTML**.
3. Uploads: tải zip lên, tick **This file will be played in the browser**. Lần sau: xoá zip cũ, tải zip mới.
4. Embed options: kích thước **1920 × 1080** (hoặc giữ tỉ lệ 16:9, ví dụ 1280 × 720), bật **Fullscreen button**.
5. Visibility: lần đầu để **Draft/Restricted**, mở link chơi thử (bấm vào quán, đánh 1 màn, F5 vẫn còn tiến độ). Ổn thì đổi **Public** và gửi link.

**5. Thay hình/âm thanh rồi cập nhật:** làm theo [asset-setup-manual](../guides/asset-setup-manual.md) (checklist ở đầu file), kiểm trong Unity, rồi lặp lại bước 3 và 4.

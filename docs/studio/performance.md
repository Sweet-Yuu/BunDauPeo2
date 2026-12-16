# Kiểm dung lượng và hiệu năng

> **Đọc khi:** kênh 🔨 làm phiên cuối của một PR có scene/UI/asset mới, khi build Android hoặc WebGL, khi Leader review cuối nhánh.
> **Cập nhật khi:** user đổi ngưỡng, hoặc đo xong (ghi vào Sổ đo). User yêu cầu 2026-11-16: phải kiểm bằng Profiler để đề xuất tối ưu sớm, tránh bản build nặng hoặc lag.

## Ngưỡng (CEO đề xuất 2026-11-16, user chỉnh được)

Máy chuẩn: Android tầm trung, RAM 3–4 GB.

| Đo gì | Ngưỡng | Đo bằng |
|---|---|---|
| Dung lượng AAB tải về (CH Play) | ≤ 150 MB (Play chặn base > 200 MB) | kích thước file sau `BuildRelease`, mục Build Report trong `Editor.log` |
| Dung lượng WebGL (itch.io) | ≤ 50 MB nén | thư mục build |
| Tăng dung lượng giữa hai lần build | ≤ 10%, quá thì tìm asset gây tăng | Sổ đo bên dưới |
| Thời gian khung, màn đứng yên (Lobby, Restaurant) | ≤ 16,7 ms trong Editor; ≥ 30 fps ổn định trên máy chuẩn | Profiler CPU, main thread |
| Thời gian khung, trận đấu và Gacha reveal | ≤ 16,7 ms trong Editor; không khung nào > 50 ms trên máy chuẩn | Profiler CPU |
| GC alloc mỗi khung | 0 B khi đứng yên; trung bình ≤ 1 KB trong trận; không lần GC > 5 ms | Profiler CPU, cột GC Alloc |
| Bộ nhớ tổng trên máy chuẩn | ≤ 600 MB | Profiler Memory |
| Batches mỗi màn UI | ≤ 100 | Profiler Rendering, Frame Debugger |
| Mở app tới màn Tiêu đề / chuyển scene | ≤ 5 s / ≤ 3 s | đồng hồ, log thời gian |

## Khi nào đo, ai đo

1. **Phiên 🔨 cuối của mỗi PR có scene, UI hoặc asset mới:** đo trong Editor (Play, Profiler qua MCP `manage_profiler` hoặc cửa sổ Profiler) các màn đã đụng, mỗi màn ~10 s. Ghi dòng "Hiệu năng" trong báo cáo cuối kênh. Cần khoá Unity như mọi lần chạy Unity.
2. **Mỗi lần build Android hoặc WebGL:** kênh build ghi dung lượng vào Sổ đo.
3. **Trước thử kín CH Play (≤ 10/12) và trước công khai:** một phiên 🔨 "Kiểm hiệu năng" trong luồng 🚀 Phát hành, đo trên điện thoại thật (Development Build, Profiler nối máy). Cần điện thoại của user (U9).
4. **Vượt ngưỡng:** kênh đo ghi rõ màn nào, số đo, nghi do đâu. Leader đề xuất sửa trong luồng; nếu cần đổi kế hoạch hoặc ảnh hưởng nhiều luồng thì 👑 CEO đề xuất với user. Không tự tối ưu ngoài phạm vi task.

## Lỗi hay gặp cần soi trước

- `Update` tạo chuỗi, list, closure, LINQ mỗi khung (GC); `GetComponent`/`Find` mỗi khung.
- Canvas lớn bị dựng lại cả khi một chữ đổi: tách canvas động khỏi tĩnh.
- Texture không nén, không Max Size hợp lý, sprite chưa vào atlas (skill `unity:manage-sprite-atlas`).
- Âm thanh Load Type sai (skill `unity:optimize-audio`), font TMP atlas quá lớn (skill `unity:optimize-text-mesh-pro`).
- Package không dùng vẫn nằm trong build.

## Sổ đo (mới nhất trên cùng)

| Ngày | Bản / màn | Dung lượng | Khung (ms) | GC/khung | Bộ nhớ | Ghi chú |
|---|---|---|---|---|---|---|
| 2026-12-16 | `user/temp` màn Tiêu đề hai hộp (D-022 bước 2, T-b): build WebGL Release và Development | **WebGL Release 32,7 MB** (≤ 50 đạt; +0,006 MB so 32,7 MB): `.data.unityweb` 17,34 MB, `.wasm.unityweb` 15,18 MB. Development 163,9 MB (không nén) | chưa đo | chưa đo | chưa đo | Bản Development chạy local: không hiện hộp (D-021), chạm vào được game. Khi tab bị ẩn lúc tải, bảng chữ quá 15 s và chữ hiện ra là khoá (`#title.tap_to_start`); tab hiện thì chữ đúng |
| 2026-12-16 | `user/temp` sửa mất dấu tiếng Việt (L-075): font LiberationSans + Inter đóng kèm; build WebGL Release và Development | **WebGL Release 32,7 MB** (≤ 50 đạt; +0,36 MB, +1,1% so 32,4 MB): `.data.unityweb` +0,36 MB, `.wasm.unityweb` không đổi. Development +0,44 MB. Hai file font gốc 782 KB | chưa đo | chưa đo | chưa đo | APK chưa build lại (ước tăng ≤ 0,8 MB, chưa đo). Inter (431 KB) chỉ dùng cho ★: muốn giảm thì thay bằng font con chỉ có ★ |
| 2026-12-16 | `user/temp` Localization (D-022 bước 1): build WebGL Release và APK Development | **WebGL Release 32,4 MB** (≤ 50 đạt; **tăng 54% so 21,0 MB, vượt ngưỡng 10%**): `.data.unityweb` 17,00 MB, `.wasm.unityweb` 15,17 MB. APK Development 65,0 MB | chưa đo | chưa đo | chưa đo | Tách +11,3 MB so bản 11/12 (build report + ruột `.data`): **art/âm thanh Tiêu đề đang làm dở +10,2 MB** (`data.unity3d` +6,9, âm thanh +3,3; 34 file, 46,4 MB chưa nén, chủ yếu `Scenes/New folder 1` 26,4, `UI/Art` 13,8, mp3 3,4). **Code +1,1 MB trở xuống** (`.wasm` +0,85, metadata +0,23; Localization + Addressables gộp cả DOTween và code khác, log không tách được). **Bảng chữ (`StreamingAssets/aa`) +0,05 MB**. Bỏ phần Tiêu đề thì ước ~22,1 MB (+5%). |
| 2026-12-10 | `feature/web-demo` bản WebGL (offline, `LocalGameServer`), Release chỉ đo dung lượng; Development chạy thử trong trình duyệt tích hợp của app (Chromium, pane ẩn) | **Release 21,0 MB** tổng (≤ 50 MB đạt): `.wasm.unityweb` 14,25 MB, `.data.unityweb` 6,56 MB, `.framework.js.unityweb` 0,09 MB, loader 0,05 MB (Gzip + fallback, nén đuôi `.unityweb`). Development 142 MB (không nén, wasm 124,6 MB) | **chưa đo**: pane ẩn nên rAF chỉ ~1 fps; cần Chrome thật nhìn thấy | chưa đo | chưa đo | batch quán chưa đo trên web; đã biết trong Editor ~128 (Lobby 16×16) / ~104 (12×12). Khởi động tới Tiêu đề mất vài giây, chưa bấm giờ |
| 2026-12-10 | `feature/restaurant-tilemap` Phiên 5d, màn Quán, Editor Play (`UnityStats`, Game view ~2566×960), đo trước/sau gộp ô sàn bằng mesh | chưa đo | 5,6 ms CPU main 4,5 ms (trước, Lv20) | 0 B mọi `Update` script dự án (`PerfRestaurantTests`); nền Editor ~800 B | chưa đo | **Batch Lv20 12×12: 420 → ~104**; 10×10 ~118; 16×16 ~128 (trước ~800). Vượt ngưỡng ≤ 100 một chút ở 16×16: còn 48+ trụ rào và đồ sân (đổi thứ tự vẽ theo chân người). Chưa đo WebGL/Android thật. |
| 2026-12-04 | `feature/restaurant-tilemap` sau đợt "Nội dung game" (bỏ nhân viên, Alerts, lọc danh sách nhân vật, Gacha Total), Editor batch (`GcMeasureTests`, 300 khung) | chưa đo | chưa đo | Restaurant idle 690 B (worst 11898 B một khung đầu), Characters danh sách 932 B (worst 12140 B một khung lúc mở), Characters chi tiết 800 B, Mission 800 B, Mail 20 quà 800 B (worst 872), Bản đồ 800 B, Trận AUTO 692 B; khung trống của Editor 822 B | chưa đo | Máy dev Windows. Tất cả trong ngưỡng 1 KB trung bình; danh sách nhân vật +110 B so với đợt 2026-11-24 (892 B) chưa tìm nguyên nhân (view chỉ vẽ lại khi có sự kiện, không mỗi khung; có thể là nền Editor dao động). Chưa đo thời gian khung (ms), dung lượng build, hay Android thật. |
| 2026-12-02 | `feature/restaurant-tilemap` sau sửa review Task 4, Editor batch (`GcMeasureTests`, 300 khung) | chưa đo | chưa đo | Restaurant đứng yên **768 B** (worst 824; nền cảnh rỗng 378; trước sửa 860). Bisect: `RestaurantRunner` và `RestaurantView` mỗi cái ~148 B, `PlaceController` 0 B (code mới không cấp phát lúc đứng yên); đã bỏ `new float[7]` + foreach interface ở `RestaurantQuality`/`RestaurantView` và gán chữ "!" mỗi khung | chưa đo | Phần còn lại ~390 B trên nền là Editor/runner, chưa tách; ngưỡng 0 B chưa đạt trong Editor, cần đo máy thật. Ghi chú đoán nguồn ở dòng dưới đã sai: nguồn thật là Quality/View |
| 2026-12-04 | `feature/restaurant-tilemap` sau Việc 4 (Gacha Total trong khung co + lịch sử 10 dòng/trang), Editor PlayMode (`ProfilerRecorder`, test `GachaTotal_Screenshots_And_Perf` và `Lobby_Screenshots_And_Perf`) | Gacha Total 0,20 ms/khung (gồm chờ vsync); Lobby 0,21 ms/khung (RestaurantView bật) | chưa đo (chưa dùng Profiler) | Gacha Total GC trung bình 1105 B/khung, worst 16034 B/300 khung; Lobby bật 952 B (worst 17440 B), tắt 788 B (worst 3212 B) | batches Lobby 305 | Máy dev Windows; cần đo lại trên máy thật | 
| 2026-12-04 | `feature/restaurant-tilemap` sau bỏ nhân viên + Xếp nhân vật + nút Ẩn/Hiện HUD (Việc 1), Restaurant đứng yên, Editor PlayMode (`GcMeasureTests`) | chưa đo | chưa đo (chưa dùng Profiler) | trung bình 558 B/khung, worst 558 B/300 khung (lần trước 860 B: bỏ `StaffPanel`/hàng nhân viên, `CastCount` không cấp phát) | chưa đo | Máy dev Windows; cần đo lại trên máy thật |
| 2026-12-03 | `feature/restaurant-tilemap` sau nhân viên tự động (D) + 2 chỗ tạm `_PH`, Lobby có 5 nhân viên đi lại, Editor PlayMode (`ProfilerRecorder`, test `Lobby_Screenshots_And_Perf`) | chưa đo | Main Thread 0,23 ms/khung (view bật), 0,18 (tắt) | view bật: trung vị 888 B/khung, **worst 17880 B** (1 khung đỉnh, chưa tìm nguồn); view tắt: 780 B, worst 3212 B | chưa đo | Máy dev Windows |
| 2026-12-03 | `feature/restaurant-tilemap` sau nhân viên tự động (D), Lobby có `RestaurantView` đi loanh quanh, Editor PlayMode (`ProfilerRecorder`, test `Lobby_Screenshots_And_Perf`) | chưa đo | Main Thread 0,18 ms/khung | trung vị 808 B/khung (worst 3240 B); Xây dựng và Cửa hàng trung vị 768 B | chưa đo | Máy dev Windows |
| 2026-12-03 | `feature/restaurant-tilemap` sau lưới 10×10 + bố cục Xây dựng, Lobby, Xây dựng và Cửa hàng, Editor PlayMode (`ProfilerRecorder`, test `Furniture_Screenshots_And_Perf`) | chưa đo | Main Thread 0,2 ms/khung (cả ba) | trung vị 848 B/khung ở Lobby, Xây dựng và Cửa hàng (nền 940 B, hơi thấp hơn; `Update` không cấp phát thêm: thêm `Tilemap` lưới tắt lúc đầu, hàng nút dưới, bỏ thanh quán); đỉnh 14008 B (một khung mở/chụp) | chưa đo | Máy dev Windows; cần đo lại trên máy thật (sàn 100 ô thay 64, camera 3,9) |
| 2026-12-02 | `feature/restaurant-tilemap` sau Task 4, Lobby và Cửa hàng, Editor PlayMode (`ProfilerRecorder`, test `Furniture_Screenshots_And_Perf`, so với `GcMeasureTests`) | chưa đo | Main Thread 0,2 ms/khung (Lobby và Cửa hàng) | `GcMeasureTests` Restaurant đứng yên trung bình 860 B (worst 932 B; nền cảnh rỗng 378 B, trước đó 570–667 B); trong test chụp trung vị 940 B, đỉnh 14136 B (một khung lúc mở/chụp) | chưa đo | Máy dev Windows. Cao hơn lần đo trước ~200 B/khung: thêm view nội thất + ghost + `LateUpdate` neo nút; chưa tách nguồn cấp phát. Cửa hàng đo cùng số với Lobby (hộp tĩnh); cần đo lại trên máy thật |
| 2026-11-28 | `feature/weather` sau Task 4, Lobby lúc mưa, Editor Play (`ProfilerRecorder`, ~300 khung, so với quang) | chưa đo | Main Thread 4,99 ms trung bình (quang 5,01 ms) | trung vị 2519 B lúc mưa, 2643 B lúc quang (nền của Editor đang Play có cầu nối lệnh, cao hơn `GcMeasureTests`) | chưa đo | Máy dev Windows. Mưa không thêm GC hay thời gian so với quang; `WeatherView.Refresh` chỉ cấp phát khi số giây đổi |
| 2026-11-26 | `feature/online-4` sau O4-b, Editor batch (`GcMeasureTests`, 300 khung) | chưa đo | chưa đo | Hộp thư **20 thư quà** đứng yên 892 B (worst 948 B); Nhiệm vụ 892 B; Restaurant 650 B; khung trống của Editor 822 B | chưa đo | Máy dev Windows. Hộp thư 20 quà bằng trang Nhiệm vụ, trong ngưỡng 1 KB. Chưa đo thời gian khung (ms), dung lượng build, hay Android thật. |
| 2026-11-24 | `feature/character-level` sau Task 8, Editor batch (`GcMeasureTests`, 300 khung) | chưa đo | chưa đo | Characters danh sách 892 B, Characters chi tiết 1024 B (một khung đỉnh 12 KB lúc mở panel), Restaurant 782 B, Trận AUTO 692 B (khung trống của Editor: 822 B) | chưa đo | Máy dev Windows. Màn Nhân vật cao hơn nền Editor khoảng 70 B (danh sách), trong ngưỡng 1 KB trung bình; chưa đo trên Android thật. |
| 2026-11-18 | `feature/online-2` sau O2-d, Editor batch (`GcMeasureTests`, `ProfilerRecorder` "GC Allocated In Frame", 300 khung) | chưa đo | chưa đo | Restaurant 570–667 B, Bản đồ màn 812–892 B, Trận AUTO 612–692 B (khung trống của Editor: 742–822 B; hai lần chạy) | chưa đo | Máy dev Windows, không phải máy chuẩn. Trước sửa: Restaurant 1371, Bản đồ 1596, Trận 1092 B. Phần của code giờ ≈ 0 B ở ba màn; còn lại là nền Editor. Chưa đo trên Android thật (cần điện thoại). |
| | | | | | | (hàng trên là lần đo đầu) |

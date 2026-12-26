# Lessons — sổ bài học

> **Đọc khi:** trước khi sửa code/asset, **chỉ phần có tag liên quan**: `Grep "#tag" docs/lessons/lesson.md -A 4` (tag nằm ở dòng tiêu đề, thiếu `-A` thì chỉ ra tiêu đề), đừng đọc cả file.
> **Cập nhật khi:** agent làm sai, user chỉnh lại, hoặc phát hiện một cái bẫy của dự án. Ghi ngay trong task đó.

## Tag dùng chung

`#unity-files` `#scene-prefab` `#script` `#physics` `#input` `#ui` `#art-import` `#build` `#git` `#docs` `#process` `#performance`
(Thêm tag mới ở đây trước khi dùng.)

## Cách ghi

- Thêm mục mới ở **đầu** mục "Đang hiệu lực" (mới nhất trên cùng).
- Viết thành **luật hành động được**, không kể lể. Một mục ≤ 6 dòng.
- Nâng thành luật khi lesson lặp lại ≥ 2 lần **hoặc** là quy ước áp cho mọi code/task sau: chép luật vào `guides/` (ghi số lesson trong ngoặc), rồi rút mục ở đây thành một dòng trong "Đã nâng thành luật".
- Dọn sổ: reviewer cuối nhánh làm bước nâng luật này trước khi coi nhánh là xong, để mục "Đang hiệu lực" luôn ngắn.

## Mẫu

```
### L-NNN — Tiêu đề ngắn (YYYY-MM-DD)  #tag1 #tag2
- Triệu chứng: điều đã xảy ra sai
- Nguyên nhân gốc:
- Luật từ nay: làm X / không làm Y
```

## Đang hiệu lực

### L-109 — Vòng `while` tìm lại đường có thể không bao giờ tiến (2026-12-26)  #script #test
- Triệu chứng: review độc lập thấy khách còn ở ngoài mà ô cửa bị chặn (save hỏng, món đồ to ra sau khi đã đặt) thì `CustomerFlow.Walk` gọi `Go` rồi `continue` mãi, game treo mỗi lần vào quán.
- Nguyên nhân gốc: nhánh "tìm lại" trả về đúng đường cũ, không ai kiểm là lượt lặp có tiến lên.
- Luật từ nay: vòng lặp mỗi khung có nhánh `continue` phải chắc chắn đổi trạng thái hoặc thoát; test cả dữ liệu mà giao diện không cho tạo ra (ô cửa, ô cố định bị chặn).

### L-108 — Thêm màu, hiệu ứng hay chữ vào UI mà chỉ chạy test của màn mình (2026-12-26)  #ui #test
- Triệu chứng: test quán xanh hết nhưng lượt EditMode đủ có 8 đỏ: `Color.white` viết cứng, `Mathf.MoveTowards`, ô `UiPalette` chưa khai trong test, `Text` có `LocalizedText` lại nằm trong field của view.
- Nguyên nhân gốc: các luật UI chung nằm ở `UiTuningTests`, `LobbySceneTests`, `PopupMotionTests`, `RestaurantHierarchyTests`, không nằm trong nhóm test của tính năng.
- Luật từ nay: sửa script UI hay builder thì lượt test lọc phải kèm bốn lớp đó. Chỉ bật/tắt một chữ cố định thì field là `GameObject`, không phải `Text`.

### L-107 — Lấy một mảng Transform rồi xoá con giữa chừng làm builder hỏng (2026-12-26)  #scene-prefab #script
- Triệu chứng: `GateBuilder.Build` ném `MissingReferenceException` ngay lần chạy đầu; review độc lập thấy lỗi trước khi mình đọc log.
- Nguyên nhân gốc: `GetComponentsInChildren` chụp một lần, `DestroyImmediate(padlock)` ở vòng đầu, vòng sau đọc `.name` của vật đã xoá.
- Luật từ nay: builder có `DestroyImmediate` thì mọi lần tra mảng đã chụp phải lọc `t != null`, hoặc xoá sau khi tra xong. Hàm builder mới phải có test chạy trên bản sao prefab cũ, không chỉ trên bản đã vá.

### L-106 — Test chờ 0,5 giây sau `LoadScene` rồi bấm thì raycast không trúng gì (2026-12-26)  #ui #process
- Triệu chứng: `UiDriver.Click` báo "raycast tại tâm nút không trúng gì" dù nút đã hiện; đổi `yield return null` thành chờ 0,5 giây vẫn đỏ y như cũ.
- Nguyên nhân gốc: nạp scene lâu hơn 0,5 giây thật nên lệnh chờ hết ngay khung hình đầu, lúc Canvas chưa vẽ lần nào.
- Luật từ nay: sau `LoadScene` trong test thì đợi đối tượng của scene mới (`WaitForNewHub`) hoặc đếm vài khung hình, không đợi theo giây.

### L-105 — Đo GC bằng `GC.GetAllocatedBytesForCurrentThread` trong Unity luôn ra 0 (2026-12-25)  #performance
- Triệu chứng: đo khung có Ulti (có tạo chuỗi số, chữ "Tổng") mà vẫn ra "0 B/khung", nhìn như đạt ngưỡng.
- Nguyên nhân gốc: hàm này trên Mono của Unity trả 0, không báo lỗi.
- Luật từ nay: đo rác bộ nhớ bằng `ProfilerRecorder` "GC Allocated In Frame" trên khung thật (như `GcMeasureTests`), kèm một số nền lúc đứng yên. Đừng ghìm `targetFrameRate` khi đo trong Editor: ghìm 60 thì nền Editor tự lên ~190 KB/khung. Số ra đúng 0 ở chỗ chắc chắn có cấp phát thì nghi cách đo trước.

### L-103 — `git merge` khi cây chung còn file dở của phiên khác, rồi nối lệnh xoá nhánh bằng `;` (2026-12-25)  #git #process
- Triệu chứng: gộp nhánh docs lúc cây còn 33 file dở của 🔨: merge bị từ chối, git tự cất rồi trả lại cả cây (2 commit "WIP on user/temp" mồ côi), một dòng nhật ký của 🧭 mất; lệnh xoá nhánh nối đuôi bằng `;` vẫn chạy và xoá nhánh trên origin dù chưa gộp.
- Nguyên nhân gốc: không kiểm cây sạch trước `git merge`; xoá nhánh không phụ thuộc kết quả gộp.
- Luật từ nay: cây chưa sạch thì không chạy `git merge`, chờ commit xong. Gộp, kiểm `git merge-base --is-ancestor <hash> origin/user/temp`, rồi mới xoá nhánh, mỗi bước một lệnh riêng, không nối bằng `;`; xoá nhánh trên máy bằng `-d`, không `-D`.

### L-102 — Test UI chờ model rồi khẳng định view: hai chỗ race ở `OnlinePlaytest2` và bài `[Explicit]` đỏ để sót tài khoản (2026-12-25)  #process #ui
- Triệu chứng: `Items_1_2_3_7_8` đỏ hai lần trên server thật dù app đúng. (1) Chờ `IsLinked` rồi khẳng định chữ Hồ sơ: `IsLinked` bật trước `Changed` vì còn một lượt đọc khoá itch (Cloud Save), chữ còn "Chưa liên kết". (2) Bấm `CloseButton` ngay sau khi đóng hộp: hộp đóng có hoạt cảnh (`PopupMotion`) nên còn hai nút trùng tên (`Ambiguous`). Hai lần đỏ để sót 2 tài khoản thử vì test này không dọn khi đỏ.
- Nguyên nhân gốc: test chờ trạng thái model hoặc một khung, còn thứ nó kiểm là view đã cập nhật hoặc đã đóng xong.
- Luật từ nay: chờ đúng thứ sắp khẳng định (chữ có tên, nút Đóng biến mất, có hạn chót) rồi mới khẳng định; không nới kiểm. Bài `[Explicit]` tạo tài khoản thật phải xoá ở TearDown kể cả khi đỏ như `OnlineChessPlaytest` (`OnlinePlaytest2` chưa làm vậy: còn nợ).

### L-104 — Đổi ý nghĩa một trường dữ liệu mà không tìm test dùng trường đó làm đòn bẩy (2026-12-25)  #script #process
- Triệu chứng: `Level` của quân địch thôi quyết định chỉ số; hai test dotnet đỏ dù luật đúng (`StageCommandTests` đổi `Level` để giả lập "server đổi dữ liệu làm địch mạnh hơn"; `Replay_LongestGame` nhân máu nhân vật ×20 cho địch).
- Nguyên nhân gốc: test mượn trường cũ làm công tắc cho hiệu ứng nó không còn gây ra.
- Luật từ nay: đổi nghĩa một trường thì `Grep` mọi chỗ ghi vào nó trong `Tests/` và `ServerModule/*.Tests`, rồi chạy `dotnet test` (Editor không cần đóng) trước khi mở Unity; sửa test sang trường mới, không sửa luật cho test xanh.

### L-101 — `FontStyle.Bold` trên Coiny-Regular làm chữ nhỏ nhoè (2026-12-25)  #ui #art-import
- Triệu chứng: tên chiêu, hiệu ứng, lý do ở nút chiêu và tên mèo trong ảnh `t-d1-battle-Vi.png` nhoè, còn chữ không đậm (banner, Auto) vẫn nét.
- Nguyên nhân gốc: Coiny chỉ có một độ đậm; `fontStyle = FontStyle.Bold` làm Unity vẽ đậm giả bằng cách chồng chữ lệch một chút, nét nhỏ bị nhoè.
- Luật từ nay: không đặt `FontStyle.Bold` (hay Italic) cho Text dùng Coiny; muốn nổi thì đổi cỡ, màu hoặc viền. Test `BattleTexts_NoFakeBold` giữ màn trận cờ sạch; các builder khác còn dùng Bold (xem báo cáo T-d2), sửa từng màn khi chạm tới.

### L-100 — Lọc PlayMode theo tên class làm chạy cả test `[Explicit]` chạm server thật (2026-12-25)  #process
- Triệu chứng: chia bộ PlayMode bằng `--filter` có chữ `Online`; `OnlinePlaytest2` (bộ thường luôn bỏ qua) chạy thật, tạo tài khoản thử trên `development` và để sót một cái.
- Nguyên nhân gốc: test `[Explicit]` vẫn chạy khi bộ lọc khớp tên class của nó.
- Luật từ nay: chia bộ test thì ghi đủ tên class và bỏ `OnlinePlaytest2` ra; trước khi chạy, so danh sách với các test "Skipped" của lần chạy cả bộ.

### L-099 — Hạ `resizeTextMaxSize` trong builder mà chữ trên màn không nhỏ lại (2026-12-25)  #ui #unity-files
- Triệu chứng: nút Cutscene đặt cỡ tối đa 26 nhưng chữ Anh vẫn tràn khỏi nút; trong prefab `m_MaxSize` là 36.
- Nguyên nhân gốc: lúc lưu, Unity kéo `m_MaxSize` lên bằng `m_FontSize`; nút dựng bằng `NewButton` có sẵn cỡ 36.
- Luật từ nay: bật tự co chữ với cỡ nhỏ hơn mặc định thì đặt `fontSize` và `resizeTextMaxSize` cùng một số.

### L-098 — Chữ Coiny một dòng bị khung tự xếp ép còn nửa chiều cao, dòng dưới đè lên (2026-12-25)  #ui
- Triệu chứng: bảng giữ chiêu có tiêu đề đè lên mô tả; test chỉ so nội dung chữ nên vẫn xanh, tới lúc xem ảnh mới thấy.
- Nguyên nhân gốc: với font Coiny, `Text.preferredHeight` của một dòng cỡ 40 chỉ là 21, nên `VerticalLayoutGroup` cấp quá ít chỗ.
- Luật từ nay: `Text` một dòng nằm trong LayoutGroup thì thêm `LayoutElement.minHeight` ≥ cỡ chữ × 1,2; test layout so chiều cao thật với cỡ chữ, không chỉ so nội dung.

### L-097 — Thêm field vào `PlayerSave` không đủ để giữ dữ liệu qua lần tắt game khi mất mạng (2026-12-24)  #script #process
- Triệu chứng: suýt làm "gửi lại trận thắng" chỉ bằng một field mới; mở lại game thì field đó mất vì save server ghi đè bản lưu trên máy.
- Nguyên nhân gốc: từ khi có online, mở game lấy save **từ server**, bản trên máy chỉ là bản đệm. Cũng vì vậy Reset giữ save cũ trong bộ nhớ là đẩy nó ngược lên server.
- Luật từ nay: dữ liệu chỉ có trên máy (chưa kịp gửi) phải được `OnlineStartup` đọc từ bản đệm trước khi dựng `GameSession`, và so với state server trước khi dùng. Server đã xoá thì bộ nhớ phải xoá theo, dù ghi đĩa lỗi.

### L-096 — Test EditMode gọi `ProjectSetup.Run` nên chạy test cũng ghi asset (2026-12-24)  #unity-files #build
- Triệu chứng: chạy EditMode sinh 4 Item và chữ mới trong cây; bước "chỉ thêm thưởng mẫu lúc Item vừa sinh" bị test dùng mất, 10 màn không có thưởng.
- Nguyên nhân gốc: ChapterSeedTests, ProjectSetupTests gọi `ProjectSetup.Run` trên asset thật; `BalanceSimulationTests` là test Explicit nhưng `OneTimeSetUp` vẫn chạy mỗi lượt và XOÁ cả 20 màn rồi dựng lại (đã chuyển vào trong test).
- Luật từ nay: việc chỉ làm một lần không gắn vào điều kiện "asset chưa có" trong `Run`; viết thành lệnh riêng chạy tay, chạy lại không cộng trùng. Không để bước xoá hoặc ghi asset thật trong `OneTimeSetUp` của test Explicit. Sau khi chạy EditMode thì xem `git status`.

### L-095 — Sửa file tiếp khi kênh khác đã xin tạm dừng, vì không đọc lại file ghi chú chung (2026-12-24)  #process
- Triệu chứng: 🔨 T-c sửa code thêm khoảng 13 phút sau khi 🧭 ghi "TẠM DỪNG" để 👑 dọn asset.
- Nguyên nhân gốc: chỉ đọc file ghi chú một lần lúc mở phiên; tin nhắn giữa các kênh tới trễ khi đang chạy lệnh dài.
- Luật từ nay: đọc lại phần cuối file ghi chú của 🧭 trước mỗi đợt sửa lớn và trước mỗi lần chạy Unity.

### L-094 — Hiểu sai lời user về thời hạn hiệu ứng rồi báo "code đã đúng" (2026-12-24)  #process #script
- Triệu chứng: 🔨 báo 🧭 sai hai lần về luật choáng (lần đầu "câm lặng", lần sau "giữ nguyên"), user phải giải thích ba lần.
- Nguyên nhân gốc: so lời user với cụm "1 lượt" trong spec, không so từng lượt; test `Stun_NoMoveNoSkillNoCounter_OneTurn` cũng không kiểm đánh trả ở lượt kế của đối thủ.
- Luật từ nay: luật có thời hạn thì viết ra từng lượt (A làm choáng → B → A → B), ghi mỗi lượt quân đó làm được gì, đưa user xác nhận rồi mới kết luận đúng hay sai.

### L-093 — Hướng dẫn user chơi thử mà không dặn chế độ server của Editor (2026-12-24)  #process #script
- Triệu chứng: user không qua được Tiêu đề, game báo lỗi kết nối dù mạng tốt.
- Nguyên nhân gốc: Editor đang ở `Online Mode/UGS (development)`, mà server `development` còn bản cũ, trả field `fragments` máy mới không còn: `DeserializationException` bị gộp vào hộp "không kết nối được".
- Luật từ nay: đổi `ServerState`/`GameData` mà chưa deploy thì hướng dẫn chơi thử phải ghi bước chọn `Tools/BunDauPeo/Online Mode/Local`.

### L-092 — Báo test xanh theo mã thoát của script bọc ngoài (2026-12-24)  #script #process
- Triệu chứng: 🔨 báo "ba ca PlayMode đã xanh" trong khi 2/3 ca đỏ; phải đính chính ngay sau đó.
- Nguyên nhân gốc: script gọi `unity test` rồi in thêm kết quả, nên mã thoát là của lệnh in cuối cùng (0), không phải của bộ test.
- Luật từ nay: script bọc phải trả lại mã thoát của `unity test`; chỉ báo xanh sau khi đọc số `passed`/`failed` trong file kết quả.

### L-091 — AI lấy số ngẫu nhiên từ RNG của trận nên lặp mãi một nước (2026-12-24)  #script #process
- Triệu chứng: AI Dễ của trận cờ đi qua đi lại hai ô tới hết 50 lượt khi hai bên chưa đánh nhau (khoảng 1/6 số hạt giống ở một thế thử).
- Nguyên nhân gốc: điểm ngẫu nhiên lấy từ bản sao `s.Random`, mà số này chỉ đổi khi có đòn đánh; test tiến lên chỉ thử một hạt giống.
- Luật từ nay: số ngẫu nhiên suy từ trạng thái phải trộn thứ luôn đổi mỗi lượt (`TurnsUsed`); test hành vi AI chạy nhiều hạt giống và có ca đối thủ đứng yên.

### L-090 — Sửa hàng chờ ở một đường gửi mà bỏ sót đường kia (2026-12-24)  #script #process
- Triệu chứng: sau một lần mất trả lời, hàng chờ Coin quán mãi chậm một lô: tạm dừng app không gửi hết. Vòng "lô cũ xong thì gửi lô kế" chỉ được thêm ở `CommandGate.RunAsync`, thiếu ở `SendOnceAsync`; test cũ lại ghi luôn số sai làm mong đợi.
- Luật từ nay: sửa cách gửi hay chốt lô thì sửa cả hai đường của `CommandGate` (lệnh người chơi và gửi nền), kèm test "lỗi một lần rồi mạng tốt nhiều lượt" kiểm số chờ về 0.

### L-089 — Sự kiện của scene cũ tới sau `Shutdown` gửi lệnh server bằng phiên đã bỏ (2026-12-23)  #script #process
- Triệu chứng: bị máy khác chiếm phiên, về Tiêu đề thì hộp "Máy khác" bật lại: `RestaurantService.Left` bắn lúc scene quán huỷ, hàng chờ Coin gửi tiếp qua `CommandGate` dùng chung. Chỉ PlayMode bắt được.
- Luật từ nay: thứ gì tự gửi lệnh nền (hàng chờ, đẩy save) phải bị dừng trong `OnlineStartup.TearDownGame`, không dựa vào việc bỏ tham chiếu; handler đã gắn vẫn giữ object cũ.

### L-088 — Builder sinh asset theo `Id` sửa được: test đổi `Id` để lại asset rác trong dữ liệu thật (2026-12-23)  #unity-files #script
- Triệu chứng: `ProjectSetupTests.Run_AfterSampleIdWasRenamed_DoesNotThrow` đổi Id nhân vật rồi chạy `ProjectSetup.Run`; `CreateItemData` đặt tên mảnh theo `character.Id` nên tạo hẳn `item_frag_renamed_by_test` (asset, danh mục, 3 khoá chữ). Lượt test đầu xanh, lượt sau mới đỏ.
- Luật từ nay: hàm mà `ProjectSetup.Run` gọi phải đặt tên asset theo thứ cố định (tên file), không theo field sửa được. Thêm bước dựng asset vào `Run` thì chạy EditMode **hai lượt** và xem `git status` sau test.

### L-087 — Đổi font cả game: quét `Text` mà quên `TextMesh` trong thế giới (2026-12-23)  #ui #scene-prefab
- Triệu chứng: đổi sang Coiny bằng `ProjectSetup.ApplyUiFont`, chữ UI đổi hết nhưng tên nhân vật/chấm món trên sàn quán (`TextMesh`) vẫn LiberationSans; `UiFontTests.ScenesAndPrefabs_UseOnlyTheGameFont` bắt được.
- Nguyên nhân gốc: chỉ nghĩ tới `UnityEngine.UI.Text`; `TextMesh` cũng giữ font, và renderer của nó giữ vật liệu của font.
- Luật từ nay: đổi font thì quét cả `Text` lẫn `TextMesh` (đổi luôn `MeshRenderer.sharedMaterial = font.material`); kiểm bằng GUID font trong file scene/prefab, không kiểm theo kiểu component. Coiny vẽ `/` nghiêng trái như `\` và `V` như `U` (thiết kế của font, user đã biết chữ V).

### L-086 — 👑 giao 📋 gộp nhánh worktree vào `user/temp` khi user chưa đồng ý (2026-12-23)  #git #process
- Triệu chứng: 👑 nhắn 📋 "đưa nhánh spec vào user/temp"; 📋 merge `2b84112` và push trước khi user trả lời câu hỏi gộp hay giữ nhánh riêng.
- Nguyên nhân gốc: coi việc gộp nhánh docs là thường lệ; tin nhắn kênh khác không phải lời user.
- Luật từ nay (user đổi 2026-12-24: "muốn gộp rồi xóa thì chỉ cần báo thư ký, không cần xác nhận trong kênh đó"): nhánh task đã xong và nội dung đã duyệt thì nhắn thẳng 📋, không hỏi lại. Nội dung chưa duyệt thì vẫn không gộp. Chi tiết: [unity-workflow, mục Git](../guides/unity-workflow.md#git).

### L-085 — Ảnh UI có hoạt ảnh không chấm theo số điểm ảnh khác (2026-12-18)  #process #ui
- Triệu chứng: D-023 H-b chấm ảnh `hubb-*`/`hubc-*` theo số điểm ảnh khác ảnh gốc, tiêu chí sai 2 lần: lượt chụp sau luôn lệch nhịp hoạt ảnh (khách đi, hộp mờ dần, chữ "Touch to start" nhấp nháy) với lượt gốc, kể cả màn Tiêu đề không đụng tới.
- Luật từ nay: kiểm cấu trúc bằng snapshot `diff` (thứ tự vẽ, `activeSelf`, mọi giá trị serialized); ảnh chỉ để mắt người soát (ảnh ghép gốc | sau | vùng khác tô đỏ), không đặt ngưỡng điểm ảnh.

### L-084 — Đổi cha của object làm `SetActive(true)` lúc rời scene chạy `OnEnable` (2026-12-18)  #scene-prefab #ui
- Triệu chứng: D-023 lồng `NavBar` vào `HubNav`; snapshot `diff` rỗng, EditMode xanh, nhưng 2 test PlayMode Gacha đỏ ở TearDown: `GachaView.OnDisable` lúc huỷ scene trả chủ ẩn thanh → `NavBar.SetActive(true)` → `CharactersTabDot.OnEnable` báo lỗi "Roster is not registered" (dịch vụ đã gỡ).
- Nguyên nhân gốc: lúc huỷ scene, bật lại object có cha trực tiếp là `Canvas` gốc không chạy `OnEnable`, còn có cha là object chưa bị tắt tới (anh em vẽ sau) thì chạy. Đổi cha đổi hành vi lúc rời scene, snapshot không thấy.
- Luật từ nay: `OnDisable` mà bật/tắt object khác thì bỏ qua khi rời scene (`if (gameObject.scene.isLoaded)`; `isLoaded` đã false trong lúc huỷ). Đổi cây scene thì chạy PlayMode toàn bộ, không chỉ EditMode + snapshot.

### L-083 — Test chữ so `UiText.Get(key)` với chính nó, hoặc với key trần, không bắt được key thiếu (2026-12-17)  #script #ui
- Triệu chứng: `CombatViewTextTests` so `UiText.Get("combat.skill")` với kết quả hàm dùng cùng bảng nên thiếu key vẫn xanh; `AreNotEqual(key, Get(key))` cũng vô dụng vì `GameText.Get` trả `"#key"` khi thiếu (luôn khác key trần).
- Luật từ nay: kiểm key tồn tại bằng `Assert.IsFalse(text.StartsWith("#"))`; `switch` trên enum không có nhánh mặc định "gán đại một giá trị" (ném `ArgumentOutOfRangeException` như `RarityColor`/`CurrencyName`); trường thời gian/tốc độ của `UiTuning` có `[Min(0.01f)]`.

### L-082 — Ảnh `Capture1080` chụp khi Editor đang ở Device Simulator: UI to sai tỉ lệ (2026-12-17)  #ui #process
- Triệu chứng: ảnh 1920×1080 của U-a có UI to ~1,16 lần, nút Back trông như đè tiêu đề StageInfo dù ở 16:9 thật thì không.
- Nguyên nhân gốc: `CanvasScaler` (match 0.5) tính scale theo màn Play đang chạy; Editor mở Device Simulator 2260×1080 nên ảnh chụp mang bố cục màn rộng chứ không phải 16:9.
- Luật từ nay: trước khi chụp 16:9, đặt `PlayModeWindow.SetViewType(GameView)` + `SetCustomRenderingResolution(1920, 1080, ...)`, chụp xong trả về `SimulatorView`. Lỗi bố cục màn rộng thì kiểm bằng test EditMode đặt kích thước hộp (vd `StageInfoLayoutTests`), không dựa vào ảnh.

### L-081 — Subagent review đọc `Library/PackageCache` để tra GUID script (2026-12-16)  #process
- Sai: review cuối D-022 bước 2 (subagent chỉ đọc) grep `.meta` trong `Library/PackageCache` để tìm script theo GUID, trái luật CLAUDE.md "không đụng `Library/`".
- Nguyên nhân gốc: prompt review không nhắc luật thư mục cấm; subagent không tự đọc CLAUDE.md.
- Luật từ nay: prompt giao subagent (review hay tìm kiếm) ghi rõ "không đọc `Library/`, `Logs/`, `Temp/`, `UserSettings/`, `_Scratch/`". GUID thuộc package thì tra bằng tên script/class trong `Assets/` hay docs package, hoặc bỏ qua và ghi "chưa tra được".

### L-080 — File đã ghi là "của user, không đụng" thì không hoàn nguyên, kể cả khi trông giống file build tự sinh (2026-12-16)  #git #process
- Triệu chứng: 👑 `git checkout --` `Assets/Settings/UniversalRP.asset` sau build WebGL vì diff giống hệt diff build (URP prefiltering), trong khi chính brief của 👑 ghi file này là của user, không đụng. Không còn blob để lấy lại.
- Nguyên nhân gốc: phán đoán theo mẫu diff, không hỏi chủ file; git không lưu bản chưa commit.
- Luật từ nay: file nằm trong danh sách "của user / không đụng" thì chỉ báo, không hoàn nguyên, không xoá; muốn dọn thì hỏi user. Trước khi hoàn nguyên bất kỳ file nào chưa commit mà không phải của mình: lưu `git diff <file>` vào thư mục ghi chú trước.


### L-079 — Hàm Editor sửa scene/prefab: đúng ngay lần chạy đầu, lần sau chỉ sửa tại chỗ (2026-12-16)  #process #scene-prefab #unity-files
- **Sai:** phải chạy lại builder sau khi phát hiện thiếu một cờ, nên định `git checkout` scene + `rm` prefab để dựng lại: user từ chối, rồi auto mode chặn luôn lượt `unity run -executeMethod` kế.
- **Luật:** trước khi chạy builder, soát danh sách kiểm của test (raycast, chữ, số) ngay trong code; cần sửa sau thì sửa idempotent trên bản đang có, không khôi phục/xoá file để dựng lại.
- Chữ ký hiệu trong scene (vd. `×`, U+00D7) nằm trong dải `[À-ỹ]`; kiểm chữ tiếng Việt phải loại `×÷`.

### L-078 — Đổi field/hàm private mà test gọi bằng reflection: một test hỏng kéo đỏ 19 test sau (2026-12-16)  #script #process
- Sai: chuyển `AccountBoxes` sang prefab bỏ field `_conflict`; `SmokeLoopTests` lấy nó bằng `GetField("_conflict")` → NRE giữa chừng, hộp bỏ mở, teardown Smoke không xoá `AccountBoxes` nên `AccountDim` che `TapArea` ở 19 test sau.
- Luật: trước khi đổi tên/bỏ thành viên private, `Grep "\"<tên>\""` trong `Tests/` (reflection gọi bằng chuỗi). Đọc lỗi PlayMode từ test đỏ **đầu tiên** theo thứ tự chạy; "bị che bởi" ở nhiều test thường là dây chuyền.

### L-077 — WebGL: `Task.Delay` không chạy; lỗi thứ tự nạp bảng chữ không lộ trong Editor (2026-12-16)  #script #build
- Bẫy: WebGL không có timer thread nên `Task.WhenAny(x, Task.Delay(...))` không bao giờ hết hạn; Editor tự nạp bảng đồng bộ nên đọc chữ quá sớm vẫn ra chữ.
- Luật: chờ có hạn bằng coroutine đếm `Time.realtimeSinceStartup`. Test thứ tự nạp: `GameText.ResetCache()` rồi assert `GameText.SyncLoads == 0`.
- Bộ test EditMode gọi `ProjectSetup.WireBootScene`: thêm field vào đó thì chạy test là `Boot.unity` bị ghi.

### L-076 — MonoBehaviour khai báo trong file khác tên class: scene mất script lúc chạy (2026-12-16)  #script #scene-prefab
- **Sai:** `PopupSound` nằm trong `SoundRoute.cs`; builder `AddComponent` rồi lưu thì scene chỉ giữ script nhúng (`!u!115`), lúc chạy báo `The referenced script (Unknown) is missing`, 16/17 hộp ở Quán mất tiếng (dựng lại scene thì mất cả 17).
- **Luật:** mỗi MonoBehaviour gắn vào scene/prefab ở file cùng tên class. Soát: scene không được có `!u!115`.

### L-075 — WebGL: font có sẵn của Unity làm mất dấu tiếng Việt (2026-12-16)  #ui #build
- **Sai:** bản WebGL hiện "Ting Vit" thay "Tiếng Việt" (mất ữ, ế, ệ, ạ, ơ, ư…). Có từ bản web 11/12; test Editor và ảnh chụp Editor không lộ vì Editor mượn font hệ điều hành.
- **Luật:** kiểm bản WebGL phải đổi sang tiếng Việt và đọc chữ trên màn, không chỉ xem chữ có đổi ngôn ngữ.
- **Nguyên nhân:** `LegacyRuntime.ttf` không chứa glyph nào (chỉ mượn font hệ điều hành). Chữ mới gán font bằng `UiFont.Load()`; `UiFontTests` chặn font có sẵn và ký tự thiếu glyph.

### L-074 — Localization: khi Play phải chọn được một locale lúc khởi tạo, dù chỉ đọc bảng bằng locale tường minh (2026-12-16)  #script #ui
- Bẫy: xoá hết Startup Locale Selector (để không lưu `PlayerPrefs` ngoài Reset Save) thì `InitializationOperation` `LogError` "No Locale could be selected" khi Play/bản build; EditMode không lộ vì dùng Project Locale.
- Luật: mọi đường khởi tạo Localization đi qua `GameText` (gắn selector tạm theo `GameLanguage`, gỡ sau khi xong); không gọi thẳng `LocalizationSettings` ở nơi khác. `AsyncOperationHandle.Task` không dùng trên WebGL, dùng callback `Completed`.
- Cửa sổ Device Simulator mở khi Play vẫn ra một lỗi này (plugin Localization của package tự hỏi locale): chỉ trong Editor, không vào bản build, không phải lỗi của `GameText`.

### L-073 — Báo tiến độ một tính năng: tìm cả spec đã duyệt chưa làm, kể cả trên nhánh docs riêng (2026-12-11)  #process #docs
- Sai: 👑 báo "màn đánh xong" chỉ dựa board + asset trên nhánh hiện tại, quên Combat 2 (Ẩm Chiến: bố cục hàng ngang, Aura theo hàng, Chọn Lõi, 3 wave = 3 sao) user duyệt 2026-12-01, spec nằm trên `docs/combat-aura-spec` chưa merge, bị đẩy khỏi hàng khoá khi ưu tiên demo.
- Đúng: trước khi báo, `git log --all --grep=<tính năng>` + đọc `streams/<luồng>.md`; việc đã duyệt mà chưa làm phải nằm trên board (Luồng hoặc Chờ user), không chỉ trong log luồng.


### L-072 — Test PlayMode không `GetResult()` một Task chờ tay: treo cả Editor (2026-12-11)  #process #script
- Triệu chứng: `unity test --mode PlayMode` chạy tới hết thời gian (550 giây) không ra XML; log dừng ở giữa một test.
- Nguyên nhân gốc: SetUp dựng người chơi giả bằng `account.LinkItchAsync().GetAwaiter().GetResult()` với bộ xác thực giả giữ tay (TaskCompletionSource chưa hoàn tất); luồng chính chờ chính mình.
- Luật từ nay: trong test, đối tượng giả dùng chung cho nhiều dịch vụ có cờ "hoàn tất ngay" cho phần dựng sẵn; chỉ bản "giữ tay" mới đi qua UI. Không `.GetResult()`/`.Wait()` trên Task có thể chưa xong.

### L-071 — `LocalizedText.SetKey` không vẽ lại chữ; Boot đặt ngôn ngữ theo máy (2026-12-11)  #ui
- Triệu chứng: nút Tiêu đề/Hồ sơ đổi key sang "Đăng nhập itch.io" nhưng vẫn hiện chữ cũ; ảnh chụp "VI" ra tiếng Anh.
- Nguyên nhân gốc: `SetKey` chỉ ghi key, chữ vẽ ở `OnEnable`; Boot đặt `GameLanguage.Current` theo ngôn ngữ máy nên đặt Vi trước khi nạp scene bị ghi đè.
- Luật từ nay: đổi key lúc chạy thì ghi luôn `Text.text = UiText.Get(key)`; muốn ảnh VI/EN thì đặt ngôn ngữ **sau** khi scene nạp rồi tắt/bật lại mọi `LocalizedText` (hàm `UseLanguage` trong `ItchPlayTests`).

### L-070 — View dùng lại (pool) nhớ "giá trị mặc định" bằng `== null` sẽ nhớ nhầm hình đã thay (2026-12-11)  #ui #script
- Triệu chứng: `BattleUnitView` gán hình quái rồi Bind lại quái không hình, thân vẫn hiện hình cũ (sprite mặc định của scene là null nên `if (_default == null) _default = body.sprite` chụp lại hình quái).
- Luật từ nay: nhớ mặc định bằng cờ `bool` (chụp đúng một lần), không bằng kiểm null; test Bind hai lần liên tiếp (có hình rồi không hình).

### L-059 — Image kiểu Filled không có sprite thì thanh luôn đầy; tên object `Tile_*` bị test sàn cấm (2026-12-09)  #ui #scene-prefab
- Triệu chứng: thanh thân thiết ở Hồ sơ khách luôn đầy dù điểm thấp; EditMode đỏ `FloorIsTilesCoveringTheLargestFloor` sau khi thêm mẫu hình `Tile_*_PH` cho Nối cặp.
- Nguyên nhân gốc: `Image.Type.Filled` bỏ qua `fillAmount` khi `sprite == null`; test sàn coi mọi object tên `Tile_` là ô sàn.
- Luật từ nay: thanh/vòng dùng `Filled` luôn gán sprite (UISprite/Knob); object hình món của mini game đặt tên `ConnectTile_*_PH_96x96`, không dùng tiền tố `Tile_`.

### L-069 — ProjectSetup chỉ tạo asset còn thiếu: sửa bảng màn/quái không đổi asset đã có (2026-12-10)  #unity-files #script
- **Sai:** đổi `StageTable`/`EnemyTable` rồi mô phỏng cân bằng, số vẫn là của lần dựng đầu (`GetOrCreateAsset` giữ asset có sẵn, kể cả `st_1_1` đã đổi nghĩa); `ChapterCatalog._items` còn phần tử trống sau khi xoá `ch0_3` làm `SelectMany` ném NullReference.
- **Luật:** đổi nghĩa id hoặc bỏ asset thì thêm bước migrate xoá bằng `AssetDatabase.DeleteAsset` (có cờ nhận biết, chạy một lần), không `rm` file/`.meta`; `EnsureObjects` gán lại cả khi mảng có phần tử trống. Khi chỉnh số khi mô phỏng, xoá asset sinh bằng `AssetDatabase.DeleteAsset` trong setup của test Explicit.

### L-068 — Build WebGL đổi target đang bật của Editor: test hành vi theo `UNITY_WEBGL` đỏ giả (2026-12-10)  #build #process
- **Sai:** sau `unity build --target WebGL` target đang bật của Editor thành WebGL, `WebDemo.IsWeb` = true: `ServerChoiceTests` (1 ca) và 8 PlayMode test UI tài khoản (hồ sơ, Tiêu đề, thư liên kết) đỏ dù code đúng.
- **Luật:** test dùng tham số `isWeb` tường minh khi có thể; sau mỗi lượt build WebGL đưa target về Android (`unity run . -- -buildTarget Android -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyBuildSettings`) rồi mới chạy test đầy đủ. Unity cũng thêm `m_BuildTarget: WebGL` vào `m_BuildTargetBatching` của `ProjectSettings.asset`: gỡ 3 dòng đó trước khi giao 📋.

### L-067 — WebGL: save.json không vào IndexedDB nếu trang không bật autoSyncPersistentDataPath (2026-12-10)  #build #process
- **Sai:** bản build Development WebGL chạy được nhưng mất save sau F5 (Gem 1500 → 600 → F5 → 1500): IndexedDB chỉ có `PlayerPrefs`, không có `save.json`. Unity 6 không tự sync `persistentDataPath` trừ khi trang đặt `config.autoSyncPersistentDataPath = true` (mẫu trang mặc định để dòng đó dạng comment; console có cảnh báo "Manual synchronization ... JS_FileSystem_Sync() is deprecated").
- **Luật:** bản web dùng mẫu trang `PROJECT:BunDauPeoWeb` (`Assets/WebGLTemplates/BunDauPeoWeb`, bản sao Default chỉ bật cờ này; `WebGLBuild.Problems` bắt khi chọn mẫu khác). Đã kiểm: F5 giữ Gem, rời trang rồi mở lại giữ pity, Reset + F5 vẫn là game mới. Khi đổi mẫu trang: kiểm F5 bằng Gem trừ (số không tự hồi) và kiểm IndexedDB `/idbfs` có `save.json`. Pane trình duyệt của app khi ẩn chỉ chạy ~1 fps: dùng để kiểm chức năng, không dùng để đo fps. File nén Release khi bật Decompression Fallback có đuôi `.unityweb`, không phải `.gz`.

### L-066 — Đo batch quán: batch mode không render, URP 2D mỗi SpriteRenderer một draw call (2026-12-10)  #performance #process
- **Sai:** đo batch/GC bằng test batch mode: `UnityStats`, `ProfilerRecorder` Render và Frame Debugger đều ra 0 vì không vẽ; GC ~800 B/khung gần như toàn là nền Editor (cảnh rỗng 822 B) nên suýt đi tìm rác không có.
- **Luật:** đo batch bằng Editor mở (`unity open .`, rồi `unity command script eval_file` đọc `UnityEditor.UnityStats.batches`, đo xong `unity close .`); đo rác từng `Update` bằng `GC.GetAllocatedBytesForCurrentThread` (`PerfRestaurantTests`). Nhiều SpriteRenderer rời trong URP 2D = ngần ấy draw call: gom ô cố định cùng ảnh/thứ tự vẽ thành mesh (`RestaurantFloorView.RebuildBatches`).

### L-065 — Cắt cụt file khi sửa bằng one-liner python; chữ do View ghi không được gắn LocalizedText (2026-12-10)  #process #script
- **Sai:** ghi đè file bằng `open(p,'w').write(open(p).read()...)` làm file rỗng/cụt (phải `git checkout` dựng lại); đặt `LocalizedText` lên Text mà View ghi lúc chạy (test `LocalizedTexts_KeysExist` đỏ); khung panel kín màn không dùng `FitWidthScale` nên thẻ nằm ngoài vùng bấm.
- **Luật:** sửa file bằng Edit hoặc đọc hết rồi ghi, không mở 'w' trước khi đọc xong; Text do View ghi dựng bằng `NewText` (không NewLabel); panel kín màn bọc khung 1920 trong `FitWidthScale`.

### L-064 — Khách đến quán bốc ngẫu nhiên mở popup sự kiện chặn test UI (2026-12-10)  #process #script
- **Sai:** chuyển sinh iconic/sự kiện sang lượt khách đến (20% sự kiện) làm Hub test PlayMode vấp popup ngẫu nhiên; đặt tên nút "SkipButton" trùng nút của Gacha nên test tìm theo tên báo nhiều kết quả.
- **Luật:** test hub tắt lượt bốc (`Simulation.ArrivalHook = null`, đã gắn ở `WaitForNewHub`); test iconic/sự kiện tự gọi `Iconic.Spawn(id)` / `Events.Spawn(pick)`. Tên object UI phải duy nhất trong scene (`StorySkipButton`).
- **Bổ sung (2026-12-10):** `WaitForNewHub` chỉ tắt hook sau khi nạp lại scene; đoạn chờ khách ăn (`SeedRestaurantForShots`, tới 45 giây) chạy trước đó nên vẫn có thể bốc popup sự kiện (`Hub_Screenshots…` đỏ lúc xanh lúc đỏ tuỳ thời gian scene). Test nào chờ lâu trong quán phải gán `ArrivalHook = null` ngay sau khi nạp scene.

### L-060 — Test PlayMode gọi Tick lớn sinh nhiều khách iconic ngẫu nhiên (2026-12-09)  #process #script
- Triệu chứng: sau khi có 3 khách quen, test "Cô Mai" lúc xanh lúc đỏ (hai khách ngồi, nút Giúp đầu tiên là của khách khác).
- Nguyên nhân gốc: `Tick(301)` chạy 20 lần kiểm xác suất; trước đây chỉ có một khách nên `Sitting` chặn trùng.
- Luật từ nay: test cần đúng một khách gọi `Iconic.ForceNext(id)` trước khi `Tick` (khi đó không sinh khách ngẫu nhiên tới khi khách ép xuất hiện).

### L-058 — View popup giữ `_root` riêng nên `GetComponentInParent` không tìm được nút; chụp ảnh xong cần 1–2 frame mới bấm được (2026-12-09)  #ui #process
- Triệu chứng: test PlayMode `FindButtons("PlayButton").First(b => b.GetComponentInParent<IconicIntroPopup>() != null)` ném "no matching element"; sau `ScreenCapture1080.Capture` nút trả `Blocked`.
- Nguyên nhân gốc: script popup nằm trên object anh em của `_root`, không phải cha của nút; `Capture` đổi thứ tự Canvas tạm nên raycast chưa khôi phục trong frame đó.
- Luật từ nay: lấy nút theo `_root` của view (`b.transform.IsChildOf(root)`), và `yield return null` hai lần sau mỗi `Capture` trước khi bấm. Tên object mới không được bắt đầu bằng `Tile_` (test sàn quán cấm), và `Text` mà view ghi lúc chạy không được gắn `LocalizedText`.

### L-057 — Test "cân hai bên" đo rect của Text rộng hơn chữ nên không bắt được nội dung lệch (2026-12-04)  #ui #process
- Triệu chứng: user báo màn kết quả Gacha và info nhân vật căn lệch, trong khi `PageFitTests` cân hai bên xanh. Info nhân vật: chữ cột phải dừng ở x ≈ 1520 trong khung 1920 vì rect `Text` rộng 1120; thẻ reveal có ảnh trái, tên phải-dưới; khung Total neo trên nên thừa 120 px dưới (thanh dưới ẩn lúc quay).
- Nguyên nhân gốc: test đo bao của mọi `Graphic` (gồm rect Text rỗng hay rộng) và chỉ cân trái/phải, không có tâm dọc; vùng khả dụng không tính việc thanh dưới ẩn.
- Luật từ nay: rect `Text` đặt đúng bề rộng chữ cần (không để 1120 cho dòng ngắn) để bao đo được là bao nhìn thấy; test căn giữa đo cả tâm ngang lẫn tâm dọc so với vùng khả dụng thật (`FitWidthScale.FrameWidth`, `CenterVertically`, `VerticalOffsetFor`) ở 4 tỉ lệ (`FrameContent_Centered_InAvailableArea_AtFourAspects`).

### L-056 — Toạ độ hai nút đặt ngược luật đã ghi trong game-design (Cancel/Pull again, 2026-12-04)  #ui #process
- Triệu chứng: game-design (user chốt 2026-12-03) ghi "Cancel trái, Pull again phải"; `GachaSceneBuilder` đặt Cancel x=+250 (phải), Pull again x=−250 (trái); user thấy ngược và phải nhờ đổi.
- Nguyên nhân gốc: neo `BottomCenter` có x dương = phải; code không kiểm đối chiếu luật, test chỉ kiểm không chồng/không tràn.
- Luật từ nay: nút có vị trí trái/phải đã chốt trong game-design thì test phải assert thứ tự (`a.center.x < b.center.x`), không chỉ không-chồng.

### L-055 — `git commit` không đường dẫn cuốn theo file phiên khác đã stage trong index chung (2026-12-04)  #git #process
- Triệu chứng: 7b45ecb (spec C/D lẫn vào commit luật hình tạm) và 98d3a6d (4 file xoá của việc bỏ nhân viên lẫn vào commit board.md, làm HEAD remote không biên dịch). Cả hai: `git add` đúng file được nhờ nhưng `git commit` lấy cả index, mà index chung còn file phiên khác stage sẵn.
- Nguyên nhân gốc: checkout dùng chung, index là của chung; `git add` chỉ thêm vào, không loại phần người khác để lại.
- Luật từ nay: 📋 luôn `git commit -F <msg> -- <các file được nhờ>`; trước commit chạy `git diff --cached --name-only` và báo nếu index có file ngoài danh sách.

### L-054 — `IsPointerOverGameObject` luôn true trên lớp kéo phủ kín màn, nên chặn zoom bằng nó giết luôn zoom (2026-12-03)  #input #ui #process
- Triệu chứng: review phát hiện zoom lăn chuột/chụm ngón của quán chết hẳn ở Lobby và Xây dựng sau khi thêm điều kiện "con trỏ không nằm trên UI"; test chỉ kiểm hàm `!a && !b` nên xanh.
- Nguyên nhân gốc: `WorldDrag` (Image raycast phủ kín Canvas, chính `RestaurantCamera` gắn trên đó) luôn trúng raycast, nên `EventSystem.IsPointerOverGameObject` luôn true.
- Luật từ nay: không chặn input của lớp phủ kín bằng `IsPointerOverGameObject`; nhận sự kiện qua uGUI (`IScrollHandler`, đếm ngón ở `OnPointerDown/Up`) để thứ nằm trên (trang, popup) tự chặn. Test input phải đi qua đường thật (raycast → `ExecuteEvents`), không chỉ test hàm điều kiện.
- Vòng 2: `scrollDelta` của uGUI đã tính theo nấc × `scrollDeltaPerTick` (cảnh đặt 6), không phải `Mouse.scroll` thô, nên hệ số phải tính theo nấc (test chèn đúng MỘT nấc). `pointerId` của chuột/bút dương (deviceId), của chạm là `(deviceId<<24)+touchId` (có thể âm): phân biệt bằng `ExtendedPointerEventData.pointerType`, không bằng dấu. Module có thể xoá con trỏ chạm không gọi `OnPointerUp`: đếm ngón phải kẹp theo ngón thật mỗi frame.
- Vòng 3: `OnPointerUp` được gửi trong `EventSystem.Update`, còn pha Touchscreen đã Ended từ đầu frame; script cùng `executionOrder` 0 với EventSystem không có thứ tự chắc chắn, nên kẹp đếm ở `Update` có thể hạ trước rồi `OnPointerUp` hạ thêm lần nữa (2→1→0 khi vẫn còn một ngón). Kẹp ở `LateUpdate`. Số nấc lăn lấy bằng `currentInputModule.ConvertPointerEventScrollDeltaToTicks`, không tự chia `scrollDeltaPerTick` (có thể <1).

### L-053 — Test EditMode gọi `ResetToDefaults` làm rò ngôn ngữ sang test khác; tên object trùng trong scene làm `Named` ném lỗi (2026-12-03)  #ui #process
- Triệu chứng: `NotifyRuleTests.GiftReward_HiddenWhenAllClaimed` đỏ ("Gifts to claim" thay vì tiếng Việt) chỉ khi chạy cả bộ; `Single` ném "more than one matching element" vì `NameText` có 25 chỗ trong scene.
- Nguyên nhân gốc: `ResetToDefaults` gọi `ApplyLanguage` đặt `GameLanguage.Current` = tiếng Anh, test mới không trả lại; tên chung chung ở popup mới trùng tên ở màn khác.
- Luật từ nay: test gọi `ResetToDefaults`/đổi ngôn ngữ thì `TearDown` trả `Language.Vi`; object mới trong scene đặt tên có tiền tố màn (`ProfileNameText`), grep `m_Name: <tên>` trong scene trước khi dùng.

### L-050 — Test PlayMode đặt tiến độ qua `session.Save` nên server từ chối vào trận (2026-11-29)  #script #process
- Triệu chứng: test thêm id vào `session.Save.ClearedStages` để "clear chapter 1", Bản đồ hiện đúng nhưng Vào trận không nạp scene Battle (30 s timeout).
- Nguyên nhân gốc: `EnterStageAsync` kiểm trên state của `LocalGameServer`, không đọc save cục bộ.
- Luật từ nay: test đặt trước tiến độ thì ghi vào `server.State` (ép kiểu `LocalGameServer` từ `ServiceLocator.Get<IGameServer>()`) rồi `session.ApplyServerState(server.State)`, như các test cũ.

### L-052 — Lớp bắt chạm toàn màn không được là Button; test gọi hàm private của lớp cha phải đi lên chuỗi kế thừa (2026-12-02)  #ui #script #process
- Triệu chứng: lớp tắt menu phủ cả màn bị test bố cục quét như một nút đè mọi thứ; `GetMethod("OnEnable")` trên lớp con trả null nên 13 test NullReference.
- Nguyên nhân gốc: test layout quét mọi `Button` của LobbyHud (cả tắt, L-025); reflection `NonPublic` không thấy hàm private khai báo ở lớp cha.
- Luật từ nay: lớp bắt chạm toàn màn là `Image` + `IPointerClickHandler`, không phải Button (script `ClickCatcher` từng làm việc này đã gỡ 2026-12-03 vì không còn nơi dùng; cần lại thì viết lại theo luật này); điều khiển nổi theo thế giới đặt ngoài LobbyHud. Gọi private bằng reflection thì duyệt `BaseType` với `DeclaredOnly` (`FurnitureUiRig.Call`).

### L-051 — Thế giới SpriteRenderer nằm ngoài Canvas: view bị dỡ sau người; ảnh chụp để sprite đè HUD (2026-12-02)  #scene-prefab #ui
- Triệu chứng: sau khi quán chuyển sang thế giới Tilemap, `RestaurantView.OnDisable` ném `MissingReferenceException` ở mọi lần dỡ scene (3 test PlayMode đỏ); ảnh `ScreenCapture1080` có cây đè banner và thanh dưới.
- Nguyên nhân gốc: người nằm trong object `World` ngoài Canvas nên bị huỷ trước view; Canvas Screen Space Camera xếp chung với `SpriteRenderer` theo `sortingOrder` (Overlay thật luôn ở trên nên chỉ ảnh chụp bị).
- Luật từ nay: `OnDisable` của view kiểm null trước khi `Destroy` object ngoài Canvas; `ScreenCapture1080` nâng `sortingOrder` mọi Canvas gốc/override lên +10000 khi chụp rồi khôi phục. Người/món dùng `SortingGroup` để xếp theo y.

### L-049 — Công cụ chạy lệnh (ctx_execute) có thư mục làm việc là checkout chung, không phải worktree (2026-11-27)  #git #process
- Triệu chứng: 🔨 O4-c sửa docs bằng `ctx_execute` với đường dẫn tương đối; hai file bị sửa ở `D:\Unity\BunDauPeo` (nhánh luồng khác) thay vì worktree, 📋 không thấy chúng trong worktree.
- Nguyên nhân gốc: `Bash` và `Edit`/`Write` theo thư mục worktree, còn `ctx_execute` chạy ở thư mục dự án gốc.
- Luật từ nay: ở worktree thì mọi lệnh ghi file qua `ctx_execute` dùng đường dẫn tuyệt đối vào worktree; sau khi sửa, `git status` trong worktree phải thấy file đó (và checkout chung không có thêm file lạ).

### L-048 — Kênh 🔨 sửa code trong checkout chung khi chưa có khoá, lúc checkout đang ở nhánh luồng khác (2026-11-25)  #git #process
- Triệu chứng: 🔨 O3-e (Online) viết sẵn code vào `D:\Unity\BunDauPeo` trong khi khoá Unity và nhánh checkout (`feature/character-level`) đang của luồng Nhân vật; 3 file lạc suýt lọt vào commit và test của luồng kia.
- Nguyên nhân gốc: luật khoá chỉ nói "chạy Unity", không nói "sửa file trong checkout chung".
- Luật từ nay: sửa bất kỳ file nào trong checkout chung cũng cần khoá Unity (luật 1 trong `docs/studio/README.md`). Chưa có khoá thì chỉ đọc; muốn viết trước thì dùng worktree riêng (không chạy Unity ở đó).

### L-047 — `GetOrCreateAsset` không áp init lên asset đã có; đổi builder thì scene phải dựng lại (2026-11-24)  #unity-files #scene-prefab
- Thêm dòng dữ liệu mới vào `init` của `ProjectSetup` (ví dụ thưởng thuốc cho `st_1_*`) không chạm asset đã tồn tại; test dữ liệu đỏ dù code đúng. Cần bước vá riêng, idempotent, chỉ thêm dòng còn thiếu (xem `EnsureExpPotionRewards`), và test bảng mẫu (`SampleStages_MatchSpecTable`) phải cập nhật cùng lúc.
- Đổi `*SceneBuilder` rồi chạy test scene mà chưa `RebuildRestaurantScene` thì test đọc file scene cũ và đỏ ("field null"): dựng lại scene trước khi chạy EditMode.

### L-046 — Overlay tĩnh giữ danh sách `Text` đã bị huỷ; plugin Unity ngoài đòi bản Unity mới hơn (2026-11-24)  #ui #build #process
- Overlay dựng bằng code, sống qua đổi scene (`AccountBoxes`, `OnlineOverlay`) mà giữ danh sách `Text` trong static: test dọn object thì danh sách còn trỏ vào cái đã huỷ (`MissingReferenceException` ở lần chạy sau, chỉ lộ khi chạy cả bộ). Khi dựng lại hộp (`_root == null` theo Unity) phải xoá danh sách đó.
- Plugin ngoài (Sign in with Google của Google) ghi "Unity 6.5+" thì build Android trên Unity 6.3 vỡ vì thiếu Kotlin cho `.androidlib` (AGP cũ). Đọc ghi chú bản Unity và gradle template của plugin trước khi nhập; thử xong mà vỡ thì gỡ sạch (manifest, `Assets/Plugins`, `ProjectSettings/AndroidResolverDependencies.xml`) và báo, không vá gradle đoán mò (D-011).

### L-045 — Danh sách cuộn chỉ kéo được khi bấm trúng nút trong hàng, và lăn chuột không chạy (2026-11-24)  #ui #input
- Triệu chứng: trang Nhiệm vụ phải ấn đúng nút của một dòng rồi vuốt mới cuộn; vuốt trên chữ hay khe giữa hai dòng thì đứng yên; lăn chuột không cuộn (user playtest 1, bản itch.io chạy trên máy tính).
- Nguyên nhân gốc: `ScrollRect` chỉ nhận kéo và lăn khi điểm chạm trúng một `Graphic` raycast bên dưới nó; hàng nền và khung cuộn đều `raycast: false` nên chỉ nút (Graphic duy nhất) bắt được sự kiện rồi chuyển lên `ScrollRect`. Tick lăn của Input System còn nhỏ nên độ nhạy mặc định (1) cuộn không thấy.
- Luật từ nay: dựng danh sách cuộn trong builder thì gọi `GachaSceneBuilder.ConfigureScroll(scroll)` (Image alpha ~0,004 raycast trên chính `ScrollRect`, `cullTransparentMesh = false`, `scrollSensitivity` 40); alpha 0 hẳn thì Canvas bỏ qua khi raycast. Có `ScrollListTests` đọc scene và PlayMode raycast từ dòng, nút, khe giữa hai dòng.

### L-044 — `Update` của view dùng LINQ, `foreach` qua interface, `new` và chuỗi mỗi khung: ~1 KB/khung (2026-11-18)  #script #ui
- Triệu chứng: Profiler đo ~1,5 KB GC mỗi khung ở mọi màn (ngưỡng 0 B khi đứng yên, ≤ 1 KB trong trận). Một phần là Editor (khung trống cũng ~740 B); phần của code: `_pages.OfType<>()` và `Where().ToList()` trong HubNav/BattleSession, `foreach` qua `IReadOnlyList`/`IEnumerable`, `new StaminaState` trong `StaminaService`, `new bool[]` mỗi khung, và chuỗi dựng lại mỗi khung (`WaveLabel`, `SpeedLabel`, `Substring`).
- Nguyên nhân gốc: viết view theo kiểu "vẽ lại mỗi khung, rẻ" mà không đo; `GetAllocatedBytesForCurrentThread` trả 0 trong Unity nên đo nhầm là sạch.
- Luật từ nay: trong `Update` chỉ dùng vòng `for` theo chỉ số, danh sách và mảng dựng sẵn, và chỉ gán chuỗi khi giá trị đổi. Đo bằng `ProfilerRecorder` "GC Allocated In Frame" (`GcMeasureTests`), trừ khung trống làm nền.

### L-043 — Cổng một-lệnh giữ cờ bận qua một phiên bị bỏ thì kẹt mãi (2026-11-18)  #script #process
- Triệu chứng: lệnh mất trả lời, hộp Mất kết nối bị hộp Máy khác thay, Về Tiêu đề; `Busy` vẫn true, mọi lệnh sau đó nhận lỗi im lặng.
- Nguyên nhân gốc: lời hứa "Thử lại" chỉ được trả khi người chơi bấm nút; mọi đường thoát khác (`Shutdown`) không biết cổng đang chờ.
- Luật từ nay: thứ chờ người bấm thì mọi đường bỏ phiên phải huỷ nó (`CommandGate.Abort`). Test ca "bỏ giữa chừng" cho mọi cờ bận, cả khi đang gửi lẫn khi hộp đang hiện.

### L-042 — Sửa .cs khi `unity test` đang biên dịch làm lượt chạy hỏng (2026-11-17)  #process #script
- Triệu chứng: lệnh `unity test` chạy nền báo `CS0103/CS1061` ở file tôi đang sửa dở, mất cả lượt (vài phút) mà chẳng kiểm được gì.
- Nguyên nhân gốc: Unity đọc nguồn lúc biên dịch đầu lượt; sửa tiếp trong lúc đó cho nó thấy bản nửa vời.
- Luật từ nay: đã bắt đầu `unity test`/`unity run` thì không sửa `.cs` cho tới khi nó xong (sửa docs thì được); gom xong cả nhóm sửa rồi mới chạy một lần.

### L-041 — Test service qua LocalGameServer không được khẳng định kết quả roll (2026-11-17)  #script
- Triệu chứng: `Pull_Ok_AppliesStateAndRaisesChanged` đỏ ngẫu nhiên (pity mong 1, thực 0).
- Nguyên nhân gốc: `LocalGameServer` roll bằng `System.Random` thật; 5% quay trúng SSR thì pity về 0.
- Luật từ nay: test service (Gacha) chỉ khẳng định thứ không phụ thuộc roll (Gem, số dòng, khớp với `server.State`); ca cần roll cụ thể thuộc `HandlerGachaTests` (random giả có kịch bản, L-006).

### L-040 — Trả cài đặt ký bằng setter làm Unity ghi rác vào ProjectSettings.asset (2026-11-16)  #build #editor
- Triệu chứng: sau `BuildRelease` thật, `AndroidKeystoreName` trong `ProjectSettings.asset` thành `'{inproject}: '` dù `Restore()` đã gán lại giá trị cũ (rỗng, kể cả `null`); test đọc file đỏ.
- Nguyên nhân gốc: setter `PlayerSettings.Android.keystoreName` luôn chuẩn hoá đường dẫn, không giữ được chuỗi rỗng.
- Luật từ nay: trả lại cài đặt Android mà setter chuẩn hoá bằng `SerializedObject` của `PlayerSettings`; test kiểm giá trị `SerializedObject` sau `Apply`/`Restore`, và `git diff ProjectSettings` sau build chỉ có dòng định đổi.

### L-063 — Sửa hàng loạt file bằng regex cắt "đến hết" làm mất cả phần đuôi file (2026-12-09)  #process #script
- Triệu chứng: một lệnh Python cắt khối mã trong `SmokeLoopTests.cs` bằng mẫu không có điểm dừng đóng, xoá luôn mọi thứ tới cuối file; tương tự một hàm phụ `AttendanceLine`/`DecorLine` bị cắt nhầm, chỉ lộ ra khi biên dịch.
- Nguyên nhân gốc: cắt theo mẫu mở rộng không giới hạn điểm kết thúc, và không đếm số lần khớp trước khi ghi.
- Luật từ nay: sửa file bằng script thì `assert` số lần khớp đúng 1, cắt giữa hai mốc rõ ràng, in số dòng trước/sau; mất đuôi file thì khôi phục từ `git show HEAD:<file>` rồi làm lại.

### L-039 — Dòng chữ dài thay đổi (ID người chơi) dựng đúng ảnh mô phỏng nhưng co chữ không đọc được (2026-11-15)  #ui #process
- Triệu chứng: Hồ sơ đặt ID và nút Sao chép cùng hàng như ảnh mô phỏng; ô ID còn 260 px nên ID 38 ký tự co về ~14 px, chỉ thấy khi xem ảnh chụp. User chọn cho ID một dòng riêng.
- Nguyên nhân gốc: ảnh mô phỏng vẽ ID rút gọn ("4fK2…"), không ai tính bề rộng của chuỗi dài nhất (ID UGS ~28 ký tự, ID `LocalGameServer` 38 ký tự).
- Luật từ nay: chữ có độ dài thay đổi (ID, tên, số lớn) thì trước khi dựng, tính bề rộng chuỗi dài nhất ở cỡ chữ đã chốt (Arial ~0,5 em mỗi ký tự) so với ô; không vừa thì hỏi user trước. Xem ảnh chụp có chuỗi thật dài nhất, không chỉ chuỗi mẫu.

### L-038 — Gọi UGS thật từ Editor mở bằng CLI: 403 rồi "chỉ khởi tạo trong Play Mode" (2026-11-15)  #process #unity-files
- Triệu chứng: O1-a đọc danh sách môi trường bị 403 (Editor từ `unity open` chưa đăng nhập tài khoản Unity, `CloudProjectSettings.projectId` rỗng); sau khi user đăng nhập, project chỉ có `production`; gọi `UgsGameServer` bằng `unity command script run` ở Edit mode thì `ServicesInitializationException`.
- Nguyên nhân gốc: Deployment và Environments cần Editor đã đăng nhập; `UnityServices.InitializeAsync` từ chối Edit mode.
- Luật từ nay: trước khi deploy, chạy script đọc `EnvironmentsApi` (refresh) để thấy `projectId`, người dùng và đủ môi trường; thiếu thì nhờ user đăng nhập trong cửa sổ Editor hoặc tạo môi trường, không tự làm. Gọi UGS thật thì vào Play (Boot chỉ tới Tiêu đề), `EnableBackgroundPlay()`, rồi `script run` từ file ngoài repo; thoát Play và kiểm `git status`.

### L-036 — Test chạm gửi sự kiện thẳng lên nút không bắt được nút bị che (2026-11-11)  #ui #process
- Triệu chứng: review cuối nhánh UI hub B thấy banner Gacha che "!" Thu ngân ở 16:10 và 4:3 mà mọi test xanh. `Swipe` của test kéo quán tự đặt `eligibleForClick = false`, ca bấm "!" dùng `ClickDirect` (`ExecuteEvents` thẳng lên nút).
- Nguyên nhân gốc: giả lập chạm bỏ qua raycast và chuỗi pointerDown → kéo → pointerUp của input module, nên "nút bấm được" và "kéo không bấm nhầm" luôn đúng dù code làm gì.
- Luật từ nay: test PlayMode mà điều cần kiểm là chạm hay kéo thì đi qua raycast thật (`UiDriver.Click`, `Swipe` của `SmokeLoopTests`), không `ExecuteEvents` thẳng lên nút. Nút trong `World` có thể bị HUD neo góc che tuỳ tỉ lệ màn: kèm test EditMode xét 16:9, 16:10, 4:3 (`IncidentBubbles_ClearOfHudButtons_AtEveryAspect`).

### L-022 — Lệnh Bash dài có heredoc Python lẫn tiếng Việt báo `unexpected EOF` và không chạy gì (2026-11-03)  #process
- Triệu chứng: ba lần `python - <<'EOF'` sửa nhiều file một lượt thoát mã 2 ("unexpected EOF while looking for matching `''`"), không file nào đổi; chỉ thấy khi kiểm `git status`.
- Nguyên nhân gốc: lệnh Bash nhiều chục dòng chứa chuỗi ba nháy, nháy đơn và tiếng Việt bị shell phân tích sai trước khi tới Python.
- Luật từ nay: tạo file bằng công cụ Write, sửa chỗ lớn bằng công cụ Edit; Bash chỉ cho thay thế ngắn. Sau lệnh sửa hàng loạt, kiểm `git diff --stat` có đúng file đổi trước khi chạy tiếp.

### L-021 — Test "màn hỏng" dựng config hỏng nên service không chạy, và số thô của thể lực chưa chốt thì lệch (2026-11-03)  #script #process
- Triệu chứng: ca `Invalid` của `EnterStage`/`CanEnter` dựng catalog có màn hỏng ngay từ đầu nên `CombatService.IsRunning = false` (`NullReferenceException`, log "invalid config"); và so `Save.Stamina.Current` thô trước/sau ra 0 so với 100 dù không đổi gì.
- Nguyên nhân gốc: `CombatConfig.Validate()` gom lỗi của mọi màn nên màn hỏng làm cả config hỏng; số thô trong save chỉ được chốt (đầy lúc `Anchor == 0`) khi có người đọc `Stamina.Current`.
- Luật từ nay: muốn thử trạng thái "màn hỏng" thì dựng service với màn hợp lệ rồi `TestData.Edit` làm hỏng sau; so số thô của thể lực thì đọc `Stamina.Current` một lần trước để chốt.

### L-001 — Spec tự vi phạm luật phụ thuộc assembly (2026-10-30)  #process #script
- Triệu chứng: spec nền móng đặt `StageDefinition` (Progression) trỏ tới `EnemyDefinition` (Combat) trong khi cấm hai assembly này phụ thuộc nhau; thiếu assembly Editor, thời điểm lưu save.
- Nguyên nhân gốc: viết bảng SO theo từng mảng, không kiểm từng tham chiếu với sơ đồ phụ thuộc.
- Luật từ nay: trước khi chốt spec kiến trúc, đối chiếu từng tham chiếu giữa các SO với sơ đồ assembly; save phải nói rõ khi nào ghi và ghi thế nào để không mất dữ liệu. (Phần "code `UnityEditor` nằm trong assembly Editor" đã vào code-style.)

## Đã nâng thành luật

Nội dung đầy đủ nằm trong lịch sử git của file này (trước 2026-11-03; L-025, L-027, L-028 ở commit `eef6ade`). Luật hiện hành ở file được trỏ tới.

- L-037 (2026-11-13) Test đọc Build Settings, Boot, Title và chỉ xanh sau khi `ProjectSetupTests` gọi `ProjectSetup.Run()` ghi lại file; `Rebuild` bị chặn quyền ở C1 nên lượt test đầu đỏ và tự sinh file đem commit (lần thứ 3 sau L-002, L-032)  #unity-files #process → [code-style, Test](../guides/code-style.md#test)
- L-035 (2026-11-11) Ảnh chụp để Huỷ trả về còn sống qua Reset, Huỷ ghi người đã mất vào save mới  #script #process → [code-style, Service, tiền và save](../guides/code-style.md#service-tiền-và-save)
- L-026 (2026-11-06) `Capture1080("tên")` không tự thêm đuôi `.png` (lặp ở UI hub B)  #ui #process → đã sửa công cụ: `ScreenCapture1080` tự thêm `.png`, có test; không còn luật
- L-029, L-034 (2026-11-07, 2026-11-09) Test EditMode với MonoBehaviour: `OnEnable` không chạy ngoài Play, MonoBehaviour giả trong assembly Tests không gắn được  #script #process → [code-style, Test](../guides/code-style.md#test)
- L-033 (2026-11-09) Mô phỏng UI để popup thành hộp giữa màn, user sửa thành kín màn  #ui #process → [unity-workflow, UI và hình tạm](../guides/unity-workflow.md#ui-và-hình-tạm)
- L-032 (2026-11-09) Test giữ biến asset qua `ProjectSetup.Run()` (dựng scene bằng `NewScene(Single)` dỡ asset): `finally` ném lỗi và để id `renamed_by_test` trên đĩa, 9 test đỏ theo (lặp L-002, lần này ở test; lặp tiếp ở L-037)  #unity-files #script #process → [code-style, Test](../guides/code-style.md#test)
- L-030, L-031 (2026-11-08, `#process`): id kênh lấy bằng `get_session` với `"self"`, không suy từ đường dẫn scratchpad hay transcript → [session-brief.md](../guides/session-brief.md), skill worker (Báo cáo cuối kênh), skill coordinator (Mở kênh con).

- L-028 (2026-11-06) Play đứng ở khung 2 khi cửa sổ Editor không ở trước, dù đã bật chạy nền (lặp L-009)  #process #unity-files → [unity-workflow](../guides/unity-workflow.md#công-cụ-chính-unity-cli-unity)
- L-027 (2026-11-06) Test đè nút chỉ xét nút đang bật bỏ sót nút Bỏ qua của Gacha (lặp L-025)  #ui #process → [code-style, Test](../guides/code-style.md#test)
- L-025 (2026-11-06) Nút DEV đè nút của màn game vì `DevOverlay` vẽ trên cùng  #ui #process → [unity-workflow, UI và hình tạm](../guides/unity-workflow.md#ui-và-hình-tạm), [code-style, Test](../guides/code-style.md#test)
- L-024 (2026-11-04) Kịch bản smoke test đoán theo builder: màn đầu là Truyện, `DevOverlay` không có trong test PlayMode  #process #ui → [unity-workflow, Công cụ thử tự động](../guides/unity-workflow.md#công-cụ-thử-tự-động)
- L-023 (2026-11-03) `BootScenePlayMode` làm `unity test --mode PlayMode` treo và ghi save thật  #unity-files #process → [unity-workflow, Công cụ thử tự động](../guides/unity-workflow.md#công-cụ-thử-tự-động), [D-009](../decisions/decisions.md)
- L-020 (2026-11-03) `unity status && unity run` cắt vế sau; log cũ trông như mới  #process #unity-files → [unity-workflow](../guides/unity-workflow.md#công-cụ-chính-unity-cli-unity) (lặp 2026-12-26 ở Q-b)
- L-019 (2026-11-03) Play không qua Boot khi Editor mở bằng CLI  #process #unity-files → [unity-workflow](../guides/unity-workflow.md)
- L-018 (2026-11-02) `Random` mơ hồ giữa `System` và `UnityEngine`  #script → [code-style](../guides/code-style.md)
- L-017 (2026-11-02) Commit nhiều dòng có `"` bị PowerShell 5.1 cắt  #git #process → [unity-workflow, mục Git](../guides/unity-workflow.md#git)
- L-016 (2026-11-02) `Validate()` thiếu field làm NaN hoặc làm Boot ném lỗi  #script #process → [code-style, Service](../guides/code-style.md#service-tiền-và-save)
- L-015 (2026-11-02) Cờ bool chặn dùng chung cho nhiều chủ  #script #ui → [code-style, Service](../guides/code-style.md#service-tiền-và-save)
- L-014 (2026-11-02) Lệnh thử đổi trạng thái rồi quên khôi phục  #process → [unity-workflow](../guides/unity-workflow.md)
- L-013 (2026-11-02) `GetComponentInParent` bỏ qua đối tượng tắt  #script #unity-files → [code-style, Test](../guides/code-style.md#test)
- L-012 (2026-11-02) `[TestCase]` làm tổng số test lệch kế hoạch  #process #script → [code-style, Test](../guides/code-style.md#test)
- L-011 (2026-11-02) Chụp màn bằng camera `targetTexture` 1920×1080; `unity close .` quá 30 giây  #ui #process → [unity-workflow](../guides/unity-workflow.md)
- L-010 (2026-11-02) Ảnh `capture game_view` bị bóp 16:9; cách chụp của mục này đã bị L-011 thay  #ui #process → [unity-workflow](../guides/unity-workflow.md)
- L-009 (2026-11-01) Play đứng im khi Editor không focus  #process #unity-files → [unity-workflow](../guides/unity-workflow.md)
- L-008 (2026-11-01) Dung sai test rộng hơn một bước che lỗi lệch bước  #process #script → [code-style, Test](../guides/code-style.md#test)
- L-007 (2026-11-01) Tưởng lỗi vì độ trễ lệnh CLI; bật chạy nền ghi vào ProjectSettings  #process #unity-files → [unity-workflow](../guides/unity-workflow.md)
- L-006 (2026-10-31) Test đặt tên theo tính chất nhưng vẫn xanh khi tính chất sai  #process #script → [code-style, Test](../guides/code-style.md#test)
- L-005 (2026-10-31) `git add` từng file `.cs` bỏ sót `.meta`  #git #unity-files → [unity-workflow, mục Git](../guides/unity-workflow.md#git)
- L-004 (2026-10-31) Kết luận cơ chế khi chưa tách biến  #process #unity-files → [unity-workflow](../guides/unity-workflow.md)
- L-003 (2026-10-31) Code tiền/save nuốt lỗi IO và bắn event trần  #script → [code-style, Service](../guides/code-style.md#service-tiền-và-save)
- L-002 (2026-10-30) Tham chiếu asset giữ qua `NewScene(Single)` thành null  #unity-files #scene-prefab #script → [code-style, Code Editor](../guides/code-style.md#code-editor), [code-style, Test](../guides/code-style.md#test) (lặp ở L-032, L-037; 2026-12-26: `OpenScene(Single)` cũng vậy, `CafeBuilder` nạp config trước khi mở scene)

# Spec Kattery v2 phần 2: Trận cờ 6×6

> **Trạng thái:** **user duyệt 2026-12-24** ("Trước khi duyệt spec thì tôi xin phép bổ sung ý kiến là tôi muốn bỏ icon trên đầu mấy con mèo, class của chúng sẽ được biết khi xem thông tin. Làm xong thì duyệt spec"). 🎨 Nội dung game v2 · Spec Trận cờ, 2026-12-24.
> **Dựa trên:** spec tổng [2026-12-23-kattery-v2-core-design](2026-12-23-kattery-v2-core-design.md) mục 4, 7; spec Item [2026-12-23-kattery-item-inventory-design](2026-12-23-kattery-item-inventory-design.md); [D-005, D-022, D-024, D-025](../../decisions/decisions.md).
> **Ảnh mô phỏng:** [2026-12-24-kattery-chess-battle-mockup.html](2026-12-24-kattery-chess-battle-mockup.html), user duyệt 2026-12-24 ("Duyệt bản 3"); bản 4 bỏ biểu tượng class và thêm khung L, duyệt cùng spec. **Kế hoạch:** [2026-12-24-kattery-chess-battle](../plans/2026-12-24-kattery-chess-battle.md). **Ảnh tạm:** [2026-12-24-battle-art-ph/](2026-12-24-battle-art-ph/).
> Ghi "(user)" là user chốt; "(đề xuất 🎨)" là phần Designer điền, user sửa được. "Lượt" = 1 nước của mỗi bên. "Nước" = 1 lần làm việc của một bên.

## 1. Mục đích

Thay toàn bộ chiến đấu cũ và Combat 2 bằng trận cờ 6×6: người chơi xếp mèo theo class cờ vua, đi từng nước, dùng chiêu, hạ Vua địch để nhận thưởng nuôi nhân vật và quán.

**Mục tiêu**
1. Chơi trọn chương 1: 10 màn, 1-10 là boss, trên điện thoại và web.
2. Luật tách hẳn khỏi hình, chạy giống nhau trên máy và server, test được không cần mở scene.
3. User tự chỉnh chỉ số, chiêu, quân địch, thưởng trong Inspector mà **không sửa code**.
4. Server tự kết luận thắng thua; không tin lời máy.
5. Hình, hiệu ứng, âm thanh là file thay được, không sinh bằng code lúc chạy.

**Ngoài phạm vi:** AUTO, sao, wave, nội tại; AI mức Khá/Khó; độ khó Hard, chương 2; PvP; cutscene Live2D; đơn chiến đấu của khách quen (spec Quán, nhưng luật ở đây dùng lại được: mục 5.5); lưu trận đang đánh dở; bảng kéo thả quân địch trong Editor (nhập cột/hàng bằng số).

**Thất bại dù chạy được:** thêm một nhân vật dùng loại chiêu có sẵn mà phải sửa code; máy báo thắng còn server báo thua khi người chơi không gian lận; AI đứng im chờ hết lượt.

## 2. Các cách đã cân nhắc

| Việc | Chọn | Bỏ và lý do |
|---|---|---|
| Kiểm trận | **A. Server chơi lại** danh sách nước bằng cùng code luật và AI (user: "nếu cách A không làm game bị chậm thì cứ dùng") | B. Tin cờ `won` như hiện nay: gian lận dễ. C. Gửi từng nước lên server: mỗi nước chờ mạng |
| Dữ liệu chiêu | **Một ScriptableObject mỗi chiêu**, gồm mục tiêu + danh sách hiệu ứng (enum + số) | Một class C# mỗi chiêu: thêm chiêu phải code. `SerializeReference`: nặng hơn nhu cầu |
| Dựng | **Lõi mới cạnh lõi cũ**, chạy xong mới dời code cũ vào `old/` (spec tổng 7) | Sửa dần `BattleSession`: luật khác hoàn toàn |

## 3. Class và nhân vật

### 3.1 Khoảng chỉ số theo class (user)

Class **không** có chỉ số cố định, chỉ là khoảng chuẩn cho từng nhân vật. Khoảng cấp 1, sửa được trong Inspector:

| Class | Máu | Tấn công | Chí mạng | Chỗ | Cách đi |
|---|---|---|---|---|---|
| Vua | 280–320 | 12–18 | 0–5% | 1 | 1 ô mọi hướng |
| Hậu | 135–165 | 36–44 | 15–25% | 2 | thẳng, chéo, không giới hạn |
| Xe | 155–185 | 26–32 | 5–10% | 1 | thẳng, không giới hạn |
| Tượng | 90–110 | 22–28 | 10–15% | 1 | chéo, không giới hạn |
| Mã | 105–130 | 30–36 | 20–30% | 1 | chữ L, nhảy qua quân |
| Tốt | 60–80 | 15–20 | 5–15% | 1 | tiến 1 ô khi trống; ăn chéo trước 1 ô |

- Số của nhân vật nằm ngoài khoảng thì Inspector **cảnh báo**, không chặn.
- Chí mạng ×1,5 cho mọi nhân vật. Không còn Thủ và Tốc độ.
- **Lên cấp và nâng sao:** +2% mỗi cấp, +10% mỗi sao (như hiện nay), chỉ tính vào **Máu và Tấn công**. Chí mạng không tăng. Nâng sao trước đây tăng Máu, Tấn công, Thủ; nay bỏ dòng Thủ ở màn nâng cấp, giá mảnh giữ nguyên.

### 3.2 Bộ chiêu bản đầu (user)

Mỗi nhân vật có 3 Kĩ năng + 1 Ulti **riêng** (user: "Riêng tất cả"). Bản đầu có 6 nhân vật, mỗi class một. CD tính theo nước của **bên mình**: chiêu CD 3 dùng xong phải chờ 3 nước nữa của bên mình.

| Nhân vật | Chiêu | Tác dụng | CD |
|---|---|---|---|
| **Vua** (nhân vật chính) | Hiệu triệu | 1 quân mình trong 2 ô: tấn công ×1,5, 2 lượt | 3 |
| | Thủ thành | 3×3 quanh Vua, cả Vua: nhận 60% sát thương, 2 lượt | 4 |
| | Lùi bước | Đi như Mã | 3 |
| | **Hiệu lệnh** | 1 quân mình khác, ở bất kỳ đâu: giảm 3 CD mọi chiêu, kể cả Ulti | 6 |
| **Hậu** | Đâm xuyên | 1 địch thẳng/chéo trong 3 ô: 60% tấn công | 3 |
| | Khí thế | Bản thân: tấn công ×1,5, 2 lượt | 4 |
| | Lướt đôi | Đi 2 lần trong nước này; lần 1 đã ăn quân thì không có lần 2 | 4 |
| | **Bão kiếm** | Chọn ô trong 3 ô, chữ thập 5 ô: 90% tấn công | 7 |
| **Xe** | Che chắn | 1 quân mình cùng hàng/cột: nhận 50% sát thương, 2 lượt | 4 |
| | Húc | 1 địch kề: 50% tấn công + choáng 1 lượt | 5 |
| | Lượn chéo | Đi chéo tối đa 2 ô | 3 |
| | **Càn quét** | Mọi địch cùng hàng và cột, xuyên quân: 60% tấn công | 7 |
| **Tượng** | Hồi máu | 1 quân mình trong 2 ô: hồi 15% máu tối đa | 4 |
| | Nguyền | 1 địch trên đường chéo trong 4 ô: nhận ×1,5 sát thương, 2 lượt | 4 |
| | Lướt thẳng | Đi thẳng tối đa 2 ô | 3 |
| | **Thánh quang** | Chọn ô trong 4 ô, 3×3: quân mình hồi 40% máu | 7 |
| **Mã** | Đạp | 1 địch kề: 80% tấn công | 3 |
| | Rình mồi | Bản thân: +50% chí mạng, 2 lượt | 4 |
| | Phi thẳng | Đi thẳng tối đa 3 ô, nhảy qua quân | 3 |
| | **Cú vồ cuối** | 1 địch ở ô chữ L: 150% tấn công; hạ được thì đi thêm 1 lần | 7 |
| **Tốt** | Lá chắn | Bản thân: nhận 50% sát thương, 2 lượt | 4 |
| | Thọc | 1 địch kề: 90% tấn công | 3 |
| | Bước ngang | Đi như Vua 1 ô | 3 |
| | **Không bỏ cuộc** | Bản thân: hồi 50% máu + nhận 40% sát thương, 2 lượt | 6 |

**Khuôn theo class cho nhân vật sau này (user):** Xe cân bằng nhất. Tượng chủ yếu buff, có thể debuff. Mã là sát thủ, mọi chiêu di chuyển đi xuyên quân, và chỉ Mã được vậy. Tốt yếu, thiên về sống sót, phong cấp thì rất mạnh. Hậu mạnh nhưng chiếm chỗ.

**Phong cấp (user):** Tốt đến hàng cuối phía địch, bằng bất kỳ cách đi nào, thì phong cấp ngay; Tốt địch cũng vậy ở phía người chơi; nước đi đó là nước của lượt. Nhân vật nào thành class nào là dữ liệu riêng; Tốt bản đầu thành **Hậu**. Sau phong cấp: đi như class mới, mất 3 Kĩ năng, Ulti mới CD 3 và dùng được từ nước sau. Ulti mới: mọi địch trên hàng, cột, hai đường chéo, 80% tấn công. Máu tối đa và Tấn công ×1,5, hồi 50% máu tối đa, xoá mọi buff/debuff đang có (số là đề xuất 🎨). Không tính vào giới hạn 1 Hậu.

### 3.3 Gán vào nhân vật đang có (đề xuất 🎨)

Giữ 6 Id nhân vật đang có để không phải sửa gacha và mảnh; chỉ đổi class, chỉ số, chiêu và **tên hiển thị tạm theo class** (chủ đề bún đậu đã bỏ).

| Id | Độ hiếm | Class |
|---|---|---|
| `char_long_doi` | SR | Vua (nhân vật chính) |
| `char_bun_la` | SSR | Hậu |
| `char_mam_tom` | SR | Xe |
| `char_dau_phu` | R | Tượng |
| `char_cha_com` | R | Mã |
| `char_nem_chua` | R | Tốt |

Người chơi mới có sẵn Vua, Xe, Tượng, Mã, Tốt (spec tổng 7.1); Hậu lấy từ gacha. Tài khoản tạo trước phần này thiếu quân khởi đầu nào thì server cấp bù khi đăng nhập, để không ai kẹt vì thiếu Vua.

## 4. Luật trận

### 4.1 Đội hình
- Bàn 6×6, cột 0–5, hàng 0–5; hàng 0 là hàng đầu của người chơi. Người chơi đặt ở hàng 0–1 và thấy sẵn quân địch.
- Tối đa 6 chỗ, Hậu chiếm 2 và tối đa 1. Bắt buộc đúng 1 Vua và ít nhất 1 quân khác. Không trùng nhân vật.
- Địch: đúng 1 Vua, đặt mọi ô trừ 2 hàng của người chơi, không giới hạn 6 chỗ hay 1 Hậu.

### 4.2 Một nước
Người chơi đi trước. Mỗi nước chọn 1 quân, làm đúng 1 việc: đi, ăn, dùng 1 chiêu, hoặc nhập thành.
- **Ăn quân:** bên ăn đánh trước 1 đòn, bên kia đánh trả 1 đòn nếu còn sống và không choáng (choáng giữ qua cả lượt kế của bên gây choáng, xem 4.3). Thủ chết thì bên ăn chiếm ô; thủ sống thì bên ăn về ô cũ; bên ăn chết thì ô cũ trống. Vua không có ngoại lệ.
- **Chiêu gây sát thương:** đánh thẳng, không bị đánh trả, quân dùng đứng yên.
- **Chiêu di chuyển:** đi được vào ô địch và ăn như ăn thường.
- **Tầm:** "trong N ô" tính cả chéo và bỏ qua quân chắn. Tầm thẳng/chéo bị quân chắn; Che chắn và Càn quét thì không.
- **Chiêu chọn quân hoặc chọn ô mà không trúng ai thì không dùng được.** Chiêu xuất từ chỗ quân đang đứng (lên bản thân, quanh mình) thì **luôn dùng được**, vẫn tốn lượt và hồi chiêu (user 2026-12-24, sau chơi thử 1: "không nhất thiết phải bắt trường hợp không có mục tiêu, cho dùng thoải mái"). AI không dùng chiêu không trúng ai, trừ khi hết nước khác. Sát thương vùng không trúng quân mình, hồi máu và buff không trúng địch.
- **Đi thêm** (lần 2 của Lướt đôi, Cú vồ cuối hạ được địch): chính quân đó đi hoặc ăn thêm một lần, không dùng chiêu, được chọn **Không đi**.
- **Nhập thành (user):** Vua và Xe cùng ở hàng đầu của mình, giữa trống; hai quân tiến lại gần và đổi phía. Vua đi 2 ô về phía Xe (cách nhau đúng 1 ô trống thì đi 1 ô; đứng sát thì đổi chỗ), Xe đứng ngay phía bên kia Vua. Mỗi bên 1 lần mỗi trận. Không cần "chưa từng di chuyển".
- Không có bắt tốt qua đường, không có chiếu.
- **Hết nước đi** (kể cả vì choáng): tự qua lượt và hiện thông báo. Không có nút bỏ lượt.

### 4.3 Hiệu ứng và hồi chiêu
- Buff cộng dồn bằng cách nhân (user). Chí mạng cộng thêm thì lấy mức cao nhất, trần 100%.
- "N lượt" đếm theo lượt của **bên đặt hiệu ứng**, không tính nước vừa dùng. Buff lên quân mình vì thế có hiệu lực ở N lượt kế của mình; hiệu ứng lên địch giúp bên đặt trọn N lượt kế. Nguyền: user 2026-12-24 trả lời "2 lượt" cho câu "Chiêu Nguyền nên giúp bạn đánh đau hơn trong mấy lượt?".
- **Choáng:** không đi, không chiêu, không đánh trả; quân khác cùng bên vẫn đi. User 2026-12-24: "lượt đầu bên tiên làm choáng thì đến lượt bên hậu(choáng)-tiên(vẫn choáng)- rồi đến hậu(lượt này mới hết choáng)". Nghĩa là giữ trọn lượt đầu của bên bị choáng và lượt kế của đối thủ, hết ở **đầu** lượt thứ hai. Choáng lại khi đang choáng thì tính từ đầu, không cộng dồn. Nước đi thêm không làm hết sớm; lượt bị qua vẫn tính. Ô thông tin ghi "Choáng tới đầu lượt sau của bên này".
- Đầu trận: Kĩ năng sẵn sàng, Ulti chờ 2.
- Cuối nước của một bên: mọi chiêu của bên đó giảm 1 CD; chiêu vừa dùng đặt về CD đầy.
- Máu không tự hồi; hồi không vượt tối đa.

### 4.4 Sát thương
`Tấn công × % chiêu × các % tấn công × các % nhận × (1,5 nếu chí mạng)`, tối thiểu 1. **Chỉ dùng số nguyên**: giữ giá trị ×1000, nhân từng % theo thứ tự cố định, làm tròn một lần ở cuối. Vậy điện thoại, web và server luôn ra cùng số.

### 4.5 Kết thúc
- **Thắng:** Vua địch chết. **Thua:** Vua mình chết, hoặc hết **50 lượt** (user, cố định mọi màn).
- Chỉ còn Vua thì vẫn đánh tiếp, cả hai bên (user). Bot đánh thử khoảng 744 trận như vậy, lật kèo 1 trận; xem lại khi chơi thử.

## 5. Kiến trúc

```
Characters: CharacterDefinition, ChessSkillDefinition ─┐
Combat:     StageDefinition (quân địch, AI, thưởng) ───┼─ GameDataBuilder → GameData (số thuần)
                                                       ▼
Rules (C# thuần): ChessRules · ChessAi · ChessReplay  ← máy và server dùng chung file
        │ sự kiện (đi, trúng, hồi, choáng, chết…)            │
        ▼                                                    ▼
UI: ChessBattleView phát hình + tiếng            Server: CompleteStage chơi lại rồi trao thưởng
```

### 5.1 Luật (`Assets/_Project/Rules/new/Chess/`)
| Kiểu | Việc |
|---|---|
| `ChessState` | Quân (máu, ô, CD, hiệu ứng), bên đang đi, số lượt, quân đang được đi thêm, đã nhập thành, trạng thái RNG, kết quả |
| `ChessMove` | Loại (đi / chiêu / nhập thành / không đi thêm), quân, chiêu số mấy, ô đích |
| `ChessRules` | `Create`, `LegalMoves`, `Apply` (trả danh sách sự kiện). **Một** hàm nước hợp lệ và **một** hàm áp dụng cho cả người chơi, AI, server |
| `ChessAi` | `Choose(state, level)` |
| `ChessReplay` | Tạo trận, áp dụng từng nước người chơi, tự chạy AI, trả kết quả hoặc "nước sai" |
| `ChessRandom` | RNG số nguyên riêng, có seed |

Không dùng `float`, `System.Random`, `Dictionary` duyệt theo thứ tự, giờ hệ thống. Không dùng UnityEngine (asmdef đã chặn).

### 5.2 Dữ liệu sửa trong Inspector
| Asset | Trường chính |
|---|---|
| `ChessConfig` (Characters) | Khoảng chỉ số, chỗ, số tối đa của 6 class; số lượt 50; chí mạng 150%; Ulti chờ đầu trận 2; 6 chỗ |
| `CharacterDefinition` (thêm trường) | Class cờ, Máu, Tấn công, Chí mạng, 3 Kĩ năng, Ulti, phong cấp (class, % máu, % tấn công, % hồi, Ulti mới), bộ hoạt cảnh |
| `ChessSkillDefinition` (Characters) | Icon, CD, **mục tiêu** (quân mình / địch / bản thân / ô / không cần chọn), **tầm** (hình + số ô + bị chắn không), **vùng**, **danh sách hiệu ứng**, hoạt cảnh hiệu ứng, âm thanh |
| `StageDefinition` (thêm trường) | Cấp đề xuất, mức AI, danh sách địch (nhân vật, cấp, cột, hàng), hai danh sách thưởng |
| `FrameClip` (Core) | Danh sách ảnh khung, khung/giây, lặp. Đổi ảnh = kéo ảnh khác vào |

Hiệu ứng là enum + số: sát thương %, hồi % máu, đổi % tấn công, đổi % nhận, cộng chí mạng, choáng, giảm CD, di chuyển (kiểu đi, giới hạn ô, xuyên quân), đi hai lần, đi thêm khi hạ. Mỗi hiệu ứng ghi áp lên quân mình hay địch. Chiêu mới ghép từ các loại này thì chỉ tạo asset; loại hoàn toàn mới mới cần code.

`GameDataBuilder` xuất phần số (không hình, tiếng) vào `GameData` cho server, và `Validate` chặn dữ liệu hỏng: thiếu Vua, quân địch trùng ô hay nằm trong 2 hàng người chơi, chiêu thiếu, CD < 1, choáng khác 1.

### 5.3 AI địch (user: 1-1…1-9 Dễ, 1-10 Vừa)
- Thử mọi nước hợp lệ của mình bằng đúng `ChessRules`, chấm điểm bàn cờ sau nước đó, chọn cao nhất. **Dễ** cộng thêm điểm ngẫu nhiên nên đôi lúc chọn nhầm; **Vừa** thì không.
- Điểm: máu còn lại nhân giá trị class, Tốt càng gần phong cấp càng cao, buff và debuff, và **khoảng cách tới Vua người chơi** để AI luôn tiến lên.
- Không gian lận: không biết trước chí mạng, không thêm chỉ số ẩn. Mức AI là trường của màn.
- **Để sau, không code:** Khá (tính thêm nước đáp trả), Khó (nhìn 3 nước).

### 5.4 Server
1. **`EnterStage(stageId, đội hình, dấu dữ liệu trận)`**: kiểm màn mở, sở hữu, luật đội hình, thể lực. Dấu dữ liệu khác server thì từ chối **trước khi trừ thể lực** và báo cập nhật game. Trả vé + seed; server giữ vé, seed, đội hình, cấp và sao lúc vào.
2. Máy chơi trọn trận tại chỗ, không chờ mạng, ghi lại các nước của người chơi.
3. **`CompleteStage(vé, các nước)`**: server chơi lại, tự kết luận. Thắng thì trao thưởng. Có nước sai hoặc không ra thắng thì không thưởng, ghi log.
4. Máy hiện CHIẾN THẮNG ngay, ô thưởng quay chờ server. Mất mạng thì gửi lại cùng `RequestId`; thưởng chỉ trao một lần (cơ chế sẵn có). Tắt game trước khi gửi được thì lần mở sau gửi lại (user chốt 2026-12-24), trừ khi đã vào trận khác.

- Danh sách nước có trần độ dài, vượt trần thì từ chối.
- Thua hoặc bỏ trận: không cần server xác nhận; vé cũ bị vé mới thay.
- Tăng `MinProtocolVersion` khi phát hành để bản cũ phải cập nhật.
- **Điều kiện của user:** không làm game chậm. Đo trên server thật bằng trận dài nhất (50 lượt, đông quân). Ngưỡng đề xuất 🎨: `CompleteStage` chậm hơn hiện nay không quá **0,5 giây**; vượt thì dừng và báo user.
- Giới hạn chấp nhận: người sửa game biết seed nên tính trước được chí mạng, nhưng vẫn phải thắng bằng nước hợp lệ.

### 5.5 Dùng lại cho đơn chiến đấu (spec Quán)
Đơn chiến đấu là một `StageDefinition` thường nằm ngoài chương. Luật, AI, màn đội hình, màn trận không biết màn thuộc chương hay khách quen. Spec Quán chỉ quyết cách mở màn và trao thưởng.

## 6. Màn hình (theo ảnh mô phỏng)

| Khung | Màn | Ghi chú thêm ngoài ảnh |
|---|---|---|
| L | Thông tin màn (hộp đang có) | Hai danh sách thưởng, nút **Quét**, nút **Xếp đội hình** |
| A, A2 | **Đội hình**, trang riêng ở scene Lobby, thay trang chọn đội cũ | Mở từ nút Đội hình ở cột nút phải Lobby, hoặc từ thông tin màn. Đội hình lưu trong `PlayerSave`, Reset Save Data xoá. Không hợp lệ thì nút xám, ghi lý do |
| B, B2 | Trận (scene `Battle`) | Số lượt **đã qua**, bắt đầu 00/50. Bấm địch có viền đỏ là đánh; không viền đỏ là xem; giữ 0,5 giây luôn là xem. Nút x2 nhớ lựa chọn |
| C | Dùng chiêu | Vuốt vùng cam trong tầm, **Dùng** hoặc **Huỷ**. Khi đi thêm, nút Huỷ thành **Không đi** |
| D | Ăn quân | Zoom vào hai quân, tên trên, máu dưới, khoảng 1,5 giây, x2 thì nửa thời gian |
| E, F | Ulti và Cài đặt | Luôn hiện / 1 lần mỗi mèo mỗi ngày (mặc định, đề xuất 🎨) / Không hiện. Ngày mới theo cùng mốc với nhiệm vụ ngày. Tắt cutscene vẫn có hiệu ứng và tiếng |
| G | Thắng | Thống kê từng mèo: gây, nhận, hồi, hạ. MVP = gây + hồi cao nhất, bằng nhau thì số quân hạ (đề xuất 🎨) |
| H | Thua | Lý do + tối đa 4 gợi ý, chỉ hiện việc làm được ngay: lên cấp, nâng sao, thêm mèo vào chỗ trống, quay gacha. Nút Đi mở đúng màn, đúng nhân vật |
| I | Thông báo ngắn | Qua lượt, phong cấp, nhập thành, còn 5 lượt cuối |

**Tạm dừng** giữ hộp đang có: Tiếp tục, Bỏ trận (hỏi lại, không hoàn thể lực như hiện nay).

**Hoạt cảnh và âm thanh**
- Mèo: đứng, đi, đánh, trúng đòn, dùng chiêu, bị hạ, phong cấp. Hiệu ứng: 20 bộ. Tất cả là ảnh khung PNG, tối đa 4 khung, bảng chiêu → hiệu ứng ở khung K.
- Ảnh vẽ quay sang phải; đi hoặc đánh sang trái thì **lật hình** (user). Địch dùng chung ảnh, tô hồng bằng màu của `Image`.
- Mỗi chiêu có một tiếng; thêm bước chân, đánh, trúng, chí mạng, ngã, phong cấp, thắng, thua. File tạm `_PH`, đi qua `AudioPlayer` để theo cài đặt âm lượng.
- Di chuyển và zoom dùng `UiTween`, thời gian trong `UiTuning`, màu trong `UiPalette`, chữ trong Localization `vi` + `en` (D-022).
- **Không vẽ biểu tượng class lên mèo** ở bất kỳ màn nào (user). Class ghi bằng chữ ở ô thông tin nhân vật và ở bộ lọc Đội hình.
- Phong cách nhân vật về sau: `ReferenceImages/character-cat-style.jpg` (user).

## 7. Mười màn chương 1 (đề xuất 🎨)

Quân địch ở đúng cấp đề xuất, chưa nâng sao. Cột cuối: đội khởi đầu (Vua, Xe, Tượng, Mã, Tốt) cùng cấp do bot cầm, 60–100 ván mỗi màn. Số này **chỉ để so các màn với nhau**, không phải tỉ lệ thắng của người thật.

| Màn | Địch | AI | Cấp đề xuất | Bot thắng |
|---|---|---|---|---|
| 1-1 | Vua, Tốt | Dễ | 1 | 100% |
| 1-2 | Vua, 2 Tốt | Dễ | 1 | 100% |
| 1-3 | Vua, Mã, Tốt | Dễ | 2 | 98% |
| 1-4 | Vua, Xe, 2 Tốt | Dễ | 3 | 88% |
| 1-5 | Vua, Xe, Mã, Tốt | Dễ | 4 | 83% |
| 1-6 | Vua, Hậu, 2 Tốt | Dễ | 5 | 79% |
| 1-7 | Vua, Xe, Mã, 2 Tốt | Dễ | 6 | 70% |
| 1-8 | Vua, Hậu, Xe, Tốt | Dễ | 7 | 68% |
| 1-9 | Vua, Tượng, 2 Tốt | Dễ | 8 | 60% |
| 1-10 boss | Vua, Hậu, Xe, 2 Tốt | Vừa | 10 | 50% |

Địch có Tượng hồi máu kéo trận tới hết lượt nên khó hơn số quân của nó; vì vậy Tượng chỉ ra ở 1-9. Ô đứng và số cuối chốt sau khi user chơi thử.

## 8. Thưởng và quét

- Mỗi màn hai danh sách trong Inspector, gồm Coin, Gem, Item; user tự xếp. **Cố định:** mọi lần thắng, số lượng không ngẫu nhiên. **Một lần:** nhận **thêm** ở lần thắng đầu. Hiện code trả một trong hai, phải sửa thành cộng.
- Dùng lại trường đang có (`_repeat…` là cố định, `_firstClear…` là một lần), chỉ đổi nhãn Inspector để không mất số đã nhập.
- Item đi qua `InventoryRules.Grant`; quá trần thì vào Hộp quà như spec Item. EXP người chơi = thể lực tiêu, giữ nguyên.
- **Item mới** (tên tạm, user đổi): 2 nguyên liệu hiếm, 1 nguyên liệu thăng cấp, 1 vé quét. Bản thiết kế do spec Quán tạo rồi xếp vào 1-10.
- **Quét** (đề xuất 🎨): lệnh `SweepStage(stageId)`. Màn đã thắng, tốn 1 vé + thể lực của màn, nhận thưởng cố định, có EXP, tính là 1 trận thắng cho nhiệm vụ ngày. Mỗi lần bấm quét 1 lần.
- Không còn sao màn; `StageStars` trong state để nguyên, không ghi nữa.

## 9. Code cũ

Khi bản mới chạy và user đã chơi thử, dời vào `old/` kèm `.meta`, đúng D-025 (asmdef `.Old`, `BDP_OLD`): `BattleSession` và thư mục `Battle/`, `WaveDefinition`, `EnemyDefinition`, `SkillDefinition`, `PassiveDefinition`, `GrowthStats` phần Thủ, màn trận cũ, trang chọn đội cũ, builder và test của chúng. `Rules/old/` phải loại khỏi csproj server. `CombatStats.Defense/Speed`, `CharacterClass` cũ, các trường cũ của `CharacterDefinition` và `StageDefinition` gỡ cùng lúc. Không xoá file nào.

## 10. Sửa tài liệu và sơ đồ

- Spec tổng mục 4: các điểm spec này thay (Vua không ngoại lệ; CD theo nước của bên; bỏ bắt tốt qua đường; chỉ thắng khi hạ Vua; 50 lượt cố định).
- `game-design.md`, `screen-flow.md`, `structure.md`, `asset-setup-manual.md` (cách thêm nhân vật, chiêu, màn).
- Archify `docs/diagrams/` (luồng trận, server chơi lại, thư mục) và `graphify update .` trong cùng phiên có đổi code.

## 11. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Máy và server ra kết quả khác nhau | Số nguyên, RNG riêng, dấu dữ liệu ở `EnterStage`; test chơi cùng hàng trăm trận ở Unity và dotnet rồi so từng trạng thái cuối |
| Server chạy chậm | Đo thật, ngưỡng 5.4; vượt thì báo user |
| Trận quá dài | Bot cần 25–49 lượt mỗi màn. Đo thời gian thật ở lần chơi thử đầu; chỉnh máu Vua hoặc số lượt trong `ChessConfig` |
| Trơ Vua chỉ kéo dài trận | Hỏi lại user sau chơi thử |
| Nguyền 2 lượt thực tế chỉ giúp 1 nước đánh của mình | Đúng luật đếm lượt đã chốt; yếu quá thì tăng số lượt trong asset |
| Bấm nhầm vào địch là đánh ngay | Xem ở chơi thử trên điện thoại thật |
| Ảnh tạm giống nhau, không có biểu tượng nên khó nhận ra quân | Bấm vào là thấy class; hết khi mỗi mèo có hình riêng. Hỏi user về màu thân tạm ở lần chơi thử đầu |
| Màn nhỏ khó bấm | Ô 150 px trên canvas 1080; thử trên điện thoại nhỏ nhất có |
| Đụng việc 🔨 Item đang làm (`Rules`, `StageDefinition`, server) | Trận chỉ bắt đầu code sau khi luồng Item xong |

## 12. Kiểm thử

| Loại | Ước | Nội dung |
|---|---|---|
| EditMode | ~150 | Cách đi 6 class, từng chiêu trong 24 chiêu, phong cấp, nhập thành, đi thêm, cộng dồn, CD, choáng, hết nước, hết lượt, AI hợp lệ và luôn tiến, replay, validate dữ liệu, đội hình, gợi ý khi thua, MVP, cutscene theo ngày |
| PlayMode | ~8 | Lobby → đội hình → trận → thắng → thưởng; thua → gợi ý; vuốt chiêu; x2; mất mạng lúc nhận thưởng |
| dotnet | ~20 | Vào màn, chơi lại, nước sai, gửi trùng, thưởng cộng, quét, so kết quả với Unity |

**Dừng cho user chơi thử sớm:** một màn chơi được bằng ảnh tạm, trước khi làm các màn còn lại.

## 13. Để lại cho sau

AI Khá/Khó; cutscene Live2D 3–5 giây toàn màn; chương 2 và Hard; thăng cấp mốc 20→30; đơn chiến đấu; tên và hình thật từng nhân vật; ảnh đi bộ khung 4 (hiện trùng khung 2).

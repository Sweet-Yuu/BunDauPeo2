# Spec: Combat 2 (Aura theo hàng, Nội Tại, Chọn Lõi, 3 wave = 3 sao)

> Ngày: 2026-11-30 · Trạng thái: **user duyệt bản viết và việc đổi server (lưu sao ở server, Task 8) ngày 2026-12-01; user duyệt ảnh mô phỏng bố cục hàng ngang và màn Chọn Lõi ngày 2026-12-01, 🔨 dựng UI (Task 6) được; soát lại sau D-022 và user duyệt bản sửa 2026-12-17 (ảnh mô phỏng vẽ lại thành file, user duyệt lại trước Task 6)** · Phạm vi: Combat (`BattleSession`, `BattleUnit`, `BattleFormation`, `CombatConfig`, `StageDefinition`), Characters (`CharacterDefinition`), `PlayerSave`, UI Trận (màn Chọn đội giữ nguyên)
> Nguồn: user báo gameplay 2026-11-30 (cùng hướng cốt truyện comedy, xem story-core (xem nhánh `docs/cot-truyen-spec`)); [spec Combat](2026-11-02-combat-design.md) cho phần giữ nguyên; [game-design](../../design/game-design.md) mục Chiến đấu. Kế hoạch: [combat-aura](../plans/2026-11-30-combat-aura.md).

## 1. Mục tiêu

Vẫn là chiến đấu turn-based theo tốc độ, nhưng: **Aura** (mana) riêng mỗi nhân vật và tăng theo **hàng đứng**; một **Nội Tại** xem được; **Chọn Lõi** (lên đồ kiểu Liên Minh Huyền Thoại, chọn lõi kiểu ARAM Hỗn Loạn) để lối chơi không tù túng; **đội hình tối đa 5 người, trong Trận phe ta đứng bên trái, quái bên phải**; mỗi màn **3 wave = 3 giám khảo = 3 sao**.

Thành công khi:
1. Aura tăng theo hàng đứng (mục 4); đủ Aura thì ra được Chiêu Tuyệt (ultimate).
2. Bảng hành động có 3 nút: Nội Tại (nhỏ, không bấm được, giữ để xem), Skill, Ultimate.
3. Mỗi nhân vật có 6 ô Đồ, lên đồ bằng cách chọn 1 trong 3 lõi, roll lại 1 lần; nhịp được chặn để nhân vật nhanh không chiếm hết lượt, và nhân vật **thường đủ 6 ô ở wave 3, may mắn thì ở wave 2** (mục 6).
4. Đội hình tối đa 5; hàng đứng vẫn theo luật cũ (class quyết định hàng, hệ thống tự xếp), phe ta bên trái và quái bên phải (mục 3); màn Chọn đội **giữ nguyên**.
5. Màn Battle có đúng 3 wave; kết quả 0–3 sao; sao tốt nhất được lưu (mục 7).
6. Có vai trò **Sát Thủ** (mục 8); sáu vai trò: Đỡ Đòn, Đấu Sĩ, Xạ Thủ, Trợ Thủ, Pháp Sư, Sát Thủ.

**Không đổi:** thứ tự lượt theo tốc độ, công thức sát thương, 3 hành động của nhân vật, AUTO, bỏ cuộc, thể lực, thưởng thắng, Online (server không đổi nếu chọn phương án A ở mục 7).

**Ngoài phạm vi:** kho Lõi lưu lâu dài giữa các trận, cấp nhân vật mới, thưởng theo sao, đổi luật thể lực, đổi tên và dữ liệu quái theo cốt truyện.

## 2. Đã chốt với user (2026-11-30)

- Turn-based; ba nút (Nội Tại chỉ giữ để xem, Skill, Ultimate).
- **Aura:** hàng trước tăng khi **trúng đòn**, hàng giữa tăng khi **dùng chiêu (skill)**, hàng cuối tăng khi **đánh (đánh thường)**; mỗi nhân vật có Aura tối đa riêng; đủ thì xả Ultimate.
- **Bố cục Trận: phe ta đứng bên trái, quái đứng bên phải; đội hình tối đa 5 nhân vật. Phần chọn đội giữ nguyên như kế hoạch cũ (class quyết định hàng).**
- **Lên đồ giống Liên Minh Huyền Thoại:** mỗi nhân vật 6 ô trang bị, lên đồ theo kiểu chọn lõi như ARAM Hỗn Loạn. Chọn 1 trong 3 lõi, roll lõi 1 lần. Phần chọn lõi che toàn màn **trừ nút AUTO** để hủy dễ; nếu AUTO thì sau **3 giây** tự chọn cái tốt nhất theo cách của nó. Chặn để nhân vật tốc cao không chiếm hết lượt; mục tiêu: **đủ đồ ở wave 3 là chủ yếu, may thì ở wave 2.**
- Mỗi màn 3 wave, ba giám khảo = 3 sao; quái là nguyên liệu. Sáu vai trò như trên.

**Lựa chọn của 🎨 (user chưa xét riêng, sửa được):** hàng của Sát Thủ, mọi con số, cách chặn nhịp (phiếu, mục 6), bậc và nội dung lõi, điều kiện sao, nơi lưu sao. Liệt kê ở mục 11.

## 3. Đội hình và hàng đứng (giữ luật cũ)

- Đội tối đa **5** nhân vật. **Màn Chọn đội giữ nguyên**: người chơi chỉ chọn ai vào đội; **class quyết định hàng, hệ thống tự xếp** ([spec Combat](2026-11-02-combat-design.md)): Đỡ Đòn và Đấu Sĩ đứng hàng **trước**, Trợ Thủ (hỗ trợ) và Xạ Thủ đứng hàng **giữa**, Pháp Sư đứng hàng **cuối**; hàng đầy thì người thừa sang hàng gần nhất.
- **Sát Thủ** (class mới): khởi điểm đứng hàng **giữa** (`TODO(user)` nếu muốn hàng khác).
- **Bố cục trong Trận (user chỉnh 2026-11-30, lần 3):** phe ta bên **trái** màn, quái bên **phải**. Mỗi phe xếp **một hàng ngang** (cùng một đường ngang, không phải hình thoi). **Phe ta xếp từ phải qua trái, từ hàng trước đến hàng sau**: hàng trước ở **bên phải** (gần quái nhất), hàng cuối ở **bên trái**. **Quái đối xứng**: hàng trước ở **bên trái** của phe quái (gần phe ta), hàng cuối ở bên phải. Nhân vật giữ khoảng cách, không đứng chồng lên nhau (như đã chốt 2026-11-01).
- **Hoạt cảnh đánh:** đứng yên tại vị trí cũ; khi ra đòn, nhân vật **lao tới mục tiêu, đánh, rồi chạy về vị trí cũ**. Không có đòn đánh từ xa đứng tại chỗ trừ khi skill ghi khác (`TODO(user)` nếu Xạ Thủ, Pháp Sư đứng bắn thay vì lao tới).
- Hàng cố định theo lúc vào trận, không đổi khi có người gục. Trọng số nhắm mục tiêu của quái theo hàng (`FrontWeight`, `MidWeight`, `BackWeight`) giữ nguyên.
- Không đổi `PlayerSave.BattleTeam` hay màn Chọn đội.

## 4. Aura

Thay "năng lượng chung" của spec Combat bằng Aura theo hàng. Giữ tên code `Energy`, chỉ đổi chữ hiển thị thành "Aura" (bảng `UI` của String Table, D-022).

- Mỗi nhân vật có `AuraMax` riêng (field mới trong `CharacterDefinition`, khởi điểm 100). Trận bắt đầu từ 0, giữ qua wave.
- **Nhận Aura theo hàng** (số *khởi điểm, đề xuất*, trong `CombatConfig`):

| Hàng | Sự kiện chính | Aura | Sự kiện khác | Aura |
|---|---|---|---|---|
| Trước | trúng đòn | 20 | đánh thường, skill | 5 |
| Giữa | dùng skill | 20 | đánh thường, trúng đòn | 5 |
| Cuối | đánh thường | 20 | skill, trúng đòn | 5 |

- Đủ `AuraCost` của Ultimate (field `EnergyCost` hiện có) thì ra được; ra xong trừ đúng `AuraCost`.
- Quái không dùng Aura. Không có Aura khi hạ gục.

## 5. Nội Tại

- Mỗi nhân vật có một Nội Tại: tên, mô tả hai ngôn ngữ, và (mức tối thiểu, đề xuất) **chỉ số tĩnh** cộng vào đầu trận (HP, Tấn công, Thủ, Tốc độ theo %).
- Trong Trận là **nút tròn nhỏ** cạnh Skill và Ultimate, **không bấm được**: giữ ngón tay (hoặc di chuột) để hiện mô tả, thả thì ẩn.
- **Mức đầy đủ** (chỉ khi user muốn): Nội Tại có hiệu ứng kích hoạt (khi bị đánh, khi ra chiêu...). Chưa làm.

## 6. Chọn Lõi (lên đồ)

**Đồ và ô.** Mỗi nhân vật phe ta có **6 ô Đồ**, rỗng đầu trận. Một **Lõi** được chọn sẽ chiếm một ô và **có hiệu lực suốt trận** (khác lõi một lượt trước đây). Hiệu ứng lõi (khởi điểm, đề xuất): chỉ số % (HP, Tấn công, Thủ, Tốc độ), nhận thêm Aura khi một sự kiện, hồi máu mỗi lượt, sát thương cộng thêm theo hàng của mục tiêu.

**Bậc lõi (kiểu ARAM Hỗn Loạn).** Thường, Hiếm, Thần. Bậc cao xuất hiện nhiều hơn khi qua wave: wave 1 chủ yếu Thường, wave 3 nhiều Hiếm và Thần (tỉ lệ khởi điểm trong `CombatConfig`, user chỉnh).

**Chọn lõi.** Mỗi lần: hiện **3 lõi** rút ngẫu nhiên từ kho lõi (không trùng lõi đã chọn), người chơi chọn 1; có **roll lại 1 lần** (đổi cả ba thẻ, mỗi lần chọn một lượt roll).

**Nhịp: phiếu lên đồ (chặn nhân vật nhanh).** Đủ 6 ô ở wave 3 cần đúng 6 lần chọn, nên:
- Đầu mỗi wave, mỗi nhân vật nhận **2 phiếu** (khởi điểm, `TicketsPerWave`). Phiếu chưa dùng giữ sang wave sau.
- Nhân vật dùng phiếu ở **lượt hành động của chính mình**, **tối đa 1 phiếu mỗi lượt**, nên người nhanh có nhiều lượt cũng không lấy hơn phần của mình, và người chậm vẫn đủ phiếu.
- Hết 6 ô thì không dùng phiếu nữa.
- **May mắn:** đầu wave 2 có xác suất (khởi điểm 15%, `LuckyChance`) cả đội nhận thêm **2 phiếu**, nên đủ 6 ô ở wave 2. Bình thường: wave 1 có 2 ô, wave 2 có 4, wave 3 đủ 6.

**Màn chọn lõi che toàn màn, trừ nút AUTO:**
- Người chơi chọn tay; bấm AUTO là hủy việc chọn thủ công và bật AUTO.
- Khi AUTO đang bật, bảng vẫn hiện, **đếm 3 giây** (`AutoPickSeconds`) rồi tự chọn lõi theo luật **đơn giản, chủ ý không tối ưu** (user chốt 2026-11-30): chỉ xét **từng lõi đứng lẻ trên từng nhân vật** (bậc cao nhất; hòa thì theo bảng ưu tiên theo hàng: hàng trước Thủ/HP, hàng giữa Aura, hàng cuối Tấn công). AUTO **không biết lõi kết hợp** (lõi cộng hưởng), nên trận boss lớn người chơi chọn tay sẽ mạnh hơn. Có test.
- Trong lúc chọn không có tạm dừng (bảng che nút tạm dừng); trận đứng yên.

**Dữ liệu.** `CoreDefinition` (id, tên và mô tả hai ngôn ngữ, bậc, loại và giá trị hiệu ứng) và `CoreCatalog`; user chỉnh trong Inspector; công cụ dựng dữ liệu chỉ tạo khi chưa có, **không ghi đè** phần user đã sửa. Quái không lên đồ.

**Lõi mẫu (🎨 làm tạm, user chỉnh trong Inspector; lõi gắn theo bậc, trên từng nhân vật).** Có hai loại: lõi **đứng lẻ** (dùng được một mình) và lõi **cộng hưởng** (đứng lẻ gần như vô dụng, đủ cặp mới mạnh; đây là lý do AUTO yếu hơn chọn tay).

| Bậc | Lõi | Loại | Hiệu ứng khởi điểm |
|---|---|---|---|
| Thường | Nồi Dày | Lẻ | HP +10% |
| Thường | Dao Bén | Lẻ | Tấn công +10% |
| Thường | Chân Nhanh | Lẻ | Tốc độ +10% |
| Thường | Khăn Lạnh | Lẻ | Hồi 3% HP mỗi lượt |
| Hiếm | Tường Mắm Tôm | Lẻ | Thủ +20% |
| Hiếm | Bá Khí | Lẻ | Nhận thêm 10 Aura ở sự kiện chính |
| Hiếm | Mẻ Chảo | Cộng hưởng | Đánh thường +5% sát thương mỗi lần có thêm 1 lõi "Chảo" (Chảo Đồng + Mẻ Chảo + Lửa Lớn) |
| Hiếm | Chảo Đồng | Cộng hưởng | Chỉ có tác dụng khi có ít nhất 2 lõi "Chảo" |
| Thần | Lửa Lớn | Cộng hưởng | Bậc Thần của bộ "Chảo": đủ 3 lõi Chảo thì mỗi đòn đánh thường +15% sát thương và +5 Aura |
| Thần | Dạ Gỗ Xà Cừ Ạ | Lẻ | Khi HP dưới 30% một lần mỗi trận: hồi 40% HP |
| Thần | Cộng Hưởng Aura | Cộng hưởng | Có thêm 1 lõi Aura (Bá Khí) thì Ultimate tốn ít hơn 20% Aura |

Luật: mỗi lõi thuộc **một bậc**, hiệu lực **trên chính nhân vật đã chọn nó**; nhóm cộng hưởng ghi bằng thẻ `Tag` trong `CoreDefinition`. AUTO không đọc `Tag`. Danh sách là mẫu, user thêm bớt.

**Mức đầy đủ (chưa làm):** lõi cộng hưởng với nhau giữa nhiều nhân vật, nâng bậc lõi, lõi theo vùng, lõi lưu giữa các trận.

## 7. 3 wave và 3 sao

- Màn Battle có **đúng 3 wave** (`StageDefinition.Validate` báo lỗi nếu khác 3). Mỗi wave là một món trong bữa: khai vị, món chính, tráng miệng.
- **Sao** (khởi điểm, đề xuất): sao 1 thắng trận; sao 2 thắng và **không nhân vật nào gục**; sao 3 thắng trong **không quá N vòng** (`StarRounds` theo màn; 0 = dùng `CombatConfig.DefaultStarRounds`, để user đổi một chỗ cho mọi màn, yêu cầu "dữ liệu để mở" 2026-12-17).
- **Lưu sao: phương án B, server giữ (user chốt 2026-12-01).** `ServerState` thêm danh sách sao tốt nhất theo màn; `CompleteStage` nhận và trả sao (kẹp 0..3, thắng ⇒ ≥1, chỉ ghi khi cao hơn, Story không sao); `ServerStateApplier` chép ở đủ `Apply`, `ToUploadJson`, `FromSave`; `PlayerSave.StageStars` là bản chép như `ClearedStages`; `ProtocolVersion` 3→4, `MinProtocolVersion` giữ 3; deploy module trước khi phát client mới. Chi tiết và rủi ro ở Task 8 của kế hoạch. Server tin sao client báo (như `won`): chặn sửa file save, không chặn client nói dối; nếu sao thành thưởng thì cần server tự kiểm. Màn đã qua từ trước hiển thị `max(sao đã ghi, đã qua ? 1 : 0)`, không migrate.
- Màn kết quả hiện số sao vừa đạt; bản đồ hiện sao cao nhất. Màn Story không có sao.

## 8. Sát Thủ

- Thêm `CharacterClass.Assassin = 6` (chỉ thêm cuối). Đứng **hàng giữa** theo class (mục 3, user chốt 2026-12-01; *sửa 2026-12-17: câu cũ "người chơi xếp, không có hàng mặc định" mâu thuẫn mục 3 và 11*). Không có luật riêng ngoài chỉ số và skill (`TODO(user)` nếu muốn luật nhắm riêng, ví dụ ưu tiên mục tiêu hàng cuối).

## 9. UI (ảnh mô phỏng 🎨 gửi riêng để user duyệt trước khi 🔨 dựng)

| Vùng | Tên object (theo [unity-workflow](../../guides/unity-workflow.md)) | Ghi chú |
|---|---|---|
| Thanh Aura | `AuraBar_PH_...` cạnh thanh máu nhân vật đến lượt | số hiện/tối đa; sáng khi đủ Ultimate |
| Ba nút | `PassiveButton_PH_96x96` (nhỏ, giữ để xem), `SkillButton`, `UltimateButton` | nút Nội Tại làm mờ, không bấm |
| Sáu ô Đồ | `GearGrid_PH` lưới **3 cột × 2 hàng** (như bảng đồ Liên Minh Huyền Thoại) với sáu `GearSlot_PH_64x64`, cạnh thanh máu nhân vật đến lượt | ô đầy hiện biểu tượng lõi; giữ để xem mô tả |
| Chọn lõi | `CoreOverlay_PH` phủ toàn màn trừ `AutoButton`, ba `CoreCard_PH_260x340`, nút `RerollButton_PH` (hiện còn 1 lượt), số giây đếm khi AUTO | hiện khi nhân vật dùng phiếu |
| Đầu trận | `JudgeBar_PH` ba biểu tượng giám khảo + tên wave | sáng dần theo wave |
| Kết quả | ba ngôi sao | sao đạt sáng, sao không đạt mờ |

Chữ ở String Table (D-022): bảng `UI` key `combat.*` (hai ngôn ngữ): "Aura", "Nội Tại", "Chọn Lõi", "Roll lại", "AUTO sẽ chọn sau {0}s", tên hàng, số sao, bậc lõi, class Sát Thủ; tên và mô tả lõi, Nội Tại ở bảng `Names` (`<file asset>.name|desc`, `<file nhân vật>.passive|passive_desc`). Màu ở `UiPalette.Battle`, thời gian và easing hiệu ứng ở `UiTuning.Battle`, chạy bằng `UiTween`. Ảnh mô phỏng duyệt 2026-12-01 chưa lưu thành file: 🎨 vẽ lại `2026-11-30-combat-aura-mockup.html/.png` đúng bố cục đó, user duyệt lại trước khi dựng (kế hoạch, "Trước khi bắt đầu" 2).

## 10. Dữ liệu và đồng bộ với cốt truyện

- Quái hiện là ruồi, chuột, gián (hướng cũ) và sẽ đổi thành **Nguyên Liệu Hoang** theo cốt truyện mới: chờ user chốt cốt truyện từng chapter, **không** nằm trong kế hoạch này.
- `StageDefinition` hiện có 1–3 wave mỗi màn (2026-12-17: 16/20 màn Battle có 1–2 wave): phải đủ 3 wave khi dựng lại màn theo cốt truyện mới. Trước đó, kế hoạch Task 5 thêm wave thiếu bằng bước migrate chạy một lần (dữ liệu tạm, user chốt quái của wave thêm), vì công cụ dựng không sửa asset có sẵn (L-069).
- Lời thoại và nội dung cốt truyện **không** thuộc spec này.

## 11. Quyết định của user (2026-12-01) và việc còn treo

Đã chốt:
1. **Sát Thủ đứng hàng giữa.** Hàng giữ nguyên luật spec Combat cũ: class quyết định hàng, cố định từ lúc vào trận.
2. **Aura: sự kiện chính 20, sự kiện khác 5**, `AuraMax` 100 (đều chỉnh trong `CombatConfig`).
3. **Nội Tại: hold.** Chỉ làm khung (chỉ số tĩnh); nội dung từng nhân vật hỏi sau, khi thiết kế từng người.
4. **Chọn Lõi: giữ nguyên đề xuất** (bậc, tỉ lệ theo wave, lõi mẫu, 2 phiếu mỗi wave, may mắn 15%, luật AUTO). Hỏi dần khi thiết kế màn chơi chi tiết.
5. **Lưu sao: user giao 🎨 chọn cách tối ưu, nhiều game dùng. Chọn B: server giữ sao** (user đã duyệt; 🧭 Online đã đọc code và xác nhận làm được). Làm ở Task 8, phiên riêng chạy trước. Điều kiện ba sao giữ như mục 7 (thắng; không ai gục; thắng trong N vòng, N đặt theo từng màn khi thiết kế màn).
6. **Nhắm mục tiêu: mặc định đánh theo chỉ định của người chơi; AUTO nhắm kẻ máu thấp nhất.** Sát Thủ không có luật nhắm riêng.
7. **Dữ liệu nhân vật chỉnh được trong Unity:** tên, class, mô tả, Nội Tại, điều ước nằm trong `CharacterDefinition` (ScriptableObject), chỉnh bằng Inspector; công cụ dựng dữ liệu chỉ tạo khi chưa có, không ghi đè phần user đã sửa. Hải Đường (Trợ Thủ) được duyệt là nhân vật thứ 6 của Chương 1.

**Phần hold (Nội Tại, Chọn Lõi, N vòng) làm đúng như spec này làm mẫu thử (user chốt 2026-12-01):** lõi mẫu mục 6 và Nội Tại chỉ số tĩnh là dữ liệu tạm, chỉnh trong Inspector, thiết kế thật hỏi sau.

Còn treo: ảnh mô phỏng bố cục hàng ngang (🎨 vẽ khi user quay lại), duyệt bản viết spec.

## 12. Test

EditMode: class Sát Thủ đứng hàng giữa; Aura theo hàng (sự kiện chính và phụ, không vượt `AuraMax`, Ultimate trừ đúng); Nội Tại tính chỉ số; Chọn Lõi (phiếu theo wave và cộng dồn, tối đa 1 phiếu mỗi lượt, người nhanh không lấy thêm, đủ 6 ô, không trùng lõi, roll lại đúng 1 lần, may mắn đầu wave 2 bằng `Random` giả, hiệu lực suốt trận, bậc theo wave, AUTO chọn sau 3s theo luật); đúng 3 wave; tính sao; lưu và nạp `StageStars`, Reset xoá; chữ hai ngôn ngữ. Danh sách và số ở [kế hoạch](../plans/2026-11-30-combat-aura.md).

## 13. Rủi ro

- Cân bằng Aura theo hàng (hàng giữa chỉ nhận Aura chính từ skill có hồi chiêu) cần chơi thử nhiều; nên cho Aura "sự kiện khác" đủ để hàng giữa vẫn ra Ultimate.
- Chọn Lõi thêm nhiều lần dừng trận (6 lần mỗi nhân vật, nhân năm người): AUTO và tốc độ x2 phải giữ trận nhanh; có thể gộp các lần chọn của nhiều nhân vật cùng lượt đầu wave nếu quá chậm.
- Chạm UI Trận nhiều (Aura, ô Đồ lưới 3×2, màn Chọn Lõi): cần ảnh mô phỏng được duyệt.

## 14. Phối hợp trước khi xếp 🔨

- ~~Khi user duyệt spec: tách nhánh docs Combat 2 riêng, cắt từ `main`~~ *Sửa 2026-12-17:* spec và kế hoạch đã cherry-pick vào `user/temp`; Combat 2 làm trên `user/temp` (D-022), không tách nhánh.
- Nhờ **🧭 Online đọc** phần server và lưu (mục 7, `ServerStateApplier`, `Rules`) và xác nhận phương án A hay B **trước khi xếp 🔨** (chỉ đọc, không sửa).

## 15. Docs phải sửa (trong kế hoạch)

`game-design.md` mục Chiến đấu (Aura theo hàng, Nội Tại, Chọn Lõi, 3 sao) và Màn chơi (bỏ "không có 3 sao"), mục Nhân vật (thêm class Sát Thủ, vẫn do class quyết định hàng); `screen-flow.md` (Trận); `ui-screens.md`; `docs/project/structure.md`; `roadmap.md`.

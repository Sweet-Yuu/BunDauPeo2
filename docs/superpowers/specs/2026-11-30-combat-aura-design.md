# Spec: Combat 2 (Aura theo vai trò, Nội Tại, Lên Đồ, 3 wave = 3 sao)

> Ngày: 2026-11-30 · Trạng thái: **bản nháp của 🎨, chờ user duyệt** (cần user chốt các mục ở mục 10, và duyệt ảnh mô phỏng) · Phạm vi: Combat (`BattleSession`, `BattleUnit`, `CombatConfig`, `StageDefinition`), Characters (`CharacterDefinition`), `PlayerSave`, UI Trận
> Nguồn: user báo gameplay mới 2026-11-30 (kèm hướng cốt truyện comedy, xem [story-core](../../design/story-core.md)); [spec Combat](2026-11-02-combat-design.md) cho phần giữ nguyên; [game-design](../../design/game-design.md) mục Chiến đấu. Kế hoạch: [combat-aura](../plans/2026-11-30-combat-aura.md).

## 1. Mục tiêu

Vẫn là chiến đấu turn-based theo tốc độ, nhưng mỗi nhân vật có **Aura** riêng (mana), một **Nội Tại** xem được, và **Lên Đồ** mỗi lượt để lối chơi phong phú hơn. Mỗi màn chia đúng **3 wave**, tương ứng **3 giám khảo = 3 sao**.

Thành công khi:
1. Mỗi nhân vật có Aura tối đa riêng; Aura tăng theo vai trò (mục 3); đủ Aura thì ra được Chiêu Tuyệt (ultimate).
2. Bảng hành động có 3 nút: Nội Tại (nhỏ, không bấm được, giữ để xem mô tả), Skill, Ultimate.
3. Đầu lượt của nhân vật phe ta có bước **Lên Đồ** (mục 5).
4. Màn Battle có đúng 3 wave; kết quả cho 0–3 sao; sao tốt nhất của từng màn được lưu (mục 6).
5. Có vai trò mới **Sát Thủ** (mục 7); sáu vai trò: Đỡ Đòn, Đấu Sĩ, Xạ Thủ, Trợ Thủ (hỗ trợ), Pháp Sư, Sát Thủ.

**Không đổi:** thứ tự lượt theo tốc độ, công thức sát thương, 3 hành động của mỗi nhân vật, AUTO, tạm dừng, bỏ cuộc, thể lực, thưởng thắng, Online (server không đổi nếu chọn phương án A ở mục 6).

**Ngoài phạm vi:** kho trang bị lưu lâu dài, cấp nhân vật mới, thưởng theo sao, đổi luật thể lực.

## 2. Đã chốt với user (2026-11-30)

- Turn-based; ba nút (Nội Tại chỉ giữ để xem, Skill thường, Ultimate); có Lên Đồ mỗi lượt để phong phú lối chơi.
- Aura mỗi nhân vật có tối đa riêng, tăng theo vai trò (ví dụ Đỡ Đòn nhận sát thương thì mới tăng); đủ Aura thì xả Ultimate.
- Một màn có 3 wave, ba giám khảo tương ứng 3 sao; quái là nguyên liệu (phần dữ liệu và tên, mục 9).
- Sáu vai trò: Đỡ Đòn, Đấu Sĩ, Xạ Thủ, Trợ Thủ, Pháp Sư, Sát Thủ.
- Cốt truyện không bị trói vào cơ chế này; nhưng cơ chế này là phần phải **làm** (ghi trong kế hoạch).

**Lựa chọn của 🎨 (user chưa xét riêng, sửa được):** mọi số ở mục 3–6, nội dung Lên Đồ, điều kiện sao, nơi lưu sao, vị trí Sát Thủ. Chúng nằm trong mục 10 để user chốt.

## 3. Aura

Thay "năng lượng chung" của [spec Combat](2026-11-02-combat-design.md) mục năng lượng (`MaxEnergy`, `EnergyOnBasic`, `EnergyOnSkill`, `EnergyOnHit`) bằng Aura theo vai trò. Giữ tên code `Energy` để khỏi đổi hàng loạt, chỉ đổi chữ hiển thị thành "Aura" (`UiText`).

- Mỗi nhân vật có `AuraMax` riêng (field mới trong `CharacterDefinition`, khởi điểm 100).
- Mỗi trận bắt đầu từ 0 và giữ qua các wave (như cũ).
- **Bảng nhận Aura theo vai trò** (số *khởi điểm, đề xuất*, chỉnh trong `CombatConfig`, mỗi vai một hàng):

| Vai trò | Đánh thường | Skill | Bị đánh | Hạ gục |
|---|---|---|---|---|
| Đỡ Đòn | 10 | 10 | **30** | 0 |
| Đấu Sĩ | 20 | 15 | 15 | 0 |
| Xạ Thủ | 30 | 10 | 5 | 0 |
| Trợ Thủ | 10 | **30** | 10 | 0 |
| Pháp Sư | 10 | **30** | 5 | 0 |
| Sát Thủ | 20 | 10 | 5 | **25** |

- Đủ `AuraCost` của Ultimate (field `EnergyCost` hiện có) thì ra được; ra xong trừ đúng `AuraCost`.
- Quái không dùng Aura (như cũ, không có Ultimate).

## 4. Nội Tại

- Mỗi nhân vật có một Nội Tại: tên, mô tả hai ngôn ngữ, và (mức tối thiểu, đề xuất) **chỉ số tĩnh** cộng vào đầu trận (HP, Tấn công, Thủ, Tốc độ theo %).
- Trong Trận hiện thành **nút tròn nhỏ** cạnh Skill và Ultimate, **không bấm được**: giữ ngón tay (hoặc di chuột) để hiện mô tả, thả ra thì ẩn.
- **Mức đầy đủ** (chỉ làm khi user muốn): Nội Tại có hiệu ứng kích hoạt (đầu lượt, khi bị đánh, khi hạ gục...). Hiện chưa làm.

## 5. Lên Đồ

Đầu lượt của nhân vật phe ta, trước khi chọn hành động, hiện **ba thẻ Đồ** rút ngẫu nhiên từ kho Đồ của nhân vật đó (mỗi nhân vật có 4–6 Đồ). Người chơi chọn một thẻ hoặc bỏ qua; Đồ chỉ có hiệu lực **trong lượt này** rồi mất, không tốn tài nguyên. Ví dụ hiệu ứng (đề xuất): +30% sát thương lượt này; đòn nhắm hàng sau; nhận thêm 10 Aura; bỏ qua một nửa Thủ; hồi 10% máu cho cả đội.

- AUTO chọn Đồ theo luật đơn giản (khởi điểm: thẻ đầu tiên không làm hại đội), có test.
- Quái không Lên Đồ.
- Nội dung Đồ là dữ liệu (`GearDefinition`, hai ngôn ngữ), user chỉnh được trong Inspector; công cụ dựng dữ liệu chỉ tạo khi chưa có.
- **Mức đầy đủ:** Đồ lấy từ kho người chơi (nhặt từ màn, mua) và ghép bộ. Hiện chưa làm.

## 6. 3 wave và 3 sao

- Màn Battle có **đúng 3 wave** (`StageDefinition.Validate` báo lỗi nếu khác 3). Mỗi wave là một món trong bữa: khai vị, món chính, tráng miệng.
- **Sao** (điều kiện khởi điểm, đề xuất): sao 1 thắng trận; sao 2 thắng và **không nhân vật nào gục**; sao 3 thắng trong **không quá N vòng** (N khai báo theo màn, `StarRounds`).
- **Lưu sao:** hai phương án.
  - **A (đề xuất): `PlayerSave.StageStars`** (danh sách id màn và số sao cao nhất), do máy giữ, **không đổi server**. Hợp lý vì sao chưa gắn với tiền hay thưởng. D-005: giá trị game mới là danh sách rỗng, `ResetToDefaults()` ghi đè nên tự xoá, đi theo khoá `save` của Online.
  - B: thêm vào `ServerState` và lệnh `CompleteStage` trả sao. Cần đổi `Rules`, `GameData`, `ServerModule` và deploy; chỉ nên chọn khi sao sau này có thưởng thật.
- Màn kết quả hiện số sao vừa đạt; bản đồ hiện sao cao nhất của từng màn.
- Màn Story không có sao.

## 7. Sát Thủ

- Thêm `CharacterClass.Assassin = 6` (chỉ thêm cuối). Vị trí khởi điểm: **Mid** (cùng hàng Hỗ trợ và Xạ Thủ, hệ thống tự xếp như spec Combat). `TODO(user)`: Sát Thủ đứng hàng nào, có cần luật nhắm riêng không (ví dụ ưu tiên mục tiêu hàng sau).
- Hạ gục cho Aura (bảng mục 3). Ngoài ra không có luật riêng, khác nhau ở chỉ số và skill.

## 8. UI (ảnh mô phỏng 🎨 gửi riêng để user duyệt trước khi 🔨 dựng)

| Vùng | Tên object (đặt tên theo [unity-workflow](../../guides/unity-workflow.md)) | Ghi chú |
|---|---|---|
| Thanh Aura | `AuraBar_PH_...` cạnh thanh máu của nhân vật đang đến lượt | số hiện/tối đa; sáng khi đủ Ultimate |
| Ba nút | `PassiveButton_PH_96x96` (nhỏ, giữ để xem), `SkillButton`, `UltimateButton` (có sẵn, đổi chỗ) | nút Nội Tại làm mờ, không có hiệu ứng bấm |
| Lên Đồ | `GearPanel_PH` với ba `GearCard_PH_200x260` | hiện đầu lượt phe ta; có nút "Bỏ qua" |
| Đầu trận | `JudgeBar_PH` với ba biểu tượng giám khảo + tên wave | sáng dần theo wave |
| Kết quả | ba ngôi sao | sao đạt sáng, sao không đạt mờ |

Chữ ở `UiText` (khu `combat`, hai ngôn ngữ): "Aura", "Nội Tại", "Lên Đồ", "Bỏ qua", "Khai vị/Món chính/Tráng miệng" (hoặc theo cốt truyện), số sao.

## 9. Dữ liệu và đồng bộ với cốt truyện

- Quái hiện là ruồi/chuột/gián (hướng cũ) và sẽ đổi thành **Nguyên Liệu Hoang** theo cốt truyện mới. Việc đổi tên và dữ liệu quái **chờ user chốt cốt truyện từng chapter**, không nằm trong kế hoạch này.
- Dữ liệu `StageDefinition` hiện có 1–3 wave mỗi màn: phải sửa đủ 3 wave khi dựng lại màn theo cốt truyện mới.
- Lời thoại và nội dung cốt truyện **không** nằm trong spec này.

## 10. Quyết định cần user chốt (`TODO(user)`)

1. Số khởi điểm ở mục 3 (AuraMax, bảng nhận Aura) có giữ không? Đây là cân bằng, user quyết.
2. Nội Tại: mức tối thiểu (chỉ số tĩnh) hay đầy đủ (hiệu ứng kích hoạt)?
3. Lên Đồ: cách rút ba thẻ, danh sách Đồ mẫu, và có cho bỏ qua không (mục 5).
4. Điều kiện ba sao (mục 6) và giá trị N vòng.
5. Lưu sao: phương án A (máy, đề xuất) hay B (server)? B đổi luật server nên cần user đồng ý.
6. Sát Thủ: đứng hàng nào, có luật nhắm riêng không.
7. AUTO: luật chọn Đồ.

## 11. Test

EditMode: Aura theo từng vai trò và hạ gục; `AuraMax` riêng; Ultimate trừ đúng; Nội Tại tính chỉ số; Lên Đồ (rút ba thẻ, chọn, hiệu lực một lượt, bỏ qua, AUTO); đúng 3 wave; tính sao (thắng, không ai gục, số vòng); lưu và nạp `StageStars`, Reset xoá; class Sát Thủ trong `BattleFormation`; chữ hai ngôn ngữ. Danh sách và số ở [kế hoạch](../plans/2026-11-30-combat-aura.md).

## 12. Rủi ro

- Cân bằng Aura theo vai trò cần chơi thử nhiều; số chỉ là khởi điểm.
- Lên Đồ thêm một bước mỗi lượt: có thể làm trận dài hơn; AUTO và tốc độ x2 phải giữ trận nhanh.
- Đổi tên và dữ liệu quái, màn theo cốt truyện comedy là việc nối tiếp, không làm ở đây.
- Chạm UI Trận nhiều: cần ảnh mô phỏng duyệt trước.

## 13. Docs phải sửa (trong kế hoạch)

`game-design.md` mục Chiến đấu và Màn chơi (Aura theo vai trò, Nội Tại, Lên Đồ, 3 sao; bỏ câu "không có 3 sao"), `screen-flow.md` (Trận), `ui-screens.md`, `docs/project/structure.md`, `roadmap.md`.

# Cốt truyện (Đại Hội Đấu Bếp)

> **Đọc khi:** viết spec/lời thoại cốt truyện, đặt tên nhân vật hoặc màn, quyết hình ảnh ngụ ý trong game.
> **Cập nhật khi:** user đổi cốt truyện. Chỉ **user** quyết nội dung. Nguồn sự thật là Google Doc [Cốt truyện chung](https://docs.google.com/document/d/11xYNGNT-7Y0c_pZYfnsX7ocY4AjaBF3HpgQcx3hucFo/edit); file này là bản tóm tắt cho agent.
> Trạng thái (2026-11-30): **user làm lại toàn bộ cốt truyện theo comedy thuần, cảm hứng Fate; cốt truyện cũ (chuyển sinh bi kịch, Chương 1 "Sự khởi đầu", Hợp chất X, địch toàn tôm) đã xoá khỏi repo** (user cho phép). Thẻ "Cốt truyện hồi tưởng (Chương cuối)" trong Google Doc là bản user tự viết, để nguyên, chưa dùng.

## Nguyên tắc

- Chỉ **user** chốt nội dung. Agent chỉ nháp, không tự viết spec/kế hoạch/code cho một chương khi user chưa chốt chương đó.
- Lời thoại **không code cứng**: nằm trong dữ liệu (ScriptableObject) để user sửa trong Unity.
- Tên nhân vật theo âm **Hán-Việt**; mọi thứ khác viết **thuần Việt** cho dễ đọc.
- Truyện **không hồi kết**: theo mùa; không vội đến chung kết.
- Hiện chỉ tính **Mùa 1 = Chương 1 (Hà Nội)**, chia thành các chapter; Huế, Hội An, Sài Gòn, miền Tây để sau.

## Ý chính

Mỗi mùa, Hội Đấu Bếp mở Đại Hội Đấu Bếp Thiên Hạ để chọn **Vua Bếp**. Péo (Hán-Việt tạm: Vị Thiện) là chủ quán bún đậu mắm tôm vỉa hè ở Hà Nội. **Mở đầu (user chốt 2026-12-01, tham khảo mở đầu Fate/stay night: Unlimited Blade Works):** cha mất, để lại quán nhỏ; một hôm trời mưa Péo tìm thấy ma pháp trận triệu hồi trong nhà kho, vô tình triệu hồi một Trù Linh và thành người đăng ký cuối cùng của Đại Hội. Chuyện sau cứ nối tiếp, user sẽ xem xét. Mỗi đầu bếp làm **Lễ Gọi Bếp** để gọi một **Trù Linh** (linh hồn món ăn hóa người). Đầu bếp thắng được phong Vua Bếp, Trù Linh thắng được một điều ước. Đấu bếp để lấy công thức của nhau và làm quán đối thủ sụp thành "dự án ma". Điều ước không bao giờ xong gọn (sắp thành thì bị phá, hoặc thành rồi mà Trù Linh quay lại mùa sau).

Quái là **Nguyên Liệu Hoang** (nguyên liệu biết chạy, biết cắn). Mỗi trận là bữa ba món, **ba giám khảo** (Nhan Sắc Đại Nhân, Hương Vân Phu Nhân, Vị Giác Lão Gia) chấm ba sao.

## Nhân vật (user chốt hướng 2026-12-01; tên và điều ước là nháp của Claude)

Péo (người chơi, tên do người chơi đặt; cha là người từng vào top mùa trước, để lại quán). **Trù Linh** (tên gọi chung) **không dính thức ăn**: là linh hồn **kiếp trước** của kiếm khách và sát thủ thời **Xuân Thu - Chiến Quốc** (thời sinh ra kiếm khách, sát thủ Trung Hoa); tên Hán-Việt theo **loài hoa và tính cách**; điều ước gắn với tiếc nuối kiếp trước. Đầu bếp nấu như thường (kiểu Shokugeki no Soma); Trù Linh đánh nhau, kẻ phá bĩnh, kẻ che chắn; Trù Linh bị đánh gục nghỉ hết mùa, đầu bếp vẫn thi tiếp. Mùa tối đa 7 đầu bếp; gọi thêm Trù Linh phải trả giá tương đương.

| Trù Linh | Hoa, tính cách | Kiếp trước | Điều ước |
|---|---|---|---|
| U Lan | lan: nhẫn nại, lễ phép quá | kiếm khách, cúi chào mãi nên chưa thắng trận nào | thắng một trận mà không cúi chào |
| Sương Cúc | cúc: kiêu hãnh, chịu sương | kiếm khách từ chối làm môn khách, chết đói | một bữa no |
| Yêu Đào | đào: duyên dáng, hay nói | nữ kiếm khách chỉ được khen nhan sắc | một lời khen kiếm pháp |
| Dạ Quỳnh | quỳnh: nở về đêm, ít nói | sát thủ giấu dao trong con cá nướng (nhân vật tự nghĩ, không dùng tên hay chuyện của người thật) | ăn nốt con cá |
| Hàn Mai | mai: chịu rét, vững | cận vệ chết vì che cho con mèo của chủ | được nói một tiếng cảm ơn |
| Tĩnh Liên | sen: thanh tịnh | lang y kiêm sát thủ, bị gọi dậy giữa đêm | ngủ trọn một đêm |
| Tử Đằng (của Phổ Hương) | tử đằng: lười | kiếm khách ngủ gật | (chưa viết) |

Hội trưởng Thực Thần Lão (nói bằng thơ ăn uống). Đối thủ mỗi vùng: Phổ Hương Đại Sư (Hà Nội, phở), Ngự Trù Cẩn Nhi (Huế), Cao Lâu Tiên Sinh (Hội An), Tây Cống Hào (Sài Gòn), Lục Tỉnh Đại Ca (miền Tây). Vai trò chiến đấu do game quyết định. Quái là Nguyên Liệu (chỉ là tưởng tượng của đầu bếp, tượng trưng nấu ăn tốn sức); mỗi trận một đề món do giám khảo ra.

**Số nhân vật Chương 1 không giới hạn** (user chốt 2026-12-01): 🎨 được thêm Trù Linh và đầu bếp khác ngoài các nhân vật trên, không gò vào 5 người; mọi tên mới theo luật hoa + tính cách, không dùng tên người thật.

## Chương 1 (Hà Nội, Mùa 1), 6 chapter (nháp)

1-1 Trận Pháp Trong Kho (cha mất, ma pháp trận, triệu hồi U Lan, đăng ký cuối cùng). 1-2 Lễ Gọi Bếp (đăng ký, gọi thêm Dạ Quỳnh bằng hũ mắm của cha). 1-3 Chợ Nguyên Liệu (trận đầu, Sương Cúc tự đến gia nhập). 1-4 Đấu Ở Phố Cổ (đấu Phổ Hương Đại Sư, lấy công thức nước dùng). 1-5 Hồ Tây Về Chiều (trận cuối). 1-6 Quãng Nghỉ (bảng xếp hạng, báo hiệu Huế). Bản tiểu thuyết nháp v2 nằm ở thẻ "Chương 1 - tiểu thuyết v2 (Claude)" của Google Doc.

## Trend đã chọn

Farm aura / "+1000 aura", bá khí, dự án ma, "Dạ gỗ xà cừ ạ" (câu cửa miệng của U Lan), "Hồi chiều trời mưa", "6-7", "Nếu em biến thành con gián", "Chị thắng rồi đấy nhưng em thì chưa thua" (user thêm 2026-11-30; nguồn gốc do user nhớ, chưa kiểm chứng).

## Cách chơi nối với truyện

Cách chơi (Aura theo hàng, Nội Tại, Chọn Lõi, 3 wave 3 sao) nằm ở [spec Combat 2](../superpowers/specs/2026-11-30-combat-aura-design.md), truyện không bị trói vào đó.

## Còn mở (`TODO(user)`)

- Duyệt điều ước nháp của Claude cho từng Trù Linh; thêm Bỉ Ngạn (pháp sư) và các Trù Linh sau.
- Chốt từng chapter của Chương 1 trước khi viết hội thoại hay spec.
- `docs/vision/vision.md` dòng 37 lệch hướng comedy; chỉ sửa khi user cho phép.
- Hệ thống hội thoại (màn hội thoại, Log/Auto, ô Cốt truyện) dùng lại từ [spec Cốt truyện Ch1 cũ](../superpowers/specs/2026-11-21-story-ch1-design.md) (phần 3-6); phần lời thoại và nhân vật trong spec đó **đã lỗi thời**.

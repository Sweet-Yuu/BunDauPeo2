# Nháp 20 đoạn truyện tạm của màn đánh (demo)

> **Trạng thái:** nháp chờ user duyệt (🎨 soạn 2026-12-10 theo yêu cầu của 🧭 Nội dung game #1). Đây là **dữ liệu tạm, sẽ thay hoàn toàn bằng cốt truyện thật** ([D-020](../../decisions/decisions.md)); không coi là cốt truyện chính thức. Spec: [2026-12-10-demo-stop-points-design.md](2026-12-10-demo-stop-points-design.md) mục 2.3.
> **Quy ước:** mỗi màn xong mở 1 đoạn = 1 câu tiếng Việt + 1 câu tiếng Anh; sẽ nằm trong `StoryScript` `StageStory_<id màn>` (1 dòng, người nói trống = người dẫn). Chương 1 "Tỉnh dậy ở Threat City", chương 2 "Kho mắm có khách lạ" (tên cũ đã có). Màn 10 mỗi chương là boss. Bối cảnh bám tên chương và thế giới Threat City đã có; chưa đối chiếu `story-core.md`, 🧭/Designer Cốt truyện duyệt để khỏi lệch.

| Id màn | Màn | Tiếng Việt | English |
|---|---|---|---|
| `st_1_1` | 1-1 | Bạn tỉnh dậy giữa một thành phố lạ, mùi bún đậu mắm tôm thoang thoảng đâu đây. | You wake up in a strange city, the smell of bun dau mam tom drifting in the air. |
| `st_1_2` | 1-2 | Lũ ruồi vo ve quanh con hẻm, chúng không muốn bạn đi tiếp. | Flies buzz around the alley, as if they do not want you to go on. |
| `st_1_3` | 1-3 | Một tấm bảng cũ ghi "Threat City": nơi bữa ăn nào cũng phải giành lấy. | An old sign reads "Threat City": a place where every meal has to be fought for. |
| `st_1_4` | 1-4 | Tiếng bụng réo dẫn bạn tới quán ăn ở cuối phố. | A rumbling stomach leads you to the eatery at the end of the street. |
| `st_1_5` | 1-5 | Chủ quán ở lại một mình và nhờ bạn đuổi lũ chuột khỏi bếp. | The owner is all alone and asks you to drive the rats out of the kitchen. |
| `st_1_6` | 1-6 | Trong bếp, bạn gặp những người bạn đầu tiên, cũng lạc tới thành phố này. | In the kitchen you meet your first friends, who also got lost in this city. |
| `st_1_7` | 1-7 | Mỗi món ăn giữ một ký ức, và bạn bắt đầu nhớ mình từng là ai. | Every dish holds a memory, and you begin to remember who you were. |
| `st_1_8` | 1-8 | Gián kéo đến theo mùi mắm, nhưng cả nhóm đứng vững. | Roaches follow the smell of fish sauce, but the group holds its ground. |
| `st_1_9` | 1-9 | Có ai đó phía sau đang điều khiển lũ quái, chúng ngày một đông. | Someone behind the scenes is steering the pests, and there are more every day. |
| `st_1_10` | 1-10 (boss) | Thủ lĩnh của lũ chuột chặn đường; hạ nó thì con hẻm mới yên. | The rats' leader blocks the way; beat it and the alley will finally be quiet. |
| `st_2_1` | 2-1 | Quán đã yên, nhưng kho mắm cuối phố bỗng sáng đèn giữa đêm. | The eatery is calm again, but the fish-sauce store down the street lights up at night. |
| `st_2_2` | 2-2 | Bạn lần theo mùi mắm nồng tới cánh cửa kho khép hờ. | You follow the strong smell of fish sauce to the half-open door of the store. |
| `st_2_3` | 2-3 | Bên trong có một vị khách lạ, không ăn gì mà chỉ nhìn bạn. | Inside sits a stranger who eats nothing and only watches you. |
| `st_2_4` | 2-4 | Vị khách nói kho mắm giữ một bí mật của cả thành phố. | The stranger says the store keeps a secret of the whole city. |
| `st_2_5` | 2-5 | Chuột trong kho không giống chuột ngoài phố: chúng canh giữ thứ gì đó. | The rats in the store are not like the ones outside: they guard something. |
| `st_2_6` | 2-6 | Mỗi thùng mắm mở ra lại thêm một manh mối nhỏ. | Every barrel you open gives one more small clue. |
| `st_2_7` | 2-7 | Gián và chuột bắt tay nhau, hẳn có kẻ đã dạy chúng phối hợp. | Roaches and rats team up; someone must have taught them to work together. |
| `st_2_8` | 2-8 | Người bạn đồng hành nhớ ra giọng nói đã gọi mình tới đây. | A companion remembers the voice that called them here. |
| `st_2_9` | 2-9 | Cửa tầng hầm hé mở, hơi lạnh phả ra mùi giáp xác. | The cellar door creaks open and a cold breath smelling of shells drifts out. |
| `st_2_10` | 2-10 (boss) | Chuột Chúa chắn lối; thắng nó thì kho mắm mới chịu nói ra bí mật. | The Rat King bars the way; beat it and the store will give up its secret. |

Ghi chú: tên "Chuột Chúa" lấy từ `Enemy_RatKing` hiện có; boss chương 1 là "thủ lĩnh của lũ chuột" (tên cuối tuỳ phương án boss chương 1 ở spec mục 2.2). User sửa chữ trực tiếp trong file này hoặc nhắn 🎨; sửa xong 🔨 nhập vào asset.

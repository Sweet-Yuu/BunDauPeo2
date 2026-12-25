using System;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Số khởi điểm của trận cờ (spec Trận cờ 3 và 7). Chỉ tạo asset còn thiếu và điền chỗ còn trống:
    // số đã chỉnh trong Inspector không bị ghi đè, nên chạy lại bao nhiêu lần cũng được.
    public static class ChessDataSetup
    {
        private const string Data = "Assets/_Project/Characters/Data/new";
        private const string AnimationsFolder = Data + "/Animations";
        internal const string StagesFolder = "Assets/_Project/Combat/Data/new/Stages";

        public static string SkillPath(string id) => $"{Data}/ChessSkills/ChessSkill_{id}.asset";
        public static string ClipPath(string file) => $"{AnimationsFolder}/{file}.asset";
        public static string FxClipPath(string name) => ClipPath($"Fx{name}_PH");

        private static string CharacterPath(string id) => $"{Data}/Characters/{id}.asset";

        // Cột Fx: hoạt ảnh tạm theo bảng khung K của mockup. Cast, Strip: giây thi triển và giây của dải Ulti (spec game feel 2.2, đề xuất 🎨).
        private static readonly (string Id, int Cooldown, ChessTarget Target, ChessRange Range, int Cells, ChessArea Area, ChessSkillEffect[] Effects, string Fx, float Cast, float Strip,
            string Vi, string En, string DescVi, string DescEn)[] SkillTable =
        {
            ("rally", 3, ChessTarget.Ally, ChessRange.Any, 2, ChessArea.Single, new[] { Ally(ChessEffectKind.AttackPercent, 150, 2) }, "BuffAttack", 0.45f, 0f,
                "Hiệu triệu", "Rally", "1 quân mình trong {0} ô: tấn công {1}%, {2} lượt", "1 ally within {0} cells: attack {1}%, {2} turns"),
            ("fortress", 4, ChessTarget.Around, ChessRange.Any, 0, ChessArea.Square3, new[] { Ally(ChessEffectKind.TakenPercent, 60, 2) }, "Shield", 0.5f, 0f,
                "Thủ thành", "Fortress", "Quân mình ở 3×3 quanh Vua, kể cả Vua: nhận {1}% sát thương, {2} lượt", "Allies in the 3×3 around the King, King included: take {1}% damage, {2} turns"),
            ("step_back", 3, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { MoveAs(ChessClass.Knight, 0) }, "Dash", 0.2f, 0f,
                "Lùi bước", "Step Back", "Đi như Mã", "Move like a Knight"),
            ("command", 6, ChessTarget.AllyOther, ChessRange.Any, 0, ChessArea.Single, new[] { Ally(ChessEffectKind.ReduceCooldown, 3) }, "Command", 0.45f, 0.9f,
                "Hiệu lệnh", "Command", "1 quân mình khác, ở bất kỳ đâu: giảm {1} nước chờ của mọi chiêu, kể cả Ulti", "1 other ally anywhere: every skill waits {1} fewer moves, Ultimate included"),

            ("pierce", 3, ChessTarget.Enemy, ChessRange.Line, 3, ChessArea.Single, new[] { Foe(ChessEffectKind.Damage, 60) }, "Pierce", 0.3f, 0f,
                "Đâm xuyên", "Pierce", "1 địch thẳng hoặc chéo trong {0} ô: {1}% tấn công", "1 enemy straight or diagonal within {0} cells: {1}% attack"),
            ("momentum", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, new[] { Ally(ChessEffectKind.AttackPercent, 150, 2) }, "BuffAttack", 0.35f, 0f,
                "Khí thế", "Momentum", "Bản thân: tấn công {1}%, {2} lượt", "Self: attack {1}%, {2} turns"),
            ("double_dash", 4, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { Foe(ChessEffectKind.DoubleMove, 0) }, "Dash", 0.2f, 0f,
                "Lướt đôi", "Double Dash", "Đi 2 lần trong nước này; lần đầu đã ăn quân thì không có lần sau", "Move twice this turn; no second move if the first one captures"),
            ("blade_storm", 7, ChessTarget.Cell, ChessRange.Any, 3, ChessArea.Cross, new[] { Foe(ChessEffectKind.Damage, 90) }, "SwordStorm", 0.5f, 1f,
                "Bão kiếm", "Blade Storm", "Chọn ô trong {0} ô, vùng chữ thập: {1}% tấn công", "Pick a cell within {0} cells, cross area: {1}% attack"),

            ("shelter", 4, ChessTarget.Ally, ChessRange.SameRowColumn, 0, ChessArea.Single, new[] { Ally(ChessEffectKind.TakenPercent, 50, 2) }, "Shield", 0.4f, 0f,
                "Che chắn", "Shelter", "1 quân mình cùng hàng hoặc cột: nhận {1}% sát thương, {2} lượt", "1 ally in the same row or column: takes {1}% damage, {2} turns"),
            ("ram", 5, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, new[] { Foe(ChessEffectKind.Damage, 50), Foe(ChessEffectKind.Stun, 0, 1) }, "Stomp", 0.4f, 0f,
                "Húc", "Ram", "1 địch ở ô kề: {1}% tấn công, choáng {4} lượt", "1 adjacent enemy: {1}% attack, stunned for {4} turn"),
            ("diagonal_glide", 3, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { MoveAs(ChessClass.Bishop, 2) }, "Dash", 0.2f, 0f,
                "Lượn chéo", "Diagonal Glide", "Đi chéo tối đa {0} ô", "Move diagonally up to {0} cells"),
            ("sweep", 7, ChessTarget.Around, ChessRange.Any, 0, ChessArea.RowColumn, new[] { Foe(ChessEffectKind.Damage, 60) }, "Sweep", 0.6f, 1f,
                "Càn quét", "Sweep", "Mọi địch cùng hàng và cột, xuyên quân: {1}% tấn công", "Every enemy in the same row and column, through pieces: {1}% attack"),

            ("mend", 4, ChessTarget.Ally, ChessRange.Any, 2, ChessArea.Single, new[] { Ally(ChessEffectKind.Heal, 15) }, "Heal", 0.45f, 0f,
                "Hồi máu", "Mend", "1 quân mình trong {0} ô: hồi {1}% máu tối đa", "1 ally within {0} cells: heals {1}% max HP"),
            ("curse", 4, ChessTarget.Enemy, ChessRange.Diagonal, 4, ChessArea.Single, new[] { Foe(ChessEffectKind.TakenPercent, 150, 2) }, "Curse", 0.5f, 0f,
                "Nguyền", "Curse", "1 địch trên đường chéo trong {0} ô: nhận {1}% sát thương, {2} lượt", "1 enemy on a diagonal within {0} cells: takes {1}% damage, {2} turns"),
            ("straight_glide", 3, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { MoveAs(ChessClass.Rook, 2) }, "Dash", 0.2f, 0f,
                "Lướt thẳng", "Straight Glide", "Đi thẳng tối đa {0} ô", "Move straight up to {0} cells"),
            ("smite", 7, ChessTarget.Cell, ChessRange.Any, 4, ChessArea.Square3, new[] { Ally(ChessEffectKind.Heal, 40) }, "HolyLight", 0.7f, 1.1f,
                "Thánh quang", "Holy Light", "Chọn ô trong {0} ô, vùng 3×3: quân mình hồi {1}% máu", "Pick a cell within {0} cells, 3×3 area: allies heal {1}% HP"),

            ("stomp", 3, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, new[] { Foe(ChessEffectKind.Damage, 80) }, "Stomp", 0.3f, 0f,
                "Đạp", "Stomp", "1 địch ở ô kề: {1}% tấn công", "1 adjacent enemy: {1}% attack"),
            ("stalk", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, new[] { Ally(ChessEffectKind.CritBonus, 50, 2) }, "CritUp", 0.3f, 0f,
                "Rình mồi", "Stalk", "Bản thân: +{1}% chí mạng, {2} lượt", "Self: +{1}% crit, {2} turns"),
            ("knight_dash", 3, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { MoveAs(ChessClass.Rook, 3, true) }, "Dash", 0.2f, 0f,
                "Phi thẳng", "Straight Leap", "Đi thẳng tối đa {0} ô, nhảy qua quân", "Move straight up to {0} cells, jumping over pieces"),
            ("final_pounce", 7, ChessTarget.Enemy, ChessRange.KnightJump, 0, ChessArea.Single,
                new[] { Foe(ChessEffectKind.Damage, 150), Foe(ChessEffectKind.ExtraMoveOnKill, 0) }, "Claw", 0.25f, 0.8f,
                "Cú vồ cuối", "Final Pounce", "1 địch ở ô chữ L: {1}% tấn công; hạ được thì đi thêm 1 lần", "1 enemy an L-jump away: {1}% attack; move once more on a kill"),

            ("guard", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, new[] { Ally(ChessEffectKind.TakenPercent, 50, 2) }, "Shield", 0.3f, 0f,
                "Lá chắn", "Guard", "Bản thân: nhận {1}% sát thương, {2} lượt", "Self: takes {1}% damage, {2} turns"),
            ("jab", 3, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, new[] { Foe(ChessEffectKind.Damage, 90) }, "Pierce", 0.25f, 0f,
                "Thọc", "Jab", "1 địch ở ô kề: {1}% tấn công", "1 adjacent enemy: {1}% attack"),
            ("side_step", 3, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, new[] { MoveAs(ChessClass.King, 1) }, "Dash", 0.2f, 0f,
                "Bước ngang", "Side Step", "Đi như Vua", "Move like a King"),
            ("never_give_up", 6, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single,
                new[] { Ally(ChessEffectKind.Heal, 50), Ally(ChessEffectKind.TakenPercent, 40, 2) }, "Heal", 0.45f, 0.9f,
                "Không bỏ cuộc", "Never Give Up", "Bản thân: hồi {1}% máu, nhận {3}% sát thương, {4} lượt", "Self: heals {1}% HP, takes {3}% damage, {4} turns"),

            // Ulti của Tốt đã phong cấp; spec chưa đặt tên nên đây là tên tạm.
            ("crowned_wrath", 3, ChessTarget.Around, ChessRange.Any, 0, ChessArea.RowColumnDiagonals, new[] { Foe(ChessEffectKind.Damage, 80) }, "QueenBlast", 0.6f, 1.1f,
                "Cơn thịnh nộ", "Crowned Wrath", "Mọi địch trên hàng, cột và hai đường chéo: {1}% tấn công", "Every enemy on the row, column and both diagonals: {1}% attack"),
        };

        // WindUp, Lunge: nhịp đánh thường, giây (spec game feel 2.1, đề xuất 🎨). Skills: 3 Kĩ năng rồi Ulti. OldVi, OldEn: tên món cũ, chỉ đổi khi bảng chữ vẫn còn đúng tên đó.
        private static readonly (string Id, ChessClass Class, int Hp, int Attack, int Crit, float WindUp, float Lunge, string Skills, string OldVi, string OldEn, string Vi, string En)[] CharacterTable =
        {
            ("char_long_doi", ChessClass.King, 300, 15, 0, 0.28f, 0.10f, "rally fortress step_back command", "Lòng Dồi", "Long Doi", "Vua", "King"),
            ("char_bun_la", ChessClass.Queen, 150, 40, 20, 0.20f, 0.07f, "pierce momentum double_dash blade_storm", "Bún Lá", "Bun La", "Hậu", "Queen"),
            ("char_mam_tom", ChessClass.Rook, 170, 29, 8, 0.26f, 0.09f, "shelter ram diagonal_glide sweep", "Mắm Tôm", "Mam Tom", "Xe", "Rook"),
            ("char_dau_phu", ChessClass.Bishop, 100, 25, 12, 0.22f, 0.08f, "mend curse straight_glide smite", "Đậu Phụ", "Dau Phu", "Tượng", "Bishop"),
            ("char_cha_com", ChessClass.Knight, 118, 33, 25, 0.12f, 0.05f, "stomp stalk knight_dash final_pounce", "Chả Cốm", "Cha Com", "Mã", "Knight"),
            ("char_nem_chua", ChessClass.Pawn, 70, 18, 10, 0.16f, 0.06f, "guard jab side_step never_give_up", "Nem Chua", "Nem Chua", "Tốt", "Pawn"),
        };

        // Chương 1 (spec 7). K Q R B N P là class; PP là hai Tốt. Cấp quân địch bằng cấp đề xuất.
        private static readonly (string Id, string Enemies, ChessAiLevel Ai, int Level)[] StageTable =
        {
            ("st_1_1", "KP", ChessAiLevel.Easy, 1), ("st_1_2", "KPP", ChessAiLevel.Easy, 1), ("st_1_3", "KNP", ChessAiLevel.Easy, 2),
            ("st_1_4", "KRPP", ChessAiLevel.Easy, 3), ("st_1_5", "KRNP", ChessAiLevel.Easy, 4), ("st_1_6", "KQPP", ChessAiLevel.Easy, 5),
            ("st_1_7", "KRNPP", ChessAiLevel.Easy, 6), ("st_1_8", "KQRP", ChessAiLevel.Easy, 7), ("st_1_9", "KBPP", ChessAiLevel.Easy, 8),
            ("st_1_10", "KQRPP", ChessAiLevel.Normal, 10),
        };

        // Chữ của màn trận cờ. Dòng đã có thì giữ chữ đã sửa.
        private static readonly (string Key, string Vi, string En)[] UiRows =
        {
            ("chess.turns", "{0}/{1}", "{0}/{1}"),
            ("chess.your_turn", "Lượt của bạn", "Your turn"),
            ("chess.auto", "Auto", "Auto"),
            ("chess.auto_turn", "Tự động đánh", "Auto battle"),
            ("chess.enemy_turn", "Lượt của địch", "Enemy turn"),
            ("chess.class_king", "Vua", "King"),
            ("chess.class_queen", "Hậu", "Queen"),
            ("chess.class_rook", "Xe", "Rook"),
            ("chess.class_bishop", "Tượng", "Bishop"),
            ("chess.class_knight", "Mã", "Knight"),
            ("chess.class_pawn", "Tốt", "Pawn"),
            ("chess.enemy_name", "{0} địch · cấp {1}", "Enemy {0} · Lv {1}"),
            ("chess.class_none", "thường lệ", "usual"),
            ("chess.class_hp", "Class: {0} · Máu {1}/{2}", "Class: {0} · HP {1}/{2}"),
            ("chess.stats", "Tấn công {0} · Chí mạng {1}%", "Attack {0} · Crit {1}%"),
            ("chess.card_stats", "Tấn công {0}\nChí mạng {1}%", "Attack {0}\nCrit {1}%"),
            ("chess.no_status", "Không có trạng thái", "No status"),
            ("chess.status_title", "Trạng thái", "Status"),
            ("chess.no_target", "Chưa có mục tiêu", "No target"),
            ("chess.stunned_now", "Đang choáng", "Stunned"),
            ("chess.skill_wait", "Chờ lại {0} nước", "Cooldown {0} moves"),
            ("chess.skill_wait_ulti", "Ulti · chờ lại {0} nước", "Ultimate · cooldown {0} moves"),
            ("chess.view_only", "Chỉ để xem", "View only"),
            ("chess.use", "Dùng", "Use"),
            ("chess.cancel", "Huỷ", "Cancel"),
            ("chess.duel_enemy", "{0} địch", "Enemy {0}"),
            ("chess.crit", "CHÍ MẠNG!", "CRITICAL!"),
            ("cutscene.title", "Cutscene Ulti", "Ultimate cutscene"),
            ("cutscene.always", "Luôn hiện", "Always show"),
            ("cutscene.daily", "1 lần mỗi mèo mỗi ngày", "Once per cat per day"),
            ("cutscene.never", "Không hiện", "Never show"),
            ("cutscene.note", "Ngày mới tính theo giờ đặt lại hằng ngày của game", "A new day starts at the game's daily reset"),
            ("chess.skip_extra", "Không đi", "Skip"),
            ("chess.aim_target", "Chọn mục tiêu", "Pick a target"),
            ("chess.aim_place", "Vuốt để đặt chiêu", "Drag to place"),
            ("chess.aim_from_self", "Bấm Dùng để tung chiêu", "Tap Use to cast"),
            ("chess.castle", "Nhập thành", "Castle"),
            ("chess.castle_hint", "Vua và Xe sang chỗ mờ trên bàn, tính là một nước.", "King and Rook move to the faded spots. Counts as one move."),
            ("chess.castle_hint_two", "Vua và Xe sang chỗ mờ trên bàn, tính là một nước. Chạm Xe kia để đổi.", "King and Rook move to the faded spots. Counts as one move. Tap the other Rook to switch."),
            // Hiệu ứng của chiêu (spec Trận cờ 6.1): chip_ là chữ ngắn trên nút; _desc: {0} là số trong dữ liệu, {1} là số đó đổi ra lần.
            ("chess.chip_cooldown", "−{0} nước", "−{0} moves"),
            ("chess.chip_move", "Đi {0} ô", "Move {0}"),
            ("chess.chip_like", "Như {0}", "Like {0}"),
            ("chess.tip_turns", "{0} · {1} lượt", "{0} · {1} turns"),
            ("chess.tip_turns_left", "{0} · còn {1} lượt", "{0} · {1} turns left"),
            ("chess.fx_damage", "Sát thương", "Damage"),
            ("chess.fx_damage_desc", "Đánh bằng {0}% tấn công, không bị đánh trả.", "Hits for {0}% attack, no counterattack."),
            ("chess.fx_heal", "Hồi máu", "Heal"),
            ("chess.fx_heal_desc", "Hồi {0}% máu tối đa.", "Restores {0}% of max HP."),
            ("chess.fx_attack", "Tăng tấn công", "Attack up"),
            ("chess.fx_attack_desc", "Tấn công ×{1}.", "Attack ×{1}."),
            ("chess.fx_guard", "Sát thương nhận", "Damage taken"),
            ("chess.fx_guard_desc", "Chỉ nhận {0}% sát thương.", "Takes only {0}% damage."),
            ("chess.fx_curse", "Nguyền", "Curse"),
            ("chess.fx_curse_desc", "Nhận ×{1} sát thương.", "Takes ×{1} damage."),
            ("chess.fx_crit", "Tăng chí mạng", "Crit up"),
            ("chess.fx_crit_desc", "Tỉ lệ chí mạng +{0}%, đòn chí mạng ×{1}.", "Crit chance +{0}%, crits hit ×{1}."),
            ("chess.fx_stun", "Choáng", "Stun"),
            ("chess.fx_stun_desc", "Không đi, không dùng chiêu, không đánh trả, tới đầu lượt sau của bên này.", "Cannot move, use skills or strike back until this side's next turn starts."),
            ("chess.fx_cooldown", "Bớt chờ", "Faster skills"),
            ("chess.fx_cooldown_desc", "Mọi chiêu của quân đó bớt chờ {0} nước.", "Every skill of that piece waits {0} fewer moves."),
            ("chess.fx_move", "Di chuyển", "Move"),
            ("chess.fx_move_desc", "Đi như {0}", "Moves like a {0}"),
            ("chess.fx_move_limit", "Đi như {0}, tối đa {1} ô", "Moves like a {0}, up to {1} cells"),
            ("chess.fx_move_jump", "nhảy qua quân khác.", "jumping over pieces."),
            ("chess.fx_move_no_jump", "không nhảy qua quân khác.", "not over other pieces."),
            ("chess.fx_double", "Đi 2 lần", "Move twice"),
            ("chess.fx_double_desc", "Lần đầu đã ăn quân thì không có lần 2.", "No second move if the first one captures."),
            ("chess.fx_extra", "Đi tiếp", "Go again"),
            ("chess.fx_extra_desc", "Hạ được địch thì quân này đi thêm 1 lần.", "On a kill, this piece moves once more."),
            ("chess.extra_title", "Đi thêm 1 lần", "Move once more"),
            ("chess.extra_hint", "Chạm ô xanh hoặc viền đỏ để đi tiếp, hoặc bấm Không đi.", "Tap a green cell or a red frame to move again, or tap Skip."),
            ("chess.passed", "Không còn nước đi, qua lượt", "No moves left, turn passed"),
            ("chess.enemy_passed", "Địch không còn nước đi, qua lượt", "Enemy has no moves, turn passed"),
            ("chess.promoted", "Phong cấp!", "Promoted!"),
            ("chess.castled", "Nhập thành", "Castling"),
            ("chess.total", "Tổng {0}", "Total {0}"),
            ("chess.shake_on", "Rung và chớp: Bật", "Shake & flash: On"),
            ("chess.shake_off", "Rung và chớp: Tắt", "Shake & flash: Off"),
            ("chess.turns_left", "Còn {0} lượt", "{0} turns left"),
            ("chess.won", "Thắng!", "Victory!"),
            ("chess.lost", "Thua", "Defeat"),
            ("chess.win_title", "CHIẾN THẮNG", "VICTORY"),
            ("chess.win_line", "Màn {0} · {1}/{2} lượt", "Stage {0} · {1}/{2} turns"),
            ("chess.stat_dealt", "Gây", "Dealt"),
            ("chess.stat_taken", "Nhận", "Taken"),
            ("chess.stat_healed", "Hồi máu", "Healed"),
            ("chess.stat_kills", "Hạ quân", "Kills"),
            ("chess.reward_wait", "Đang nhận thưởng...", "Claiming reward..."),
            ("chess.reward_offline", "Chưa gửi được thưởng. Game sẽ gửi lại khi có mạng.", "The reward was not sent yet. The game will retry when you are online."),
            ("chess.reward_fixed", "Thưởng cố định", "Fixed reward"),
            ("chess.reward_once", "Thưởng một lần", "One-time reward"),
            ("chess.mvp", "MVP", "MVP"),
            ("chess.mvp_line", "{0} sát thương · hạ {1} quân", "{0} damage · {1} kills"),
            ("chess.to_map", "Về bản đồ", "Back to map"),
            ("chess.next_stage", "Màn sau", "Next stage"),
            ("chess.lose_title", "THUA RỒI", "DEFEAT"),
            ("chess.lose_king", "Vua của bạn đã bị hạ · {0}/{1} lượt", "Your King fell · {0}/{1} turns"),
            ("chess.lose_turns", "Hết {0} lượt mà chưa hạ được Vua địch", "Out of turns ({0}) before the enemy King fell"),
            ("chess.tip_level_title", "Lên cấp cho {0}", "Level up {0}"),
            ("chess.tip_level_detail", "Cấp {0}, màn này đề xuất cấp {1}. Bạn đủ Coin để lên cấp.", "Level {0}, this stage suggests level {1}. You have enough Coin."),
            ("chess.tip_star_title", "Nâng sao cho {0}", "Star up {0}"),
            ("chess.tip_star_detail", "Đã đủ mảnh để nâng sao.", "You have enough shards to star up."),
            ("chess.tip_slot_title", "Thêm mèo vào đội", "Add a cat to the team"),
            ("chess.tip_slot_detail", "Đội còn chỗ, {0} chưa ra trận.", "The team has room, and {0} is not in it."),
            ("chess.tip_gacha_title", "Quay thêm mèo mới", "Pull a new cat"),
            ("chess.tip_gacha_detail", "Bạn đang có đủ Gem cho 1 lượt quay.", "You have enough Gem for one pull."),
            ("chess.tip_go", "Đi", "Go"),
            ("chess.tip_none", "Chưa có gì làm được ngay. Thử đổi đội hình hoặc đánh lại.", "Nothing to do right now. Try changing the formation or retry."),
            ("chess.lose_formation", "Đổi đội hình", "Formation"),
            ("chess.lose_retry", "Đánh lại", "Retry"),
            ("combat.enter_bad_formation", "Đội hình chưa hợp lệ.", "The formation is not valid."),
            ("combat.reward_done", "Thưởng của trận này đã nhận.", "This battle's reward was already claimed."),
            ("combat.reward_outdated", "Game vừa cập nhật giữa trận nên chưa có thưởng. Đã hoàn thể lực.", "The game was updated mid-battle, so there is no reward. Stamina was refunded."),
            ("combat.reward_rejected", "Không xác nhận được trận, chưa có thưởng.", "The battle could not be verified, no reward."),

            // Màn Đội hình (spec Trận cờ 6, khung A, A2).
            ("formation.title", "Đội hình", "Formation"),
            ("formation.stage_line", "Màn {0} · cấp đề xuất {1}", "Stage {0} · recommended Lv {1}"),
            ("formation.filter_all", "Tất cả", "All"),
            ("formation.placed", "Đã xếp", "Placed"),
            ("formation.slots", "Đã dùng {0}/{1} chỗ\nHậu chiếm {2} chỗ", "{0}/{1} slots used\nA Queen takes {2}"),
            ("formation.start", "Vào trận", "Start"),
            ("formation.save", "Lưu", "Save"),
            ("formation.saved", "Đã lưu đội hình.", "Formation saved."),
            ("formation.stamina", "{0} thể lực", "{0} stamina"),
            ("formation.pick_cell", "Chạm một ô trong hai hàng dưới để đặt.", "Tap a cell in the two bottom rows to place."),
            ("formation.not_owned", "Bạn chưa có mèo này. Giữ để xem thông tin.", "You do not own this cat yet. Hold to see its info."),
            ("formation.name_level", "{0} · cấp {1}", "{0} · Lv {1}"),
            ("formation.error_noking", "Cần 1 Vua", "Needs 1 King"),
            ("formation.error_toomanykings", "Chỉ được 1 Vua", "Only 1 King allowed"),
            ("formation.error_toomanyqueens", "Chỉ được 1 Hậu", "Only 1 Queen allowed"),
            ("formation.error_toomanyslots", "Hết chỗ trong đội", "No slots left"),
            ("formation.error_toofewpieces", "Cần ít nhất 2 mèo", "Needs at least 2 cats"),
            ("formation.error_duplicatecharacter", "Mèo này đã ở trong đội", "This cat is already placed"),
            ("formation.error_badcell", "Chỉ đặt được ở hai hàng dưới", "Only the two bottom rows"),
            ("formation.error_unknowncharacter", "Chưa có mèo này", "You do not own this cat"),
            ("formation.move_king", "Đi 1 ô, mọi hướng.", "Moves 1 cell in any direction."),
            ("formation.move_queen", "Đi thẳng hoặc chéo, bao nhiêu ô cũng được.", "Moves straight or diagonally, any distance."),
            ("formation.move_rook", "Đi thẳng, bao nhiêu ô cũng được.", "Moves straight, any distance."),
            ("formation.move_bishop", "Đi chéo, bao nhiêu ô cũng được.", "Moves diagonally, any distance."),
            ("formation.move_knight", "Đi hình chữ L, nhảy qua quân khác.", "Moves in an L shape and jumps over pieces."),
            ("formation.move_pawn", "Tiến 1 ô, đánh chéo. Tới hàng cuối thì phong cấp.", "Moves 1 cell forward, attacks diagonally. Promotes on the last row."),

            // Thông tin màn và Quét (spec Trận cờ 8, khung L).
            ("stage.title", "Màn {0}", "Stage {0}"),
            ("stage.info_line", "Cấp đề xuất {0} · {1} thể lực · tối đa {2} lượt", "Recommended Lv {0} · {1} stamina · up to {2} turns"),
            ("stage.reward_fixed", "Thưởng cố định", "Every win"),
            ("stage.reward_once", "Thưởng một lần", "First win"),
            ("stage.reward_claimed", "Đã nhận", "Claimed"),
            ("stage.sweep", "Quét", "Sweep"),
            ("stage.sweep_cost", "1 vé (đang có {0}) · {1} thể lực", "1 ticket (have {0}) · {1} stamina"),
            ("stage.sweep_no_ticket", "Hết vé quét", "No sweep tickets"),
            ("stage.sweep_locked", "Thắng màn này để mở", "Win this stage first"),
            ("stage.sweep_done", "Quét xong: {0}", "Swept: {0}"),
            ("stage.prepare", "Xếp đội hình", "Set formation"),
            ("stage.no_battle", "Màn này chưa có trận cờ.", "This stage has no battle yet."),
        };

        // Lệnh: `unity run . -- -executeMethod BunDauPeo.EditorTools.ChessDataSetup.Run` (Editor đóng).
        public static void Run()
        {
            Ensure();
            ProjectSetup.WireBootScene();
        }

        public static void Ensure()
        {
            ProjectSetup.GetOrCreateAsset<ChessConfig>(ProjectSetup.ChessConfigPath, null);
            var animations = EnsureAnimations();
            foreach (var row in SkillTable)
            {
                var skill = ProjectSetup.GetOrCreateAsset<ChessSkillDefinition>(SkillPath(row.Id), asset => ProjectSetup.Apply(asset, so =>
                {
                    WriteSkill(so, row.Id, row.Cooldown, row.Target, row.Range, row.Cells, row.Area, row.Effects);
                    var clip = AssetDatabase.LoadAssetAtPath<FrameClip>(FxClipPath(row.Fx));
                    so.FindProperty("_effect").objectReferenceValue = clip;
                    // Biểu tượng tạm: khung thứ ba của hiệu ứng, lúc hình rõ nhất.
                    so.FindProperty("_icon").objectReferenceValue = clip != null && clip.Frames.Count > 2 ? clip.Frames[2] : null;
                }));
                FillPace(skill, ("_castSeconds", row.Cast), ("_stripSeconds", row.Strip));
                ProjectSetup.AddTextRow("Names", $"ChessSkill_{row.Id}.name", row.Vi, row.En);
                ProjectSetup.AddTextRow("Names", $"ChessSkill_{row.Id}.desc", row.DescVi, row.DescEn);
            }

            foreach (var (key, vi, en) in UiRows) ProjectSetup.AddTextRow("UI", key, vi, en);
            Rename("UI", "chess.no_status", "Không có hiệu ứng", "No effects", "Không có trạng thái", "No status");
            Rename("UI", "chess.no_target", "Chưa có mục tiêu trong tầm", "No target in range", "Chưa có mục tiêu", "No target");
            EnsureEffectIcons();
            EnsureSounds();
            foreach (var row in CharacterTable) EnsureCharacter(row, animations);
            ExtendStarters();
            foreach (var row in StageTable) EnsureStage(row);
            AssetDatabase.SaveAssets();
        }

        // Icon hiệu ứng (tools/gen_battle_icons.py) vào bảng màu; ô đã có hình là user chọn thì giữ.
        internal static void EnsureEffectIcons()
        {
            var palette = AssetDatabase.LoadAssetAtPath<UiPalette>(ProjectSetup.UiPalettePath);
            if (palette == null) return;
            var added = false;
            foreach (var style in palette.Chess.Effects)
            {
                if (style.Icon != null) continue;
                style.Icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath(IconName(style)));
                added |= style.Icon != null;
            }

            if (added) EditorUtility.SetDirty(palette);
        }

        // Tiếng tạm (tools/gen_battle_sfx.py) vào ô Sound của chiêu và vào các cue trận cờ của bảng âm; ô đã có clip là user chọn thì giữ.
        internal static void EnsureSounds()
        {
            foreach (var row in SkillTable)
            {
                var skill = LoadSkill(row.Id);
                if (skill == null || skill.Sound != null) continue;
                var clip = LoadSound(string.Concat(row.Id.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1))));
                if (clip != null) ProjectSetup.Apply(skill, so => so.FindProperty("_sound").objectReferenceValue = clip);
            }

            var bank = AudioBuilder.EnsureBank();
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                var slot = bank.Find(cue);
                if (!cue.ToString().StartsWith("Chess") || slot == null || slot.Clips.Length > 0) continue;
                var clip = LoadSound(cue.ToString());
                if (clip == null) continue;
                slot.Clips = new[] { clip };
                EditorUtility.SetDirty(bank);
            }

            AssetDatabase.SaveAssets();
        }

        internal static string SoundPath(string name) => $"{AudioFolderImporter.SfxFolder}/Battle/Sfx_{name}_PH.wav";

        private static AudioClip LoadSound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath(name));

        internal static string IconPath(string name) => $"{BattleArtImporter.Folder}/Icon/Ico_{name}_PH_128x128.png";

        private static string IconName(ChessEffectStyle style) => style.Kind switch
        {
            ChessEffectKind.AttackPercent => "AttackUp",
            ChessEffectKind.TakenPercent => style.Harmful ? "Curse" : "GuardUp",
            ChessEffectKind.CritBonus => "CritUp",
            ChessEffectKind.ReduceCooldown => "Cooldown",
            ChessEffectKind.MoveAs => "Move",
            ChessEffectKind.ExtraMoveOnKill => "ExtraMove",
            _ => style.Kind.ToString(),
        };

        private static void EnsureCharacter((string Id, ChessClass Class, int Hp, int Attack, int Crit, float WindUp, float Lunge, string Skills, string OldVi, string OldEn, string Vi, string En) row,
            CharacterAnimationSet animations)
        {
            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(CharacterPath(row.Id));
            if (character == null) return;
            if (character.ChessClass == ChessClass.None)
            {
                ProjectSetup.Apply(character, so =>
                {
                    WriteStats(so, row.Class, row.Hp, row.Attack, row.Crit);
                    var skills = row.Skills.Split(' ').Select(LoadSkill).ToArray();
                    ProjectSetup.SetObjects(so.FindProperty("_chessSkills"), skills.Take(3).ToArray());
                    so.FindProperty("_chessUltimate").objectReferenceValue = skills[3];
                    so.FindProperty("_animations").objectReferenceValue = animations;
                    if (row.Class != ChessClass.Pawn) return;
                    var promotion = so.FindProperty("_chessPromotion");
                    promotion.FindPropertyRelative("Class").intValue = (int)ChessClass.Queen;
                    promotion.FindPropertyRelative("HpPercent").intValue = 150;
                    promotion.FindPropertyRelative("AttackPercent").intValue = 150;
                    promotion.FindPropertyRelative("HealPercent").intValue = 50;
                    promotion.FindPropertyRelative("Ultimate").objectReferenceValue = LoadSkill("crowned_wrath");
                });
                EditorUtility.SetDirty(character);
            }

            FillPace(character, ("_attackWindUp", row.WindUp), ("_attackLunge", row.Lunge));
            var fragment = "item.item_frag_" + row.Id.Substring("char_".Length);
            Rename("Names", $"{row.Id}.name", row.OldVi, row.OldEn, row.Vi, row.En);
            Rename("UI", $"{fragment}.name", $"Mảnh {row.OldVi}", $"{row.OldEn} Fragment", $"Mảnh {row.Vi}", $"{row.En} Fragment");
            Rename("UI", $"{fragment}.desc", $"Dùng để nâng sao {row.OldVi}.", $"Used to raise {row.OldEn}'s stars.",
                $"Dùng để nâng sao {row.Vi}.", $"Used to raise {row.En}'s stars.");
        }

        // Chỉ điền ô đang là 0: số user đã chỉnh không bao giờ bị đè.
        private static void FillPace(Object asset, params (string Field, float Seconds)[] rows)
        {
            var so = new SerializedObject(asset);
            foreach (var (field, seconds) in rows)
            {
                var slot = so.FindProperty(field);
                if (slot.floatValue <= 0f) slot.floatValue = seconds;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
        }

        private static ChessSkillDefinition LoadSkill(string id) => AssetDatabase.LoadAssetAtPath<ChessSkillDefinition>(SkillPath(id));

        // Chỉ thay khi chữ vẫn là mặc định cũ; chữ user đã sửa thì giữ.
        private static void Rename(string tableName, string key, string oldVi, string oldEn, string vi, string en)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            foreach (var (code, from, to) in new[] { ("vi", oldVi, vi), ("en", oldEn, en) })
            {
                var table = (StringTable)collection.GetTable(code);
                var entry = table.GetEntry(key);
                if (entry == null || entry.Value != from) continue;
                entry.Value = to;
                EditorUtility.SetDirty(table);
            }
        }

        // Người mới cần Vua mới lập được đội (spec 7). Danh sách khác mặc định cũ là user đã chọn lại: giữ nguyên.
        private static void ExtendStarters()
        {
            var config = AssetDatabase.LoadAssetAtPath<NewGameConfig>(ProjectSetup.NewGameConfigPath);
            if (config == null) return;
            ProjectSetup.Apply(config, so =>
            {
                var list = so.FindProperty("_starterCharacters");
                var ids = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Select(c => c != null ? c.name : "").ToArray();
                if (!ids.SequenceEqual(new[] { "char_nem_chua", "char_cha_com", "char_dau_phu" })) return;
                ProjectSetup.SetObjects(list, ids.Concat(new[] { "char_long_doi", "char_mam_tom" })
                    .Select(id => (Object)AssetDatabase.LoadAssetAtPath<CharacterDefinition>(CharacterPath(id))).ToArray());
            });
            EditorUtility.SetDirty(config);
        }

        // Số khởi đầu của quân địch (spec 7, SỐ TẠM, user sửa ở Inspector: Stage → Chess Enemies → Hp, Attack, Crit Percent). Chỉ để điền một lần.
        // Bot đo: Vua địch mất 3,5 đòn (1-1) tới 8 đòn (1-10) của đội khởi đầu đúng cấp, một đòn ≈ 26 × (1 + 2% mỗi cấp); Tốt 1,2 → 1,9 đòn;
        // quân khác theo tỉ lệ máu gốc so với Vua; Tấn công = số gốc × (1 → 2 dần theo màn); Chí mạng = số gốc.
        internal static (int Hp, int Attack, int Crit) StartingStats(int stageNo, int level, CharacterDefinition c)
        {
            var t = (stageNo - 1) / 9.0;
            var blow = 26 * (1 + 0.02 * (level - 1));
            int Round5(double v) => (int)(Math.Round(v / 5) * 5);
            var kingHp = Round5((3.5 + 4.5 * t) * blow);
            var hp = c.ChessClass == ChessClass.King ? kingHp
                : c.ChessClass == ChessClass.Pawn ? Round5((1.2 + 0.7 * t) * blow)
                : Round5(kingHp * c.ChessHp / 300.0);
            return (Math.Max(hp, 5), (int)Math.Round(c.ChessAttack * (1 + t)), c.ChessCrit);
        }

        private static int StageNo(string id) => int.Parse(id.Substring(id.LastIndexOf('_') + 1));

        private static void EnsureStage((string Id, string Enemies, ChessAiLevel Ai, int Level) row)
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>($"{StagesFolder}/{row.Id}.asset");
            if (stage == null) return;
            if (stage.Enemies.Count > 0)
            {
                FillEnemyStats(stage, row);
                return;
            }
            var pawns = 0;
            var enemies = row.Enemies.Select(letter =>
            {
                var chessClass = (ChessClass)".KQRBNP".IndexOf(letter);
                var (column, line) = chessClass switch
                {
                    ChessClass.King => (3, 5),
                    ChessClass.Queen => (2, 5),
                    ChessClass.Rook => (0, 5),
                    ChessClass.Bishop => (4, 5),
                    ChessClass.Knight => (1, 5),
                    _ => (pawns++ == 0 ? 2 : 4, 4),
                };
                var id = CharacterTable.Single(c => c.Class == chessClass).Id;
                return (AssetDatabase.LoadAssetAtPath<CharacterDefinition>(CharacterPath(id)), column, line);
            }).ToArray();
            ProjectSetup.Apply(stage, so => WriteStage(so, row.Level, row.Ai, enemies, c => StartingStats(StageNo(row.Id), row.Level, c)));
            EditorUtility.SetDirty(stage);
        }

        // Màn đã có quân địch từ trước khi có Hp: chỉ điền quân chưa có số (Hp = 0, Validate không cho Hp < 1). Số đã gõ không bao giờ bị đè.
        private static void FillEnemyStats(StageDefinition stage, (string Id, string Enemies, ChessAiLevel Ai, int Level) row)
        {
            ProjectSetup.Apply(stage, so =>
            {
                var list = so.FindProperty("_chessEnemies");
                for (var i = 0; i < list.arraySize; i++)
                {
                    var e = list.GetArrayElementAtIndex(i);
                    var character = e.FindPropertyRelative("Character").objectReferenceValue as CharacterDefinition;
                    if (character == null || e.FindPropertyRelative("Hp").intValue > 0) continue;
                    var (hp, attack, crit) = StartingStats(StageNo(row.Id), row.Level, character);
                    e.FindPropertyRelative("Hp").intValue = hp;
                    e.FindPropertyRelative("Attack").intValue = attack;
                    e.FindPropertyRelative("CritPercent").intValue = crit;
                }
            });
            EditorUtility.SetDirty(stage);
        }

        // ---- Hoạt ảnh ----

        // Mỗi nhóm ảnh cùng tên trong Art/new/Battle thành một FrameClip; ảnh thay bằng tay trong clip thì giữ.
        private static CharacterAnimationSet EnsureAnimations()
        {
            foreach (var path in Files("Fx").Select(ClipName).Distinct()) Clip("Fx", path, 12f, false);
            var cat = Files("Cat").Select(ClipName).Distinct()
                .ToDictionary(name => name, name => Clip("Cat", name, 8f, name is "Idle" or "Walk"));
            return ProjectSetup.GetOrCreateAsset<CharacterAnimationSet>(ClipPath("CatAnimations_PH"), asset => ProjectSetup.Apply(asset, so =>
            {
                foreach (var pair in cat) so.FindProperty("_" + pair.Key.ToLowerInvariant()).objectReferenceValue = pair.Value;
            }));
        }

        private static string[] Files(string kind) =>
            Directory.GetFiles($"{BattleArtImporter.Folder}/{kind}", $"{kind}_*.png").Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToArray();

        // "Cat_Idle_01_PH_512x512.png" → "Idle".
        private static string ClipName(string file) => Path.GetFileName(file).Split('_')[1];

        private static FrameClip Clip(string kind, string name, float framesPerSecond, bool loop) =>
            ProjectSetup.GetOrCreateAsset<FrameClip>(ClipPath($"{kind}{name}_PH"), asset => ProjectSetup.Apply(asset, so =>
            {
                var frames = Files(kind).Where(f => ClipName(f) == name).Select(f => (Object)AssetDatabase.LoadAssetAtPath<Sprite>(f)).ToArray();
                ProjectSetup.SetObjects(so.FindProperty("_frames"), frames);
                so.FindProperty("_framesPerSecond").floatValue = framesPerSecond;
                so.FindProperty("_loop").boolValue = loop;
            }));

        // ---- Ghi field (test dùng chung) ----

        internal static void WriteSkill(SerializedObject so, string id, int cooldown, ChessTarget target, ChessRange range, int cells, ChessArea area, ChessSkillEffect[] effects)
        {
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_cooldown").intValue = cooldown;
            so.FindProperty("_target").intValue = (int)target;
            so.FindProperty("_range").intValue = (int)range;
            so.FindProperty("_rangeCells").intValue = cells;
            so.FindProperty("_area").intValue = (int)area;
            var list = so.FindProperty("_effects");
            list.arraySize = effects.Length;
            for (var i = 0; i < effects.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Kind").intValue = (int)effects[i].Kind;
                e.FindPropertyRelative("Value").intValue = effects[i].Value;
                e.FindPropertyRelative("Turns").intValue = effects[i].Turns;
                e.FindPropertyRelative("OnAllies").boolValue = effects[i].OnAllies;
                e.FindPropertyRelative("MoveClass").intValue = (int)effects[i].MoveClass;
                e.FindPropertyRelative("MoveLimit").intValue = effects[i].MoveLimit;
                e.FindPropertyRelative("IgnoreBlockers").boolValue = effects[i].IgnoreBlockers;
            }
        }

        internal static void WriteStats(SerializedObject so, ChessClass chessClass, int hp, int attack, int crit)
        {
            so.FindProperty("_chessClass").intValue = (int)chessClass;
            so.FindProperty("_chessHp").intValue = hp;
            so.FindProperty("_chessAttack").intValue = attack;
            so.FindProperty("_chessCrit").intValue = crit;
        }

        // Không đưa số thì địch lấy số gốc của nhân vật (test dùng).
        internal static void WriteStage(SerializedObject so, int level, ChessAiLevel ai, (CharacterDefinition Character, int Column, int Row)[] enemies) =>
            WriteStage(so, level, ai, enemies, c => (Math.Max(c.ChessHp, 1), c.ChessAttack, c.ChessCrit));

        internal static void WriteStage(SerializedObject so, int level, ChessAiLevel ai, (CharacterDefinition Character, int Column, int Row)[] enemies,
            Func<CharacterDefinition, (int Hp, int Attack, int Crit)> stats)
        {
            so.FindProperty("_recommendedLevel").intValue = level;
            so.FindProperty("_aiLevel").intValue = (int)ai;
            var list = so.FindProperty("_chessEnemies");
            list.arraySize = enemies.Length;
            for (var i = 0; i < enemies.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Character").objectReferenceValue = enemies[i].Character;
                e.FindPropertyRelative("Level").intValue = level;
                e.FindPropertyRelative("Column").intValue = enemies[i].Column;
                e.FindPropertyRelative("Row").intValue = enemies[i].Row;
                var (hp, attack, crit) = stats(enemies[i].Character);
                e.FindPropertyRelative("Hp").intValue = hp;
                e.FindPropertyRelative("Attack").intValue = attack;
                e.FindPropertyRelative("CritPercent").intValue = crit;
            }
        }

        private static ChessSkillEffect Ally(ChessEffectKind kind, int value, int turns = 0) => new() { Kind = kind, Value = value, Turns = turns, OnAllies = true };
        private static ChessSkillEffect Foe(ChessEffectKind kind, int value, int turns = 0) => new() { Kind = kind, Value = value, Turns = turns };
        private static ChessSkillEffect MoveAs(ChessClass c, int limit, bool jump = false) =>
            new() { Kind = ChessEffectKind.MoveAs, MoveClass = c, MoveLimit = limit, IgnoreBlockers = jump };
    }
}

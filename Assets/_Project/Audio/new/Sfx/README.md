# Audio/Sfx: tiếng động

Thả `.ogg`/`.wav` tiếng động vào đây; Unity tự đặt Import Settings (mono, giải nén khi nạp, Vorbis). Sau đó kéo clip vào `SoundBank_PH`. Chi tiết: docs/guides/asset-setup-manual.md.

## Battle/: tiếng trận cờ

33 file `Sfx_<Tên>_PH.wav` (mono, 44,1 kHz, tối đa 1 giây): 25 tiếng chiêu (`Sfx_<IdChiêu>_PH`, ví dụ `Sfx_BladeStorm_PH`) và 8 tiếng chung (`ChessStep`, `ChessSwing`, `ChessHit`, `ChessCrit`, `ChessDown`, `ChessPromote`, `ChessWin`, `ChessLose`).

**Quyền dùng:** tự tạo bằng script `tools/gen_battle_sfx.py` (`python tools/gen_battle_sfx.py Assets/_Project/Audio/new/Sfx/Battle`), không lấy từ nguồn ngoài, dùng tự do. Thay bằng tiếng thật: thả file cùng tên đè lên, hoặc kéo clip khác vào ô **Sound** của chiêu (`ChessSkill_<Id>.asset`) hay vào cue `Chess*` của `SoundBank_PH`. `ChessDataSetup.EnsureSounds` chỉ điền ô còn trống, không ghi đè clip đã chọn.

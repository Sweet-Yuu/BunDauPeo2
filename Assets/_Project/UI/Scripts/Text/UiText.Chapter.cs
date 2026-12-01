namespace BunDauPeo.UI
{
    public static partial class UiText
    {
        private static readonly (string Key, string Vi, string En)[] Chapter =
        {
            // Bản đồ nhiều chapter (spec Nhiều chương mục 6). Tên chapter nằm trong asset, không ở đây.
            ("chapter.label", "Chương {0} · Chapter {1}", "Part {0} · Chapter {1}"),
            ("chapter.locked_title", "???", "???"),
            ("chapter.locked_hint", "Clear chapter {0} để mở", "Clear chapter {0} to unlock"),
            ("chapter.progress", "{0}/{1} màn", "{0}/{1} stages"),
            ("chapter.story_only", "Truyện", "Story"),
            ("chapter.boss", "BOSS", "BOSS"),
        };
    }
}

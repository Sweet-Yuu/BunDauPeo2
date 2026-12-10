namespace BunDauPeo.Restaurant
{
    // Chín mục chất lượng (spec redesign 4.2). Giá trị số được ghim vì FurnitureDefinition lưu enum dạng số: chỉ thêm ở cuối.
    public enum QualityCategory
    {
        Attendance = 0,
        FastService = 1,
        Hygiene = 2,
        Safety = 3,
        Waiting = 4,
        Drinks = 5,
        Entertainment = 6,
        BadWeather = 7,
        Decor = 8,
    }
}

using BunDauPeo.Rules;

namespace BunDauPeo.Tests
{
    // Như GameData xuất thật (spec Item 5.1) và Roster.FragmentItemOf: mỗi nhân vật một Item mảnh "item_frag_<id bỏ char_>".
    internal static class FragmentItems
    {
        public static string Id(string characterId) => "item_frag_" + (characterId.StartsWith("char_") ? characterId.Substring("char_".Length) : characterId);

        public static GameData With(GameData data)
        {
            foreach (var c in data.Characters)
                if (!data.Items.Exists(i => i.Group == (int)ItemGroup.Fragment && i.CharacterId == c.Id))
                    data.Items.Add(new ItemData { Id = Id(c.Id), Group = (int)ItemGroup.Fragment, CharacterId = c.Id });
            return data;
        }
    }
}

using UnityEditor;

namespace BunDauPeo.EditorTools
{
    // Dọn một lần: tự xoá chính nó (và .meta) qua AssetDatabase.
    public static class OldRestaurantArchiver
    {
        public static void Archive() => AssetDatabase.DeleteAsset("Assets/_Project/Editor/OldRestaurantArchiver.cs");
    }
}

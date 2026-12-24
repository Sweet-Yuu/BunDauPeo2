using BunDauPeo.Characters;
using UnityEditor;

namespace BunDauPeo.EditorTools
{
    // Inspector thường, thêm lời nhắc khi số trận cờ nằm ngoài khoảng chuẩn của class. Chỉ nhắc, không chặn lưu (spec Trận cờ 3.1).
    [CustomEditor(typeof(CharacterDefinition))]
    public class CharacterDefinitionEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var config = AssetDatabase.LoadAssetAtPath<ChessConfig>(ProjectSetup.ChessConfigPath);
            if (config == null) return;
            foreach (var warning in config.RangeWarnings((CharacterDefinition)target)) EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }
    }
}

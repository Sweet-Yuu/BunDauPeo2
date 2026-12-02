using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Một lần: cất Room và Garden của quán cũ thành prefab trong _Old/ (chỉ phần hình) trước khi dựng lại scene. Chạy qua `unity run`.
    public static class OldRestaurantArchiver
    {
        private const string Folder = "Assets/_Project/Restaurant/Prefabs/_Old";

        public static void Archive()
        {
            Directory.CreateDirectory(Folder);
            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            Save(scene, "Room", "RoomOld", "Templates", "Actors", "IncidentBubble");
            Save(scene, "Garden", "GardenOld");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OldRestaurantArchiver OK");
        }

        private static void Save(UnityEngine.SceneManagement.Scene scene, string name, string prefabName, params string[] strip)
        {
            Transform found = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) found = t;
            if (found == null) throw new System.InvalidOperationException($"{name} not found in {scene.path}");

            var copy = Object.Instantiate(found.gameObject);
            copy.name = prefabName;
            foreach (var child in strip)
            {
                var part = copy.transform.Find(child);
                if (part != null) Object.DestroyImmediate(part.gameObject);
            }

            PrefabUtility.SaveAsPrefabAsset(copy, $"{Folder}/{prefabName}.prefab");
            Object.DestroyImmediate(copy);
        }
    }
}

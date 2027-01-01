using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--room 2 had a single torch in the bottom-left corner: the right half of the room had no breather.
    //--this copies it to the bottom-right corner (same look, same light; RoomSanity makes it solid and fire at runtime)
    public static class RoomTwoSecondTorch
    {
        private static readonly Vector2 SPOT = new Vector2(29.2f, 59.1f);   //--mirror of Torch_1 (10.8, 59.1)

        [MenuItem("Repercusión/23. Segunda antorcha (sala 2)", priority = 42)]
        public static void Add()
        {
            if (GameObject.Find("Room2_Insecurity") == null) EditorSceneManager.OpenScene("Assets/Repercusion/Scenes/Demo.unity");
            GameObject room = GameObject.Find("Room2_Insecurity");
            Transform first = room != null ? room.transform.Find("Torch_1") : null;
            if (first == null) { Debug.LogError("Repercusión: no encontré Room2_Insecurity/Torch_1"); return; }
            if (room.transform.Find("Torch_2") != null) { Debug.Log("Repercusión: la sala 2 ya tiene Torch_2"); return; }

            GameObject copy = Object.Instantiate(first.gameObject, first.parent);
            copy.name = "Torch_2";
            copy.transform.position = new Vector3(SPOT.x, SPOT.y, first.position.z);
            copy.transform.SetSiblingIndex(first.GetSiblingIndex() + 1);
            Undo.RegisterCreatedObjectUndo(copy, "Segunda antorcha");

            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: segunda antorcha en la sala 2");
        }
    }
}

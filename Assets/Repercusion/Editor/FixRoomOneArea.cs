using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--room 1: its trigger only covered the lower part of the floor. When Eco walked up, the game thought
    //--she had left the room: echoes faded without doing anything and sanity stopped draining.
    //--this makes the trigger cover the whole floor (y 36 to 48)
    public static class FixRoomOneArea
    {
        [MenuItem("Repercusión/18. Ajustar área de la sala 1", priority = 37)]
        public static void Fix()
        {
            GameObject room = GameObject.Find("Room1_FirstEcho");
            BoxCollider2D box = room != null ? room.GetComponent<BoxCollider2D>() : null;
            if (box == null) { Debug.LogError("Repercusión: no encontré Room1_FirstEcho"); return; }
            Undo.RecordObject(box, "Ajustar área sala 1");
            const float bottom = 36f, top = 48f;
            float centerY = (bottom + top) / 2f - room.transform.position.y;
            box.offset = new Vector2(box.offset.x, centerY);
            box.size = new Vector2(box.size.x, top - bottom);
            EditorUtility.SetDirty(box);
            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: área de la sala 1 ajustada");
        }
    }
}

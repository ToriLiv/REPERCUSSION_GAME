using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--room 2: the wall column left of the exit gate copies the column on the right (mirror), so both sides match
    public static class FixRoomTwoWall
    {
        [MenuItem("Repercusión/17. Igualar pared de la reja (sala 2)", priority = 36)]
        public static void Fix()
        {
            Tilemap art = null;
            foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
                if (t.name == "Walls_Art") art = t;
            if (art == null) { Debug.LogError("Repercusión: no encontré Walls_Art"); return; }

            Undo.RecordObject(art, "Igualar pared sala 2");
            //--bottom and middle rows (y 69 and 70): left column x 24 takes the tile of the right column x 28
            for (int y = 69; y <= 70; y++)
            {
                Vector3Int right = new Vector3Int(28, y, 0), left = new Vector3Int(24, y, 0);
                art.SetTile(left, art.GetTile(right));
                art.SetTransformMatrix(left, art.GetTransformMatrix(right));
            }
            EditorUtility.SetDirty(art);
            EditorSceneManager.MarkSceneDirty(art.gameObject.scene);
            EditorSceneManager.SaveScene(art.gameObject.scene);
            Debug.Log("Repercusión: pared de la reja de la sala 2 igualada");
        }
    }
}

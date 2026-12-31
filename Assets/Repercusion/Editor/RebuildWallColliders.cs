using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--rebuilds the wall collision shape from the tiles. When tiles are changed by a script (like menu 15),
    //--the combined collider can keep the OLD shape saved: in room 4 the old end wall stayed as an invisible wall
    public static class RebuildWallColliders
    {
        [MenuItem("Repercusión/19. Regenerar choques de las paredes", priority = 38)]
        public static void Rebuild()
        {
            //--1) turn each tile collider off and on so it reads the tiles again
            foreach (TilemapCollider2D tc in Object.FindObjectsByType<TilemapCollider2D>())
            {
                tc.enabled = false;
                tc.enabled = true;
                tc.ProcessTilemapChanges();
            }
            //--2) one editor frame later the combined shape is rebuilt and the scene saved
            EditorApplication.delayCall += () =>
            {
                foreach (CompositeCollider2D composite in Object.FindObjectsByType<CompositeCollider2D>())
                {
                    composite.GenerateGeometry();
                    EditorUtility.SetDirty(composite);
                }
                UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Repercusión: choques de las paredes regenerados");
            };
        }
    }
}

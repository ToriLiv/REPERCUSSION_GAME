using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion
{
    //--safety net: when a scene loads, the wall collision is rebuilt from the tiles,
    //--so a stale saved shape can never leave an invisible wall in the game
    public static class WallColliderRefresh
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            Refresh();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Refresh();
        }

        private static void Refresh()
        {
            foreach (TilemapCollider2D tc in Object.FindObjectsByType<TilemapCollider2D>())
            {
                tc.ProcessTilemapChanges();
                CompositeCollider2D composite = tc.GetComponent<CompositeCollider2D>();
                if (composite != null) composite.GenerateGeometry();
            }
        }
    }
}

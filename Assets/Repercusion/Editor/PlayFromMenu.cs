using UnityEditor;
using UnityEditor.SceneManagement;

namespace Repercusion.Tools
{
    //--makes Unity Play always start in the Menu
    [InitializeOnLoad]
    public static class PlayFromMenu
    {
        private const string KEY = "Repercusion.EmpezarDesdeMenu";
        private const string OPTION = "Repercusión/Play empieza en el Menú principal";

        static PlayFromMenu()
        {
            EditorApplication.delayCall += Apply;
        }

        private static bool Active
        {
            get { return EditorPrefs.GetBool(KEY, true); }
            set { EditorPrefs.SetBool(KEY, value); }
        }

        [MenuItem(OPTION, priority = 60)]
        private static void Toggle()
        {
            Active = !Active;
            Apply();
        }

        [MenuItem(OPTION, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(OPTION, Active);
            return true;
        }

        private static void Apply()
        {
            SceneAsset menu = null;
            if (Active)
            {
                foreach (string id in AssetDatabase.FindAssets("MenuPrincipal t:Scene"))
                {
                    string route = AssetDatabase.GUIDToAssetPath(id);
                    if (route.EndsWith("/MenuPrincipal.unity"))
                    {
                        menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(route);
                        break;
                    }
                }
            }
            EditorSceneManager.playModeStartScene = menu;
        }
    }
}

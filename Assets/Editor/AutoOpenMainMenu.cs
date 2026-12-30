using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayRunner.EditorTools
{
    /// <summary>
    /// Ensures the project opens on Assets/Scenes/MainMenu.unity instead of a blank Untitled scene.
    /// Does not interfere when the user is already editing MainMenu, GameScene, or any saved scene.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenMainMenu
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string SessionKey = "SubwayRunner_AutoOpenedMainMenu";

        static AutoOpenMainMenu()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += OpenIfUntitled;
        }

        private static void OpenIfUntitled()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SessionKey, false)) return;

            Scene active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path))
            {
                SessionState.SetBool(SessionKey, true);
                return;
            }

            // Only replace the blank default Untitled scene (Main Camera + Directional Light)
            if (active.rootCount <= 2 && AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath) != null)
            {
                bool isDefaultBlank = true;
                foreach (GameObject go in active.GetRootGameObjects())
                {
                    if (go.name != "Main Camera" && go.name != "Directional Light")
                    {
                        isDefaultBlank = false;
                        break;
                    }
                }

                if (isDefaultBlank)
                {
                    SessionState.SetBool(SessionKey, true);
                    EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
                }
            }
        }
    }
}

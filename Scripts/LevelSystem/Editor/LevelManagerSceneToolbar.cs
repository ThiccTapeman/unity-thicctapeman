using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.LevelSystem.Editor
{
    [InitializeOnLoad]
    public static class LevelManagerSceneToolbar
    {
        // ------------------------------------ //
        // Toolbar Layout                       //
        // ------------------------------------ //
        #region Toolbar Layout

        private const float ToolbarWidth = 220f;
        private const float ToolbarHeight = 72f;

        #endregion

        // ------------------------------------ //
        // Scene View Registration              //
        // ------------------------------------ //
        #region Scene View Registration

        static LevelManagerSceneToolbar()
        {
            SceneView.duringSceneGui += OnSceneGUI;
        }

        #endregion

        // ------------------------------------ //
        // Toolbar Drawing                      //
        // ------------------------------------ //
        #region Toolbar Drawing

        private static void OnSceneGUI(SceneView sceneView)
        {
            Handles.BeginGUI();
            Rect area = new Rect(10f, 10f, ToolbarWidth, ToolbarHeight);
            GUILayout.BeginArea(area, "Level Manager", GUI.skin.window);

            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rebuild Level From List"))
                {
                    LevelManager manager = LevelManager.GetInstance();
                    if (manager != null)
                    {
                        manager.BuildLevel();
                        EditorUtility.SetDirty(manager);
                    }
                }
            }

            if (GUILayout.Button("Open Section Editor"))
            {
                LevelSectionEditorWindow.ShowWindow();
            }

            GUILayout.EndArea();
            Handles.EndGUI();
        }

        #endregion

    }
}

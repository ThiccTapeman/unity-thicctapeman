using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.LevelSystem.Editor
{
    [CustomEditor(typeof(LevelManager))]
    public class LevelManagerEditor : UnityEditor.Editor
    {
        // ------------------------------------ //
        // Level Manager Inspector              //
        // ------------------------------------ //
        #region Level Manager Inspector

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            LevelManager system = (LevelManager)target;
            using (new EditorGUILayout.VerticalScope("box"))
            {
                if (GUILayout.Button("Build Level From List"))
                {
                    Undo.RecordObject(system, "Build Level");
                    system.BuildLevel();
                    EditorUtility.SetDirty(system);
                }

                if (GUILayout.Button("Collect Sections From Children"))
                {
                    Undo.RecordObject(system, "Collect Level Sections");
                    system.CollectSections();
                    EditorUtility.SetDirty(system);
                }
            }
        }

        #endregion

    }
}

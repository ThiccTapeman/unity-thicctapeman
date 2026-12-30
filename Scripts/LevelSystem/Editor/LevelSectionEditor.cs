using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.LevelSystem.Editor
{
    [CustomEditor(typeof(LevelSection))]
    public class LevelSectionEditor : UnityEditor.Editor
    {
        // ------------------------------------ //
        // Section Inspector                    //
        // ------------------------------------ //
        #region Section Inspector

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            LevelSection section = (LevelSection)target;
            using (new EditorGUILayout.VerticalScope("box"))
            {
                if (GUILayout.Button("Bake From Scene"))
                {
                    Undo.RecordObject(section, "Bake Level Section");
                    if (section.sectionData != null)
                    {
                        Undo.RecordObject(section.sectionData, "Bake Level Section Data");
                    }

                    section.BakeToData();
                    EditorUtility.SetDirty(section);
                    if (section.sectionData != null)
                    {
                        EditorUtility.SetDirty(section.sectionData);
                    }
                }

                if (GUILayout.Button("Apply To Scene"))
                {
                    Undo.RecordObject(section, "Apply Level Section");
                    section.ApplyFromData(true);
                    EditorUtility.SetDirty(section);
                }
            }
        }

        #endregion

        private void OnSceneGUI()
        {
            LevelSection section = (LevelSection)target;
            float width = serializedObject.FindProperty("connectionGizmoWidth").floatValue;
            if (width <= 0f) return;

            GUIStyle labelStyle = new GUIStyle(EditorStyles.boldLabel);
            labelStyle.normal.textColor = Color.green;
            Handles.Label(section.transform.TransformPoint(new Vector3(-width * 0.5f, section.StartLocalY, 0f)),
                $"Start Y: {section.StartLocalY:0.##}", labelStyle);
            labelStyle.normal.textColor = Color.red;
            Handles.Label(section.transform.TransformPoint(new Vector3(width * 0.5f, section.EndLocalY, 0f)),
                $"End Y: {section.EndLocalY:0.##}", labelStyle);
        }

    }
}

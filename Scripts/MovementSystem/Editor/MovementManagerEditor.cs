#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.Movement
{
    [CustomEditor(typeof(MovementManager))]
    public class MovementManagerEditor : Editor
    {
        // ------------------------------------ //
        // Inspector State                      //
        // ------------------------------------ //
        #region Inspector State

        private SerializedProperty rbProp;
        private SerializedProperty rb3dProp;
        private SerializedProperty abilitiesProp;
        private SerializedProperty inputManagerProp;

        private readonly List<bool> abilityFoldouts = new List<bool>();
        private readonly Dictionary<Object, Editor> cachedEditors = new Dictionary<Object, Editor>();

        #endregion

        // ------------------------------------ //
        // Initialization And Cleanup           //
        // ------------------------------------ //
        #region Initialization And Cleanup

        private void OnEnable()
        {
            rbProp = serializedObject.FindProperty("rb");
            rb3dProp = serializedObject.FindProperty("rb3d");
            abilitiesProp = serializedObject.FindProperty("abilities");
            inputManagerProp = serializedObject.FindProperty("inputManager");
        }

        private void OnDisable()
        {
            foreach (var kvp in cachedEditors)
            {
                if (kvp.Value != null)
                {
                    DestroyImmediate(kvp.Value);
                }
            }
            cachedEditors.Clear();
        }

        #endregion

        // ------------------------------------ //
        // Inspector Drawing                    //
        // ------------------------------------ //
        #region Inspector Drawing

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(rbProp);
            EditorGUILayout.PropertyField(rb3dProp);
            EditorGUILayout.PropertyField(inputManagerProp);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("animator"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("horizontalSpeedFloat"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("groundedBool"));

            DrawAbilitiesList();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawAbilitiesList()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Abilities", EditorStyles.boldLabel);

            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(abilitiesProp.FindPropertyRelative("Array.size"), new GUIContent("Size"));
            EnsureFoldoutSize();

            for (int i = 0; i < abilitiesProp.arraySize; i++)
            {
                SerializedProperty element = abilitiesProp.GetArrayElementAtIndex(i);
                Object ability = element.objectReferenceValue;
                string label = ability != null ? $"{ability.name} ({ability.GetType().Name})" : $"Element {i}";

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                abilityFoldouts[i] = EditorGUILayout.Foldout(abilityFoldouts[i], label, true);
                EditorGUILayout.PropertyField(element, GUIContent.none);
                EditorGUILayout.EndHorizontal();

                if (abilityFoldouts[i] && ability != null)
                {
                    EditorGUI.indentLevel++;
                    DrawAbilityInspector(ability);
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUI.indentLevel--;
        }

        #endregion

        // ------------------------------------ //
        // Foldout And Editor Cache             //
        // ------------------------------------ //
        #region Foldout And Editor Cache

        private void EnsureFoldoutSize()
        {
            int size = abilitiesProp.arraySize;
            while (abilityFoldouts.Count < size) abilityFoldouts.Add(false);
            while (abilityFoldouts.Count > size) abilityFoldouts.RemoveAt(abilityFoldouts.Count - 1);
        }

        private void DrawAbilityInspector(Object ability)
        {
            Editor editor = GetCachedEditor(ability);
            if (editor == null) return;
            editor.OnInspectorGUI();
        }

        private Editor GetCachedEditor(Object target)
        {
            if (target == null) return null;
            if (!cachedEditors.TryGetValue(target, out Editor editor) || editor == null)
            {
                Editor.CreateCachedEditor(target, null, ref editor);
                cachedEditors[target] = editor;
            }
            return editor;
        }

        #endregion

    }
}
#endif

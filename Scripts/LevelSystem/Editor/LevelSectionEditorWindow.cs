using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThiccTapeman.LevelSystem.Editor
{
    public class LevelSectionEditorWindow : EditorWindow
    {
        // ------------------------------------ //
        // Window State                         //
        // ------------------------------------ //
        #region Window State

        private const string PreviewRootName = "LevelSectionPreview";

        private LevelManager manager;
        private LevelSectionSO sectionData;
        private int sectionIndex;
        private LevelSectionSO prevSection;
        private LevelSectionSO nextSection;
        private Vector2 buildDirection = Vector2.right;
        private float sectionSpacing = 0f;
        private bool isolateSection;

        #endregion

        // ------------------------------------ //
        // Window Setup And Selection           //
        // ------------------------------------ //
        #region Window Setup And Selection

        [MenuItem("ThiccTapeman/Level/Section Editor")]
        public static void ShowWindow()
        {
            LevelSectionEditorWindow window = GetWindow<LevelSectionEditorWindow>("Level Section Editor");
            window.minSize = new Vector2(300f, 260f);
            window.RefreshFromSelection();
        }

        private void OnEnable()
        {
            RefreshFromSelection();
            Selection.selectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged()
        {
            RefreshFromSelection();
            Repaint();
        }

        #endregion

        // ------------------------------------ //
        // Window Drawing                       //
        // ------------------------------------ //
        #region Window Drawing

        private void OnGUI()
        {
            manager = (LevelManager)EditorGUILayout.ObjectField("Level Manager", manager, typeof(LevelManager), true);
            buildDirection = EditorGUILayout.Vector2Field("Build Direction", buildDirection);
            sectionSpacing = EditorGUILayout.FloatField("Section Spacing", sectionSpacing);

            EditorGUILayout.Space();
            DrawSectionSelection();

            using (new EditorGUILayout.VerticalScope("box"))
            {
                GUILayout.Label("Tiling Preview", EditorStyles.boldLabel);
                prevSection = (LevelSectionSO)EditorGUILayout.ObjectField("Previous Section", prevSection, typeof(LevelSectionSO), false);
                nextSection = (LevelSectionSO)EditorGUILayout.ObjectField("Next Section", nextSection, typeof(LevelSectionSO), false);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Build Preview"))
                    {
                        BuildPreview();
                    }

                    if (GUILayout.Button("Clear Preview"))
                    {
                        ClearPreview();
                    }

                    if (GUILayout.Button("Start Editing"))
                    {
                        BuildPreview();
                        isolateSection = true;
                        IsolateToSection();
                    }
                }
            }

            using (new EditorGUILayout.VerticalScope("box"))
            {
                GUILayout.Label("Section Focus", EditorStyles.boldLabel);
                bool newIsolate = EditorGUILayout.Toggle("Isolate Section", isolateSection);
                if (newIsolate != isolateSection)
                {
                    isolateSection = newIsolate;
                    if (isolateSection)
                    {
                        IsolateToSection();
                    }
                    else
                    {
                        SceneVisibilityManager.instance.ShowAll();
                    }
                }
            }
        }

        private void DrawSectionSelection()
        {
            using (new EditorGUILayout.VerticalScope("box"))
            {
                GUILayout.Label("Section", EditorStyles.boldLabel);
                sectionData = (LevelSectionSO)EditorGUILayout.ObjectField("Section Asset", sectionData, typeof(LevelSectionSO), false);

                if (manager != null && manager.sectionData != null && manager.sectionData.Count > 0)
                {
                    string[] options = new string[manager.sectionData.Count];
                    int selectedIndex = Mathf.Clamp(sectionIndex, 0, manager.sectionData.Count - 1);
                    for (int i = 0; i < manager.sectionData.Count; i++)
                    {
                        LevelSectionSO data = manager.sectionData[i];
                        options[i] = data != null ? data.name : $"Section {i}";
                        if (data == sectionData)
                        {
                            selectedIndex = i;
                        }
                    }

                    int newIndex = EditorGUILayout.Popup("From Manager List", selectedIndex, options);
                    if (newIndex != selectedIndex)
                    {
                        sectionIndex = newIndex;
                        sectionData = manager.sectionData[newIndex];
                    }
                    else
                    {
                        sectionIndex = selectedIndex;
                    }
                }

                if (GUILayout.Button("Use Selected Section"))
                {
                    RefreshFromSelection();
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Selection Lookup                     //
        // ------------------------------------ //
        #region Selection Lookup

        private void RefreshFromSelection()
        {
            if (manager == null)
            {
                manager = LevelManager.GetInstance();
            }

            if (Selection.activeGameObject != null)
            {
                LevelSection section = Selection.activeGameObject.GetComponentInParent<LevelSection>();
                if (section != null)
                {
                    sectionData = section.sectionData;
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Preview Building                     //
        // ------------------------------------ //
        #region Preview Building

        private void BuildPreview()
        {
            ClearPreview();
            if (sectionData == null)
            {
                return;
            }

            List<LevelSectionSO> list = BuildPreviewList();
            if (list.Count == 0)
            {
                return;
            }

            Vector3 direction = new Vector3(buildDirection.x, buildDirection.y, 0f);
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.right;
            }

            direction.Normalize();
            GameObject previewRoot = GetOrCreatePreviewRoot();

            List<Vector3> positions = new List<Vector3>();
            float offset = 0f;
            float nextStartY = 0f;
            int currentIndex = list.IndexOf(sectionData);
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }
            for (int i = 0; i < list.Count; i++)
            {
                LevelSectionSO data = list[i];
                if (data == null)
                {
                    positions.Add(Vector3.zero);
                    continue;
                }

                Bounds localBounds = data.localBounds;
                float centerProj = Vector3.Dot(direction, localBounds.center);
                float extentProj = Mathf.Abs(direction.x) * localBounds.extents.x +
                                   Mathf.Abs(direction.y) * localBounds.extents.y +
                                   Mathf.Abs(direction.z) * localBounds.extents.z;
                float minProj = centerProj - extentProj;

                Vector3 pos = direction * (offset - minProj);
                pos.y = nextStartY - data.startLocalY;
                nextStartY = pos.y + data.endLocalY;
                positions.Add(pos);
                offset += extentProj * 2f + sectionSpacing;
            }

            Vector3 shift = Vector3.zero;
            if (currentIndex >= 0 && currentIndex < positions.Count)
            {
                shift = -positions[currentIndex];
            }

            for (int i = 0; i < list.Count; i++)
            {
                LevelSectionSO data = list[i];
                if (data == null)
                {
                    continue;
                }

                GameObject go = new GameObject($"Preview_{i}_{data.name}");
                go.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
                go.transform.SetParent(previewRoot.transform, false);
                go.transform.localPosition = positions[i] + shift;

                LevelSection section = go.AddComponent<LevelSection>();
                section.sectionData = data;
                section.ApplyFromData(true);
            }

            SceneView.RepaintAll();
        }

        private List<LevelSectionSO> BuildPreviewList()
        {
            List<LevelSectionSO> list = new List<LevelSectionSO>();
            if (prevSection != null)
            {
                list.Add(prevSection);
            }
            else if (manager != null && manager.sectionData != null && manager.sectionData.Count > 0)
            {
                int prevIndex = Mathf.Clamp(sectionIndex - 1, 0, manager.sectionData.Count - 1);
                LevelSectionSO data = manager.sectionData[prevIndex];
                if (data != null && data != sectionData)
                {
                    list.Add(data);
                }
            }

            if (sectionData != null)
            {
                list.Add(sectionData);
            }

            if (nextSection != null)
            {
                list.Add(nextSection);
            }
            else if (manager != null && manager.sectionData != null && manager.sectionData.Count > 0)
            {
                int nextIndex = Mathf.Clamp(sectionIndex + 1, 0, manager.sectionData.Count - 1);
                LevelSectionSO data = manager.sectionData[nextIndex];
                if (data != null && data != sectionData)
                {
                    list.Add(data);
                }
            }

            return list;
        }

        #endregion

        // ------------------------------------ //
        // Preview Cleanup And Root             //
        // ------------------------------------ //
        #region Preview Cleanup And Root

        private void ClearPreview()
        {
            GameObject root = GameObject.Find(PreviewRootName);
            if (root == null)
            {
                return;
            }

            DestroyImmediate(root);
            SceneView.RepaintAll();
        }

        private GameObject GetOrCreatePreviewRoot()
        {
            GameObject root = GameObject.Find(PreviewRootName);
            if (root == null)
            {
                root = new GameObject(PreviewRootName);
                root.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
            }

            return root;
        }

        #endregion

        // ------------------------------------ //
        // Scene Visibility                     //
        // ------------------------------------ //
        #region Scene Visibility

        private void IsolateToSection()
        {
            SceneVisibilityManager.instance.ShowAll();
            if (sectionData == null)
            {
                return;
            }

            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null)
                {
                    continue;
                }

                if (root.name == PreviewRootName)
                {
                    continue;
                }

                SceneVisibilityManager.instance.Hide(root, true);
            }

            LevelSection[] sections = Object.FindObjectsByType<LevelSection>(FindObjectsSortMode.None);
            for (int i = 0; i < sections.Length; i++)
            {
                LevelSection section = sections[i];
                if (section != null && section.sectionData == sectionData)
                {
                    SceneVisibilityManager.instance.Show(section.gameObject, true);
                }
            }
        }

        #endregion

    }
}

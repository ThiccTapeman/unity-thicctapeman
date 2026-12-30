using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    [CustomEditor(typeof(ColorManager))]
    public sealed class ColorManagerEditor : Editor
    {
        private int pairId;
        private int otherPairId = 1;
        private Color newColor = new(1f, 0.35f, 0.1f);

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Three colors at rest; up to four during a swap. Unmatched input shades use the nearest source. "
                + "Targets are starting colors; runtime swaps do not change the saved pairs.", MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Test Swap (Play Mode)", EditorStyles.boldLabel);
            pairId = EditorGUILayout.Popup("Pair ID", pairId, new[] { "0 - First", "1 - Second", "2 - Third" });
            newColor = EditorGUILayout.ColorField(new GUIContent("New Color"), newColor, true, false, false);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || ColorManager.IsSwapping
                || ColorManager.Instance != target))
            {
                if (GUILayout.Button("Swap")) ColorManager.Swap(pairId, newColor);
            }

            otherPairId = EditorGUILayout.Popup("Exchange With", otherPairId, new[] { "0 - First", "1 - Second", "2 - Third" });
            using (new EditorGUI.DisabledScope(!Application.isPlaying || ColorManager.IsSwapping
                || ColorManager.Instance != target || pairId == otherPairId))
            {
                if (GUILayout.Button("Swap Pairs")) ColorManager.SwapPairs(pairId, otherPairId);
            }

            if (Application.isPlaying && ColorManager.IsSwapping)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), ColorManager.SwapProgress, "Swapping pixels");
                Repaint();
            }
        }
    }
}

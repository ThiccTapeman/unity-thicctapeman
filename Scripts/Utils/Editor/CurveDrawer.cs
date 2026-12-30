#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ThiccTapeman.Curve))]
public class CurveDrawer : PropertyDrawer
{
    private const float LINE = 20f;
    private static float scroll;

    public override float GetPropertyHeight(SerializedProperty prop, GUIContent label)
    {
        if (!prop.isExpanded)
            return LINE * 2;

        return 260f;
    }

    public override void OnGUI(Rect rect, SerializedProperty prop, GUIContent label)
    {
        EditorGUI.BeginProperty(rect, label, prop);

        float y = rect.y;

        SerializedProperty show = prop.FindPropertyRelative("show");
        SerializedProperty points = prop.FindPropertyRelative("points");

        // ---- CURVE FOLDOUT ----
        prop.isExpanded = EditorGUI.Foldout(
            new Rect(rect.x, y, rect.width, LINE),
            prop.isExpanded,
            label,
            true
        );
        y += LINE;

        // ---- SHOW TOGGLE (ALWAYS VISIBLE) ----
        EditorGUI.PropertyField(
            new Rect(rect.x + 16, y, rect.width - 16, LINE),
            show,
            new GUIContent("Show In Scene")
        );
        y += LINE;

        if (!prop.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        // ---- CURVE SETTINGS ----
        EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, LINE),
            prop.FindPropertyRelative("closed"));
        y += LINE;

        EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, LINE),
            prop.FindPropertyRelative("resolution"));
        y += LINE;

        if (GUI.Button(new Rect(rect.x, y, rect.width, LINE), "Add Point"))
            points.arraySize++;
        y += LINE;

        // ---- SCROLL ----
        Rect viewRect = new Rect(rect.x, y, rect.width, rect.height - (y - rect.y));
        Rect contentRect = new Rect(0, 0, rect.width - 16, GetContentHeight(points));

        scroll = GUI.BeginScrollView(viewRect, new Vector2(0, scroll), contentRect).y;

        float cy = 0;

        for (int i = 0; i < points.arraySize; i++)
        {
            SerializedProperty p = points.GetArrayElementAtIndex(i);

            // ---- POINT HEADER ----
            Rect header = new Rect(0, cy, contentRect.width, LINE);
            Rect fold = new Rect(header.x, header.y, header.width - 120, LINE);
            Rect dup = new Rect(header.xMax - 120, header.y, 60, LINE);
            Rect rem = new Rect(header.xMax - 60, header.y, 60, LINE);

            p.isExpanded = EditorGUI.Foldout(
                fold,
                p.isExpanded,
                $"Point {i}",
                true
            );

            if (GUI.Button(dup, "Dup"))
            {
                points.InsertArrayElementAtIndex(i);
                break;
            }

            if (GUI.Button(rem, "Remove"))
            {
                points.DeleteArrayElementAtIndex(i);
                break;
            }

            cy += LINE;

            if (!p.isExpanded)
                continue;

            // ---- POINT DATA ----
            DrawProp(ref cy, contentRect, p.FindPropertyRelative("position"));
            DrawProp(ref cy, contentRect, p.FindPropertyRelative("handleIn"));
            DrawProp(ref cy, contentRect, p.FindPropertyRelative("handleOut"));
            DrawProp(ref cy, contentRect, p.FindPropertyRelative("sharp"));
        }

        GUI.EndScrollView();
        EditorGUI.EndProperty();
    }

    void DrawProp(ref float y, Rect rect, SerializedProperty prop)
    {
        EditorGUI.PropertyField(
            new Rect(20, y, rect.width, LINE),
            prop
        );
        y += LINE;
    }

    private float GetContentHeight(SerializedProperty points)
    {
        float h = LINE;
        for (int i = 0; i < points.arraySize; i++)
        {
            h += LINE; // header
            if (points.GetArrayElementAtIndex(i).isExpanded)
                h += LINE * 4;
        }
        return h;
    }
}

#endif

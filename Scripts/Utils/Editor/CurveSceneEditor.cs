#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ThiccTapeman;
using System.Reflection;

[InitializeOnLoad]
public static class CurveSceneRenderer
{
    private const float PICK_SIZE = 0.2f;

    private static Curve activeCurve;
    private static int selectedPoint = -1;

    static CurveSceneRenderer()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static void OnSceneGUI(SceneView view)
    {
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            DrawCurvesOn(mb);
        }
    }

    private static void DrawCurvesOn(MonoBehaviour mb)
    {
        var fields = mb.GetType().GetFields(
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic
        );

        foreach (var f in fields)
        {
            if (f.FieldType != typeof(Curve)) continue;

            Curve c = (Curve)f.GetValue(mb);
            if (c == null || !c.show || c.points.Count < 2)
                continue;

            bool worldSpace = false;
            if (mb is ThiccTapeman.Movement.CurvePath path)
            {
                worldSpace = path.worldSpace;
            }

            DrawCurve(c, worldSpace ? null : mb.transform);
        }
    }

    private static void DrawCurve(Curve c, Transform t)
    {
        DrawFilledShape(c, t);

        int segs = c.closed ? c.points.Count : c.points.Count - 1;

        Handles.color = Color.green;
        for (int i = 0; i < segs; i++)
        {
            Vector3 prev = ToWorld(t, c.Evaluate(i, 0));
            for (int j = 1; j <= c.resolution; j++)
            {
                float tt = j / (float)c.resolution;
                Vector3 p = ToWorld(t, c.Evaluate(i, tt));
                Handles.DrawLine(prev, p);
                prev = p;
            }
        }

        for (int i = 0; i < c.points.Count; i++)
        {
            var p = c.points[i];
            Vector3 wp = ToWorld(t, p.position);

            Handles.color =
                (activeCurve == c && selectedPoint == i)
                ? Color.yellow
                : Color.white;

            if (Handles.Button(
                wp,
                Quaternion.identity,
                PICK_SIZE,
                PICK_SIZE,
                Handles.SphereHandleCap))
            {
                activeCurve = c;
                selectedPoint = i;
            }

            if (activeCurve == c && selectedPoint == i)
                DrawPoint(c, p, t);
        }
    }

    private static void DrawPoint(Curve c, Curve.Point p, Transform t)
    {
        Handles.color = Color.yellow;

        EditorGUI.BeginChangeCheck();
        Vector3 wp = Handles.PositionHandle(
            ToWorld(t, p.position),
            Quaternion.identity
        );

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(t, "Move Curve Point");
            p.position = ToLocal(t, wp);
            if (t != null) EditorUtility.SetDirty(t);
        }

        if (p.sharp)
        {
            DrawTangent(ref p.handleOut, p.position, t, Color.red);
            DrawTangent(ref p.handleIn, p.position, t, Color.red);
        }
        else
        {
            DrawTangent(ref p.handleOut, p.position, t, Color.cyan);
            p.handleIn = -p.handleOut;
        }
    }

    private static void DrawTangent(ref Vector3 h, Vector3 basePos, Transform t, Color c)
    {
        Handles.color = c;

        EditorGUI.BeginChangeCheck();
        Vector3 w = Handles.PositionHandle(
            ToWorld(t, basePos + h),
            Quaternion.identity
        );

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(t, "Move Curve Handle");
            h = ToLocal(t, w) - basePos;
            if (t != null) EditorUtility.SetDirty(t);
        }

        Handles.DrawLine(
            ToWorld(t, basePos),
            ToWorld(t, basePos + h)
        );
    }

    private static void DrawFilledShape(Curve c, Transform t)
    {
        if (!c.closed) return;

        int segs = c.points.Count;
        if (segs < 2) return;

        var poly = new Vector3[segs * c.resolution];
        int idx = 0;

        for (int i = 0; i < segs; i++)
            for (int j = 0; j < c.resolution; j++)
                poly[idx++] = ToWorld(t, c.Evaluate(i, j / (float)c.resolution));

        Handles.color = new Color(0f, 1f, 0f, 0.12f);
        Handles.DrawAAConvexPolygon(poly);
    }

    private static Vector3 ToWorld(Transform t, Vector3 p)
    {
        return t != null ? t.TransformPoint(p) : p;
    }

    private static Vector3 ToLocal(Transform t, Vector3 p)
    {
        return t != null ? t.InverseTransformPoint(p) : p;
    }
}

#endif

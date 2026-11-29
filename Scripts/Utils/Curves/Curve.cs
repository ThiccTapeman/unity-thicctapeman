using UnityEngine;
using System.Collections.Generic;

namespace ThiccTapeman
{
    [System.Serializable]
    public class Curve
    {
        public enum ScatterPattern
        {
            Grid,
            Hex
        }

        [System.Serializable]
        public class Point
        {
            public Vector3 position;
            public Vector3 handleIn = Vector3.left;
            public Vector3 handleOut = Vector3.right;
            public bool sharp;
        }

        public bool show = false;
        public bool closed;
        public int resolution = 24;
        public List<Point> points = new();

        // ---------------- CORE ----------------

        public Vector3 Evaluate(int i, float t)
        {
            Point a = points[i];
            Point b = points[(i + 1) % points.Count];

            Vector3 p0 = a.position;
            Vector3 p1 = a.position + a.handleOut;
            Vector3 p2 = b.position + b.handleIn;
            Vector3 p3 = b.position;

            float u = 1f - t;
            return
                u * u * u * p0 +
                3 * u * u * t * p1 +
                3 * u * t * t * p2 +
                t * t * t * p3;
        }

        // ---------------- SAMPLING ----------------

        public List<Vector3> GetSampledPoints(Transform space = null)
        {
            List<Vector3> pts = new();
            int segs = closed ? points.Count : points.Count - 1;

            for (int i = 0; i < segs; i++)
            {
                for (int j = 0; j < resolution; j++)
                {
                    float t = j / (float)resolution;
                    Vector3 p = Evaluate(i, t);
                    pts.Add(space ? space.TransformPoint(p) : p);
                }
            }

            return pts;
        }

        public float GetLength()
        {
            var pts = GetSampledPoints();
            float len = 0f;

            for (int i = 1; i < pts.Count; i++)
                len += Vector3.Distance(pts[i - 1], pts[i]);

            return len;
        }

        public Vector3 GetPointAtDistance(float distance)
        {
            var pts = GetSampledPoints();
            float acc = 0f;

            for (int i = 1; i < pts.Count; i++)
            {
                float d = Vector3.Distance(pts[i - 1], pts[i]);
                if (acc + d >= distance)
                {
                    float t = (distance - acc) / d;
                    return Vector3.Lerp(pts[i - 1], pts[i], t);
                }
                acc += d;
            }

            return pts[^1];
        }

        // ---------------- SCATTER ----------------

        public List<Vector3> ScatterOnCurve(float spacing)
        {
            List<Vector3> result = new();
            float length = GetLength();

            for (float d = 0; d <= length; d += spacing)
                result.Add(GetPointAtDistance(d));

            return result;
        }

        // ---------------- SCATTER (XY) ----------------

        public List<Vector3> ScatterOnSurface(
            float spacing,
            ScatterPattern pattern = ScatterPattern.Grid,
            Transform space = null
        )
        {
            List<Vector3> result = new();
            if (!closed) return result;

            var poly = GetSampledPoints(space);
            Bounds b = GetBoundsXY(poly);

            float xStep = spacing;
            float yStep = spacing * (pattern == ScatterPattern.Hex ? 0.866f : 1f);

            int row = 0;

            for (float y = b.min.y; y <= b.max.y; y += yStep)
            {
                float offset = (pattern == ScatterPattern.Hex && row % 2 == 1)
                    ? spacing * 0.5f
                    : 0f;

                for (float x = b.min.x; x <= b.max.x; x += xStep)
                {
                    Vector3 p = new Vector3(x + offset, y, b.center.z);
                    if (ContainsPointXY(poly, p))
                        result.Add(p);
                }

                row++;
            }

            return result;
        }

        // ---------------- CONTAINS ----------------

        public bool ContainsPoint(Vector3 point)
        {
            if (!closed || points.Count < 3)
                return false;

            var poly = GetSampledPoints();
            bool inside = false;

            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector3 a = poly[i];
                Vector3 b = poly[j];

                if (((a.y > point.y) != (b.y > point.y)) &&
                    (point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x))
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        // ---------------- UTIL (XY) ----------------

        static Bounds GetBoundsXY(List<Vector3> pts)
        {
            Bounds b = new Bounds(pts[0], Vector3.zero);
            for (int i = 1; i < pts.Count; i++)
                b.Encapsulate(pts[i]);
            return b;
        }

        static bool ContainsPointXY(List<Vector3> poly, Vector3 p)
        {
            bool inside = false;

            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector3 a = poly[i];
                Vector3 b = poly[j];

                if (((a.y > p.y) != (b.y > p.y)) &&
                    (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x))
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        // ---------------- UTIL ----------------

        static Bounds GetBounds(List<Vector3> pts)
        {
            Bounds b = new Bounds(pts[0], Vector3.zero);
            for (int i = 1; i < pts.Count; i++)
                b.Encapsulate(pts[i]);
            return b;
        }

        static bool ContainsPoint(List<Vector3> poly, Vector3 p)
        {
            bool inside = false;

            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector3 a = poly[i];
                Vector3 b = poly[j];

                if (((a.z > p.z) != (b.z > p.z)) &&
                    (p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x))
                {
                    inside = !inside;
                }
            }

            return inside;
        }
    }
}

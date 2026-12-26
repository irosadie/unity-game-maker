using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Example
{
    public enum DrawingKind { Route, Discs }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudDrawing : MaskableGraphic
    {
        public DrawingKind kind;
        public override Texture mainTexture => Texture2D.whiteTexture;
        public float separation;
        public IReadOnlyList<Vector3> Trail { get; set; }
        public IReadOnlyList<Vector3> Errors { get; set; }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 center = r.center;
            if (kind == DrawingKind.Discs)
            {
                float x = 14 + separation * 39;
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 c = center + Vector2.right * i * x;
                    for (int j = 0; j < 30; j++)
                    {
                        Vector2 a = Polar(j * 12, r.height * .43f);
                        Vector2 b = Polar((j + 1) * 12, r.height * .43f);
                        a.x *= .28f;
                        b.x *= .28f;
                        Line(v, c + a, c + b, 3, color);
                    }
                }
                Line(v, center + Vector2.left * (x + 51), center + Vector2.right * (x + 51), 1.5f, color * new Color(1, 1, 1, .55f));
                return;
            }
            DrawPath(v, r);
        }

        void DrawPath(VertexHelper v, Rect r)
        {
            if (Trail == null || Trail.Count == 0) return;
            Vector2 minimum = new(Trail[0].x, Trail[0].z);
            Vector2 maximum = minimum;
            foreach (Vector3 p in Trail)
            {
                minimum = Vector2.Min(minimum, new Vector2(p.x, p.z));
                maximum = Vector2.Max(maximum, new Vector2(p.x, p.z));
            }

            for (int i = 1; i < 8; i++)
            {
                float x = r.xMin + i * r.width / 8;
                float y = r.yMin + i * r.height / 8;
                var grid = new Color(.42f, .56f, .59f, .26f);
                Line(v, new Vector2(x, r.yMin), new Vector2(x, r.yMax), 1, grid);
                Line(v, new Vector2(r.xMin, y), new Vector2(r.xMax, y), 1, grid);
            }
            Vector2 extent = maximum - minimum;
            float scale = Mathf.Min(r.width * .84f / Mathf.Max(6, extent.x), r.height * .81f / Mathf.Max(6, extent.y));
            Vector2 origin = (minimum + maximum) * .5f;
            Vector2 Map(Vector3 p) => r.center + (new Vector2(p.x, p.z) - origin) * scale;
            // Roads give the trace a sense of place.
            var tarmac = new Color(.36f, .39f, .42f, .55f);
            foreach (RoadMap.Road road in RoadMap.Roads)
            {
                Vector2 a = Map(road.EastWest ? new Vector3(road.From, 0, road.Center) : new Vector3(road.Center, 0, road.From));
                Vector2 b = Map(road.EastWest ? new Vector3(road.To, 0, road.Center) : new Vector3(road.Center, 0, road.To));
                float half = road.HalfWidth * scale;
                float left = Mathf.Max(r.xMin, a.x - (road.EastWest ? 0 : half)), right = Mathf.Min(r.xMax, b.x + (road.EastWest ? 0 : half));
                float low = Mathf.Max(r.yMin, a.y - (road.EastWest ? half : 0)), high = Mathf.Min(r.yMax, b.y + (road.EastWest ? half : 0));
                if (left >= right || low >= high) continue;
                Line(v, new Vector2(left, (low + high) / 2), new Vector2(right, (low + high) / 2), high - low, tarmac);
            }
            for (int i = 1; i < Trail.Count; i++)
                Line(v, Map(Trail[i - 1]), Map(Trail[i]), 3.3f, color);
            Line(v, Map(Trail[0]) - Vector2.right * 4, Map(Trail[0]) + Vector2.right * 4, 7, Color.white);
            if (Errors == null) return;
            foreach (Vector3 error in Errors)
            {
                Vector2 p = Map(error);
                if (!r.Contains(p)) continue;
                Line(v, p - Vector2.one * 4, p + Vector2.one * 4, 2, new Color(1, .54f, .32f));
                Line(v, p + new Vector2(4, -4), p + new Vector2(-4, 4), 2, new Color(1, .54f, .32f));
            }
        }

        static Vector2 Polar(float degrees, float radius)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }

        static void Line(VertexHelper v, Vector2 a, Vector2 b, float width, Color tint)
        {
            if ((b - a).sqrMagnitude < .0001f) return;
            Vector2 offset = Vector2.Perpendicular((b - a).normalized) * width * .5f;
            int i = v.currentVertCount;
            v.AddVert(a - offset, tint, Vector2.one * .5f);
            v.AddVert(a + offset, tint, Vector2.one * .5f);
            v.AddVert(b + offset, tint, Vector2.one * .5f);
            v.AddVert(b - offset, tint, Vector2.one * .5f);
            v.AddTriangle(i, i + 1, i + 2);
            v.AddTriangle(i, i + 2, i + 3);
        }
    }
}

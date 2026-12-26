using System;
using Example.Domain.Delivery;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Hud
{
    /// <summary>
    /// The whole way to the school in a small box, lying on its side: the kitchen left, the school right.
    /// Sideways bends are stretched a little, or they would not show at this size.
    /// </summary>
    [UxmlElement]
    public sealed partial class MiniMap : VisualElement
    {
        private const float Inset = 26f;
        private const float MostStretch = 3f;

        private static readonly Color Edge = new(0.05f, 0.06f, 0.08f, 0.95f);
        private static readonly Color Ahead = new(0.82f, 0.84f, 0.88f);
        private static readonly Color Done = new(0.30f, 0.82f, 0.42f);
        private static readonly Color Red = new(0.95f, 0.27f, 0.22f);
        private static readonly Color Green = new(0.33f, 0.86f, 0.45f);
        private static readonly Color Truck = new(1f, 0.80f, 0.15f);
        private static readonly Color Police = new(0.22f, 0.48f, 1f);
        private static readonly Color School = new(0.96f, 0.96f, 0.98f);

        private RouteMap _map;
        private Vector2 _origin, _along, _across;
        private float _scaleAlong, _scaleAcross, _left, _middle;

        public MiniMap()
        {
            generateVisualContent += Draw;
            pickingMode = PickingMode.Ignore;
        }

        public RouteMap Map
        {
            get => _map;
            set
            {
                if (_map != null) _map.Changed -= MarkDirtyRepaint;
                _map = value;
                if (_map != null) _map.Changed += MarkDirtyRepaint;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = contentRect.size;
            if (_map == null || size.x <= 2f * Inset || size.y <= 2f * Inset) return;
            Frame(size);

            var painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            Road(painter, 0f, _map.RouteMeters, 15f, Edge);
            Road(painter, 0f, _map.RouteMeters, 8f, Ahead);
            Road(painter, 0f, _map.PlayerMeters, 8f, Done);

            for (var i = 0; i < _map.Lights.Count; i++) Dot(painter, Place(_map.Lights[i]), 7f, _map.Stopping(i) ? Red : Green);
            DrawSchool(painter, Place(_map.RouteMeters));
            if (_map.PoliceMeters is { } police) Dot(painter, Place(police), 10f, Police);
            DrawTruck(painter);
        }

        // Turns the route so that it runs from left to right, and fits it into the box.
        private void Frame(Vector2 size)
        {
            var road = _map.Road;
            _origin = new Vector2(road[0].X, road[0].Y);
            _along = (new Vector2(road[road.Count - 1].X, road[road.Count - 1].Y) - _origin).normalized;
            if (_along == Vector2.zero) _along = Vector2.up;
            _across = new Vector2(_along.y, -_along.x); // To the right of the way there: down on the screen.

            float minAlong = 0f, maxAlong = 1f, minAcross = 0f, maxAcross = 0f;
            foreach (var point in road)
            {
                var from = new Vector2(point.X, point.Y) - _origin;
                minAlong = Mathf.Min(minAlong, Vector2.Dot(from, _along));
                maxAlong = Mathf.Max(maxAlong, Vector2.Dot(from, _along));
                minAcross = Mathf.Min(minAcross, Vector2.Dot(from, _across));
                maxAcross = Mathf.Max(maxAcross, Vector2.Dot(from, _across));
            }

            _scaleAlong = (size.x - 2f * Inset) / (maxAlong - minAlong);
            _scaleAcross = Mathf.Min(_scaleAlong * MostStretch, (size.y - 2f * Inset) / Mathf.Max(1f, maxAcross - minAcross));
            _left = Inset - minAlong * _scaleAlong;
            _middle = size.y / 2f - (minAcross + maxAcross) / 2f * _scaleAcross;
        }

        private Vector2 Place(float meters)
        {
            var point = _map.At(meters);
            var from = new Vector2(point.X, point.Y) - _origin;
            return new Vector2(_left + Vector2.Dot(from, _along) * _scaleAlong, _middle + Vector2.Dot(from, _across) * _scaleAcross);
        }

        private void Road(Painter2D painter, float from, float to, float width, Color color)
        {
            if (to - from < 1f) return;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(Place(from));
            var step = _map.RouteMeters / (_map.Road.Count - 1);
            for (var meters = from + step; meters < to; meters += step) painter.LineTo(Place(meters));
            painter.LineTo(Place(to));
            painter.Stroke();
        }

        private static void Dot(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.strokeColor = Edge;
            painter.lineWidth = 3f;
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Fill();
            painter.Stroke();
        }

        private static void DrawSchool(Painter2D painter, Vector2 at)
        {
            painter.fillColor = School;
            painter.strokeColor = Edge;
            painter.lineWidth = 3f;
            painter.BeginPath();
            painter.MoveTo(at + new Vector2(-13f, 11f));
            painter.LineTo(at + new Vector2(-13f, -5f));
            painter.LineTo(at + new Vector2(0f, -18f));
            painter.LineTo(at + new Vector2(13f, -5f));
            painter.LineTo(at + new Vector2(13f, 11f));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
            painter.fillColor = Red;
            painter.BeginPath();
            painter.MoveTo(at + new Vector2(-4f, 11f));
            painter.LineTo(at + new Vector2(-4f, 1f));
            painter.LineTo(at + new Vector2(4f, 1f));
            painter.LineTo(at + new Vector2(4f, 11f));
            painter.ClosePath();
            painter.Fill();
        }

        // An arrow that points the way the road goes there.
        private void DrawTruck(Painter2D painter)
        {
            var at = Place(_map.PlayerMeters);
            var reach = Mathf.Min(20f, _map.RouteMeters - _map.PlayerMeters);
            var forward = reach > 1f ? Place(_map.PlayerMeters + reach) - at : at - Place(_map.PlayerMeters - 20f);
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector2.right;
            var side = new Vector2(-forward.y, forward.x);
            painter.fillColor = Truck;
            painter.strokeColor = Edge;
            painter.lineWidth = 3.5f;
            painter.BeginPath();
            painter.MoveTo(at + forward * 17f);
            painter.LineTo(at - forward * 11f + side * 12f);
            painter.LineTo(at - forward * 5f);
            painter.LineTo(at - forward * 11f - side * 12f);
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }
    }
}

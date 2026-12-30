using System;
using UnityEngine;

namespace __NS__.Gameplay
{
    /// <summary>
    /// Things at a regular spacing along the path (posts, lamps, trees): only those around the camera exist, taken from a pool. 8 km of posts cost as much as 500 m.
    /// Only for what looks the same everywhere. Obstacles and coins that remember being hit keep their state in the level data, not in the pooled object.
    /// </summary>
    public sealed class PathStream : MonoBehaviour
    {
        ScenePool pool; Func<int, Vector3> place; float spacing, ahead, behind; int count, first, end; GameObject[] shown;

        /// <param name="place">Position of number i, whose z must be about i x spacing.</param>
        /// <param name="ahead">Where fog has swallowed everything: DrawMath.FogEnd.</param>
        /// <param name="behind">The longest shadow that may still reach into view: DrawMath.ShadowReach, plus the size of one object.</param>
        public static PathStream Create(Transform parent, string name, Func<GameObject> make, Func<int, Vector3> place, int count, float spacing, float ahead, float behind)
        {
            var s = new GameObject(name).AddComponent<PathStream>(); s.transform.SetParent(parent, false);
            s.place = place; s.count = count; s.spacing = spacing; s.ahead = ahead; s.behind = behind;
            int size = Mathf.Min(count, Core.DrawMath.RowsInWindow(ahead, behind, spacing) + 1); s.shown = new GameObject[size + 1];
            s.pool = new ScenePool(make, s.transform, size); return s;
        }

        void LateUpdate() { var cam = Camera.main; if (cam != null) Show(cam.transform.position.z); }

        void Show(float z)
        {
            int from = Mathf.Clamp(Mathf.CeilToInt((z - behind) / spacing), 0, count), to = Mathf.Clamp(Mathf.FloorToInt((z + ahead) / spacing) + 1, from, count);
            while (first < end && (first < from || first >= to)) Drop(first++); // left behind, or a jump to another place
            while (end > first && end > to) Drop(--end);
            if (first == end) first = end = from;
            while (first > from) Take(--first); while (end < to) Take(end++);
        }

        void Take(int i) => shown[i % shown.Length] = pool.Get(place(i), Quaternion.identity);
        void Drop(int i) { pool.Release(shown[i % shown.Length]); shown[i % shown.Length] = null; }
        void OnDestroy() => pool?.Dispose();
    }
}

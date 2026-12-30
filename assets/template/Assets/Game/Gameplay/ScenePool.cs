using System;
using __NS__.Core;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace __NS__.Gameplay
{
    /// <summary>
    /// Reuses scene objects instead of creating and destroying them while playing. Unity's own ObjectPool does the storing; this adds filling it up front, counters for the audit (P3) and the debug switch.
    /// reset puts back everything a user of the object may have changed: velocity, trails, particles, timers, colours, event handlers.
    /// </summary>
    public sealed class ScenePool : IDisposable
    {
        /// <summary>Objects that had to be made after Prepare, in all pools together. Should stay 0 while playing.</summary>
        public static int MadeLate { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => MadeLate = 0;

        readonly ObjectPool<GameObject> store; readonly Func<GameObject> make; readonly Action<GameObject> reset; readonly Transform home; bool preparing;
        /// <summary>In use now, and the most that ever were: the number to pass as size next time.</summary>
        public int Used { get; private set; }
        public int Peak { get; private set; }

        /// <param name="size">DrawMath.PoolSize or DrawMath.RowsInWindow. Made at once, so do this while the level loads.</param>
        /// <param name="max">What comes back while this many are stored is destroyed, so one busy moment does not keep its memory forever. Twice the size when not given.</param>
        public ScenePool(Func<GameObject> make, Transform home, int size, int max = 0, Action<GameObject> reset = null)
        {
            this.make = make; this.home = home; this.reset = reset; max = Mathf.Max(max > 0 ? max : size * 2, size, 1);
            store = new ObjectPool<GameObject>(Make, null, null, g => { if (g != null) Object.Destroy(g); }, Debug.isDebugBuild, Mathf.Max(size, 1), max); // the check for returning twice costs time, test builds only
            Prepare(size);
        }

        GameObject Make() { if (!preparing) MadeLate++; var g = make(); g.transform.SetParent(home, false); return g; }

        void Prepare(int size)
        {
            preparing = true; var all = new GameObject[size]; for (int i = 0; i < size; i++) all[i] = store.Get();
            foreach (var g in all) { g.SetActive(false); store.Release(g); } preparing = false;
        }

        public GameObject Get(Vector3 at, Quaternion turn)
        {
            var g = Effects.IsOn(Effect.ObjectPooling) ? store.Get() : Make(); // switched off = create and destroy, to measure the difference
            g.transform.SetPositionAndRotation(at, turn); reset?.Invoke(g); g.SetActive(true); Used++; Peak = Mathf.Max(Peak, Used); return g; // placed before it wakes up: no trail or collision from its old spot
        }

        public void Release(GameObject g)
        {
            if (g == null) return; Used--; g.SetActive(false);
            if (Effects.IsOn(Effect.ObjectPooling)) store.Release(g); else Object.Destroy(g);
        }

        public void Dispose() => store.Dispose();
    }
}

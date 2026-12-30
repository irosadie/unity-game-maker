using System.Collections.Generic;
using Example.Core;
using Example.Gameplay;
using UnityEngine;

namespace Example.Performance
{
    /// <summary>Drives the street scene: the camera glides along, sparks rise from a pool, and the baked lamps are swapped for live ones when switch 10 is off, so that both can be measured.</summary>
    public sealed class Street : MonoBehaviour
    {
        const float SparksPerSecond = 60f, SparkLife = 2f, Speed = 8f;
        public Camera cam; public GameObject spark; public Light[] liveLamps; public float length;
        ScenePool sparks; readonly Queue<(GameObject body, float born)> alive = new Queue<(GameObject, float)>(); float start, next; int made;

        void Start()
        {
            start = next = Time.time; sparks = new ScenePool(() => Instantiate(spark), transform, DrawMath.PoolSize(SparksPerSecond, SparkLife, 2)); // + 2: one slow frame may make two at once
            Effects.Changed += Lamps; Lamps();
        }
        void OnDestroy() { Effects.Changed -= Lamps; sparks?.Dispose(); }
        void Lamps() { foreach (var l in liveLamps) l.enabled = !Effects.IsOn(Effect.LightBaking); }

        void Update()
        {
            float t = Time.time - start; cam.transform.position = new Vector3(0f, 2.2f, Mathf.Repeat(t * Speed, length * 0.5f));
            while (alive.Count > 0 && Time.time - alive.Peek().born > SparkLife) sparks.Release(alive.Dequeue().body);
            for (; next <= Time.time; next += 1f / SparksPerSecond, made++)
                alive.Enqueue((sparks.Get(cam.transform.position + new Vector3(Mathf.Sin(made * 2.4f) * 3f, -2f, 8f + made % 7), Quaternion.Euler(made * 40f, made * 70f, 0f)), Time.time));
            foreach (var (body, born) in alive) body.transform.position += Vector3.up * (1.6f * Time.deltaTime);
        }
    }
}

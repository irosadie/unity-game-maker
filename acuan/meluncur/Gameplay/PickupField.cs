using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Gameplay
{
    /// <summary>Ikan, anak kucing, dan sasaran mendarat.</summary>
    public sealed class PickupField : MonoBehaviour
    {
        sealed class Fish { public Vector3 home; public Transform view; public bool taken; public float fly = -1f; public Vector3 from; public int group = -1; }
        sealed class Kitten { public string id; public Vector3 home; public GameObject view; public bool taken, secret; }

        const int PoolSize = 130;
        const float ViewAhead = 170f;
        readonly List<Fish> fish = new List<Fish>();
        readonly Stack<Transform> pool = new Stack<Transform>();
        readonly List<Kitten> kittens = new List<Kitten>();
        readonly List<Fish> flying = new List<Fish>();
        /// <summary>Papan dan portal yang sudah berhasil dimasuki; ikannya tersedot otomatis.</summary>
        readonly HashSet<int> claimed = new HashSet<int>();
        PlayerController player;
        int firstFish;
        Vector3 last;

        public float Magnet = 2f;
        public int Total => fish.Count;
        public readonly List<string> Found = new List<string>();
        public bool SecretFound { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public float TargetRadius { get; private set; }

        public void Build(RouteProfile route, List<Vector3> fishPoints, List<RewardPoint> rewards, PlayerController owner)
        {
            player = owner; last = owner.State.position;
            foreach (var p in fishPoints) fish.Add(new Fish { home = p });
            foreach (var r in rewards) fish.Add(new Fish { home = r.position, group = r.item });
            fish.Sort((a, b) => a.home.z.CompareTo(b.home.z));
            for (int i = 0; i < PoolSize; i++)
            {
                var go = Modules.World.CreateProp("fish", transform);
                go.SetActive(false); pool.Push(go.transform);
            }
            foreach (var spot in route.Mission.kittens) AddKitten(route, spot, false);
            if (route.Mission.secret != null && route.Mission.secret.Exists) AddKitten(route, route.Mission.secret, true);
            if (route.Mission.target != null && route.Mission.target.Exists)
            {
                TargetPoint = route.SpotPosition(route.Mission.target);
                TargetRadius = route.Mission.target.radius;
                var garden = new GameObject("Hamparan teratai");
                garden.transform.SetParent(transform, false);
                garden.AddComponent<LotusGarden>().Build(new LotusPlan(route), player);
            }
        }

        public void Claim(int item) => claimed.Add(item);

        void AddKitten(RouteProfile route, SpotDefinition spot, bool secret)
        {
            Vector3 p = route.SpotPosition(spot);
            p.y = Mathf.Max(p.y, route.SurfaceHeight(p.x, p.z)) + Mathf.Max(0f, spot.height);
            var view = Modules.Characters.CreateKitten(spot.id, transform);
            view.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
            kittens.Add(new Kitten { id = spot.id, home = p, view = view, secret = secret });
        }

        public void Tick(float dt)
        {
            Vector3 now = player.State.position;
            Vector3 body = now + Vector3.up * 1.1f;
            while (firstFish < fish.Count && fish[firstFish].home.z < now.z - 14f) { Release(fish[firstFish]); firstFish++; }
            float spin = Time.time * 110f;
            for (int i = firstFish; i < fish.Count && fish[i].home.z < now.z + ViewAhead; i++)
            {
                var f = fish[i];
                if (f.taken) continue;
                if (f.group >= 0 && f.home.z < now.z + 3f && claimed.Contains(f.group)) { Collect(f); continue; }
                Offer(f, spin, body);
            }
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var f = flying[i]; f.fly += dt / 0.26f;
                if (f.fly >= 1f || f.view == null) { Release(f); flying.RemoveAt(i); continue; }
                f.view.position = Vector3.Lerp(f.from, body, f.fly * f.fly) + Vector3.up * Mathf.Sin(f.fly * Mathf.PI) * 0.7f;
                f.view.localScale = Vector3.one * (1f - f.fly * 0.75f);
                f.view.Rotate(0f, 900f * dt, 0f);
            }
            foreach (var k in kittens)
            {
                if (k.taken) continue;
                bool near = Mathf.Abs(k.home.z - now.z) < 260f;
                if (k.view.activeSelf != near) k.view.SetActive(near);
                if (!near) continue;
                Vector3 flat = body - k.home; flat.y *= 0.55f;
                if (flat.magnitude < (k.secret ? 8f : 10f))
                {
                    k.taken = true; k.view.SetActive(false);
                    Found.Add(k.id); SecretFound |= k.secret;
                    GameEvents.RaiseKittenFound(k.id, k.home, k.secret);
                }
            }
            last = now;
        }

        /// <summary>Menampilkan satu ikan dan mengambilnya bila tersentuh.</summary>
        void Offer(Fish f, float spin, Vector3 body)
        {
            if (f.view == null)
            {
                if (pool.Count == 0) return;
                f.view = pool.Pop(); f.view.gameObject.SetActive(true); f.view.localScale = Vector3.one;
            }
            f.view.SetPositionAndRotation(f.home + Vector3.up * Mathf.Sin(Time.time * 2.4f + f.home.z * 0.12f) * 0.16f, Quaternion.Euler(0f, spin + f.home.z * 9f, 0f));
            if (SegmentDistance(last + Vector3.up * 1.1f, body, f.home) < Magnet + 0.9f) Collect(f);
        }

        void Collect(Fish f)
        {
            f.taken = true; f.fly = 0f; f.from = f.view != null ? f.view.position : f.home; flying.Add(f);
            player.FishCount++; if (f.group >= 0) player.BonusFish++;
            GameEvents.RaiseFishCollected(f.from, player.ComboState.AddFish());
        }

        void Release(Fish f)
        {
            if (f.view == null) return;
            f.view.gameObject.SetActive(false); pool.Push(f.view); f.view = null;
        }

        static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }
    }
}

using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Characters
{
    /// <summary>
    /// Bonk: stars pop and then circle above the Hero's head, and a bandaged bump grows.
    /// Triggered when a life is lost. Getting hit again while the bump is there makes it bigger.
    /// </summary>
    public sealed partial class HeroView
    {
        const int Orbit = 5, Burst = 7;
        const float DizzySeconds = 2.8f, BumpSeconds = 9f;
        /// <summary>Points in model space: top of the skull (slightly to the side so it is visible from behind) and the centre of the star ring.</summary>
        static readonly Vector3 BumpAt = new Vector3(0.19f, 1.585f, -0.07f), HaloAt = new Vector3(0f, 2.0f, 0f);

        Transform bonk, bump;
        readonly Transform[] orbit = new Transform[Orbit], burst = new Transform[Burst];
        Mesh starMesh, bumpMesh; Material starLook, bumpLook;
        float dizzy, bumpLeft, bumpAge, bumpSize, burstAge = 9f;
        int lastLives;
        bool knockedOut;

        void Bonk(bool last)
        {
            if (bonk == null) BuildBonk();
            bumpSize = bumpLeft > 0f ? Mathf.Min(1.6f, bumpSize + 0.22f) : 1f;
            bumpLeft = BumpSeconds; bumpAge = 0f; dizzy = DizzySeconds; burstAge = 0f; knockedOut = last;
        }

        void ClearBonk(int lives)
        {
            lastLives = lives; dizzy = bumpLeft = 0f; burstAge = 9f; knockedOut = false;
            if (bonk != null) { bonk.gameObject.SetActive(false); bump.gameObject.SetActive(false); }
        }

        /// <summary>The head wobbles while dizzy.</summary>
        void Daze()
        {
            if (dizzy <= 0f) return;
            float k = Mathf.Clamp01(dizzy / 0.6f);
            this[P.HeadRoll] += Mathf.Sin(time * 7f) * 13f * k; this[P.HeadPitch] += (6f + Mathf.Cos(time * 7f) * 6f) * k; this[P.EyeOpen] = Mathf.Min(this[P.EyeOpen], 0.12f); this[P.EarOut] = 30f * k; this[P.Mouth] = 0.55f * k;
        }

        void AnimateBonk(float dt)
        {
            if (bonk == null) return;
            // Out of lives: stays dizzy until the mission restarts.
            if (knockedOut) { dizzy = Mathf.Max(dizzy, 1f); bumpLeft = Mathf.Max(bumpLeft, 1f); }
            dizzy = Mathf.Max(0f, dizzy - dt); bumpLeft = Mathf.Max(0f, bumpLeft - dt); bumpAge += dt; burstAge += dt;

            bool lump = bumpLeft > 0f;
            bump.gameObject.SetActive(lump);
            if (lump)
            {
                // Pops in with a bounce, then throbs, and deflates at the end.
                float pop = 1f - Mathf.Exp(-bumpAge * 9f) * Mathf.Cos(bumpAge * 18f);
                float throb = 1f + 0.07f * Mathf.Sin(bumpAge * 9f) * Mathf.Clamp01(1.5f - bumpAge * 0.4f);
                float size = bumpSize * pop * Mathf.Clamp01(bumpLeft / 0.5f);
                bump.localScale = new Vector3(size, size * throb, size);
                bool capped = hat != null && hat.gameObject.activeSelf;
                bump.localPosition = BumpAt + Vector3.up * (capped ? 0.17f : 0f) - hero.BindPosition(head);
            }

            bool seeing = dizzy > 0f || burstAge < 0.6f;
            bonk.gameObject.SetActive(seeing);
            if (!seeing) return;
            var headBone = hero[head];
            float scale = headBone.lossyScale.y;
            bonk.position = headBone.position + transform.up * ((HaloAt.y - hero.BindPosition(head).y) * scale);
            bonk.rotation = transform.rotation;
            var eye = Camera.main != null ? Camera.main.transform.position : bonk.position - transform.forward * 5f;
            float spin = time * 4.2f, show = Mathf.Clamp01(dizzy / 0.45f) * Mathf.Clamp01((DizzySeconds - dizzy) / 0.18f + (knockedOut ? 1f : 0f));
            for (int i = 0; i < Orbit; i++)
            {
                float a = spin + i * Mathf.PI * 2f / Orbit;
                orbit[i].localPosition = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.1f + Mathf.Sin(time * 6f + i) * 0.025f, Mathf.Sin(a) * 0.4f);
                orbit[i].rotation = Quaternion.LookRotation(orbit[i].position - eye) * Quaternion.Euler(0f, 0f, time * 150f + i * 40f);
                orbit[i].localScale = Vector3.one * (show * (i % 2 == 0 ? 1f : 0.72f));
            }
            float u = Mathf.Clamp01(burstAge / 0.6f);
            for (int i = 0; i < Burst; i++)
            {
                float a = i * Mathf.PI * 2f / Burst + 0.3f, far = 0.25f + 0.85f * Ease.Smooth(u);
                burst[i].localPosition = new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far * 0.8f - 0.25f, -0.15f);
                burst[i].rotation = Quaternion.LookRotation(burst[i].position - eye) * Quaternion.Euler(0f, 0f, u * 220f);
                burst[i].localScale = Vector3.one * (Mathf.Sin(Mathf.PI * u) * (i % 2 == 0 ? 0.95f : 0.6f));
            }
        }

        void BuildBonk()
        {
            var toon = Resources.Load<Material>("ExampleToon");
            starLook = new Material(toon); starLook.SetFloat("_Emission", 0.75f);
            bumpLook = new Material(toon); bumpLook.SetFloat("_Emission", 0.06f); bumpLook.SetFloat("_Gloss", 0.35f);
            starMesh = Star(0.155f, 0.07f, 0.05f); bumpMesh = Lump(0.185f);

            bonk = new GameObject("Stars").transform; bonk.SetParent(transform, false);
            for (int i = 0; i < Orbit; i++) orbit[i] = Piece("Rotation", bonk, starMesh, starLook);
            for (int i = 0; i < Burst; i++) burst[i] = Piece("Letup", bonk, starMesh, starLook);
            bump = Piece("Bump", hero[head], bumpMesh, bumpLook);
        }

        static Transform Piece(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Chubby five-pointed star: two pyramids back to back, brighter in the middle.</summary>
        static Mesh Star(float outer, float inner, float depth)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var c = new System.Collections.Generic.List<Color>(); var t = new System.Collections.Generic.List<int>();
            Color mid = new Color(1f, 0.97f, 0.55f), tip = new Color(1f, 0.68f, 0.05f);
            Vector3 Rim(int i) { float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? outer : inner; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); }
            for (int i = 0; i < 10; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    int q = v.Count;
                    Vector3 first = side < 0f ? Rim(i + 1) : Rim(i), second = side < 0f ? Rim(i) : Rim(i + 1);
                    v.Add(Vector3.forward * (side * depth)); v.Add(first); v.Add(second); c.Add(mid); c.Add(tip); c.Add(tip);
                    t.Add(q); t.Add(q + 1); t.Add(q + 2);
                }
            return Made(v, c, t);
        }

        /// <summary>Pink bump dome with a crossed plaster.</summary>
        static Mesh Lump(float radius)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var c = new System.Collections.Generic.List<Color>(); var t = new System.Collections.Generic.List<int>();
            Color top = new Color(0.86f, 0.08f, 0.14f), skirt = new Color(0.98f, 0.34f, 0.34f), tape = new Color(1f, 0.93f, 0.8f);
            const int rows = 8, sides = 20;
            Vector3 Dome(float down, float around, float r) => new Vector3(Mathf.Sin(down) * Mathf.Cos(around) * r, Mathf.Cos(down) * r * 1.15f, Mathf.Sin(down) * Mathf.Sin(around) * r);
            void Grid(int across, int along, System.Func<int, int, Vector3> at, System.Func<int, Color> paint)
            {
                int start = v.Count, w = along + 1;
                for (int i = 0; i <= across; i++) for (int k = 0; k <= along; k++) { v.Add(at(i, k)); c.Add(paint(i)); }
                for (int i = 0; i < across; i++)
                    for (int k = 0; k < along; k++) { int q = start + i * w + k; t.Add(q); t.Add(q + 1); t.Add(q + w); t.Add(q + 1); t.Add(q + w + 1); t.Add(q + w); }
            }
            Grid(rows, sides, (i, k) => Dome(i / (float)rows * 1.75f, k * Mathf.PI * 2f / sides, radius), i => Color.Lerp(top, skirt, Mathf.Clamp01(i / (float)rows * 1.3f - 0.15f)));
            // Two curved plaster strips following the dome.
            for (int strip = 0; strip < 2; strip++)
            {
                var turn = Quaternion.Euler(0f, 45f + strip * 90f, 0f);
                float lift = radius * (1.06f + strip * 0.015f);
                Grid(10, 2, (i, k) =>
                {
                    float a = Mathf.Lerp(-0.6f, 0.6f, i / 10f);
                    var p = new Vector3(Mathf.Sin(a) * lift, Mathf.Cos(a) * lift * 1.15f, (k - 1) * radius * 0.11f);
                    return turn * p;
                }, _ => tape);
            }
            return Made(v, c, t);
        }

        static Mesh Made(System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<Color> c, System.Collections.Generic.List<int> t)
        {
            var m = new Mesh();
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        void DisposeBonk()
        {
            if (bonk == null) return;
            Destroy(starMesh); Destroy(bumpMesh); Destroy(starLook); Destroy(bumpLook);
        }
    }
}

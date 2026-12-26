using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Acuan.Feedback
{
    /// <summary>
    /// Lensa kamera yang kecipratan air: embun buram, tetes bulat, tetes tak beraturan, dan lelehan yang turun.
    /// Bertahan 3–4 detik, dan banyaknya diacak tiap kejadian (sedikit, sedang, atau guyuran).
    /// Yang besar tinggal di tepi dan bagian atas, supaya kucing dan jalurnya tetap terlihat.
    /// Gambar di belakang kamera hanya disalin selama masih ada air, jadi tanpa air tidak ada biaya tambahan.
    /// Satuan jarak: tinggi layar = 2, x dari -aspek sampai aspek.
    /// </summary>
    public sealed class LensWater
    {
        const int Max = 128, MaxQuads = 160;
        const float Grow = 1.3f; // ruang di quad untuk bayangan tetes dan tepi embun yang bergerigi
        const float Portion = 0.65f, DotSize = 0.78f; // takaran banyaknya percikan, dan besarnya tetes (bukan embun)

        enum Kind { Fog, Drop, Run }

        struct Bead
        {
            public Kind kind;
            public Vector2 p;
            public float w, h, angle, rough, age, life, seed, slide, top;
            public bool alive;
        }

        readonly Bead[] beads = new Bead[Max];
        readonly Vector3[] pos = new Vector3[MaxQuads * 4];
        readonly Vector4[] local = new Vector4[MaxQuads * 4], form = new Vector4[MaxQuads * 4], light = new Vector4[MaxQuads * 4];
        readonly Vector2[] corner = new Vector2[MaxQuads * 4];
        readonly GameObject view;
        readonly Mesh mesh;
        readonly Material material;
        Camera camera;
        float aspect = 0.46f;
        int next, quads;

        public LensWater(Transform host)
        {
            var tri = new int[MaxQuads * 6];
            for (int i = 0; i < MaxQuads; i++)
            {
                int v = i * 4, t = i * 6;
                tri[t] = v; tri[t + 1] = v + 1; tri[t + 2] = v + 2; tri[t + 3] = v; tri[t + 4] = v + 2; tri[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Air lensa", vertices = pos, uv = corner, triangles = tri, bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f) };
            mesh.MarkDynamic();
            material = new Material(Resources.Load<Shader>("Feedback/Shaders/FxLensWater"));
            view = Fx.Renderer("Air lensa", host, mesh, material);
            view.SetActive(false);
        }

        /// <summary>0..1: kerasnya kejadian. Banyaknya air tetap diacak: kadang cuma beberapa tetes, kadang diguyur.</summary>
        public void Splash(float strength)
        {
            float roll = Random.value;
            float amount = (roll < 0.35f ? Random.Range(0.3f, 0.55f) : roll < 0.75f ? Random.Range(0.8f, 1.1f) : Random.Range(1.4f, 1.75f))
                           * (0.5f + 0.5f * Mathf.Clamp01(strength)) * Portion;
            float life = Random.Range(3f, 4f);
            int Count(float n) => Mathf.RoundToInt(n * amount * Random.Range(0.65f, 1.35f));

            // embun: bercak buram, ada yang hampir bulat dan ada yang melebar tak beraturan
            for (int i = Count(3.2f); i > 0; i--)
            {
                float w = Random.Range(0.13f, 0.27f);
                bool round = Random.value < 0.35f;
                Add(new Bead { kind = Kind.Fog, p = Edge(), w = w, h = w * (round ? 1f : Random.Range(0.55f, 1.8f)), angle = Random.Range(0f, 3.14f),
                    rough = round ? 0.06f : Random.Range(0.25f, 0.5f), life = life * Random.Range(0.85f, 1f) });
            }
            // butiran halus
            for (int i = Count(24f); i > 0; i--)
            {
                float r = Random.Range(0.004f, 0.011f) * DotSize;
                Add(new Bead { kind = Kind.Drop, p = Anywhere(), w = r, h = r, rough = 0.05f, life = Random.Range(1.6f, life) });
            }
            // tetes bulat
            for (int i = Count(8f); i > 0; i--)
            {
                float r = Random.Range(0.018f, 0.045f) * DotSize;
                Add(new Bead { kind = Kind.Drop, p = Anywhere(), w = r, h = r * Random.Range(1f, 1.2f), angle = Random.Range(-0.2f, 0.2f),
                    rough = Random.Range(0.02f, 0.08f), life = Random.Range(2.6f, life), slide = r > 0.03f * DotSize ? Random.Range(0f, 0.12f) : 0f });
            }
            // gumpalan tak beraturan: lonjong, penyok, sering bertumpuk dua-tiga
            for (int i = Count(4f); i > 0; i--)
            {
                Vector2 at = Edge();
                for (int k = Random.Range(1, 4); k > 0; k--)
                {
                    float w = Random.Range(0.035f, 0.085f) * DotSize;
                    Add(new Bead { kind = Kind.Drop, p = at, w = w, h = w * Random.Range(0.5f, 1.9f), angle = Random.Range(0f, 3.14f),
                        rough = Random.Range(0.3f, 0.65f), life = Random.Range(2.5f, life), slide = Random.Range(0f, 0.05f) });
                    at += Random.insideUnitCircle * w * 1.3f;
                }
            }
            // lelehan: satu tetes berat turun dan meninggalkan jejak
            for (int i = Count(2.4f); i > 0; i--)
            {
                float r = Random.Range(0.028f, 0.048f) * DotSize;
                var p = new Vector2((Random.value < 0.5f ? -1f : 1f) * Random.Range(0.6f, 0.93f) * aspect, Random.Range(0f, 0.9f));
                Add(new Bead { kind = Kind.Run, p = p, top = p.y, w = r, h = r * 1.3f, rough = 0.1f, life = life, slide = Random.Range(0.14f, 0.34f) });
            }
        }

        /// <summary>Tepi kiri atau kanan, sesekali bagian atas: tempat untuk bercak besar.</summary>
        Vector2 Edge() => Random.value < 0.75f
            ? new Vector2((Random.value < 0.5f ? -1f : 1f) * Random.Range(0.68f, 1.08f) * aspect, Random.Range(-0.9f, 0.95f))
            : new Vector2(Random.Range(-0.8f, 0.8f) * aspect, Random.Range(0.55f, 0.95f));

        /// <summary>Seluruh layar kecuali kotak tempat kucing.</summary>
        Vector2 Anywhere()
        {
            var p = new Vector2(Random.Range(-0.98f, 0.98f) * aspect, Random.Range(-0.95f, 0.95f));
            if (Mathf.Abs(p.x) < 0.45f * aspect && p.y > -0.75f && p.y < 0.15f) p.x = (p.x < 0f ? -1f : 1f) * Random.Range(0.5f, 0.98f) * aspect;
            return p;
        }

        void Add(Bead b)
        {
            b.seed = Random.value; b.alive = true;
            beads[next] = b;
            next = (next + 1) % Max;
        }

        public void Tick(float dt, Camera cam)
        {
            if (cam != null) { camera = cam; aspect = cam.aspect; }
            bool any = false;
            for (int i = 0; i < Max; i++)
            {
                ref var b = ref beads[i];
                if (!b.alive) continue;
                b.age += dt;
                if (b.age >= b.life) { b.alive = false; continue; }
                any = true;
                // turun tersendat: diam sebentar, lalu meluncur lagi, seperti air di kaca
                if (b.slide > 0f) b.p.y -= b.slide * dt * Mathf.Max(0f, 0.35f + Mathf.Sin(b.age * 4.5f + b.seed * 20f));
            }
            if (view.activeSelf != any) { view.SetActive(any); NeedScene(any); }
            if (!any) return;

            quads = 0;
            Draw(Kind.Fog); Draw(Kind.Run); Draw(Kind.Drop); // embun paling bawah, tetes paling atas
            for (int i = quads * 4; i < pos.Length; i++) { pos[i] = Vector3.zero; form[i] = Vector4.zero; }
            mesh.SetVertices(pos, 0, pos.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetUVs(0, corner); mesh.SetUVs(1, local); mesh.SetUVs(2, form); mesh.SetUVs(3, light);
        }

        void Draw(Kind pass)
        {
            for (int i = 0; i < Max; i++)
            {
                ref var b = ref beads[i];
                if (!b.alive) continue;
                float t = b.age / b.life, fade = Mathf.Clamp01(b.age / 0.07f);
                if (pass == Kind.Fog)
                {
                    if (b.kind == Kind.Fog) Quad(b.p, b.w, b.h, b.angle, 0f, b.rough, b.seed, fade * Mathf.Clamp01((1f - t) / 0.55f), Mathf.Clamp01(t * 1.5f - 0.35f), Grow, Grow);
                    continue;
                }
                fade *= Mathf.Clamp01((1f - t) / 0.35f);
                if (pass == Kind.Run)
                {
                    float half = (b.top - b.p.y) * 0.5f;
                    if (b.kind == Kind.Run && half > 0.005f) Quad(new Vector2(b.p.x, b.p.y + half), b.w, half, 0f, 2f, 0f, b.seed, fade, 0f, Grow * 1.4f, 1f);
                }
                else if (b.kind != Kind.Fog) Quad(b.p, b.w, b.h, b.angle, 1f, b.rough, b.seed, fade, 0f, Grow, Grow);
            }
        }

        void Quad(Vector2 centre, float w, float h, float angle, float kind, float rough, float seed, float fade, float dry, float growX, float growY)
        {
            if (quads >= MaxQuads) return;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), size = Mathf.Max(w, h);
            int v = quads++ * 4;
            for (int k = 0; k < 4; k++)
            {
                float x = (k < 2 ? -1f : 1f) * growX, y = (k == 1 || k == 2 ? 1f : -1f) * growY;
                var o = new Vector2(x * w * cos - y * h * sin, x * w * sin + y * h * cos);
                pos[v + k] = new Vector3((centre.x + o.x) / aspect, centre.y + o.y, 0f);
                corner[v + k] = new Vector2(x, y);
                // jarak dari pusat dalam uv layar, untuk pembiasan; arah tegak layar, untuk cahaya
                local[v + k] = new Vector4(o.x / aspect * 0.5f, o.y * 0.5f, seed, fade);
                form[v + k] = new Vector4(kind, rough, dry, 0f);
                light[v + k] = new Vector4(o.x / size, o.y / size, w / aspect * 0.5f, 0f);
            }
        }

        void NeedScene(bool needed)
        {
            if (camera != null) camera.GetUniversalAdditionalCameraData().requiresColorTexture = needed;
        }

        public void Reset()
        {
            for (int i = 0; i < Max; i++) beads[i].alive = false;
            view.SetActive(false); NeedScene(false);
        }

        public void Dispose() { Object.Destroy(material); Object.Destroy(mesh); }
    }
}

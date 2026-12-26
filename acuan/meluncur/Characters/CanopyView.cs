using UnityEngine;

namespace Acuan.Characters
{
    /// <summary>
    /// Paralayang bertelinga kucing. Sembilan tulang membentuk busur, jadi mengembang, bergelombang, dan
    /// menekuk saat belok tanpa menyentuh titik mesh. Tali ikut karena berbagi tulang dengan bahu dan tangan.
    /// </summary>
    internal sealed class CanopyView
    {
        const int Stations = 9;
        const float BackY = 1.05f, BackZ = -0.42f;
        readonly Rig rig; readonly int[] station = new int[Stations]; readonly int[] riser = new int[2], grip = new int[2];
        readonly Vector3[] rest = new Vector3[Stations]; readonly float[] restAngle = new float[Stations];
        readonly Vector3 center; Mesh plain, batik; bool usesBatik;
        Spring spread, height, roll; float time; string id;

        public Transform LeftTip { get; }
        public Transform RightTip { get; }
        public Transform Root => rig.root;
        /// <summary>Seberapa lebar kanopi terlihat saat ini, bisa sedikit di atas 1 saat memantul.</summary>
        public float Openness => spread.x;

        public CanopyView(Transform parent)
        {
            rig = new Rig("kanopi", parent); plain = rig.skin.sharedMesh;
            for (int i = 0; i < Stations; i++) { station[i] = rig.Index("c" + i); rest[i] = rig.RestPosition(station[i]); restAngle[i] = -Mathf.DeltaAngle(0f, rig.RestRotation(station[i]).eulerAngles.z); }
            center = rest[Stations / 2];
            for (int i = 0; i < 2; i++) { riser[i] = rig.Index(i == 0 ? "riserL" : "riserR"); grip[i] = rig.Index(i == 0 ? "gripL" : "gripR"); }
            LeftTip = CharacterFactory.Child("Ujung Kiri", rig[station[0]]).transform; RightTip = CharacterFactory.Child("Ujung Kanan", rig[station[Stations - 1]]).transform;
            LeftTip.localPosition = RightTip.localPosition = Vector3.back * 0.5f;
        }

        public bool SetStyle(string canopy)
        {
            if (canopy == id) return false;
            bool first = id == null; id = canopy; bool wantsBatik = canopy == "batik"; Mesh source = null;
            if (wantsBatik && batik == null) batik = CharacterFactory.Load<GameObject>("kanopi_batik").GetComponent<SkinnedMeshRenderer>().sharedMesh;
            if (first || wantsBatik != usesBatik) source = wantsBatik ? batik : plain;
            usesBatik = wantsBatik; rig.Paint(Coats.CanopyFor(canopy), source);
            return !first;
        }

        public void Hide() { spread.Set(0f); height.Set(0f); roll.Set(0f); rig.root.gameObject.SetActive(false); }

        /// <param name="open">State.canopy, 0..1.</param>
        /// <param name="swing">Putaran seluruh gantungan terhadap akar.</param>
        /// <param name="pull">-1..1, rem kiri/kanan ditarik.</param>
        public void Tick(float dt, float open, Quaternion swing, Vector3 pivot, float pull, float speed01, bool folding, Vector3 shoulderL, Vector3 shoulderR, Quaternion shoulders, Vector3 handL, Vector3 handR, Quaternion handRotL, Quaternion handRotR)
        {
            time += dt;
            // Satu pantulan besar saat mengembang; melipat cepat tanpa pantulan.
            float w = Mathf.Max(0f, spread.Step(Ease.Smooth(open), folding ? 3.2f : 2.3f, folding ? 0.95f : 0.42f, dt));
            float h = Mathf.Max(0f, height.Step(Ease.Smooth(open * 1.5f), folding ? 2.8f : 2.1f, folding ? 0.95f : 0.6f, dt));
            bool visible = w > 0.07f || (open > 0f && !folding); if (rig.root.gameObject.activeSelf != visible) rig.root.gameObject.SetActive(visible);
            if (!visible) return;

            float bend = roll.Step(pull, 1.6f, 0.45f, dt), flap = 0.018f + 0.05f * speed01, thin = Mathf.Clamp01(w);
            Vector3 c = Vector3.LerpUnclamped(new Vector3(0f, BackY, BackZ), center, h);
            for (int i = 0; i < Stations; i++)
            {
                float u = i / (Stations - 1f) * 2f - 1f, au = Mathf.Abs(u);
                Vector3 p = rest[i] - center;
                p.x *= Mathf.LerpUnclamped(0.06f, 1f, w); p.y *= Mathf.LerpUnclamped(0.35f, 1f, 2f - w) * Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(w * 1.7f)); // melebar = busur lebih datar, terlipat = gulungan kecil
                float ripple = Mathf.Sin(time * (3.1f + 13f * speed01) + u * 5f) * flap * (0.3f + au);
                float inside = Mathf.Max(0f, bend * u); // sisi dalam belokan ditarik turun dan ke belakang
                p.y += ripple - inside * 0.30f * au + Mathf.Max(0f, -bend * u) * 0.12f; p.z -= inside * 0.28f + (1f - thin) * au * 0.5f;
                var bone = rig[station[i]];
                Quaternion local = Quaternion.Euler(-inside * 14f + ripple * 60f, bend * 6f, -restAngle[i] * Mathf.LerpUnclamped(0.25f, 1f, 2f - Mathf.Max(w, 0.6f)));
                bone.localPosition = pivot + swing * (c + p - pivot); bone.localRotation = swing * local;
                float puff = 1f + Mathf.Sin(time * 2.2f + u * 3f) * 0.035f + (w - thin) * 0.8f;
                bone.localScale = new Vector3(Mathf.Lerp(0.12f, 1f, thin), Mathf.Lerp(0.25f, 1f, thin) * puff, Mathf.Lerp(0.18f, 1f, thin));
            }
            Place(riser[0], shoulderL, shoulders, h); Place(riser[1], shoulderR, shoulders, h); Place(grip[0], handL, handRotL, h); Place(grip[1], handR, handRotR, h);
        }

        void Place(int bone, Vector3 p, Quaternion r, float scale) { var t = rig[bone]; t.localPosition = p; t.localRotation = r; t.localScale = Vector3.one * Mathf.Clamp(scale * 2f, 0.01f, 1f); }

        public void Dispose() => rig.Dispose();
    }
}

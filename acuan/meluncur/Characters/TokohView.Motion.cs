using Acuan.Core;
using UnityEngine;

namespace Acuan.Characters
{
    public sealed partial class TokohView
    {
        enum Act { Ride, Finish, Idle }

        /// <summary>Isi satu pose. Tangan dan kaki kiri/kanan simetris kecuali diberi tambahan.</summary>
        enum P
        {
            HipX, HipY, HipZ, HipPitch, HipYaw, HipRoll, ChestPitch, ChestYaw, ChestRoll, HeadPitch, HeadYaw, HeadRoll,
            HandX, HandY, HandZ, /* selisih kiri-kanan */ HandSplit, HandZSplit, /* 1 = tangan menurut arah dunia, bukan dada */ HandFree,
            FootX, FootY, FootZ, FootPitch, FootSplit, TailPitch, TailYaw, TailCurl, TailSide, TailSwing, TailRate,
            EarBack, EarOut, EyeOpen, Happy, Mouth, BoardPitch, RigY, Count
        }

        const int Count = (int)P.Count, TailBones = 7;
        readonly float[] pose = new float[Count], want = new float[Count];
        int hips, chest, head, mouth, bag;
        readonly int[] ear = new int[2], arm = new int[2], hand = new int[2], leg = new int[2], foot = new int[2], cheek = new int[2], eye = new int[2], happy = new int[2], tail = new int[TailBones];
        readonly Quaternion[] armBind = new Quaternion[2], legBind = new Quaternion[2];
        readonly Vector3[] armRest = new Vector3[2], legRest = new Vector3[2], handAt = new Vector3[2], footAt = new Vector3[2]; readonly Quaternion[] footTurn = new Quaternion[2];
        float armLength, legLength; Vector3 bagRest;

        Act act; float actTime, time, hang, calm, look = -1f, lookAt = 14f, blinkAt = 2f, twitch, twitchAt = 4f, splash = -1f, wet, gladTime, yawnAt = 6f, showCanopy, swingPhase, fear;
        int twitchEar; bool delivered, wasAirborne; float lastCanopy, lastPitch, lastSpeed; GlideMode lastMode;
        Vector3 finishPoint, parcelFrom; float finishYaw;
        Spring squash, lean, bob, slope, legSway, legKick, tailYaw, tailLift, headLag, bodyRoll, hatJiggle;

        float this[P p] { get => want[(int)p]; set => want[(int)p] = value; }
        float Now(P p) => pose[(int)p];

        void FindBones()
        {
            hips = tokoh.Index("hips"); chest = tokoh.Index("chest"); head = tokoh.Index("head"); mouth = tokoh.Index("mouth"); bag = tokoh.Index("bag"); bagRest = tokoh.RestPosition(bag);
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "L" : "R";
                ear[i] = tokoh.Index("ear" + s); arm[i] = tokoh.Index("arm" + s); hand[i] = tokoh.Index("hand" + s); leg[i] = tokoh.Index("leg" + s); foot[i] = tokoh.Index("foot" + s); cheek[i] = tokoh.Index("cheek" + s); eye[i] = tokoh.Index("eye" + s); happy[i] = tokoh.Index("happy" + s);
                armBind[i] = tokoh.RestRotation(arm[i]); legBind[i] = tokoh.RestRotation(leg[i]);
                Vector3 a = tokoh.RestPosition(hand[i]) - tokoh.RestPosition(arm[i]); armLength = a.magnitude; armRest[i] = a / armLength;
                Vector3 l = tokoh.BindPosition(foot[i]) + Vector3.up * AnkleHeight - tokoh.BindPosition(leg[i]); legLength = l.magnitude; legRest[i] = l / legLength;
            }
            for (int i = 0; i < TailBones; i++) tail[i] = tokoh.Index("tail" + i);
        }
        const float AnkleHeight = 0.10f;

        void Snap()
        {
            squash.Set(1f); lean.Set(0f); bob.Set(0f); slope.Set(0f); legSway.Set(0f); legKick.Set(0f); tailYaw.Set(0f); tailLift.Set(0f); headLag.Set(0f); bodyRoll.Set(0f); hang = 0f; wasAirborne = false; gladTime = 0f;
            var s = Riding ? readout.State : default; lastPitch = s.pitch; lastSpeed = s.speed; lastMode = s.mode; lastCanopy = s.canopy;
            ClearBonk(s.lives);
            Choose(s, 0f); System.Array.Copy(want, pose, Count); Tick(0f);
        }

        bool Riding => act != Act.Idle && readout != null;

        // ---------- Pose tiap keadaan ----------
        void Base()
        {
            System.Array.Clear(want, 0, Count);
            this[P.HipY] = 0.40f; this[P.HipPitch] = 7f; this[P.HipYaw] = 9f; this[P.ChestPitch] = 3f; this[P.ChestYaw] = -3f; this[P.HeadPitch] = -7f; this[P.HeadYaw] = -6f;
            this[P.HandX] = 0.50f; this[P.HandY] = 0.04f; this[P.HandZ] = 0.08f; this[P.FootX] = 0.205f; this[P.FootZ] = 0.05f;
            this[P.TailPitch] = 44f; this[P.TailCurl] = 9f; this[P.TailSwing] = 9f; this[P.TailRate] = 0.55f; this[P.EyeOpen] = 1f; this[P.EarOut] = 0f;
        }

        void Hanging()
        {
            this[P.RigY] = 0.55f; this[P.HandFree] = 1f; this[P.HandX] = 0.33f; this[P.HandY] = 0.40f; this[P.HandZ] = 0.05f; this[P.HipYaw] = 0f; this[P.ChestYaw] = 0f; this[P.HeadYaw] = 0f;
            this[P.HipPitch] = -5f; this[P.ChestPitch] = 2f; this[P.HeadPitch] = -5f; this[P.HipY] = 0.44f; this[P.FootX] = 0.19f; this[P.FootY] = -0.06f; this[P.FootZ] = 0.02f; this[P.FootPitch] = 66f; this[P.FootSplit] = 0.035f;
            this[P.TailPitch] = -26f; this[P.TailYaw] = 34f; this[P.TailSide] = 5f; this[P.TailCurl] = 15f; this[P.TailSwing] = 13f; this[P.TailRate] = 0.45f; this[P.BoardPitch] = 14f; this[P.EarOut] = 4f;
        }

        void Choose(in GlideState s, float dt)
        {
            Base();
            if (act == Act.Idle) { ChooseIdle(dt); return; }
            if (readout == null) return;
            if (s.mode == GlideMode.Launch)
            {   // Regang tinggi, lalu mengayuh panik kecil saat jatuh sebelum paralayang terbuka
                float fall = Mathf.InverseLerp(4f, -30f, s.pitch); fear = Mathf.Lerp(fear, fall, Ease.Follow(5f, dt));
                this[P.HipY] = 0.50f; this[P.HipPitch] = -8f + fear * 16f; this[P.ChestPitch] = -8f; this[P.HeadPitch] = -12f; this[P.HandX] = 0.44f; this[P.HandY] = 0.36f - fear * 0.12f; this[P.HandZ] = 0.04f;
                this[P.HandSplit] = Mathf.Sin(time * 17f) * 0.16f * fear; this[P.HandZSplit] = Mathf.Cos(time * 17f) * 0.14f * fear;
                this[P.TailPitch] = 14f + fear * 40f; this[P.TailCurl] = 1f; this[P.TailSwing] = 16f * fear; this[P.TailRate] = 4f; this[P.EyeOpen] = 1.16f; this[P.Mouth] = 0.35f + 0.5f * fear; this[P.EarOut] = -5f;
                return;
            }
            fear = 0f;
            if (s.mode == GlideMode.Glide || s.mode == GlideMode.Dive || s.mode == GlideMode.Swoop)
            {
                Hanging(); float open = Mathf.Clamp01(s.canopy);
                if (s.mode == GlideMode.Dive)
                {   // Meluncur seperti roket: badan datar, telinga rebah, kaki tertarik ke belakang
                    float d = Mathf.InverseLerp(0f, -34f, s.pitch);
                    this[P.HipPitch] = Mathf.Lerp(10f, 58f, d); this[P.ChestPitch] = 8f; this[P.HeadPitch] = Mathf.Lerp(-8f, -46f, d); this[P.HandX] = 0.30f; this[P.HandY] = 0.33f; this[P.HandZ] = -0.06f;
                    this[P.FootY] = Mathf.Lerp(0f, 0.30f, d); this[P.FootZ] = Mathf.Lerp(0f, -0.40f, d); this[P.FootPitch] = Mathf.Lerp(66f, 104f, d); this[P.BoardPitch] = Mathf.Lerp(14f, 40f, d); this[P.HipY] = 0.52f;
                    this[P.TailPitch] = 6f; this[P.TailYaw] = 0f; this[P.TailSide] = 0f; this[P.TailCurl] = 3f; this[P.TailSwing] = 9f; this[P.TailRate] = 4.6f; this[P.EarBack] = 1f; this[P.EyeOpen] = 0.55f;
                }
                else if (s.mode == GlideMode.Swoop)
                {   // Mengayun naik: rebah ke belakang, kaki terlempar ke depan, bahagia
                    this[P.HipPitch] = -34f; this[P.ChestPitch] = -8f; this[P.HeadPitch] = 4f; this[P.HandX] = 0.36f; this[P.HandY] = 0.20f; this[P.HandZ] = 0.10f; this[P.FootZ] = 0.30f; this[P.FootY] = 0.03f; this[P.FootPitch] = 26f; this[P.BoardPitch] = -24f;
                    this[P.TailPitch] = -60f; this[P.TailCurl] = 16f; this[P.TailSwing] = 18f; this[P.TailRate] = 1.1f; this[P.Happy] = 1f; this[P.Mouth] = 0.9f; this[P.EarOut] = 8f;
                }
                if (open < 0.95f) { this[P.HandY] = 0.46f; this[P.HandX] = 0.28f; this[P.EyeOpen] = 1.15f; this[P.EarOut] = -6f; }
                return;
            }
            if (act == Act.Finish) { ChooseFinish(); return; }

            // Di atas air
            float fast = Mathf.InverseLerp(12f, 26f, s.speed);
            this[P.HipY] = Mathf.Lerp(0.40f, 0.355f, fast); this[P.HipPitch] += fast * 7f + Mathf.Max(0f, s.surfaceSlope) * 0.3f; this[P.HeadPitch] -= fast * 6f; this[P.EarBack] = fast * 0.55f; this[P.HandZ] -= fast * 0.10f;
            if (s.diving)
            {   // Menekan papan
                this[P.HipY] = 0.285f; this[P.HipPitch] = 25f; this[P.ChestPitch] = 8f; this[P.HeadPitch] = -27f; this[P.HandX] = 0.47f; this[P.HandY] = -0.02f; this[P.HandZ] = -0.20f; this[P.TailPitch] = 22f; this[P.TailCurl] = 4f; this[P.EarBack] = 0.75f; this[P.EyeOpen] = 0.75f;
            }
            float ahead = float.MaxValue; foreach (float z in fallZ) if (z > s.position.z) ahead = Mathf.Min(ahead, z - s.position.z);
            float pounce = Mathf.Max(ahead < s.speed * 1.5f ? 1f : 0f, s.diving ? Mathf.Clamp01((s.modeTime > 0.3f ? holdTime - 0.25f : 0f) * 4f) * 0.7f : 0f);
            if (pounce > 0f)
            {   // Ancang-ancang: pantat bergoyang seperti kucing hendak menerkam
                float wag = Mathf.Sin(time * 2f * Mathf.PI * 3.1f) * pounce;
                this[P.HipX] = wag * 0.10f; this[P.HipRoll] = wag * 14f; this[P.HipYaw] = 9f * (1f - pounce) + wag * 17f; this[P.HeadYaw] = -this[P.HipYaw]; this[P.HeadRoll] = -wag * 9f;
                this[P.HipY] = Mathf.Min(this[P.HipY], Mathf.Lerp(0.4f, 0.30f, pounce)); this[P.HipPitch] = Mathf.Max(this[P.HipPitch], 22f * pounce); this[P.HeadPitch] = -24f * pounce; this[P.TailPitch] = 58f; this[P.TailCurl] = 2f; this[P.TailSwing] = 22f; this[P.TailRate] = 3.1f; this[P.EarOut] = -5f;
            }
            else if (calm > 4.5f && look < 0f)
            {   // Duduk seperti roti di atas papan
                Loaf(); this[P.EyeOpen] = 0.55f;
            }
            if (s.stun > 0f || (splash >= 0f && splash < 1.05f))
            {   // Basah kuyup, lalu mengibas
                bool soaked = splash < 0.2f; this[P.HipY] = soaked ? 0.27f : 0.36f; this[P.HeadPitch] = soaked ? 24f : 6f; this[P.EarBack] = 0.4f; this[P.EarOut] = 34f; this[P.HandX] = soaked ? 0.36f : 0.52f; this[P.HandY] = soaked ? -0.24f : 0.10f; this[P.EyeOpen] = 0.08f; this[P.TailPitch] = soaked ? -20f : 40f; this[P.TailCurl] = 0f; this[P.Mouth] = 0f;
            }
        }
        float holdTime;

        void Loaf()
        {
            this[P.HipY] = 0.24f; this[P.HipPitch] = 6f; this[P.HipYaw] = 0f; this[P.ChestYaw] = 0f; this[P.HeadYaw] = 0f; this[P.ChestPitch] = 8f; this[P.HeadPitch] = -6f; this[P.HandX] = 0.13f; this[P.HandY] = -0.33f; this[P.HandZ] = 0.33f;
            this[P.FootX] = 0.24f; this[P.FootZ] = 0.20f; this[P.TailPitch] = -4f; this[P.TailYaw] = 46f; this[P.TailSide] = 17f; this[P.TailCurl] = 1f; this[P.TailSwing] = 5f; this[P.TailRate] = 0.4f;
        }

        void ChooseIdle(float dt)
        {
            Loaf();
            this[P.HipPitch] = -5f; this[P.HipY] = 0.27f; this[P.ChestPitch] = 1f; this[P.HeadPitch] = 3f + Mathf.Sin(time * 0.9f) * 2f; this[P.HandX] = 0.14f; this[P.HandY] = -0.44f; this[P.HandZ] = 0.36f; this[P.FootZ] = 0.26f; this[P.FootPitch] = -16f; this[P.FootX] = 0.27f;
            this[P.HeadYaw] = Mathf.Sin(time * 0.37f) * 9f; this[P.HeadRoll] = Mathf.Sin(time * 0.53f) * 5f; this[P.TailSwing] = 16f; this[P.TailRate] = 0.5f; this[P.TailPitch] = 14f; this[P.TailYaw] = 34f; this[P.TailCurl] = 7f;
            yawnAt -= dt;
            if (yawnAt < 0f)
            {   // Menguap pelan
                float y = Ease.Window(-yawnAt, 2.7f, 0.9f, 0.6f); this[P.Mouth] = y * 1.35f; this[P.HeadPitch] = -17f * y; this[P.EyeOpen] = 1f - 0.93f * y; this[P.EarBack] = 0.5f * y; this[P.ChestPitch] = -5f * y;
                if (yawnAt < -2.7f) yawnAt = 11f + Mathf.Repeat(time * 3.7f, 7f);
            }
            if (gladTime > 0f) { this[P.Happy] = 1f; this[P.Mouth] = 0.8f; this[P.HeadPitch] = -8f; this[P.EarOut] = 6f; this[P.HandX] = 0.46f; this[P.HandY] = 0.16f; this[P.HandZ] = 0.12f; }
        }

        void ChooseFinish()
        {
            float t = actTime; this[P.HipYaw] = 0f; this[P.ChestYaw] = 0f; this[P.HeadYaw] = 0f; this[P.HipPitch] = 2f; this[P.HeadPitch] = -5f; this[P.EarOut] = 4f; this[P.TailPitch] = 62f; this[P.TailCurl] = 8f; this[P.TailRate] = 1.6f; this[P.TailSwing] = 20f;
            if (t < HoldAt) { this[P.HandX] = 0.20f; this[P.HandY] = -0.10f; this[P.HandZ] = 0.30f; }
            else if (t < ThrowAt) { this[P.HipY] = 0.29f; this[P.HipPitch] = 14f; this[P.HeadPitch] = -14f; this[P.HandX] = 0.17f; this[P.HandY] = -0.10f; this[P.HandZ] = 0.40f; this[P.Happy] = 1f; }
            else if (t < ThrowAt + 0.30f) { this[P.HipY] = 0.47f; this[P.HipPitch] = -6f; this[P.HandX] = 0.24f; this[P.HandY] = 0.30f; this[P.HandZ] = 0.42f; this[P.Happy] = 1f; this[P.Mouth] = 1f; }
            else
            {   // Lompat-lompat girang sambil mengangkat tangan
                float c = Mathf.Repeat(t - ThrowAt, 3.4f), sway = Mathf.Sin(time * 8.5f); bool jump = c < 1.75f;
                this[P.Happy] = 1f; this[P.Mouth] = 0.9f; this[P.HandX] = jump ? 0.42f : 0.46f; this[P.HandY] = jump ? 0.42f : 0.24f; this[P.HandZ] = 0.08f; this[P.HandSplit] = sway * (jump ? 0.05f : 0.13f); this[P.ChestRoll] = sway * 7f; this[P.HeadRoll] = -sway * 9f; this[P.HipX] = sway * 0.03f; this[P.HipY] = 0.40f; this[P.HeadPitch] = -10f;
            }
        }
        const float HoldAt = 0.26f, ThrowAt = 0.62f, FlightTime = 0.60f;
        /// <summary>Tinggi lompatan akar badan saat penyerahan dan selebrasi.</summary>
        float FinishHop()
        {
            float t = actTime - ThrowAt; if (t < 0f) return 0f; if (t < 0.42f) return Ease.Hump(t / 0.42f) * 0.42f;
            t = Mathf.Repeat(t, 3.4f); if (t < 0.55f || t > 1.75f) return 0f; return Ease.Hump(Mathf.Repeat(t - 0.55f, 0.4f) / 0.4f) * 0.26f;
        }

        // ---------- Jalankan ----------
        internal void Tick(float dt)
        {
            if (tokoh == null) return;
            var s = Riding ? readout.State : default; time += dt; actTime += dt;
            bool air = s.Airborne; float speed01 = Mathf.InverseLerp(12f, 30f, s.speed);
            holdTime = s.diving && !air ? holdTime + dt : 0f;
            if (dt > 0f) { React(s, air, dt); Moods(s, air, dt); }
            Choose(s, dt);
            Daze();
            float follow = Ease.Follow(act == Act.Idle ? 6f : s.mode == GlideMode.Launch || splash >= 0f || act == Act.Finish ? 17f : 11f, dt);
            for (int i = 0; i < Count; i++) pose[i] = Mathf.Lerp(pose[i], want[i], follow);
            hang = Mathf.MoveTowards(hang, air && s.canopy > 0f ? 1f : 0f, dt * (air ? 4.5f : 9f)); float hung = Ease.Smooth(hang);

            // ---------- Pegas ----------
            float bank = s.bank, turn = Mathf.Clamp(bank / 40f, -1f, 1f);
            float leaning = lean.Step(bank, 2.6f, 0.55f, dt), rolling = bodyRoll.Step(bank, 1.15f, 0.42f, dt);
            float tilt = slope.Step(air ? Mathf.Clamp(s.pitch, -30f, 25f) * 0.8f : s.surfaceSlope, 3.4f, 0.6f, dt);
            float climb = Riding && dt > 0f ? Mathf.Clamp((Mathf.Sin(s.pitch * Mathf.Deg2Rad) * s.speed - Mathf.Sin(lastPitch * Mathf.Deg2Rad) * lastSpeed) / dt, -60f, 60f) : 0f;
            float knee = Mathf.Clamp(bob.Step(air ? 0f : climb * -0.0032f, 2.8f, 0.38f, dt), -0.14f, 0.08f);
            float swayX = legSway.Step(-bank * 0.55f, 0.75f, 0.28f, dt), swayZ = legKick.Step(Mathf.Clamp(climb * 0.35f, -16f, 16f), 0.8f, 0.3f, dt);
            float rudder = tailYaw.Step(Mathf.Clamp(s.steer, -1f, 1f) * 52f + turn * 16f, 1.7f, 0.35f, dt), lift = tailLift.Step(Mathf.Clamp(climb * -0.6f, -18f, 18f), 1.8f, 0.35f, dt);
            float sq = Mathf.Clamp(squash.Step(1f, 3.1f, 0.30f, dt), 0.55f, 1.4f);
            lastPitch = s.pitch; lastSpeed = s.speed; lastMode = s.mode; lastCanopy = s.canopy; wasAirborne = air;

            // ---------- Papan dan akar badan ----------
            float ripple = act == Act.Idle ? 0f : Mathf.Sin(time * 3.3f) * 0.018f + Mathf.Sin(time * 5.1f) * 0.008f * (1f + speed01);
            Quaternion surfTurn = Quaternion.Euler(-tilt + Mathf.Sin(time * 2.1f) * 1.2f, 0f, -leaning * 0.62f);
            Vector3 surfBoard = new Vector3(0f, BoardRest + ripple * (air ? 0f : 1f), 0f);
            Vector3 stand = surfBoard + surfTurn * new Vector3(0f, DeckHeight, 0f); Quaternion standTurn = Quaternion.Euler(-tilt * 0.42f, 0f, -leaning * 0.42f);

            // Gantungan: seluruh badan mengayun di bawah kanopi; kanopi miring dulu, badan menyusul.
            float dive01 = s.mode == GlideMode.Dive ? Mathf.InverseLerp(0f, -34f, s.pitch) : 0f;
            Vector3 pivot = new Vector3(0f, 2.3f, 0f);
            Quaternion swing = Quaternion.Euler(Mathf.Clamp(-s.pitch, -30f, 26f) * 0.32f, 0f, -rolling * 0.62f), wingTurn = Quaternion.Euler(Mathf.Clamp(-s.pitch, -26f, 40f) * 0.42f, 0f, -leaning * 0.60f);
            float bobbing = Mathf.Sin(time * 1.55f) * 0.05f;
            Vector3 hanging = pivot + swing * (new Vector3(0f, Now(P.RigY) + bobbing, 0f) - pivot);

            var body = tokoh.root; Vector3 origin = Vector3.Lerp(stand, hanging, hung); Quaternion facing = Quaternion.Slerp(standTurn, swing, hung);
            float idleHop = act == Act.Idle && gladTime > 0f ? Ease.Hump(1f - gladTime / 1.1f) * 0.16f : 0f;
            if (act == Act.Finish)
            {
                Vector3 d = transform.InverseTransformPoint(finishPoint); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                finishYaw = Mathf.LerpAngle(finishYaw, yaw, Ease.Follow(9f, dt)); facing *= Quaternion.Euler(0f, finishYaw, 0f); origin += Vector3.up * FinishHop();
            }
            else finishYaw = 0f;
            if (act == Act.Idle) origin = new Vector3(0f, idleHop, 0f);
            float shake = splash >= 0.2f && splash < 1.0f ? Ease.Window(splash - 0.2f, 0.8f, 0.08f, 0.25f) : 0f, shiver = Mathf.Sin(splash * 2f * Mathf.PI * 8.5f) * shake;
            body.localPosition = origin; body.localRotation = facing; body.localScale = new Vector3(1f + (1f - sq) * 0.55f, sq, 1f + (1f - sq) * 0.55f);

            // ---------- Batang badan ----------
            float carve = Mathf.Clamp(leaning / 40f, -1.3f, 1.3f) * (1f - hung);
            var pelvis = tokoh[hips]; pelvis.localPosition = new Vector3(Now(P.HipX) + carve * 0.09f, Now(P.HipY) + knee * (1f - hung) - Mathf.Abs(carve) * 0.05f, Now(P.HipZ));
            pelvis.localRotation = Quaternion.Euler(Now(P.HipPitch), Now(P.HipYaw) + shiver * 15f, Now(P.HipRoll) - carve * 13f);
            float breath = 1f + Mathf.Sin(time * 2.3f) * 0.012f; pelvis.localScale = Vector3.one;
            var torso = tokoh[chest]; torso.localRotation = Quaternion.Euler(Now(P.ChestPitch), Now(P.ChestYaw) - shiver * 24f, Now(P.ChestRoll) - carve * 10f - rolling * 0.12f * hung); torso.localScale = new Vector3(breath, 1f, breath);
            float turnHead = headLag.Step(Mathf.Clamp(s.steer, -1f, 1f) * 20f, 2.4f, 0.6f, dt), glance = Glance();
            var skull = tokoh[head]; torso.localRotation *= Quaternion.Euler(0f, glance * 42f, 0f); pelvis.localRotation *= Quaternion.Euler(0f, glance * 16f, 0f);
            float tremble = speed01 * (dive01 + (s.diving ? 0.3f : 0f));
            skull.localRotation = Quaternion.Euler(Now(P.HeadPitch) + Mathf.Abs(glance) * 7f + Mathf.Sin(time * 47f) * 0.9f * tremble, Now(P.HeadYaw) + turnHead + glance * 88f + shiver * 34f, Now(P.HeadRoll) + carve * 15f + rolling * 0.25f * hung + Mathf.Sin(time * 1.1f) * 2f - glance * 9f);

            Limbs(hung, carve, swayX, swayZ, surfBoard, surfTurn, ripple);
            Tail(rudder, lift, carve, shiver, hung);
            Face(tremble, shiver, dt);
            tokoh[bag].localRotation = Quaternion.Euler(0f, 0f, lift * 0.8f + shiver * 25f); tokoh[bag].localPosition = bagRest + Vector3.up * knee * -0.15f;

            // ---------- Kanopi ----------
            if (showCanopy > 0f || act != Act.Idle)
            {
                float open = act == Act.Idle ? Mathf.Clamp01(showCanopy * 2.5f) : s.canopy; showCanopy = Mathf.Max(0f, showCanopy - dt);
                bool mini = act == Act.Idle; canopy.Root.localScale = Vector3.one * (mini ? 0.30f : 1f); canopy.Root.localPosition = mini ? new Vector3(0f, 0.42f, -0.25f) : Vector3.zero;
                Quaternion toRoot = body.localRotation * pelvis.localRotation * torso.localRotation;
                if (mini) canopy.Tick(dt, open, Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.4f) * 4f), pivot, 0f, 0f, showCanopy <= 0.4f, MiniHook(-1f), MiniHook(1f), Quaternion.identity, MiniHook(-1.6f), MiniHook(1.6f), Quaternion.identity, Quaternion.identity);
                else canopy.Tick(dt, open, wingTurn, pivot, turn, speed01 * (0.35f + 0.65f * dive01), !air, Here(torso, new Vector3(-0.20f, 0.16f, -0.12f)), Here(torso, new Vector3(0.20f, 0.16f, -0.12f)), Quaternion.Slerp(toRoot, wingTurn, 0.65f), Here(tokoh[hand[0]], Vector3.zero), Here(tokoh[hand[1]], Vector3.zero), wingTurn, wingTurn);
                if (mini && showCanopy <= 0f && canopy.Openness < 0.04f) canopy.Hide();
            }

            for (int i = 0; i < passengers.Count; i++)
            {   // Penumpang ikut miring, sedikit terlambat dari Tokoh
                passengerLean[i] = Mathf.Lerp(passengerLean[i], leaning, Ease.Follow(5.5f - i, dt));
                passengers[i].localRotation = Quaternion.Euler(Mathf.Clamp(climb * -0.12f, -8f, 8f), i == 2 ? 0f : (i == 0 ? -14f : 12f), (passengerLean[i] - leaning) * -0.9f - passengerLean[i] * 0.45f);
            }
            if (act == Act.Finish) Deliver();
            Soak(dt);
            AnimateBonk(dt);
        }

        static Vector3 MiniHook(float x) => new Vector3(0.27f * x, 2.0f, 0f);
        Vector3 Here(Transform t, Vector3 p) => transform.InverseTransformPoint(t.TransformPoint(p));

        /// <summary>Kejadian dibaca dari perubahan State, bukan dari GameEvents, supaya Tokoh bisa dipakai di mana saja.</summary>
        void React(in GlideState s, bool air, float dt)
        {
            if (splash >= 0f) { splash += dt; if (splash > 1.3f) splash = -1f; }
            if (Riding) { if (s.lives < lastLives) Bonk(s.lives <= 0); lastLives = s.lives; }
            if (wasAirborne && !air && act != Act.Idle)
            {
                float hit = Mathf.Max(0f, -Mathf.Sin(lastPitch * Mathf.Deg2Rad) * lastSpeed);
                if (s.stun > 0f) { splash = 0f; wet = 1f; squash.v = -11f; } else squash.v = -Mathf.Clamp(1.5f + hit * 0.35f, 1.5f, 6.5f);
                bob.v -= Mathf.Clamp(hit * 0.10f, 0.2f, 1.1f); tailLift.v += 160f; foreach (var k in passengerViews) k.Cheer();
            }
            if (!wasAirborne && air) { squash.v = 4.2f; tailLift.v -= 120f; }
            if (lastCanopy <= 0f && s.canopy > 0f && air) { squash.v = 6f; legKick.v = 150f; tailLift.v = -260f; twitch = 0.45f; } // hentakan saat kanopi terbuka
            if (s.mode == GlideMode.Swoop && lastMode != GlideMode.Swoop) { squash.v = -3f; legKick.v = 120f; }
        }

        void Moods(in GlideState s, bool air, float dt)
        {
            gladTime = Mathf.Max(0f, gladTime - dt); swingPhase += dt * Now(P.TailRate) * 2f * Mathf.PI;
            bool still = act == Act.Ride && readout != null && Mathf.Abs(s.steer) < 0.12f && !s.diving && s.stun <= 0f && s.mode != GlideMode.Launch;
            calm = still && !air && Mathf.Abs(s.surfaceSlope) < 3.5f && s.speed < 14.5f ? calm + dt : 0f;
            // Menengok ke kamera saat tenang
            if (look >= 0f) { look += dt * (still ? 1f : 3f); if (look > GlanceTime) { look = -1f; lookAt = 15f + Mathf.Repeat(time * 7.3f, 10f); } }
            else if (still && s.mode != GlideMode.Swoop) { lookAt -= dt; if (lookAt <= 0f) { look = 0f; twitch = 0.45f; } }
            twitch = Mathf.Max(0f, twitch - dt); twitchAt -= dt; if (twitchAt <= 0f) { twitch = 0.4f; twitchAt = 3f + Mathf.Repeat(time * 2.9f, 4f); twitchEar = 1 - twitchEar; }
            blinkAt -= dt; if (blinkAt < -0.13f) blinkAt = 2.2f + Mathf.Repeat(time * 1.9f, 2.6f);
        }
        const float GlanceTime = 1.9f;
        float Glance() => look < 0f ? 0f : Ease.Window(look, GlanceTime, 0.35f, 0.4f) * (twitchEar == 0 ? 1f : -1f);

        void Limbs(float hung, float carve, float swayX, float swayZ, Vector3 boardAt, Quaternion boardTurn, float ripple)
        {
            var body = tokoh.root; var torso = tokoh[chest]; var pelvis = tokoh[hips];
            Quaternion fromBody = Quaternion.Inverse(body.localRotation), chestTurn = pelvis.localRotation * torso.localRotation;
            float free = Now(P.HandFree);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f; Vector3 shoulder = tokoh.RestPosition(arm[i]);
                Vector3 h = new Vector3(Now(P.HandX) * side, Now(P.HandY) + side * Now(P.HandSplit) - carve * side * 0.13f, Now(P.HandZ) + side * Now(P.HandZSplit));
                // Rem: tangan sisi belokan turun
                h.y -= hung * Mathf.Max(0f, side * readoutSteer()) * 0.17f;
                Vector3 reach = Vector3.Lerp(h - shoulder, Quaternion.Inverse(chestTurn) * h, free);
                float stretch = Mathf.Clamp(reach.magnitude / armLength, 0.55f, 1.75f); Vector3 dir = reach.normalized;
                Quaternion q = Quaternion.FromToRotation(armRest[i], dir) * armBind[i]; float thin = 1f / Mathf.Sqrt(Mathf.Lerp(1f, stretch, 0.7f));
                var a = tokoh[arm[i]]; a.localRotation = q; a.localScale = new Vector3(thin, thin, stretch);
                var w = tokoh[hand[i]]; w.localPosition = shoulder + dir * (stretch * armLength); w.localRotation = q; handAt[i] = w.localPosition;
            }

            // Kaki: menapak papan, atau menggantung dan berayun
            Quaternion dangle = Quaternion.Euler(swayZ, 0f, swayX); Vector3 hipCenter = pelvis.localPosition;
            bool standing = act != Act.Ride; Vector3 toes = Vector3.zero; Quaternion hangFoot = Quaternion.identity;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f; Vector3 slot = new Vector3(Now(P.FootX) * side, DeckHeight, Now(P.FootZ));
                Vector3 onBoard = fromBody * (boardAt + boardTurn * slot - body.localPosition); Quaternion boardFoot = fromBody * boardTurn;
                if (standing) { onBoard = new Vector3(slot.x, Now(P.FootY), slot.z); boardFoot = Quaternion.Euler(Now(P.FootPitch), side * 14f, 0f); }
                Vector3 free3 = new Vector3(Now(P.FootX) * side, Now(P.FootY) + side * Now(P.FootSplit) * Mathf.Sin(time * 1.9f), Now(P.FootZ));
                free3 = hipCenter + dangle * (free3 - hipCenter); Quaternion freeTurn = dangle * Quaternion.Euler(Now(P.FootPitch) + Mathf.Sin(time * 1.9f + i * 2f) * 6f, 0f, 0f);
                Vector3 at = Vector3.Lerp(onBoard, free3, hung); Quaternion turn = Quaternion.Slerp(boardFoot, freeTurn, hung);
                var f = tokoh[foot[i]]; f.localPosition = at; f.localRotation = turn; footAt[i] = at; footTurn[i] = turn; toes += (at + turn * new Vector3(0f, 0f, 0.13f)) * 0.5f; if (i == 0) hangFoot = turn; 
                Vector3 joint = tokoh.RestPosition(leg[i]), ankle = Quaternion.Inverse(pelvis.localRotation) * (at + turn * Vector3.up * AnkleHeight - pelvis.localPosition) - joint;
                float stretch = Mathf.Clamp(ankle.magnitude / legLength, 0.35f, 2.1f), thin = 1f / Mathf.Sqrt(Mathf.Lerp(1f, stretch, 0.55f));
                var l = tokoh[leg[i]]; l.localRotation = Quaternion.FromToRotation(legRest[i], ankle.normalized) * legBind[i]; l.localScale = new Vector3(thin, thin, stretch);
            }

            // Papan tergantung pada tali di ujung jari kaki
            Quaternion loose = body.localRotation * dangle * Quaternion.Euler(Now(P.BoardPitch) + Mathf.Sin(time * 1.3f) * 3f, 0f, Mathf.Sin(time * 1.1f) * 4f);
            Vector3 looseAt = body.localPosition + body.localRotation * toes + loose * new Vector3(0f, -0.075f, -0.115f);
            if (act == Act.Idle) { board.localPosition = new Vector3(-0.92f, 1.12f, -0.42f); board.localRotation = Quaternion.Euler(-84f, 0f, 0f) * Quaternion.Euler(0f, 10f, 180f); }
            else { board.localPosition = Vector3.Lerp(boardAt, looseAt, hung); board.localRotation = Quaternion.Slerp(boardTurn, loose, hung); }
        }
        float readoutSteer() => Riding ? readout.State.steer : 0f;

        void Tail(float rudder, float lift, float carve, float shiver, float hung)
        {
            float swing = Now(P.TailSwing), curl = Now(P.TailCurl), side = Now(P.TailSide);
            for (int i = 0; i < TailBones; i++)
            {
                float wave = Mathf.Sin(swingPhase - i * 0.55f) * swing * (0.35f + i * 0.13f), whip = i / (TailBones - 1f);
                if (i == 0) tokoh[tail[0]].localRotation = Quaternion.Euler(Now(P.TailPitch) + lift, Now(P.TailYaw) + rudder * 0.55f + wave + shiver * 30f, 0f);
                else tokoh[tail[i]].localRotation = Quaternion.Euler(curl + lift * 0.18f + Mathf.Cos(swingPhase * 0.7f - i * 0.5f) * swing * 0.12f, side + rudder * 0.13f + wave * 0.55f - shiver * 14f * whip, 0f);
                float puff = 1f + Mathf.Clamp01(fear * 1.2f) * 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(whip * 0.8f + 0.2f)); tokoh[tail[i]].localScale = new Vector3(i == 0 ? puff : 1f, i == 0 ? puff : 1f, 1f);
            }
        }

        void Face(float tremble, float shiver, float dt)
        {
            float glad = Mathf.Max(Now(P.Happy), Ease.Smooth(gladTime * 4f)), open = Now(P.EyeOpen) * (blinkAt < 0f ? 0.1f : 1f);
            bool smiling = glad > 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, jitter = Mathf.Sin(time * 61f + i * 2f) * tremble, flick = twitch > 0f && (i == twitchEar || look >= 0f) ? Mathf.Sin(twitch * 42f) * 13f * Mathf.Min(1f, twitch * 5f) : 0f;
                tokoh[ear[i]].localRotation = Quaternion.Euler(-62f * Now(P.EarBack) + jitter * 5f, side * -14f * Now(P.EarBack), -side * (Now(P.EarOut) + 14f * Now(P.EarBack) + flick) + shiver * 26f);
                tokoh[eye[i]].localScale = smiling ? Vector3.zero : new Vector3(1f, Mathf.Max(0.08f, open), 1f); tokoh[happy[i]].localScale = smiling ? Vector3.one : Vector3.zero;
                tokoh[cheek[i]].localPosition = tokoh.RestPosition(cheek[i]) + new Vector3(side * (0.012f * tremble + 0.012f * jitter), 0.012f * Mathf.Sin(time * 53f + i) * tremble, -0.03f * tremble) + Vector3.right * shiver * 0.03f;
            }
            float m = Now(P.Mouth); tokoh[mouth].localScale = m < 0.06f ? Vector3.zero : new Vector3(0.75f + 0.25f * m, m, 1f);
        }

        void Deliver()
        {
            if (delivered) return;
            float t = actTime;
            if (t < HoldAt * 0.6f) return;
            if (parcel == null || !parcel.gameObject.activeSelf) ShowParcel(true);
            Vector3 l = tokoh[hand[0]].position, r = tokoh[hand[1]].position, held = (l + r) * 0.5f + tokoh.root.forward * 0.10f + Vector3.up * 0.08f;
            if (t < ThrowAt) { parcel.SetPositionAndRotation(held, tokoh.root.rotation); parcel.localScale = Vector3.one * Ease.Smooth((t - HoldAt * 0.6f) / 0.16f); parcelFrom = held; return; }
            float u = (t - ThrowAt) / FlightTime;
            if (u >= 1f) { delivered = true; ShowParcel(false); return; }
            Vector3 to = finishPoint + Vector3.up * 1.05f; Vector3 back = parcelFrom - to; back.y = 0f; to += back.normalized * 0.55f;
            parcel.position = Vector3.Lerp(parcelFrom, to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.25f); parcel.rotation = tokoh.root.rotation * Quaternion.Euler(u * 360f, 0f, 0f);
        }

        /// <summary>Bulu menggelap saat basah lalu kering setelah mengibas.</summary>
        void Soak(float dt)
        {
            if (wet <= 0f) return;
            if (splash > 0.25f || splash < 0f) wet = Mathf.Max(0f, wet - dt * 1.1f);
            if (wet <= 0f) { tokoh.skin.SetPropertyBlock(null); return; }
            tint.SetColor(BaseColor, Color.Lerp(Color.white, new Color(0.60f, 0.66f, 0.80f), Ease.Smooth(wet))); tokoh.skin.SetPropertyBlock(tint);
        }
    }
}

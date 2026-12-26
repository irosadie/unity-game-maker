using System.Collections.Generic;
using Example.Core;
using UnityEngine;

namespace Example.Characters
{
    /// <summary>
    /// Hero, board and paraglider. This file handles object setup, costume and passengers;
    /// all motion lives in HeroView.Motion.cs.
    /// </summary>
    public sealed partial class HeroView : MonoBehaviour, ICharacterView
    {
        const int MaxPassengers = 4;
        const float DeckHeight = 0.055f, BoardRest = 0.05f;
        /// <summary>The first two passengers sit on the tail of the board so the camera sees them, the rest on the nose.</summary>
        static readonly Vector3[] Seats = { new Vector3(-0.15f, 0.075f, -0.66f), new Vector3(0.16f, 0.09f, -0.80f), new Vector3(0.02f, 0.10f, 0.66f), new Vector3(-0.02f, 0.075f, -1.0f) };

        IGlideReadout readout;
        Rig hero; CanopyView canopy;
        Transform board, parcel; MeshFilter boardMesh, hat;
        readonly List<Transform> passengers = new List<Transform>(MaxPassengers);
        readonly List<KittenView> passengerViews = new List<KittenView>(MaxPassengers);
        readonly float[] passengerLean = new float[MaxPassengers];
        CosmeticLoadout worn;
        MaterialPropertyBlock tint;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        float[] fallZ = System.Array.Empty<float>();

        public Transform Root => transform;
        public Transform Head => hero[head];
        public Transform LeftTip => canopy.LeftTip;
        public Transform RightTip => canopy.RightTip;

        void Awake() { if (hero == null) Build(); GameEvents.MissionStarted += OnMission; }

        /// <summary>Called by Awake; the photo studio in the Editor calls it itself.</summary>
        internal void Build()
        {
            boardMesh = CharacterFactory.Prop("Board", transform, null, "Gear"); board = boardMesh.transform;
            hero = new Rig("hero", transform); canopy = new CanopyView(transform); tint = new MaterialPropertyBlock();
            FindBones(); SetCosmetics(CosmeticLoadout.Default); ResetPose();
        }

        public void Bind(IGlideReadout source) { readout = source; ResetPose(); }

        /// <summary>Waterfall lip positions are read from the mission data, for the wind-up wiggle.</summary>
        void OnMission(MissionDefinition mission)
        {
            int n = 0; foreach (var s in mission.segments) if (s.type == "falls") n++;
            fallZ = new float[n]; n = 0; float z = 0f;
            foreach (var s in mission.segments) { bool falls = s.type == "falls"; if (falls) fallZ[n++] = z; z += falls ? RouteProfile.FallsLength : Mathf.Max(20f, s.length); }
        }

        // ---------- Costume ----------
        public void SetCosmetics(in CosmeticLoadout l)
        {
            if (hero == null) Build();
            string fur = l.fur ?? "orange", hatId = l.hat != null && Coats.Hats.Contains(l.hat) ? l.hat : "none";
            string boardId = l.board != null && Coats.Boards.Contains(l.board) ? l.board : "coconut";
            if (worn.fur != fur) hero.Paint(Coats.Hero(fur));
            if (worn.board != boardId) boardMesh.sharedMesh = CharacterFactory.Load<Mesh>("board_" + boardId);
            if (worn.hat != hatId)
            {
                if (hat == null) { hat = CharacterFactory.Prop("Hat", hero[head], null, "Gear"); hat.transform.localPosition = -hero.BindPosition(head); }
                hat.gameObject.SetActive(hatId != "none");
                if (hatId != "none") hat.sharedMesh = CharacterFactory.Load<Mesh>("hat_" + hatId);
            }
            bool newCanopy = canopy.SetStyle(l.canopy ?? "caramel");
            if (newCanopy && act == Act.Idle) showCanopy = 3.2f; // wardrobe: a tiny canopy appears for a moment
            if (act == Act.Idle && worn.fur != null && (worn.fur != fur || worn.hat != hatId || worn.board != boardId)) { squash.v += 3.2f; gladTime = 1.1f; }
            worn = new CosmeticLoadout { fur = fur, board = boardId, hat = hatId, canopy = l.canopy ?? "caramel", trail = l.trail };
        }

        // ---------- Passengers ----------
        public void AddPassenger(string kittenId)
        {
            if (passengers.Count >= MaxPassengers) return;
            int i = passengers.Count; var go = CharacterFactory.Child("Passenger " + kittenId, board); var k = go.AddComponent<KittenView>(); k.Build(kittenId); k.RideAlong();
            go.transform.localPosition = Seats[i]; go.transform.localScale = Vector3.one * 0.52f;
            passengers.Add(go.transform); passengerViews.Add(k); passengerLean[i] = 0f; gladTime = 1.4f; twitch = 0.45f;
        }

        public void ClearPassengers()
        {
            foreach (var p in passengers) if (p != null) CharacterFactory.Discard(p.gameObject);
            passengers.Clear(); passengerViews.Clear();
        }

        // ---------- Acting ----------
        public void PlayFinish(Vector3 lookAt) { act = Act.Finish; actTime = 0f; finishPoint = lookAt; delivered = false; ShowParcel(false); foreach (var k in passengerViews) k.RideAlong(); }

        public void PlayIdle()
        {
            act = Act.Idle; actTime = 0f; canopy.Hide(); ShowParcel(false); showCanopy = 0f; yawnAt = 6f; ClearPassengers(); Snap();
        }

        public void ResetPose()
        {
            act = Act.Ride; actTime = 0f; canopy.Hide(); ShowParcel(false); showCanopy = 0f; wet = 0f; splash = -1f; look = -1f; lookAt = 14f; calm = 0f; ClearPassengers(); Snap();
        }

        void ShowParcel(bool on)
        {
            if (parcel == null) { if (!on) return; parcel = CharacterFactory.Prop("Package", transform, CharacterFactory.Load<Mesh>("package"), "Fur").transform; }
            parcel.gameObject.SetActive(on);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        void OnDestroy() { GameEvents.MissionStarted -= OnMission; hero?.Dispose(); canopy?.Dispose(); DisposeBonk(); }
    }
}

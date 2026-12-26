using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Characters
{
    /// <summary>
    /// Tokoh, papan, dan paralayang. Berkas ini mengurus susunan benda, kostum, dan penumpang;
    /// semua gerak ada di TokohView.Motion.cs.
    /// </summary>
    public sealed partial class TokohView : MonoBehaviour, ICharacterView
    {
        const int MaxPassengers = 4;
        const float DeckHeight = 0.055f, BoardRest = 0.05f;
        /// <summary>Dua penumpang pertama di ekor papan supaya terlihat kamera, sisanya di hidung papan.</summary>
        static readonly Vector3[] Seats = { new Vector3(-0.15f, 0.075f, -0.66f), new Vector3(0.16f, 0.09f, -0.80f), new Vector3(0.02f, 0.10f, 0.66f), new Vector3(-0.02f, 0.075f, -1.0f) };

        IGlideReadout readout;
        Rig tokoh; CanopyView canopy;
        Transform board, parcel; MeshFilter boardMesh, hat;
        readonly List<Transform> passengers = new List<Transform>(MaxPassengers);
        readonly List<KittenView> passengerViews = new List<KittenView>(MaxPassengers);
        readonly float[] passengerLean = new float[MaxPassengers];
        CosmeticLoadout worn;
        MaterialPropertyBlock tint;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        float[] fallZ = System.Array.Empty<float>();

        public Transform Root => transform;
        public Transform Head => tokoh[head];
        public Transform LeftTip => canopy.LeftTip;
        public Transform RightTip => canopy.RightTip;

        void Awake() { if (tokoh == null) Build(); GameEvents.MissionStarted += OnMission; }

        /// <summary>Dipanggil Awake; studio foto di Editor memanggilnya sendiri.</summary>
        internal void Build()
        {
            boardMesh = CharacterFactory.Prop("Papan", transform, null, "Perlengkapan"); board = boardMesh.transform;
            tokoh = new Rig("tokoh", transform); canopy = new CanopyView(transform); tint = new MaterialPropertyBlock();
            FindBones(); SetCosmetics(CosmeticLoadout.Default); ResetPose();
        }

        public void Bind(IGlideReadout source) { readout = source; ResetPose(); }

        /// <summary>Letak bibir air terjun dibaca dari data misi, untuk ancang-ancang goyang pantat.</summary>
        void OnMission(MissionDefinition mission)
        {
            int n = 0; foreach (var s in mission.segments) if (s.type == "falls") n++;
            fallZ = new float[n]; n = 0; float z = 0f;
            foreach (var s in mission.segments) { bool falls = s.type == "falls"; if (falls) fallZ[n++] = z; z += falls ? RouteProfile.FallsLength : Mathf.Max(20f, s.length); }
        }

        // ---------- Kostum ----------
        public void SetCosmetics(in CosmeticLoadout l)
        {
            if (tokoh == null) Build();
            string fur = l.fur ?? "oranye", hatId = l.hat != null && Coats.Hats.Contains(l.hat) ? l.hat : "none";
            string boardId = l.board != null && Coats.Boards.Contains(l.board) ? l.board : "kelapa";
            if (worn.fur != fur) tokoh.Paint(Coats.Tokoh(fur));
            if (worn.board != boardId) boardMesh.sharedMesh = CharacterFactory.Load<Mesh>("papan_" + boardId);
            if (worn.hat != hatId)
            {
                if (hat == null) { hat = CharacterFactory.Prop("Topi", tokoh[head], null, "Perlengkapan"); hat.transform.localPosition = -tokoh.BindPosition(head); }
                hat.gameObject.SetActive(hatId != "none");
                if (hatId != "none") hat.sharedMesh = CharacterFactory.Load<Mesh>("topi_" + hatId);
            }
            bool newCanopy = canopy.SetStyle(l.canopy ?? "karamel");
            if (newCanopy && act == Act.Idle) showCanopy = 3.2f; // lemari: kanopi mungil muncul sebentar
            if (act == Act.Idle && worn.fur != null && (worn.fur != fur || worn.hat != hatId || worn.board != boardId)) { squash.v += 3.2f; gladTime = 1.1f; }
            worn = new CosmeticLoadout { fur = fur, board = boardId, hat = hatId, canopy = l.canopy ?? "karamel", trail = l.trail };
        }

        // ---------- Penumpang ----------
        public void AddPassenger(string kittenId)
        {
            if (passengers.Count >= MaxPassengers) return;
            int i = passengers.Count; var go = CharacterFactory.Child("Penumpang " + kittenId, board); var k = go.AddComponent<KittenView>(); k.Build(kittenId); k.RideAlong();
            go.transform.localPosition = Seats[i]; go.transform.localScale = Vector3.one * 0.52f;
            passengers.Add(go.transform); passengerViews.Add(k); passengerLean[i] = 0f; gladTime = 1.4f; twitch = 0.45f;
        }

        public void ClearPassengers()
        {
            foreach (var p in passengers) if (p != null) CharacterFactory.Discard(p.gameObject);
            passengers.Clear(); passengerViews.Clear();
        }

        // ---------- Lakon ----------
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
            if (parcel == null) { if (!on) return; parcel = CharacterFactory.Prop("Paket", transform, CharacterFactory.Load<Mesh>("paket"), "Bulu").transform; }
            parcel.gameObject.SetActive(on);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        void OnDestroy() { GameEvents.MissionStarted -= OnMission; tokoh?.Dispose(); canopy?.Dispose(); DisposeBonk(); }
    }
}

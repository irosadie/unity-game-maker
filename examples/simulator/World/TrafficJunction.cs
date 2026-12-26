using System;
using UnityEngine;

namespace Example
{
    public enum SignalColor { Red, Amber, Green }

    public sealed class TrafficJunction : MonoBehaviour
    {
        public VehicleRig player;
        public MeshRenderer[] northSouthLamps;
        public MeshRenderer[] eastWestLamps;
        public TextMesh[] countdowns;
        public float stopLine = 9.6f;
        public const float Cycle = 37;
        float clock;
        int second = -1;
        SignalColor northSouth, eastWest;
        Vector3 previousPosition;
        bool first;
        public event Action RedLightCrossed;

        void OnEnable()
        {
            clock = 0;
            first = true;
            second = -1;
            Refresh();
        }

        public SignalColor ColorFor(bool axisNorthSouth)
        {
            if (axisNorthSouth)
            {
                if (clock < 13) return SignalColor.Green;
                if (clock < 16) return SignalColor.Amber;
            }
            else
            {
                if (clock >= 18 && clock < 31) return SignalColor.Green;
                if (clock >= 31 && clock < 34) return SignalColor.Amber;
            }
            return SignalColor.Red;
        }

        /// Seconds until the given axis turns green again, or zero while it is not red.
        public float RedSecondsLeft(bool axisNorthSouth)
        {
            if (ColorFor(axisNorthSouth) != SignalColor.Red) return 0;
            return axisNorthSouth ? Cycle - clock : Mathf.Repeat(18 - clock, Cycle);
        }

        void FixedUpdate()
        {
            clock = Mathf.Repeat(clock + Time.fixedDeltaTime, Cycle);
            Refresh();
            Vector3 point = player.transform.position + player.transform.forward * VehicleRig.HalfLength;
            // Left-hand traffic: northbound cars keep to -x, but eastbound cars keep to +z, so that axis is mirrored.
            if (!first && (CrossedRed(previousPosition.z, point.z, point.x, northSouth) ||
                           CrossedRed(previousPosition.x, point.x, -point.z, eastWest)))
                RedLightCrossed?.Invoke();
            first = false;
            previousPosition = point;
        }

        public bool CrossedRed(float previous, float current, float lane, SignalColor color)
        {
            if (color != SignalColor.Red || Mathf.Abs(current - previous) > 5) return false;
            return (lane < -.22f && lane > -5.6f && previous < -stopLine && current >= -stopLine) ||
                   (lane > .22f && lane < 5.6f && previous > stopLine && current <= stopLine);
        }

        void Refresh()
        {
            var ns = ColorFor(true);
            var ew = ColorFor(false);
            int frame = Mathf.FloorToInt(clock);
            if (second == frame && northSouth == ns && eastWest == ew) return;
            second = frame;
            northSouth = ns;
            eastWest = ew;
            ShowLamps(northSouthLamps, ns);
            ShowLamps(eastWestLamps, ew);
            float nextNs = clock < 13 ? 13 : clock < 16 ? 16 : Cycle;
            float nextEw = clock < 18 ? 18 : clock < 31 ? 31 : clock < 34 ? 34 : Cycle + 18;
            for (int i = 0; i < countdowns.Length; i++)
                countdowns[i].text = Mathf.CeilToInt((i < 2 ? nextNs : nextEw) - clock).ToString("00");
        }

        static void ShowLamps(MeshRenderer[] banks, SignalColor color)
        {
            for (int i = 0; i < banks.Length; i++) banks[i].enabled = i % 3 == (int)color;
        }
    }
}

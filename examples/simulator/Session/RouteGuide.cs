using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    public enum RouteTurn { Straight, Left, Right, Finish }

    /// Spoken, turn-by-turn guidance around the training loop. The line always stays in the left lane.
    public sealed class RouteGuide
    {
        readonly struct Step
        {
            public readonly Vector3 Node;
            public readonly RouteTurn Turn;
            public readonly string Text;

            public Step(float x, float z, RouteTurn turn, string text)
            {
                Node = new Vector3(x, 0, z);
                Turn = turn;
                Text = text;
            }
        }

        const float Spacing = 1.5f;
        static readonly Step[] Steps =
        {
            new(0, 0, RouteTurn.Straight, "Straight on at the traffic lights"), new(0, 112, RouteTurn.Right, "Turn right onto the village road"),
            new(128, 112, RouteTurn.Right, "Follow the road to the right"), new(128, 0, RouteTurn.Straight, "Straight past the T-junction"),
            new(128, -112, RouteTurn.Right, "Turn right onto the main road"), new(0, -112, RouteTurn.Right, "Turn right toward the city"),
            new(-2.6f, -46, RouteTurn.Finish, "Destination ahead")
        };
        readonly List<Vector3> path = new();
        readonly int[] stepIndex = new int[7];
        int at;
        public int StepNumber { get; private set; }
        public int StepCount => Steps.Length;
        public bool Finished => StepNumber >= Steps.Length;
        public RouteTurn Turn => Finished ? RouteTurn.Finish : Steps[StepNumber].Turn;
        public string Text => Finished ? "Route finished" : OffRoute ? "Return to the guide line" : Steps[StepNumber].Text;
        public float Distance => Finished ? 0 : Mathf.Max(0, (stepIndex[StepNumber] - at) * Spacing);
        public bool OffRoute { get; private set; }
        public IReadOnlyList<Vector3> Path => path;

        public RouteGuide()
        {
            var corners = new[]
            {
                new Vector3(-2.6f, 0, -44), new Vector3(-2.6f, 0, 114), new Vector3(129.8f, 0, 114.1f),
                new Vector3(129.8f, 0, -114.8f), new Vector3(-2.6f, 0, -114.8f), new Vector3(-2.6f, 0, -46)
            };
            List<Vector3> rounded = RoadMap.Rounded(corners, false, 8.5f);
            float carry = 0;
            for (int i = 1; i < rounded.Count; i++)
            {
                float length = Vector3.Distance(rounded[i - 1], rounded[i]);
                for (; carry < length; carry += Spacing) path.Add(Vector3.Lerp(rounded[i - 1], rounded[i], carry / length));
                carry -= length;
            }
            int from = 0;
            for (int i = 0; i < Steps.Length; i++)
            {
                // The path passes the finish near its start as well, so each search begins at the previous step.
                float best = float.MaxValue;
                for (int j = from; j < path.Count; j++)
                {
                    float distance = (path[j] - Steps[i].Node).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    stepIndex[i] = j;
                }
                from = stepIndex[i] + 1;
            }
        }

        public void Reset()
        {
            at = StepNumber = 0;
            OffRoute = false;
        }

        public void Update(Vector3 position)
        {
            position.y = 0;
            float best = float.MaxValue;
            int nearest = at;
            for (int i = Mathf.Max(0, at - 8); i < Mathf.Min(path.Count, at + 40); i++)
            {
                float distance = (path[i] - position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }
            OffRoute = best > 14 * 14;
            if (OffRoute) return;
            at = nearest;
            while (!Finished && at >= stepIndex[StepNumber] - (Turn == RouteTurn.Finish ? 3 : 0)) StepNumber++;
        }

        public void Draw(LineRenderer line)
        {
            int count = Mathf.Clamp(path.Count - at - 2, 0, 30);
            line.positionCount = count;
            for (int i = 0; i < count; i++) line.SetPosition(i, path[at + 2 + i] + Vector3.up * .07f);
        }
    }
}

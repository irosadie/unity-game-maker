using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    /// A pedestrian that walks between two points. With a junction assigned it only sets off when the
    /// red phase is long enough to reach the other side.
    public sealed class CrosswalkWalker : MonoBehaviour
    {
        public static readonly List<CrosswalkWalker> Active = new();
        const float Pace = 1.35f;
        const float CycleLength = 1.42f;
        public TrafficJunction junction;
        public Vector3 start;
        public Vector3 end;
        public Mesh[] poses;
        public Mesh standing;
        public MeshFilter figure;
        Vector3 target;
        float waiting, walked;
        public bool Walking { get; private set; }

        void OnEnable()
        {
            Active.Add(this);
            transform.position = start;
            target = end;
            waiting = junction ? 3 : 1;
            Face(end - start);
            Show(standing);
        }

        void OnDisable() => Active.Remove(this);

        void Update()
        {
            Walking = false;
            if (waiting > 0)
            {
                waiting -= Time.deltaTime;
                Show(standing);
                return;
            }

            Vector3 difference = Flat(target - transform.position);
            bool atKerb = Flat(transform.position - start).sqrMagnitude < .01f || Flat(transform.position - end).sqrMagnitude < .01f;
            if (junction && atKerb && junction.RedSecondsLeft(true) < difference.magnitude / Pace + 1.5f)
            {
                Show(standing);
                return;
            }

            Walking = true;
            float step = Time.deltaTime * Pace;
            Face(difference);
            Vector3 moved = Vector3.MoveTowards(transform.position, new Vector3(target.x, transform.position.y, target.z), step);
            // Step down from the pavement and up again on the other side.
            float ground = Physics.Raycast(moved + Vector3.up, Vector3.down, out RaycastHit hit, 2, 1 << 9) ? hit.point.y : moved.y;
            moved.y = Mathf.MoveTowards(moved.y, ground, step * .5f);
            transform.position = moved;
            walked += step;
            if (poses is { Length: > 0 }) Show(poses[(int)(walked / CycleLength * poses.Length) % poses.Length]);
            if (Flat(target - transform.position).sqrMagnitude > .003f) return;
            target = target == end ? start : end;
            waiting = junction ? 5 : 2;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

        void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        void Show(Mesh mesh)
        {
            if (figure && mesh && figure.sharedMesh != mesh) figure.sharedMesh = mesh;
        }
    }
}

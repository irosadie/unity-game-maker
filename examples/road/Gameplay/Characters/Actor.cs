using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Example.Gameplay.Characters
{
    /// <summary>
    /// A person in the game. Plays motion-captured clips and blends between them, then adds what a
    /// scene asks for: where to look, what to reach for, whether they are speaking.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Actor : MonoBehaviour
    {
        private const float MaxTurn = 65f;
        private const float JawDegrees = 6f;
        private const float FistDegrees = 42f; // For every joint of a closed hand.

        [Serializable]
        private struct Motion
        {
            public string name;
            public AnimationClip clip;
        }

        private struct Reach
        {
            public Transform Upper, Lower, Hand;
            public Vector3 Target, Elbow;
            public Quaternion? Rotation;
            public float Weight, Grip;
            public List<Transform> Fingers;
        }

        [SerializeField] private Motion[] motions;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private float[] _weights;
        private int _current;
        private float _fade = 0.01f;
        private float _speed = 1f;
        private Transform _neck, _head, _jaw;
        private Quaternion _headForward;
        private Quaternion _jawShut;
        private Vector3 _gaze;
        private float _gazeWeight;
        private Reach _left, _right;
        private bool _ready;

        public Transform Head => _head;
        public Transform LeftHand => _left.Hand;
        public Transform RightHand => _right.Hand;

        /// <summary>The point to turn the head to, or null to look ahead.</summary>
        public Vector3? LookAt { get; set; }

        /// <summary>Bows the head by this many degrees.</summary>
        public float Bow { get; set; }

        public bool Speaking { get; set; }

        private void Awake() => Prepare();

        private void Prepare()
        {
            if (_ready) return;
            _ready = true;
            _left.Fingers = new List<Transform>();
            _right.Fingers = new List<Transform>();
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                // Finger 0 is the thumb, which closes the other way round.
                if (bone.name.StartsWith("Bip01 L Finger") && !bone.name.StartsWith("Bip01 L Finger0")) _left.Fingers.Add(bone);
                if (bone.name.StartsWith("Bip01 R Finger") && !bone.name.StartsWith("Bip01 R Finger0")) _right.Fingers.Add(bone);
                switch (bone.name)
                {
                    case "Bip01 Neck": _neck = bone; break;
                    case "Bip01 Head": _head = bone; break;
                    case "Bip01 MJaw": _jaw = bone; break;
                    case "Bip01 L UpperArm": _left.Upper = bone; break;
                    case "Bip01 L Forearm": _left.Lower = bone; break;
                    case "Bip01 L Hand": _left.Hand = bone; break;
                    case "Bip01 R UpperArm": _right.Upper = bone; break;
                    case "Bip01 R Forearm": _right.Lower = bone; break;
                    case "Bip01 R Hand": _right.Hand = bone; break;
                }
            }
            if (_jaw) _jawShut = _jaw.localRotation;
            _headForward = Quaternion.Inverse(_head.rotation) * transform.rotation;
            _weights = new float[motions.Length];
            _weights[0] = 1f;
        }

        private void OnEnable()
        {
            Prepare();
            var animator = GetComponent<Animator>();
            _graph = PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, motions.Length);
            for (var i = 0; i < motions.Length; i++)
            {
                var clip = AnimationClipPlayable.Create(_graph, motions[i].clip);
                _graph.Connect(clip, 0, _mixer, i);
                _mixer.SetInputWeight(i, _weights[i]);
            }
            AnimationPlayableOutput.Create(_graph, "Actor", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _mixer.GetInput(_current).SetSpeed(_speed);
        }

        private void OnDisable() => _graph.Destroy();

        /// <summary>Changes over to another motion.</summary>
        /// <param name="from">Seconds into the clip.</param>
        public void Play(string motion, float fade = 0.3f, float speed = 1f, float from = 0f)
        {
            Prepare();
            _current = Array.FindIndex(motions, m => m.name == motion);
            if (_current < 0) throw new ArgumentException($"{name} does not know the motion {motion}");
            _fade = Mathf.Max(0.001f, fade);
            _speed = speed;
            if (!_graph.IsValid()) return;
            var clip = _mixer.GetInput(_current);
            clip.SetTime(from);
            clip.SetTime(from); // Twice, so that nothing between the old and the new time is played.
            clip.SetSpeed(speed);
            if (fade <= 0f) Blend(1f);
        }

        /// <summary>Puts a hand somewhere, whatever the motion does with it.</summary>
        /// <param name="elbow">The side the elbow points to.</param>
        /// <param name="weight">0 leaves the hand to the motion.</param>
        /// <param name="grip">How far the fingers close: 0 is as in the motion, 1 a fist.</param>
        public void Hold(bool right, Vector3 target, Vector3 elbow, float weight, Quaternion? rotation = null, float grip = 0f)
        {
            ref var reach = ref right ? ref _right : ref _left;
            reach.Target = target;
            reach.Elbow = elbow;
            reach.Weight = weight;
            reach.Rotation = rotation;
            reach.Grip = grip;
        }

        /// <summary>How a hand is turned when the fingers point one way and the palm faces another.</summary>
        public static Quaternion Hand(Vector3 fingers, Vector3 palm) =>
            Quaternion.LookRotation(Vector3.Cross(-fingers, palm), Vector3.ProjectOnPlane(palm, fingers));

        /// <summary>Lets go of everything a scene asked for.</summary>
        public void Relax()
        {
            _left.Weight = _right.Weight = 0f;
            LookAt = null;
            Speaking = false;
            Bow = 0f;
        }

        private void Update()
        {
            Blend(Time.deltaTime / _fade);
        }

        private void Blend(float step)
        {
            var sum = 0f;
            for (var i = 0; i < _weights.Length; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == _current ? 1f : 0f, step);
                sum += _weights[i];
            }
            for (var i = 0; i < _weights.Length; i++) _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.0001f));
        }

        // The clips have just been written to the bones; everything here comes on top.
        private void LateUpdate() => Pose();

        /// <summary>Lays gaze, speech and hands over whatever pose the bones are in. The game does this every frame by itself.</summary>
        public void Pose()
        {
            Turn();
            Speak();
            Stretch(ref _left);
            Stretch(ref _right);
        }

        private void Turn()
        {
            _gazeWeight = Mathf.MoveTowards(_gazeWeight, LookAt.HasValue ? 1f : 0f, Time.deltaTime * 2.5f);
            if (LookAt is { } point)
            {
                var wanted = transform.InverseTransformDirection((point - _head.position).normalized);
                _gaze = _gaze == Vector3.zero ? wanted : Vector3.Slerp(_gaze, wanted, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
            var forward = _head.rotation * _headForward * Vector3.forward;
            if (_gazeWeight > 0f && _gaze != Vector3.zero)
            {
                var aim = Vector3.RotateTowards(transform.forward, transform.TransformDirection(_gaze), MaxTurn * Mathf.Deg2Rad, 0f);
                var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(forward, aim), Mathf.SmoothStep(0f, 1f, _gazeWeight));
                // The neck takes part of the turn, as it does in life.
                _neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * _neck.rotation;
                _head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * _head.rotation;
            }
            if (Bow != 0f) _head.rotation = Quaternion.AngleAxis(Bow, _head.rotation * _headForward * Vector3.right) * _head.rotation;
        }

        private void Speak()
        {
            if (!_jaw) return;
            _jaw.localRotation = _jawShut; // No clip moves the face, so the last turn is still there.
            if (!Speaking) return;
            var open = Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 7f, 0.4f) * 1.7f - 0.35f);
            _jaw.rotation = Quaternion.AngleAxis(open * JawDegrees, _head.rotation * _headForward * Vector3.right) * _jaw.rotation;
        }

        private static void Stretch(ref Reach reach)
        {
            if (reach.Weight <= 0f) return;
            var shoulder = reach.Upper.position;
            var elbow = reach.Lower.position;
            var hand = reach.Hand.position;
            var held = reach.Hand.rotation;
            var target = Vector3.Lerp(hand, reach.Target, reach.Weight);
            float upper = Vector3.Distance(shoulder, elbow), lower = Vector3.Distance(elbow, hand);
            var length = Mathf.Clamp(Vector3.Distance(shoulder, target), Mathf.Abs(upper - lower) + 0.01f, upper + lower - 0.002f);
            var direction = (target - shoulder).normalized;
            var along = (upper * upper + length * length - lower * lower) / (2f * length);
            var side = Vector3.ProjectOnPlane(Vector3.Lerp(elbow - shoulder, reach.Elbow, reach.Weight), direction).normalized;
            var bend = shoulder + direction * along + side * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));

            reach.Upper.rotation = Quaternion.FromToRotation(elbow - shoulder, bend - shoulder) * reach.Upper.rotation;
            reach.Lower.rotation = Quaternion.FromToRotation(reach.Hand.position - reach.Lower.position, target - reach.Lower.position) * reach.Lower.rotation;
            if (reach.Rotation is { } rotation) reach.Hand.rotation = Quaternion.Slerp(held, rotation, reach.Weight);
            if (reach.Grip <= 0f) return;
            foreach (var finger in reach.Fingers) finger.localRotation *= Quaternion.Euler(0f, 0f, -FistDegrees * reach.Grip * reach.Weight);
        }
    }
}

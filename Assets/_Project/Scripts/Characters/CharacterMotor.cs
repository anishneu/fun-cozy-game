using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Moves a character with a CharacterController. Whoever controls the character
    /// (player input, NPC brain, bot, or later the network) only sets DesiredMove.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        public float walkSpeed = 2.4f;
        public float runSpeed = 4.2f;
        public float acceleration = 20f;
        public float turnSpeed = 720f;
        public float gravity = -25f;

        /// <summary>World-space move direction, magnitude 0..1.</summary>
        public Vector3 DesiredMove;
        public bool Run;
        public float SpeedMultiplier = 1f;
        /// <summary>When set, the character faces this direction instead of its movement.</summary>
        public Vector3? FaceDirection;
        /// <summary>No self-movement (sitting, stunned, knocked down).</summary>
        public bool Frozen;

        CharacterController _cc;
        Vector3 _planar, _impulse, _burst;
        float _vy, _burstUntil;

        /// <summary>True during a burst (dash, dodge, charge).</summary>
        public bool Bursting => Time.time < _burstUntil;

        /// <summary>Move at exactly this velocity for a moment, whatever the input (a dash or a dodge
        /// covers a set distance instead of a nudge that fades out).</summary>
        public void Burst(Vector3 velocity, float seconds)
        {
            velocity.y = 0f;
            _burst = velocity;
            _burstUntil = Time.time + seconds;
            _impulse = Vector3.zero;
        }

        public Vector3 PlanarVelocity => _planar + _impulse;
        public float PlanarSpeed => PlanarVelocity.magnitude;
        public CharacterController Controller => _cc;

        public static CharacterMotor Add(GameObject go, float height = 1.45f, float radius = 0.28f)
        {
            var cc = go.AddComponent<CharacterController>();
            cc.height = height;
            cc.radius = radius;
            cc.center = new Vector3(0, height / 2f, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.minMoveDistance = 0f;
            return go.AddComponent<CharacterMotor>();
        }

        void Awake() => _cc = GetComponent<CharacterController>();

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var move = new Vector3(DesiredMove.x, 0, DesiredMove.z);
            move = Vector3.ClampMagnitude(move, 1f);
            var target = Frozen ? Vector3.zero : move * (Run ? runSpeed : walkSpeed) * SpeedMultiplier;
            if (Bursting && !Frozen) _planar = _burst;
            else if (_burstUntil > 0f) { _planar = Vector3.ClampMagnitude(_burst, walkSpeed); _burstUntil = 0f; }   // ease out of the burst
            else _planar = Vector3.MoveTowards(_planar, target, acceleration * dt);
            _impulse = Vector3.MoveTowards(_impulse, Vector3.zero, 25f * dt);

            var face = FaceDirection ?? (_planar.sqrMagnitude > 0.04f ? _planar : Vector3.zero);
            face.y = 0;
            if (face.sqrMagnitude > 0.0001f && !Frozen)
            {
                var rot = Quaternion.LookRotation(face);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * dt);
            }

            if (!_cc.enabled)
            {
                // "Ghost" movement (e.g. walking through the front door) when collision is off.
                if (!Frozen) transform.position += (_planar + _impulse) * dt;
                return;
            }
            if (_cc.isGrounded && _vy < 0) _vy = -2f;
            _vy += gravity * dt;
            _cc.Move((_planar + _impulse + Vector3.up * _vy) * dt);
        }

        public void AddImpulse(Vector3 v) => _impulse += new Vector3(v.x, 0, v.z);

        public void FaceNow(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        public void Teleport(Vector3 position, Quaternion? rotation = null)
        {
            bool was = _cc.enabled;
            _cc.enabled = false;
            transform.position = position;
            if (rotation.HasValue) transform.rotation = rotation.Value;
            _cc.enabled = was;
            _planar = _impulse = Vector3.zero;
            _vy = 0;
            _burstUntil = 0f;
        }

        public void SetCollision(bool on)
        {
            _cc.enabled = on;
            if (!on) { _planar = _impulse = Vector3.zero; }
        }
    }
}

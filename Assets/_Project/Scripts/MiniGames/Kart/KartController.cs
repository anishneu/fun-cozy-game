using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    public interface IKartInput
    {
        float Throttle { get; }
        float Steer { get; }
        bool UseItem { get; }
        void Tick(KartController kart);
    }

    public sealed class PlayerKartInput : IKartInput
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool UseItem { get; private set; }

        public void Tick(KartController kart)
        {
            var m = GameInput.MoveValue;
            Throttle = m.y;
            Steer = m.x;
            UseItem = GameInput.Pressed(GameInput.UseItem);
        }
    }

    /// <summary>
    /// Arcade kart: a Rigidbody locked to the ground plane. We set the forward speed directly
    /// and bleed off sideways velocity for grip. Walls are plain colliders.
    /// Tracks its own race progress along the track's sample points.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        public Participant Driver;
        public IKartInput Input;
        public KartTrack Track;
        public RaceManager Race;
        public bool IsLocal;

        public float MaxSpeed = 24f, Acceleration = 15f, SteerRate = 100f, Grip = 7f;
        public float SpeedFactor = 1f;

        public KartItem HeldItem { get; private set; }
        public int TrackIndex { get; private set; }
        public float Progress { get; private set; }
        public int LapsDone => Mathf.FloorToInt(Progress / Track.Count);
        public bool Finished { get; set; }
        public float FinishTime { get; set; }
        public int Place { get; set; }
        public float Speed => Vector3.Dot(_rb.linearVelocity, transform.forward);
        public bool IsBoosting => Time.time < _boostUntil;

        Rigidbody _rb;
        Transform _body;
        CharacterAnimator _driverAnim;
        int _samples;
        float _boostUntil, _boostPower = 1f, _spinUntil, _lastProgressTime, _bestProgress;

        public static KartController Create(Transform parent, Participant driver, Vector3 position, Quaternion rotation, KartTrack track, int startIndex, bool isLocal)
        {
            var go = new GameObject("Kart: " + driver.displayName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, rotation);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 120f;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.linearDamping = 0f;
            rb.angularDamping = 8f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 0.8f, 2.2f);
            col.center = new Vector3(0, 0.4f, 0);

            var k = go.AddComponent<KartController>();
            k._rb = rb;
            k.IsLocal = isLocal;
            k.Driver = driver;
            k.Track = track;
            k.TrackIndex = track.Wrap(startIndex);
            k._samples = k.TrackIndex - track.Count; // starting behind the line
            k.Progress = k._samples;
            k._bestProgress = k.Progress;
            k.BuildVisual();
            return k;
        }

        void BuildVisual()
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            var paint = Driver.appearance != null ? Driver.appearance.topColor : Color.red;
            var trim = Driver.appearance != null ? Driver.appearance.accentColor : Color.white;
            KartVisual.Build(_body, this, paint, trim, 1 + Mathf.Abs(Driver.displayName.GetHashCode()) % 6);

            var driverRoot = new GameObject("Driver").transform;
            driverRoot.SetParent(_body, false);
            driverRoot.localPosition = new Vector3(0, 0.34f, -0.25f);
            driverRoot.localScale = Vector3.one * 0.66f;
            var visual = CharacterVisual.Create(driverRoot, Driver.appearance);
            visual.ShowShadow(false);
            _driverAnim = visual.gameObject.AddComponent<CharacterAnimator>();
            _driverAnim.Visual = visual;
            _driverAnim.SeatHeight = 0.62f;   // head and shoulders clear the seat back and rear wing
            _driverAnim.Pose = CharacterPose.Drive;

            if (!IsLocal)
                WorldUI.Instance.Add(transform, Vector3.up * 2.1f, Driver.displayName, 18);
        }

        public void GiveItem(KartItem item)
        {
            if (HeldItem == null) HeldItem = item;
        }

        public void Boost(float seconds, float power)
        {
            _boostUntil = Time.time + seconds;
            _boostPower = Mathf.Max(power, IsBoosting ? _boostPower : 1f);
        }

        public void SpinOut(float seconds)
        {
            _spinUntil = Time.time + seconds;
            _boostUntil = 0;
            if (IsLocal) Toasts.Show("Spun out!");
        }

        void Update()
        {
            Input?.Tick(this);
            if (Input != null && Input.UseItem && HeldItem != null && Race.Racing && Time.time > _spinUntil)
            {
                var item = HeldItem;
                HeldItem = null;
                item.Use(this);
            }

            UpdateProgress();

            bool spinning = Time.time < _spinUntil;
            float steerLean = Input != null ? -Input.Steer * 6f : 0f;
            _body.localRotation = spinning
                ? _body.localRotation * Quaternion.Euler(0, 900f * Time.deltaTime, 0)
                : Quaternion.Slerp(_body.localRotation, Quaternion.Euler(0, 0, steerLean), 1f - Mathf.Exp(-10f * Time.deltaTime));

            if (Race != null && Race.Racing && !Finished && Progress > _bestProgress + 1f)
            {
                _bestProgress = Progress;
                _lastProgressTime = Time.time;
            }
            else if (Race != null && Race.Racing && !Finished && Time.time - _lastProgressTime > 6f)
            {
                Respawn();
            }
        }

        void UpdateProgress()
        {
            int idx = Track.Nearest(transform.position, TrackIndex);
            int delta = idx - TrackIndex;
            if (delta > Track.Count / 2) delta -= Track.Count;
            if (delta < -Track.Count / 2) delta += Track.Count;
            _samples += delta;
            TrackIndex = idx;
            float frac = Vector3.Dot(transform.position - Track.Point(idx), Track.Tangent(idx)) / Mathf.Max(0.1f, Track.SampleSpacing);
            Progress = _samples + Mathf.Clamp(frac, -0.5f, 0.5f);
        }

        void Respawn()
        {
            _lastProgressTime = Time.time;
            var p = Track.Point(TrackIndex);
            _rb.position = p + Vector3.up * 0.05f;
            _rb.rotation = Quaternion.LookRotation(Track.Tangent(TrackIndex));
            _rb.linearVelocity = Vector3.zero;
            if (IsLocal) Toasts.Show("Back on track!");
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var fwd = _rb.rotation * Vector3.forward;
            var v = _rb.linearVelocity;
            float speed = Vector3.Dot(v, fwd);
            bool spinning = Time.time < _spinUntil;
            bool canDrive = Race != null && Race.Racing && !spinning;

            float throttle = canDrive && Input != null ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            float steer = canDrive && Input != null ? Mathf.Clamp(Input.Steer, -1f, 1f) : 0f;
            if (Finished) throttle *= 0.6f;

            float top = MaxSpeed * SpeedFactor * (IsBoosting ? _boostPower : 1f);
            float accel = IsBoosting ? Acceleration * 2.2f : Acceleration;

            if (spinning) speed = Mathf.MoveTowards(speed, 0f, 22f * dt);
            else if (throttle > 0.05f) speed = Mathf.MoveTowards(speed, top * throttle, accel * dt);
            else if (throttle < -0.05f) speed = speed > 0.5f ? Mathf.MoveTowards(speed, 0f, 32f * dt) : Mathf.MoveTowards(speed, -8f, accel * 0.6f * dt);
            else speed = Mathf.MoveTowards(speed, 0f, 6f * dt);
            if (speed > top) speed = Mathf.MoveTowards(speed, top, 12f * dt);

            float turn = steer * SteerRate * Mathf.Clamp01(Mathf.Abs(speed) / 5f) * Mathf.Sign(speed) * dt;
            var newRot = _rb.rotation * Quaternion.Euler(0, turn, 0);
            _rb.MoveRotation(newRot);
            var newFwd = newRot * Vector3.forward;

            var lateral = v - fwd * Vector3.Dot(v, fwd);
            lateral *= Mathf.Clamp01(1f - Grip * dt);
            _rb.linearVelocity = newFwd * speed + lateral;
            _rb.angularVelocity = Vector3.zero;

            if (_driverAnim != null) _driverAnim.Speed = 0f;
        }
    }
}

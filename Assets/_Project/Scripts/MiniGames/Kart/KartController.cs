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
        /// <summary>Held to drift through a corner (Shift).</summary>
        bool Drift { get; }
        void Tick(KartController kart);
    }

    public sealed class PlayerKartInput : IKartInput
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool UseItem { get; private set; }
        public bool Drift { get; private set; }

        public void Tick(KartController kart)
        {
            var m = GameInput.MoveValue;
            Throttle = m.y;
            Steer = m.x;
            UseItem = GameInput.Pressed(GameInput.UseItem);
            Drift = GameInput.GameplayAllowed && GameInput.Sprint.IsPressed();
        }
    }

    /// <summary>
    /// Arcade kart: a Rigidbody locked to the ground plane. We set the forward speed directly
    /// and bleed off sideways velocity for grip. Walls are plain colliders.
    /// Tracks its own race progress along the track's sample points.
    /// Karts bang into each other: both get shoved apart and slide for a moment; the one that
    /// was rammed (from behind or the side) loses speed, and a hard hit spins it out and bounces
    /// it into the air. Sliding along a wall barely slows it; a hard knock throws sparks and costs a little speed. Past the finish line it brakes to a stop and stays parked. Tucking in behind another
    /// kart builds a slipstream (a little extra top speed); running off the road slows you down.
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
        /// <summary>Still racing: the race is on (or over, but this kart hasn't reached the line yet). Past the line a kart brakes to a stop and stays parked.</summary>
        public bool Driving => Race != null && (Race.Racing || Race.Over) && !Finished;
        public float FinishTime { get; set; }
        public int Place { get; set; }
        public float Speed => Vector3.Dot(_rb.linearVelocity, transform.forward);
        public bool IsBoosting => Time.time < _boostUntil;
        public bool IsSpinning => Time.time < _spinUntil;
        /// <summary>0..1: how much slipstream this kart has built up behind another one.</summary>
        public float Draft { get; private set; }
        public bool OffRoad { get; private set; }
        /// <summary>Drifting: -1 left, +1 right, 0 not. DriftLevel 0..3 is the mini-turbo charged so far.</summary>
        public int DriftDir { get; private set; }
        public int DriftLevel => _driftCharge >= 2.3f ? 3 : _driftCharge >= 1.4f ? 2 : _driftCharge >= 0.6f ? 1 : 0;
        public bool Shielded => Time.time < _shieldUntil;
        /// <summary>An item box was hit: the item is still being picked (the roulette).</summary>
        public bool ItemRolling => _pendingItem != null;

        /// <summary>Fire the held item (the item key, or a click on it in the HUD). False if there's nothing to use right now.</summary>
        public bool TryUseItem()
        {
            if (HeldItem == null || Race == null || !Race.Racing || Finished || Time.time <= _spinUntil) return false;
            var item = HeldItem;
            HeldItem = null;
            item.Use(this);
            return true;
        }
        public float ItemRollLeft => Mathf.Max(0f, _itemReadyAt - Time.time);

        float _driftCharge, _shieldUntil, _itemReadyAt, _nextDriftSpark;
        KartItem _pendingItem;
        GameObject _bubble;

        static readonly Color[] DriftColors = { Color.white, new(0.45f, 0.75f, 1f), new(1f, 0.6f, 0.2f), new(0.85f, 0.45f, 1f) };

        Rigidbody _rb;
        Transform _body;
        CharacterAnimator _driverAnim;
        int _samples;
        float _boostUntil, _boostPower = 1f, _spinUntil, _lastProgressTime, _bestProgress;
        static int _nextSerial;
        AudioSource _engine;
        int _soundedLevel;
        readonly int _serial = ++_nextSerial;   // orders a pair of karts (a bump is handled once)
        float _gripLossUntil, _yawKick, _hop, _hopV, _lastBumpAt, _nextDust, _nextWind, _pitch, _lastSpeed, _draftTime;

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

            var col = go.AddComponent<BoxCollider>();   // (karts on the grid are spaced so these never start overlapping)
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
            int number = Driver.appearance != null && Driver.appearance.kartNumber > 0 ? Driver.appearance.kartNumber : 1 + Mathf.Abs(Driver.displayName.GetHashCode()) % 6;
            KartVisual.Build(_body, this, paint, trim, number);

            var driverRoot = new GameObject("Driver").transform;
            driverRoot.SetParent(_body, false);
            driverRoot.localPosition = new Vector3(0, 0.34f, -0.25f);
            driverRoot.localScale = Vector3.one * 0.66f;
            var visual = CharacterVisual.Create(driverRoot, Driver.appearance);
            visual.ShowShadow(false);
            _driverAnim = visual.gameObject.AddComponent<CharacterAnimator>();
            _driverAnim.Visual = visual;
            _driverAnim.SeatHeight = 0.66f;   // the back of the head peeks over the seat back and rear wing
            _driverAnim.Pose = CharacterPose.Drive;
            // your own engine hums along (pitch follows the speed)
            if (IsLocal) _engine = Audio.Loop(Sfx.Engine, transform);

            if (!IsLocal)
                WorldUI.Instance.Add(transform, Vector3.up * 1.7f, Driver.displayName, 17, slanted: true);
        }

        /// <summary>Smoke test hook (sent by name): a random item, as if from an item box.</summary>
        void SmokeGiveItem() => GiveItem(KartItemSet.Instance.RandomItem());

        /// <summary>An item box: the item arrives after a short roulette.</summary>
        public void GiveItem(KartItem item)
        {
            if (HeldItem != null || _pendingItem != null || item == null) return;
            _pendingItem = item;
            _itemReadyAt = Time.time + 1.1f;
        }

        /// <summary>A bubble around the kart that pops instead of the next spin-out.</summary>
        public void Shield(float seconds)
        {
            _shieldUntil = Time.time + seconds;
            if (_bubble == null)
            {
                _bubble = MaterialKit.Prim(PrimitiveType.Sphere, "Bubble", transform, new Vector3(0, 0.7f, 0), new Vector3(2.6f, 1.9f, 3.2f), new Color(0.6f, 0.85f, 1f, 0.28f), false, MaterialKit.Glass);
            }
            _bubble.SetActive(true);
        }

        /// <summary>A hit that would spin the kart out: a shield pops instead. True if it went through.</summary>
        public bool TrySpin(float seconds)
        {
            if (Shielded)
            {
                _shieldUntil = 0f;
                if (IsLocal) Audio.Play(Sfx.ShieldPop);
                if (_bubble != null) _bubble.SetActive(false);
                KartFx.Sparks(transform.position + Vector3.up * 0.6f, 8f);
                if (IsLocal) WorldUI.Instance.Pop(transform, Vector3.up * 2.2f, "BLOCKED!", HudKit.Paper, 28, 0.8f);
                return false;
            }
            SpinOut(seconds);
            return true;
        }

        /// <summary>Jumped the start (throttle held too early): the engine stalls for a moment.</summary>
        public void Stall(float seconds)
        {
            _spinUntil = 0f;
            _stallUntil = Time.time + seconds;
            for (int i = 0; i < 5; i++) KartFx.Dust(transform.position - transform.forward, Random.insideUnitSphere, 1f);
        }

        float _stallUntil;

        public void Boost(float seconds, float power)
        {
            _boostUntil = Time.time + seconds;
            _boostPower = Mathf.Max(power, IsBoosting ? _boostPower : 1f);
        }

        public void SpinOut(float seconds)
        {
            _spinUntil = Time.time + seconds;
            _boostUntil = 0;
            if (IsLocal) { Toasts.Show("Spun out!"); Audio.Play(Sfx.SpinOut); }
        }

        // ---------------- bumps and crashes ----------------

        void OnCollisionEnter(Collision c)
        {
            if (Race == null || !Race.Racing) return;
            var other = c.collider.GetComponentInParent<KartController>();
            var point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            float impact = c.relativeVelocity.magnitude;
            if (other != null)
            {
                // both karts get the callback: handle the pair once
                if (other._serial < _serial) return;
                Bump(this, other, impact, point);
            }
            else
            {
                // a wall: what counts is how hard you hit it, not how fast you slid along it. A scrape
                // just slides you along; a real knock costs a little speed and turns your nose back to the road
                if (c.contactCount > 0 && Mathf.Abs(c.GetContact(0).normal.y) > 0.6f) return;   // the ground, not a wall
                var r = Track.Right(TrackIndex);
                float off = Vector3.Dot(_rb.position - Track.Point(TrackIndex), r);
                if (Mathf.Abs(off) < Track.HalfWidth - 1.6f) return;   // only the barriers along the edge
                float side = Mathf.Sign(off);   // +1: the wall's on your right
                var toRoad = -r * side;
                var v = _rb.linearVelocity;
                float into = Mathf.Max(0f, -Vector3.Dot(v, toRoad));
                into = Mathf.Max(into, Mathf.Abs(Vector3.Dot(c.relativeVelocity, toRoad)) * 0.5f);
                if (into > 0f) v += toRoad * Mathf.Max(0f, -Vector3.Dot(v, toRoad));   // no pushing into it
                if (into < 4f) { _rb.linearVelocity = v * 0.99f; return; }
                KartFx.Sparks(point, into * 0.5f);
                if (IsLocal) Audio.Play(Sfx.Bump, Mathf.Lerp(0.25f, 0.6f, Mathf.InverseLerp(4f, 16f, into)));
                _rb.linearVelocity = v * Mathf.Lerp(0.96f, 0.82f, Mathf.InverseLerp(4f, 18f, into));
                _yawKick -= side * into * 1.5f;
                if (IsLocal) Race.Shake(Mathf.Min(0.15f, into * 0.008f));
            }
        }

        static void Bump(KartController a, KartController b, float impact, Vector3 point)
        {
            if (Time.time - Mathf.Max(a._lastBumpAt, b._lastBumpAt) < 0.25f || impact < 2.5f) return;
            a._lastBumpAt = b._lastBumpAt = Time.time;
            var toB = b.transform.position - a.transform.position;
            toB.y = 0f;
            if (toB.sqrMagnitude < 0.001f) toB = a.transform.right;
            toB.Normalize();
            // who rammed whom: driving into the other one, faster
            float aAttack = Vector3.Dot(a.transform.forward, toB) * Mathf.Max(0f, a.Speed);
            float bAttack = Vector3.Dot(b.transform.forward, -toB) * Mathf.Max(0f, b.Speed);
            var rammer = aAttack >= bAttack ? a : b;
            var victim = rammer == a ? b : a;
            var away = (victim.transform.position - rammer.transform.position);
            away.y = 0f;
            away.Normalize();

            // shove both apart and let them slide for a moment
            float push = Mathf.Clamp(impact * 0.45f, 1.5f, 9f);
            victim._rb.linearVelocity += away * push;
            rammer._rb.linearVelocity -= away * push * 0.35f;
            victim._gripLossUntil = Time.time + 0.45f;
            rammer._gripLossUntil = Time.time + 0.2f;
            float side = Vector3.Dot(victim.transform.right, away) >= 0f ? 1f : -1f;
            victim._yawKick += side * impact * 6f;
            rammer._yawKick -= side * impact * 2f;
            victim._rb.linearVelocity *= Mathf.Lerp(0.92f, 0.7f, Mathf.InverseLerp(4f, 16f, impact));
            rammer._rb.linearVelocity *= 0.95f;

            bool crash = impact > 11f && !victim.IsSpinning;
            if (crash && victim.Shielded) { victim.TrySpin(0f); crash = false; }   // the bubble takes it
            if (crash) Debug.Log($"[Kart] crash: {rammer.Driver.displayName} into {victim.Driver.displayName} at {impact:0.0} m/s");
            KartFx.Sparks(point, impact);
            if (crash)
            {
                // a proper crash: the victim spins out and bounces into the air
                victim._spinUntil = Time.time + Mathf.Lerp(0.8f, 1.4f, Mathf.InverseLerp(11f, 22f, impact));
                victim._boostUntil = 0f;
                victim._hopV = Mathf.Lerp(3.5f, 6f, Mathf.InverseLerp(11f, 22f, impact));
                for (int i = 0; i < 6; i++) KartFx.Dust(victim.transform.position + Random.insideUnitSphere * 0.8f, Random.insideUnitSphere * 1.5f, 1f);
            }
            foreach (var k in new[] { a, b })
            {
                if (!k.IsLocal) continue;
                Audio.Play(crash ? Sfx.Crash : Sfx.Bump, crash ? 1f : 0.8f);
                k.Race.Shake(crash ? 0.5f : Mathf.Min(0.3f, impact * 0.02f));
                string word = crash ? (k == victim ? "CRASH!" : "TAKEDOWN!") : "BUMP!";
                WorldUI.Instance.Pop(k.transform, Vector3.up * 2.2f, word, crash ? HudKit.Hot : HudKit.Paper, crash ? 34 : 26, 0.8f);
            }
        }

        void UpdateDraft(float dt)
        {
            // in a slipstream: close behind another kart, lined up with it, at speed
            bool inDraft = false;
            if (Race != null && Race.Racing && Speed > 12f)
                foreach (var k in Race.Karts)
                {
                    if (k == this) continue;
                    var d = k.transform.position - transform.position;
                    d.y = 0f;
                    float dist = d.magnitude;
                    if (dist < 2.5f || dist > 10f) continue;
                    if (Vector3.Angle(transform.forward, d) < 11f && Vector3.Dot(k.transform.forward, transform.forward) > 0.8f) { inDraft = true; break; }
                }
            _draftTime = inDraft ? _draftTime + dt : Mathf.Max(0f, _draftTime - dt * 2f);
            Draft = Mathf.Clamp01((_draftTime - 0.5f) / 1f);
            if (Draft > 0.5f && Time.time > _nextWind)
            {
                _nextWind = Time.time + 0.06f;
                var side = transform.right * Random.Range(-0.9f, 0.9f);
                KartFx.Wind(transform.position + transform.forward * 1.6f + side + Vector3.up * Random.Range(0.4f, 1.3f), -transform.forward);
            }
        }

        void Update()
        {
            if (_engine != null)
            {
                // idle putter on the grid, revs with speed, a lift while boosting
                float sp = Mathf.Clamp01(Mathf.Abs(Speed) / Mathf.Max(1f, MaxSpeed));
                _engine.pitch = 0.65f + sp * 1.25f + (IsBoosting ? 0.25f : 0f);
                _engine.volume = 0.35f * Audio.SfxGain * (Finished ? 0.5f : 1f);
            }
            if (IsLocal)
            {
                int lvl = DriftDir != 0 ? DriftLevel : 0;
                if (lvl > _soundedLevel) Audio.Play(Sfx.DriftLevel, 1f, 0.9f + lvl * 0.2f, 0f);
                _soundedLevel = lvl;
            }
            Input?.Tick(this);
            if (_pendingItem != null && Time.time >= _itemReadyAt) { HeldItem = _pendingItem; _pendingItem = null; }
            if (_bubble != null && _bubble.activeSelf)
            {
                if (!Shielded) _bubble.SetActive(false);
                else _bubble.transform.localScale = new Vector3(2.6f, 1.9f, 3.2f) * (1f + 0.04f * Mathf.Sin(Time.time * 6f));
            }
            if (Input != null && Input.UseItem) TryUseItem();

            UpdateProgress();

            float dt = Time.deltaTime;
            bool spinning = Time.time < _spinUntil;
            UpdateDraft(dt);

            // body: lean into turns, nose up when accelerating and down when braking, bounce after a crash
            float steerLean = Input != null && !spinning ? -Input.Steer * 6f : 0f;
            float accel = dt > 0f ? (Speed - _lastSpeed) / dt : 0f;
            _lastSpeed = Speed;
            _pitch = Mathf.Lerp(_pitch, Mathf.Clamp(-accel * 0.35f, -4f, 5f), 1f - Mathf.Exp(-6f * dt));
            if (_hop > 0f || _hopV > 0f)
            {
                _hopV -= 18f * dt;
                _hop += _hopV * dt;
                if (_hop <= 0f)
                {
                    _hop = 0f;
                    if (_hopV < -2f) { for (int i = 0; i < 4; i++) KartFx.Dust(transform.position + Random.insideUnitSphere * 0.7f, Random.insideUnitSphere, 0.9f); _hopV = -_hopV * 0.3f; }
                    else _hopV = 0f;
                }
            }
            _body.localPosition = new Vector3(0f, _hop, 0f);
            float airRoll = _hop > 0.01f ? Mathf.Sin(Time.time * 14f) * 18f * Mathf.Clamp01(_hop) : 0f;
            float driftYaw = DriftDir * 24f;
            _body.localRotation = spinning
                ? _body.localRotation * Quaternion.Euler(0, 900f * dt, 0)
                : Quaternion.Slerp(_body.localRotation, Quaternion.Euler(_pitch, driftYaw, steerLean + airRoll - DriftDir * 4f), 1f - Mathf.Exp(-10f * dt));

            // drift sparks from the rear wheels, colored by the mini-turbo charged so far
            if (DriftDir != 0 && Time.time > _nextDriftSpark)
            {
                _nextDriftSpark = Time.time + 0.04f;
                var col = DriftColors[DriftLevel];
                for (int s3 = -1; s3 <= 1; s3 += 2)
                    KartFx.DriftSpark(transform.position - transform.forward * 1f + transform.right * 0.65f * s3, -transform.forward * 3f + transform.right * s3 * 2f, col, DriftLevel);
            }

            // dust from sliding, spinning or off-road wheels
            var v = _rb.linearVelocity;
            float lateral = Mathf.Abs(Vector3.Dot(v, transform.right));
            if ((lateral > 3.5f || spinning || (OffRoad && v.magnitude > 4f)) && Time.time > _nextDust)
            {
                _nextDust = Time.time + 0.05f;
                for (int s2 = -1; s2 <= 1; s2 += 2)
                    KartFx.Dust(transform.position - transform.forward * 0.9f + transform.right * 0.6f * s2, -v * 0.15f, OffRoad ? 0.9f : 0.6f);
            }

            // stuck (wedged against something, or lost): back on the track
            if (Driving && Progress > _bestProgress + 1f)
            {
                _bestProgress = Progress;
                _lastProgressTime = Time.time;
            }
            else if (Driving && Time.time - _lastProgressTime > 6f)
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
            // past the line nobody drives: the kart brakes to a stop a short way on and stays there (only a bump moves it)
            bool canDrive = Driving && !spinning && Time.time >= _stallUntil;

            float throttle = canDrive && Input != null ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            float steer = canDrive && Input != null ? Mathf.Clamp(Input.Steer, -1f, 1f) : 0f;

            // off the road (past the track's edge) the grass slows you down
            var center = Track.Point(TrackIndex);
            float fromCenter = Mathf.Abs(Vector3.Dot(_rb.position - center, Track.Right(TrackIndex)));
            OffRoad = fromCenter > Track.HalfWidth + 0.6f;

            float top = MaxSpeed * SpeedFactor * (IsBoosting ? _boostPower : 1f) * (1f + 0.08f * Draft) * (OffRoad && !IsBoosting ? 0.62f : 1f);
            float accel = (IsBoosting ? Acceleration * 2.2f : Acceleration) * (1f + 0.2f * Draft);

            if (spinning) speed = Mathf.MoveTowards(speed, 0f, 22f * dt);
            else if (throttle > 0.05f) speed = Mathf.MoveTowards(speed, top * throttle, accel * dt);
            else if (throttle < -0.05f) speed = speed > 0.5f ? Mathf.MoveTowards(speed, 0f, 32f * dt) : Mathf.MoveTowards(speed, -8f, accel * 0.6f * dt);
            else speed = Mathf.MoveTowards(speed, 0f, (Finished ? 9f : 6f) * dt);
            if (speed > top) speed = Mathf.MoveTowards(speed, top, 12f * dt);

            // drifting: hold the drift button and steer at speed to start; the kart keeps turning
            // into the drift (steer harder to tighten it, the other way to widen it) and charges a
            // mini-turbo; let go to fire it (blue, orange, purple: longer and stronger)
            bool driftHeld = canDrive && Input != null && Input.Drift;
            if (DriftDir == 0)
            {
                if (driftHeld && Mathf.Abs(steer) > 0.3f && speed > 10f && !OffRoad)
                {
                    DriftDir = steer > 0f ? 1 : -1;
                    _driftCharge = 0f;
                    _hopV = Mathf.Max(_hopV, 2.2f);   // a little hop into the drift
                }
            }
            else if (!driftHeld || speed < 6f || spinning)
            {
                int level = DriftLevel;
                if (level > 0 && !spinning && !Finished)
                {
                    Boost(level == 3 ? 1.3f : level == 2 ? 0.9f : 0.5f, level == 3 ? 1.45f : level == 2 ? 1.35f : 1.25f);
                    if (IsLocal)
                    {
                        WorldUI.Instance.Pop(transform, Vector3.up * 2.2f, level == 3 ? "ULTRA TURBO!" : level == 2 ? "SUPER TURBO!" : "TURBO!", DriftColors[level], 26, 0.7f);
                        Audio.Play(Sfx.Turbo, 0.6f + level * 0.15f);
                    }
                }
                DriftDir = 0;
                _driftCharge = 0f;
            }
            if (DriftDir != 0)
            {
                float into = Mathf.Clamp(steer * DriftDir, -1f, 1f);   // +1 tighter, -1 wider
                steer = DriftDir * Mathf.Lerp(0.35f, 1.25f, (into + 1f) * 0.5f);
                _driftCharge += dt * (0.7f + 0.6f * Mathf.Max(0f, into));
                speed = Mathf.MoveTowards(speed, top * 0.96f, accel * 0.5f * dt);
            }

            float turn = steer * SteerRate * Mathf.Clamp01(Mathf.Abs(speed) / 5f) * Mathf.Sign(speed) * dt;
            // knocked sideways by a bump: a jolt of yaw that settles quickly
            turn += _yawKick * dt;
            _yawKick = Mathf.MoveTowards(_yawKick, 0f, Mathf.Max(60f, Mathf.Abs(_yawKick) * 6f) * dt);
            var newRot = _rb.rotation * Quaternion.Euler(0, turn, 0);
            _rb.MoveRotation(newRot);
            var newFwd = newRot * Vector3.forward;

            var lateral = v - fwd * Vector3.Dot(v, fwd);
            // right after a bump the tyres lose grip, so the kart slides
            float grip = Time.time < _gripLossUntil ? Grip * 0.22f : DriftDir != 0 ? Grip * 0.45f : Grip;
            lateral *= Mathf.Clamp01(1f - grip * dt);
            _rb.linearVelocity = newFwd * speed + lateral;
            _rb.angularVelocity = Vector3.zero;

            if (_driverAnim != null) _driverAnim.Speed = 0f;
        }
    }
}

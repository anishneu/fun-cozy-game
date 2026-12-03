using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// A racing-line follower with a personality. It aims at a point ahead on the track (in its
    /// own lane) and eases off for sharp corners. Around other karts it races: it pulls out to
    /// overtake a slower kart in its lane, tucks in behind one on a straight for the slipstream,
    /// and (if aggressive) drifts across to block a chaser or leans into a kart alongside. Now and
    /// then it makes a mistake: runs wide or wobbles. It backs up when stuck and uses items when
    /// they make sense.
    /// </summary>
    public sealed class KartAI : IKartInput
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool UseItem { get; private set; }
        public bool Drift { get; private set; }

        /// <summary>0 = clean racer, 1 = loves contact (blocks, leans on people).</summary>
        public readonly float Aggression;
        /// <summary>How often it slips up (mistakes per minute, roughly).</summary>
        public readonly float Sloppiness;

        readonly float _laneBase;
        float _lane, _stuck, _reverseUntil, _itemDelay = 1f, _laneTimer, _tacticUntil, _tacticLane, _mistakeUntil, _mistakeSteer, _nextMistakeCheck;

        public KartAI(float laneOffset = 0f)
        {
            _laneBase = laneOffset;
            _lane = laneOffset;
            Aggression = Random.value;
            Sloppiness = Random.Range(0.5f, 2.5f);
        }

        public void Tick(KartController k)
        {
            float dt = Time.deltaTime;
            var track = k.Track;
            float maxLane = track.HalfWidth - 1.4f;

            _laneTimer -= dt;
            if (_laneTimer <= 0)
            {
                _laneTimer = Random.Range(2f, 5f);
                _lane = Mathf.Clamp(_laneBase + Random.Range(-1.5f, 1.5f), -maxLane, maxLane);
            }

            // racing around the others: overtake, slipstream, block, lean on
            if (Time.time > _tacticUntil) Tactics(k, maxLane);
            float lane = Time.time < _tacticUntil ? _tacticLane : _lane;

            float lookMeters = 7f + Mathf.Abs(k.Speed) * 0.45f;
            int ahead = Mathf.Max(2, Mathf.RoundToInt(lookMeters / track.SampleSpacing));
            int idx = k.TrackIndex + ahead;
            var target = track.Point(idx) + track.Right(idx) * lane;
            var to = target - k.transform.position;
            to.y = 0;
            float angle = Vector3.SignedAngle(k.transform.forward, to, Vector3.up);

            Steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            Throttle = Mathf.Abs(angle) > 45f ? 0.5f : 1f;

            // Look further ahead for sharp corners and slow down a little.
            var farTangent = track.Tangent(k.TrackIndex + ahead * 2);
            float bend = Vector3.Angle(k.transform.forward, farTangent);
            if (bend > 50f && k.Speed > 16f) Throttle = 0.6f;
            // drift through the long bends (the cleaner drivers do it more), let go on the way out
            if (k.DriftDir == 0) Drift = bend > 38f && k.Speed > 14f && Random.value < (1.2f - Sloppiness * 0.3f) * Time.deltaTime * 3f;
            else Drift = bend > 18f;

            // the odd mistake: running wide out of a corner, or a wobble
            if (Time.time > _nextMistakeCheck)
            {
                _nextMistakeCheck = Time.time + 1f;
                if (k.Race.Racing && Random.value < Sloppiness / 60f)
                {
                    _mistakeUntil = Time.time + Random.Range(0.5f, 1f);
                    _mistakeSteer = bend > 30f ? -Mathf.Sign(angle) * 0.6f : Random.Range(-0.8f, 0.8f);
                }
            }
            if (Time.time < _mistakeUntil) Steer = Mathf.Clamp(Steer + _mistakeSteer + Mathf.Sin(Time.time * 17f) * 0.3f, -1f, 1f);

            // wedged against something (during the race or the cool-down lap after it): back out
            if (k.Driving && Mathf.Abs(k.Speed) < 1.5f) _stuck += dt; else _stuck = 0f;
            if (_stuck > 1.2f) { _reverseUntil = Time.time + 0.9f; _stuck = 0f; }
            if (Time.time < _reverseUntil) { Throttle = -1f; Steer = -Steer; }

            UseItem = false;
            if (k.HeldItem != null)
            {
                _itemDelay -= dt;
                if (_itemDelay <= 0f && k.HeldItem.AiWantsToUse(k))
                {
                    UseItem = true;
                    _itemDelay = Random.Range(0.6f, 2.5f);
                }
            }
        }

        /// <summary>Pick a lane for the next moment based on the karts around.</summary>
        void Tactics(KartController k, float maxLane)
        {
            if (k.Race == null || !k.Driving) return;
            var track = k.Track;
            var right = track.Right(k.TrackIndex);
            var center = track.Point(k.TrackIndex);
            float myLane = Vector3.Dot(k.transform.position - center, right);
            foreach (var o in k.Race.Karts)
            {
                if (o == k) continue;
                var d = o.transform.position - k.transform.position;
                d.y = 0f;
                float along = Vector3.Dot(d, k.transform.forward);
                float across = Vector3.Dot(d, right);
                float theirLane = myLane + across;

                // a kart parked past the finish line: steer round it in good time, ignore it otherwise
                if (o.Finished)
                {
                    if (along > 2f && along < 22f && Mathf.Abs(across) < 2.4f)
                    {
                        float side = theirLane > 0f ? -1f : 1f;
                        if (Mathf.Abs(theirLane + side * 3.2f) > maxLane) side = -side;
                        Set(Mathf.Clamp(theirLane + side * 3.2f, -maxLane, maxLane), 1.2f);
                        return;
                    }
                    continue;
                }

                // a kart just ahead in my lane
                if (along > 2f && along < 12f && Mathf.Abs(across) < 2.2f)
                {
                    bool slower = o.Speed < k.Speed - 1f || o.IsSpinning;
                    if (slower || along < 5f)
                    {
                        // pull out to pass on the side with more room
                        float side = theirLane > 0f ? -1f : 1f;
                        if (Mathf.Abs(theirLane + side * 3.2f) > maxLane) side = -side;
                        Set(Mathf.Clamp(theirLane + side * 3.2f, -maxLane, maxLane), Random.Range(1.2f, 2f));
                        return;
                    }
                    // a straight behind a kart going the same pace: sit in its slipstream
                    if (Vector3.Angle(k.transform.forward, track.Tangent(k.TrackIndex + 8)) < 15f)
                    {
                        Set(Mathf.Clamp(theirLane, -maxLane, maxLane), 1f);
                        return;
                    }
                }
                // someone right behind me: an aggressive driver covers the inside line
                if (along < -2f && along > -8f && Aggression > 0.55f)
                {
                    Set(Mathf.Clamp(theirLane, -maxLane, maxLane), 0.8f);
                    return;
                }
                // alongside: an aggressive driver leans into them
                if (Mathf.Abs(along) < 1.5f && Mathf.Abs(across) < 3.2f && Aggression > 0.7f && Random.value < 0.35f)
                {
                    Set(Mathf.Clamp(myLane + Mathf.Sign(across) * 1.6f, -maxLane, maxLane), 0.6f);
                    return;
                }
            }
        }

        void Set(float lane, float seconds)
        {
            _tacticLane = lane;
            _tacticUntil = Time.time + seconds;
        }
    }
}

using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// Simple racing line follower: aim at a point ahead on the track (with a personal lane
    /// offset), ease off in tight turns, back up when stuck, and use items when it makes sense.
    /// </summary>
    public sealed class KartAI : IKartInput
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool UseItem { get; private set; }

        readonly float _laneBase;
        float _lane, _stuck, _reverseUntil, _itemDelay = 1f, _laneTimer;

        public KartAI(float laneOffset = 0f)
        {
            _laneBase = laneOffset;
            _lane = laneOffset;
        }

        public void Tick(KartController k)
        {
            float dt = Time.deltaTime;
            var track = k.Track;

            _laneTimer -= dt;
            if (_laneTimer <= 0)
            {
                _laneTimer = Random.Range(2f, 5f);
                _lane = Mathf.Clamp(_laneBase + Random.Range(-1.5f, 1.5f), -track.HalfWidth + 1.5f, track.HalfWidth - 1.5f);
            }

            float lookMeters = 7f + Mathf.Abs(k.Speed) * 0.45f;
            int ahead = Mathf.Max(2, Mathf.RoundToInt(lookMeters / track.SampleSpacing));
            int idx = k.TrackIndex + ahead;
            var target = track.Point(idx) + track.Right(idx) * _lane;
            var to = target - k.transform.position;
            to.y = 0;
            float angle = Vector3.SignedAngle(k.transform.forward, to, Vector3.up);

            Steer = Mathf.Clamp(angle / 25f, -1f, 1f);
            Throttle = Mathf.Abs(angle) > 45f ? 0.5f : 1f;

            // Look further ahead for sharp corners and slow down a little.
            var farTangent = track.Tangent(k.TrackIndex + ahead * 2);
            float bend = Vector3.Angle(k.transform.forward, farTangent);
            if (bend > 50f && k.Speed > 16f) Throttle = 0.6f;

            if (k.Race.Racing && Mathf.Abs(k.Speed) < 1.5f) _stuck += dt; else _stuck = 0f;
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
    }
}

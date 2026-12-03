#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using CozyGame.Characters;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Dev check for the lobby (on with "-cozySoak"): logs "[Soak]" lines when a character stands
    /// still while it should be walking, leaves the room, overlaps someone, or a walk is blocked.
    /// <see cref="Report"/> prints the totals.
    /// </summary>
    public sealed class LobbyDiagnostics : MonoBehaviour
    {
        public LobbyDirector Dir;

        sealed class Track { public Vector3 Pos; public float Since; public bool Reported; }
        readonly Dictionary<Object, Track> _still = new();
        readonly Dictionary<string, float> _overlapSince = new();
        readonly HashSet<string> _reported = new();
        int _stuck, _outside, _overlaps, _blocked, _playerTrips, _playerSits, _playerBlocked;
        float _tick, _playerTimer;
        ActivitySpot _playerTarget;

        public static bool Enabled => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cozySoak") >= 0;

        void Start()
        {
            // The player walks around on autopilot: to random points and to free spots it then uses.
            if (Dir.PlayerController != null) Dir.PlayerController.enabled = false;
        }

        void DrivePlayer()
        {
            var me = Dir.Player;
            if (me == null) return;
            _playerTimer -= Time.deltaTime;
            if (me.Spot != null)
            {
                if (_playerTimer <= 0f) { me.Vacate(); _playerTimer = 0.5f; }
                return;
            }
            if (_playerTarget != null)
            {
                if (!me.Steering.Arrived) return;
                if (me.Steering.GaveUp && Vector3.Distance(me.transform.position, _playerTarget.Approach) > 0.7f)
                {
                    _playerBlocked++;
                    Debug.Log($"[Soak] PLAYER blocked going to {_playerTarget.name} from {me.transform.position}");
                    _playerTarget.CancelReservation(me);
                }
                else { me.Occupy(_playerTarget); _playerSits++; _playerTimer = Random.Range(4f, 10f); }
                _playerTarget = null;
                return;
            }
            if (me.Steering.HasDestination || _playerTimer > 0f) return;
            _playerTrips++;
            var free = Dir.Room.Spots.FindAll(sp => sp.IsFree && sp.Kind != SpotKind.Nap);
            if (free.Count > 0 && Random.value < 0.5f)
            {
                var sp = free[Random.Range(0, free.Count)];
                if (sp.TryReserve(me)) { _playerTarget = sp; me.Steering.SetDestination(sp.Approach); return; }
            }
            me.Steering.SetDestination(Dir.Room.RandomWanderPoint());
            _playerTimer = Random.Range(1f, 3f);
        }

        void Update()
        {
            DrivePlayer();
            _tick -= Time.deltaTime;
            if (_tick > 0f || Dir == null || Dir.Room == null) return;
            _tick = 0.25f;

            var people = new List<RoomOccupant>();
            if (Dir.Player != null) people.Add(Dir.Player);
            foreach (var f in Dir.Friends)
            {
                if (f == null) continue;
                people.Add(f.Occupant);
                bool moving = f.StateName is "Walking" or "Wandering" or "Arriving" or "Leaving";
                CheckStill(f, f.Occupant.transform.position, moving && f.Occupant.Steering.HasDestination, f.Occupant.DisplayName + " (" + f.StateName + ")");
                if (!f.IsArriving && !f.IsLeaving) CheckInside(f.Occupant.transform.position, f.Occupant.DisplayName);
            }
            if (Dir.Cat != null)
            {
                var steer = Dir.Cat.GetComponent<AgentSteering>();
                CheckStill(Dir.Cat, Dir.Cat.transform.position, steer != null && steer.HasDestination, "the cat");
            }
            if (Dir.Player != null)
            {
                CheckInside(Dir.Player.transform.position, "the player");
                CheckStill(Dir.Player, Dir.Player.transform.position, Dir.Player.Steering.HasDestination, "the player");
            }

            // overlap: two standing people closer than their bodies allow, for more than a second
            for (int i = 0; i < people.Count; i++)
                for (int j = i + 1; j < people.Count; j++)
                {
                    var a = people[i]; var b = people[j];
                    string key = a.DisplayName + "|" + b.DisplayName;
                    var d = a.transform.position - b.transform.position; d.y = 0;
                    bool standing = a.Spot == null && b.Spot == null && a.Motor.Controller.enabled && b.Motor.Controller.enabled;
                    if (standing && d.magnitude < 0.4f)
                    {
                        if (!_overlapSince.TryGetValue(key, out var t)) _overlapSince[key] = Time.time;
                        else if (Time.time - t > 1f && _reported.Add("overlap " + key))
                        {
                            _overlaps++;
                            Debug.Log($"[Soak] OVERLAP {a.DisplayName} and {b.DisplayName} at {a.transform.position}");
                        }
                    }
                    else { _overlapSince.Remove(key); _reported.Remove("overlap " + key); }
                }

            int blocked = 0;
            foreach (var f in Dir.Friends) if (f != null) blocked += f.BlockedWalks;
            if (blocked > _blocked) { Debug.Log($"[Soak] BLOCKED walk (total {blocked})"); _blocked = blocked; }
        }

        void CheckStill(Object who, Vector3 pos, bool shouldMove, string label)
        {
            if (!_still.TryGetValue(who, out var t)) { _still[who] = new Track { Pos = pos, Since = Time.time }; return; }
            if (!shouldMove || (pos - t.Pos).sqrMagnitude > 0.02f) { t.Pos = pos; t.Since = Time.time; t.Reported = false; return; }
            if (!t.Reported && Time.time - t.Since > 6f)
            {
                t.Reported = true;
                _stuck++;
                Debug.Log($"[Soak] STUCK {label} at {pos}");
            }
        }

        void CheckInside(Vector3 pos, string label)
        {
            var b = Dir.Room.NavBounds; b.Expand(new Vector3(0.8f, 10f, 0.8f));
            if (b.Contains(pos)) return;
            if (_reported.Add("out " + label)) { _outside++; Debug.Log($"[Soak] OUTSIDE {label} at {pos}"); }
        }

        /// <summary>Totals (sent by the smoke runner at the end of a soak run).</summary>
        public void Report() => Debug.Log($"[Soak] REPORT stuck={_stuck} outside={_outside} overlaps={_overlaps} blocked={_blocked} friends={Dir.Friends.Count} playerTrips={_playerTrips} playerSits={_playerSits} playerBlocked={_playerBlocked}");
    }
}
#endif

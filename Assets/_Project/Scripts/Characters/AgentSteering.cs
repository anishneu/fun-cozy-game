using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CozyGame.Characters
{
    /// <summary>
    /// Pathfinding for AI-driven characters: a NavMeshAgent plans the path and the
    /// CharacterMotor does the moving (agent.updatePosition = false).
    /// Falls back to walking straight at the target if there is no NavMesh.
    /// Characters keep a little space from each other (they step aside instead of walking into
    /// someone), and when blocked they side-step for a moment before giving up.
    /// </summary>
    public sealed class AgentSteering : MonoBehaviour
    {
        public float StoppingDistance = 0.2f;

        /// <summary>How close another character may come before this one steers around them.</summary>
        public float PersonalSpace = 0.75f;

        static readonly List<AgentSteering> Active = new();

        CharacterMotor _motor;
        NavMeshAgent _agent;
        Vector3? _destination;
        float _bestDistance, _lastProgressTime, _sidestepUntil;
        Vector3 _sidestep;

        public bool HasDestination => _destination.HasValue;
        public bool Arrived { get; private set; }
        /// <summary>True when the last destination was given up because no progress was made.</summary>
        public bool GaveUp { get; private set; }
        /// <summary>The destination being walked to (if any).</summary>
        public Vector3? Destination => _destination;

        public static AgentSteering Add(GameObject go, CharacterMotor motor)
        {
            var s = go.AddComponent<AgentSteering>();
            s._motor = motor;
            if (NavMesh.SamplePosition(go.transform.position, out _, 3f, NavMesh.AllAreas))
            {
                var agent = go.AddComponent<NavMeshAgent>();
                agent.updatePosition = false;
                agent.updateRotation = false;
                agent.radius = 0.3f;
                agent.height = 1.4f;
                agent.speed = motor.runSpeed;
                agent.acceleration = 50f;
                agent.angularSpeed = 0f;
                agent.autoBraking = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                s._agent = agent;
            }
            return s;
        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public void SetDestination(Vector3 destination)
        {
            _destination = destination;
            Arrived = false;
            GaveUp = false;
            _bestDistance = float.MaxValue;
            _lastProgressTime = Time.time;
            _sidestepUntil = 0f;
            if (AgentReady)
            {
                _agent.nextPosition = transform.position;
                _agent.SetDestination(destination);
            }
        }

        public void Stop()
        {
            _destination = null;
            if (_motor != null) _motor.DesiredMove = Vector3.zero;
            if (AgentReady) _agent.ResetPath();
        }

        bool AgentReady => _agent != null && _agent.enabled && _agent.isOnNavMesh;

        /// <summary>Solid (walking or standing, not seated or passing through a doorway).</summary>
        bool Solid => _motor != null && _motor.Controller != null && _motor.Controller.enabled && !_motor.Frozen;

        void Update()
        {
            if (AgentReady) _agent.nextPosition = transform.position;
            if (!_destination.HasValue || _motor == null) return;

            var pos = transform.position;
            var target = _destination.Value;
            var flatDelta = new Vector3(target.x - pos.x, 0, target.z - pos.z);
            float remaining = flatDelta.magnitude;

            if (remaining <= StoppingDistance)
            {
                Arrived = true;
                Stop();
                return;
            }

            if (remaining < _bestDistance - 0.1f)
            {
                _bestDistance = remaining;
                _lastProgressTime = Time.time;
            }
            else
            {
                float stalled = Time.time - _lastProgressTime;
                if (stalled > 4f)
                {
                    GaveUp = true;
                    Arrived = true;
                    Stop();
                    return;
                }
                // Blocked for a moment: step to one side, then try again.
                if (stalled > 1f && Time.time > _sidestepUntil + 0.8f)
                {
                    var side = Vector3.Cross(Vector3.up, flatDelta.normalized);
                    _sidestep = side * (Random.value < 0.5f ? 1f : -1f);
                    _sidestepUntil = Time.time + 0.6f;
                }
            }

            Vector3 dir = flatDelta;
            if (AgentReady && _agent.hasPath && !_agent.pathPending)
            {
                dir = _agent.steeringTarget - pos;
                dir.y = 0;
                if (dir.sqrMagnitude < 0.0001f) dir = flatDelta;
            }
            dir.Normalize();

            if (Time.time < _sidestepUntil) dir = (dir * 0.3f + _sidestep).normalized;
            else if (Solid) dir = AvoidOthers(pos, dir, remaining);

            float slow = Mathf.Clamp01(remaining / 0.8f + 0.35f);
            _motor.DesiredMove = dir * slow;
        }

        /// <summary>Bend the walking direction around other characters close ahead (and away from anyone too close).</summary>
        Vector3 AvoidOthers(Vector3 pos, Vector3 dir, float remaining)
        {
            var steer = Vector3.zero;
            foreach (var o in Active)
            {
                if (o == this || !o.Solid) continue;
                var d = o.transform.position - pos; d.y = 0;
                float dist = d.magnitude;
                if (dist < 0.01f || dist > PersonalSpace || dist > remaining + 0.3f) continue;
                var toO = d / dist;
                float ahead = Vector3.Dot(dir, toO);
                float w = 1f - dist / PersonalSpace;
                // push away, and slide around people in front (pass on the side they're not on)
                steer -= toO * w * 0.8f;
                if (ahead > 0.2f)
                {
                    var side = Vector3.Cross(Vector3.up, dir);
                    steer += side * (Vector3.Dot(side, toO) > 0f ? -1f : 1f) * w * ahead;
                }
            }
            var result = dir + steer;
            return result.sqrMagnitude > 0.0001f ? result.normalized : dir;
        }
    }
}

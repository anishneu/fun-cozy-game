using UnityEngine;
using UnityEngine.AI;

namespace CozyGame.Characters
{
    /// <summary>
    /// Pathfinding for AI-driven characters: a NavMeshAgent plans the path and the
    /// CharacterMotor does the moving (agent.updatePosition = false).
    /// Falls back to walking straight at the target if there is no NavMesh.
    /// </summary>
    public sealed class AgentSteering : MonoBehaviour
    {
        public float StoppingDistance = 0.2f;

        CharacterMotor _motor;
        NavMeshAgent _agent;
        Vector3? _destination;
        float _bestDistance, _lastProgressTime;

        public bool HasDestination => _destination.HasValue;
        public bool Arrived { get; private set; }
        /// <summary>True when the last destination was given up because no progress was made.</summary>
        public bool GaveUp { get; private set; }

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

        public void SetDestination(Vector3 destination)
        {
            _destination = destination;
            Arrived = false;
            GaveUp = false;
            _bestDistance = float.MaxValue;
            _lastProgressTime = Time.time;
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
            else if (Time.time - _lastProgressTime > 3f)
            {
                GaveUp = true;
                Arrived = true;
                Stop();
                return;
            }

            Vector3 dir = flatDelta;
            if (AgentReady && _agent.hasPath && !_agent.pathPending)
            {
                dir = _agent.steeringTarget - pos;
                dir.y = 0;
                if (dir.sqrMagnitude < 0.0001f) dir = flatDelta;
            }

            float slow = Mathf.Clamp01(remaining / 0.8f + 0.35f);
            _motor.DesiredMove = dir.normalized * slow;
        }
    }
}

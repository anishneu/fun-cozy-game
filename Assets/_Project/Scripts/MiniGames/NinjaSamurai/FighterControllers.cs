using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>Third-person orbit camera with mouse/right-stick look and wall avoidance.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 6.5f;
        public float MouseSensitivity = 0.12f;
        public float StickSpeed = 180f;

        float _yaw, _pitch = 18f;
        Vector3 _pos;
        bool _init;

        public Vector3 Forward => Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0, _yaw, 0) * Vector3.right;

        public void SetYaw(float yaw) => _yaw = yaw;

        void LateUpdate()
        {
            if (Target == null) return;
            if (GameInput.GameplayAllowed && Cursor.lockState == CursorLockMode.Locked)
            {
                var look = GameInput.Look.ReadValue<Vector2>();
                _yaw += look.x * MouseSensitivity;
                _pitch -= look.y * MouseSensitivity;
            }
            if (GameInput.GameplayAllowed)
            {
                var stick = GameInput.LookStick.ReadValue<Vector2>();
                _yaw += stick.x * StickSpeed * Time.deltaTime;
                _pitch -= stick.y * StickSpeed * 0.6f * Time.deltaTime;
            }
            _pitch = Mathf.Clamp(_pitch, 4f, 65f);

            var pivot = Target.position + Vector3.up * 1.7f;
            var rot = Quaternion.Euler(_pitch, _yaw, 0);
            var back = rot * Vector3.back;
            float dist = Distance;
            var hits = Physics.SphereCastAll(pivot, 0.25f, back, Distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
                if (h.collider.GetComponent<CharacterController>() == null && h.distance > 0f)
                    dist = Mathf.Min(dist, h.distance - 0.1f);

            var desired = pivot + back * Mathf.Max(1f, dist);
            if (!_init) { _pos = desired; _init = true; }
            _pos = Vector3.Lerp(_pos, desired, 1f - Mathf.Exp(-18f * Time.deltaTime));
            transform.SetPositionAndRotation(_pos, rot);
        }
    }

    /// <summary>Local player: camera-relative movement, skills on LMB / RMB / Q / F aimed where the camera looks.</summary>
    public sealed class PlayerFighterController : MonoBehaviour
    {
        public Fighter Fighter;
        public OrbitCamera Cam;

        void Update()
        {
            var f = Fighter;
            if (f == null || f.IsDown || !f.Match.Playing)
            {
                if (f != null) f.Motor.DesiredMove = Vector3.zero;
                return;
            }

            var m = GameInput.MoveValue;
            f.Motor.DesiredMove = Cam.Forward * m.y + Cam.Right * m.x;

            var aim = Cam.Forward;
            if (GameInput.Pressed(GameInput.Attack)) f.TryUseSkill(0, aim);
            if (GameInput.Pressed(GameInput.Secondary)) f.TryUseSkill(1, aim);
            if (GameInput.Pressed(GameInput.Skill3)) f.TryUseSkill(2, aim);
            if (GameInput.Pressed(GameInput.Skill4)) f.TryUseSkill(3, aim);
        }
    }

    /// <summary>
    /// Bot brain. Ninjas: crack the cage, grab the crown, run for the nearest gate, use smoke
    /// and dash to escape. Samurai: guard posts around the cage, chase intruders and the
    /// crown carrier, return a dropped crown.
    /// </summary>
    public sealed class FighterBot : MonoBehaviour
    {
        public Fighter Fighter;
        public int Index;

        float _think;
        Vector3 _lastGoal = new(9999, 0, 9999);

        void Update()
        {
            var f = Fighter;
            if (f == null) return;
            if (!f.Match.Playing || f.IsDown)
            {
                f.Steering.Stop();
                _lastGoal = new Vector3(9999, 0, 9999);
                return;
            }
            _think -= Time.deltaTime;
            if (_think > 0f) return;
            _think = Random.Range(0.18f, 0.32f);
            if (f.Team == Team.Ninja) ThinkNinja();
            else ThinkSamurai();
        }

        void ThinkNinja()
        {
            var f = Fighter;
            var m = f.Match;
            var crown = m.Crown;
            var enemy = NearestEnemy(12f, out float ed);

            if (f.CarryingCrown)
            {
                MoveTo(m.Dojo.NearestEscape(f.transform.position));
                if (enemy != null && ed < 6f) UseSkills(enemy, ed, allowMelee: ed < 1.6f);
                return;
            }

            bool crownFree = crown.Current == Crown.State.Dropped || (crown.Current == Crown.State.OnPedestal && !m.Cage.Intact);
            if (crownFree)
            {
                MoveTo(crown.Position);
                if (enemy != null && ed < 2f) UseSkills(enemy, ed, true);
                return;
            }

            if (crown.Current == Crown.State.Carried)
            {
                if (enemy != null && ed < 7f) Engage(enemy, ed);
                else MoveTo(crown.Carrier.transform.position + crown.Carrier.transform.right * (Index % 2 == 0 ? 2f : -2f));
                return;
            }

            // Cage still intact. Guards close by? Smoke the cage so they lose sight of us.
            if (enemy != null && ed < 5f && m.Cage.DistanceFrom(f.transform.position) < 3f && !f.InSmoke && f.TryUseSkill(3, f.transform.forward))
                return;
            if (enemy != null && ed < 3f && !f.InSmoke && (f.Hp > f.MaxHp * 0.3f || Random.value < 0.3f))
            {
                Engage(enemy, ed);
                return;
            }
            var point = m.Dojo.CageAttackPoint(Index);
            var flat = point - f.transform.position;
            flat.y = 0;
            if (flat.magnitude > 0.6f && m.Cage.DistanceFrom(f.transform.position) > 1.4f)
            {
                MoveTo(point);
            }
            else
            {
                f.Steering.Stop();
                _lastGoal = new Vector3(9999, 0, 9999);
                f.TryUseSkill(0, m.Cage.transform.position - f.transform.position);
            }
            if (enemy != null && ed > 4f && ed < 12f && Random.value < 0.15f)
                f.TryUseSkill(1, enemy.transform.position - f.transform.position);
        }

        void ThinkSamurai()
        {
            var f = Fighter;
            var m = f.Match;
            var crown = m.Crown;

            if (crown.Current == Crown.State.Carried && crown.Carrier != null)
            {
                var c = crown.Carrier;
                float d = Flat(c.transform.position - f.transform.position).magnitude;
                Engage(c, d);
                return;
            }
            if (crown.Current == Crown.State.Dropped)
            {
                MoveTo(crown.Position);
                return;
            }

            Fighter target = null;
            float best = float.MaxValue;
            foreach (var e in m.Fighters)
            {
                if (e.Team == f.Team || e.IsDown) continue;
                float dSelf = Flat(e.transform.position - f.transform.position).magnitude;
                if (e.InSmoke && dSelf > 3f) continue;
                float dCage = Flat(e.transform.position).magnitude;
                if (dCage > 7f && dSelf > 4f) continue; // guards stay near the cage instead of chasing everywhere
                if (dSelf < best) { best = dSelf; target = e; }
            }
            if (target != null) Engage(target, best);
            else MoveTo(m.Dojo.GuardPost(Index));
        }

        void Engage(Fighter e, float d)
        {
            var f = Fighter;
            if (d > 1.5f) MoveTo(e.transform.position);
            else
            {
                f.Steering.Stop();
                _lastGoal = new Vector3(9999, 0, 9999);
                f.Motor.FaceNow(e.transform.position - f.transform.position);
            }
            UseSkills(e, d, true);
        }

        void UseSkills(Fighter e, float d, bool allowMelee)
        {
            var f = Fighter;
            var aim = e.transform.position - f.transform.position;
            for (int i = 0; i < f.Loadout.skills.Count; i++)
            {
                if (i == 0 && !allowMelee) continue;
                if (f.CooldownRemaining(i) > 0f) continue;
                var s = f.Loadout.skills[i];
                if (s != null && Random.value < s.BotDesire(f, e, d) && f.TryUseSkill(i, aim)) return;
            }
        }

        void MoveTo(Vector3 goal)
        {
            if ((goal - _lastGoal).sqrMagnitude < 0.36f && Fighter.Steering.HasDestination) return;
            _lastGoal = goal;
            Fighter.Steering.SetDestination(goal);
        }

        Fighter NearestEnemy(float maxDist, out float dist)
        {
            Fighter best = null;
            dist = float.MaxValue;
            foreach (var e in Fighter.Match.Fighters)
            {
                if (e.Team == Fighter.Team || e.IsDown) continue;
                float d = Flat(e.transform.position - Fighter.transform.position).magnitude;
                if (d > maxDist || d >= dist) continue;
                if (e.InSmoke && d > 3f) continue;
                best = e;
                dist = d;
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}

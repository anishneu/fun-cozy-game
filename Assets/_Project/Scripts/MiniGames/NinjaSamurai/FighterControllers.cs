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
        /// <summary>Over the shoulder: the camera sits a little to the right so you see what's in front of you.</summary>
        public float Shoulder = 0.75f;
        /// <summary>Degrees per second the camera drifts around on its own (while you're knocked out).</summary>
        public float AutoSpin;

        float _yaw, _pitch = 18f, _shake;
        Vector3 _pos;
        bool _init;

        public Vector3 Forward => Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0, _yaw, 0) * Vector3.right;

        public void SetYaw(float yaw) => _yaw = yaw;

        /// <summary>A short camera shake (hits, parries); amount is roughly meters.</summary>
        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        void LateUpdate()
        {
            if (Target == null) return;
            if (GameInput.GameplayAllowed && Cursor.lockState == CursorLockMode.Locked)
            {
                var look = GameInput.Look.ReadValue<Vector2>();
                _yaw += look.x * MouseSensitivity * GameSettings.MouseSensitivity;
                _pitch -= look.y * MouseSensitivity * GameSettings.MouseSensitivity;
            }
            if (GameInput.GameplayAllowed)
            {
                var stick = GameInput.LookStick.ReadValue<Vector2>();
                _yaw += stick.x * StickSpeed * Time.deltaTime;
                _pitch -= stick.y * StickSpeed * 0.6f * Time.deltaTime;
            }
            // (The camera only turns when you turn it: walking sideways stays sideways on screen.)
            _yaw += AutoSpin * Time.deltaTime;
            _pitch = Mathf.Clamp(_pitch, 4f, 65f);

            var rot = Quaternion.Euler(_pitch, _yaw, 0);
            var pivot = Target.position + Vector3.up * 1.9f + Quaternion.Euler(0, _yaw, 0) * Vector3.right * Shoulder;
            var back = rot * Vector3.back;
            float dist = Distance;
            var hits = Physics.SphereCastAll(pivot, 0.25f, back, Distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
                if (h.collider.GetComponent<CharacterController>() == null && h.distance > 0f)
                    dist = Mathf.Min(dist, h.distance - 0.1f);

            var desired = pivot + back * Mathf.Max(1f, dist);
            if (!_init) { _pos = desired; _init = true; }
            _pos = Vector3.Lerp(_pos, desired, 1f - Mathf.Exp(-18f * Time.deltaTime));
            var jitter = _shake > 0.001f ? (Vector3)Random.insideUnitCircle * _shake : Vector3.zero;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 1.2f);
            transform.SetPositionAndRotation(_pos + rot * jitter, rot);
        }
    }

    /// <summary>
    /// Local player: camera-relative movement, skills on 1 / 2 / 3 / 4 aimed where the camera looks
    /// (or, walking sideways or back, where you walk), dodge on Space. A ring on the floor marks
    /// the enemy your next swing will lock on to.
    /// </summary>
    public sealed class PlayerFighterController : MonoBehaviour
    {
        public Fighter Fighter;
        public OrbitCamera Cam;
        FloorMarker _marker;

        void Start() => _marker = CombatFx.Marker(new Color(1f, 0.42f, 0.38f, 0.9f));

        void OnDestroy() { if (_marker != null) Destroy(_marker.gameObject); }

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

            // aim where the camera looks; when walking sideways or back, aim where you walk
            var aim = m.sqrMagnitude > 0.1f && m.y < 0.5f ? f.Motor.DesiredMove.normalized : Cam.Forward;
            if (GameInput.Pressed(GameInput.Attack)) Use(f, 0, aim);
            if (GameInput.Pressed(GameInput.Secondary)) Use(f, 1, aim);
            if (GameInput.Pressed(GameInput.Skill3)) Use(f, 2, aim);
            if (GameInput.Pressed(GameInput.Skill4)) Use(f, 3, aim);
            if (GameInput.Pressed(GameInput.Ultimate))
            {
                bool ult = f.TryUseUltimate(aim);
                if (!ult && f.UltReady) f.Match.OnUltBlocked();
                if (LogSkills) Debug.Log($"[Skill] ultimate pressed -> {(ult ? "used" : "not ready")}");
            }
            if (GameInput.Pressed(GameInput.Dodge))
            {
                bool dodged = f.TryDodge(m.sqrMagnitude > 0.1f ? f.Motor.DesiredMove : -Cam.Forward);
                if (LogSkills) Debug.Log($"[Skill] dodge pressed -> {(dodged ? "dodged" : "not ready")}");
            }

            // the enemy the next swing locks on to
            if (_marker != null && f.Loadout.skills.Count > 0 && f.Loadout.skills[0] is MeleeSkill melee)
            {
                var t = f.FindTarget(aim, melee.range + melee.lunge, 75f);
                if (t != null) _marker.Place(t.transform.position, 0.75f);
            }
        }

        static void Use(Fighter f, int slot, Vector3 aim)
        {
            bool used = f.TryUseSkill(slot, aim);
            if (!used && slot < f.Loadout.skills.Count && !f.HasCharge(slot)) f.Match.OnNoCharge(slot);
            if (LogSkills) Debug.Log($"[Skill] slot {slot + 1} pressed -> {(used ? "used " + f.Loadout.skills[slot].displayName : "not ready")}");
        }

        /// <summary>The key test ("-cozyKeyTest") logs every skill press.</summary>
        static readonly bool LogSkills = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cozyKeyTest") >= 0;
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

        float _think, _nextDodgeCheck;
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
            // Now and then, hop aside from a swing that's coming in.
            if (Time.time >= _nextDodgeCheck)
            {
                _nextDodgeCheck = Time.time + 0.1f;
                foreach (var e in f.Match.Fighters)
                {
                    if (e.Team == f.Team || e.IsDown || Time.time - e.LastAttackAt > 0.1f) continue;
                    var d = Flat(f.transform.position - e.transform.position);
                    if (d.magnitude > 2.8f || Random.value > 0.3f) continue;
                    var side = Vector3.Cross(Vector3.up, d.normalized) * (Random.value < 0.5f ? 1f : -1f);
                    if (f.TryDodge(side + d.normalized * 0.5f)) break;
                }
            }
            _think -= Time.deltaTime;
            if (_think > 0f) return;
            _think = Random.Range(0.18f, 0.32f);
            // a full meter: use it when enemies are in reach
            if (f.UltReady)
            {
                var near = NearestEnemy(f.Team == Team.Ninja ? 9f : 4f, out _);
                if (near != null && f.TryUseUltimate(near.transform.position - f.transform.position)) return;
            }
            // hurt: grab an onigiri if one is close (not while carrying the crown)
            if (f.Hp < f.MaxHp * 0.4f && !f.CarryingCrown)
            {
                HealthPickup best = null;
                float bd = 12f;
                foreach (var h in HealthPickup.Active)
                {
                    if (!h.Available) continue;
                    float d = Flat(h.transform.position - f.transform.position).magnitude;
                    if (d < bd) { bd = d; best = h; }
                }
                if (best != null) { MoveTo(best.transform.position); return; }
            }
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

            // badly hurt and not needed for the crown: fall back, throwing stars, until health returns
            if (f.Hp < f.MaxHp * 0.35f && enemy != null && ed < 6f && crown.Current != Crown.State.Carried)
            {
                var away = Flat(f.transform.position - enemy.transform.position).normalized;
                MoveTo(f.transform.position + away * 5f + (m.SpawnPoint(Team.Ninja) - f.transform.position).normalized * 2f);
                if (ed < 2.2f) f.TryDodge(away);
                if (ed > 3f) f.TryUseSkill(1, enemy.transform.position - f.transform.position);
                return;
            }

            if (crown.Current == Crown.State.Carried)
            {
                if (enemy != null && ed < 7f) Engage(enemy, ed);
                else MoveTo(crown.Carrier.transform.position + crown.Carrier.transform.right * (Index % 2 == 0 ? 2f : -2f));
                return;
            }

            // Cage still intact. Guards close by? Smoke the cage so they lose sight of us.
            if (enemy != null && ed < 5f && m.Cage.DistanceFrom(f.transform.position) < 3f && !f.Hidden && f.TryUseSkill(3, f.transform.forward))
                return;
            if (enemy != null && ed < 3f && !f.Hidden && (f.Hp > f.MaxHp * 0.3f || Random.value < 0.3f))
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
                // smoke hides a ninja, but not the sound of glass cracking: anyone at the cage is heard
                bool atCage = m.Cage.Intact && m.Cage.DistanceFrom(e.transform.position) < 1.6f;
                if (e.Hidden && dSelf > 3.5f && !(atCage && dSelf < 6f)) continue;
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
                if (f.CooldownRemaining(i) > 0f || !f.HasCharge(i)) continue;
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
                if (e.Hidden && d > 3.5f) continue;
                best = e;
                dist = d;
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}

using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// A combatant (player, friend or bot). Holds HP, cooldowns and status effects. Controllers
    /// (PlayerFighterController / FighterBot) only set Motor.DesiredMove and call TryUseSkill.
    /// </summary>
    public sealed class Fighter : MonoBehaviour
    {
        public Participant Info;
        public Team Team;
        public TeamLoadout Loadout;
        public NinjaSamuraiMatch Match;
        public bool IsLocal;

        public CharacterVisual Visual { get; private set; }
        public CharacterAnimator Anim { get; private set; }
        public CharacterMotor Motor { get; private set; }
        public AgentSteering Steering { get; private set; }

        public float Hp;
        public float MaxHp => Loadout.maxHp;
        public float BlockUntil, StunUntil, InvulnerableUntil;
        public int KOs, Downs;
        public readonly float[] CooldownUntil = new float[4];
        public float RespawnAt { get; private set; }

        public bool IsDown { get; private set; }
        public bool IsBlocking => Time.time < BlockUntil;
        public bool IsStunned => Time.time < StunUntil;
        public bool CanAct => !IsDown && !IsStunned && Match.Playing;
        public bool CarryingCrown => Match.Crown != null && Match.Crown.Carrier == this;
        public bool InSmoke => SmokeCloud.Contains(transform.position);
        public Vector3 Chest => transform.position + Vector3.up * 0.9f;

        float _speedBuff = 1f, _speedBuffUntil, _chargeUntil, _chargeDamage, _chargeKnock;
        readonly HashSet<Fighter> _chargeHits = new();
        WorldLabel _tag;

        public static Fighter Spawn(NinjaSamuraiMatch match, Participant info, Team team, Vector3 position, bool isLocal)
        {
            var go = new GameObject($"{team}: {info.displayName}");
            go.transform.SetParent(match.transform, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(-position.WithY(0).normalized);

            var f = go.AddComponent<Fighter>();
            f.Info = info;
            f.Team = team;
            f.Match = match;
            f.IsLocal = isLocal;
            f.Loadout = TeamLoadout.Load(team);
            f.Hp = f.MaxHp;

            f.Visual = CharacterVisual.Create(go.transform, info.appearance);
            f.Anim = go.AddComponent<CharacterAnimator>();
            f.Anim.Visual = f.Visual;
            f.Motor = CharacterMotor.Add(go, f.Visual.TotalHeight, 0.3f);
            f.Motor.walkSpeed = f.Loadout.moveSpeed;
            f.Motor.runSpeed = f.Loadout.moveSpeed;
            f.Motor.turnSpeed = 900f;
            f.Steering = AgentSteering.Add(go, f.Motor);
            f.Steering.StoppingDistance = 0.35f;
            f.AddTeamGear();

            var label = isLocal ? $"{info.displayName} (you)" : info.displayName;
            f._tag = WorldUI.Instance.Add(go.transform, Vector3.up * (f.Visual.TotalHeight + 0.35f), label, 20, color: f.Loadout.teamColor);
            return f;
        }

        void AddTeamGear()
        {
            var hand = Visual.HandR;
            var steel = new Color(0.86f, 0.88f, 0.94f);
            if (Team == Team.Ninja)
            {
                var cloth = new Color(0.22f, 0.24f, 0.36f);
                Visual.AddHeadLayer(CharacterArt.Headband(PaperView.Front, cloth), CharacterArt.Headband(PaperView.Side, cloth), CharacterArt.Headband(PaperView.Back, cloth), 69);
                Visual.AttachSprite(hand, SpriteKit.InkLimb, new Vector2(0, -0.01f), new Vector2(0.03f, 0.26f), steel, 77);
                Visual.AttachSprite(hand, SpriteKit.InkLimb, new Vector2(0, 0.03f), new Vector2(0.04f, 0.07f), cloth, 78);
            }
            else
            {
                var red = new Color(0.78f, 0.26f, 0.24f);
                var gold = new Color(0.98f, 0.8f, 0.36f);
                Visual.AddHeadLayer(CharacterArt.Kabuto(PaperView.Front, red, gold), CharacterArt.Kabuto(PaperView.Side, red, gold), CharacterArt.Kabuto(PaperView.Back, red, gold), 69);
                Visual.AttachSprite(hand, SpriteKit.InkLimb, new Vector2(0, -0.03f), new Vector2(0.032f, 0.44f), steel, 77);
                Visual.AttachSprite(hand, SpriteKit.InkLimb, new Vector2(0, 0.05f), new Vector2(0.045f, 0.11f), new Color(0.2f, 0.15f, 0.18f), 78);
            }
        }

        public bool TryUseSkill(int slot, Vector3 aim)
        {
            if (!CanAct || slot < 0 || slot >= Loadout.skills.Count) return false;
            var skill = Loadout.skills[slot];
            if (skill == null || Time.time < CooldownUntil[slot]) return false;
            aim.y = 0;
            if (aim.sqrMagnitude < 0.001f) aim = transform.forward;
            aim.Normalize();
            Motor.FaceNow(aim);
            if (!skill.Activate(this, aim)) return false;
            CooldownUntil[slot] = Time.time + skill.cooldown;
            return true;
        }

        public float CooldownRemaining(int slot) => Mathf.Max(0f, CooldownUntil[slot] - Time.time);

        public void TakeHit(Fighter attacker, float damage, Vector3 knock)
        {
            if (IsDown || Time.time < InvulnerableUntil) return;
            if (IsBlocking && attacker != null)
            {
                var toAttacker = attacker.transform.position - transform.position;
                if (Vector3.Dot(transform.forward, toAttacker) > 0f)
                {
                    damage *= 0.25f;
                    knock *= 0.3f;
                    attacker.Stun(0.8f);
                    WorldUI.Instance.Say(transform, Vector3.up * 2.2f, "Blocked!", 0.8f);
                }
            }
            Hp -= damage;
            Motor.AddImpulse(knock);
            if (!Anim.IsPlayingOneShot) Anim.PlayOneShot(CharacterPose.Stunned, 0.2f);
            if (Hp <= 0f) GoDown(attacker);
        }

        public void Stun(float seconds)
        {
            StunUntil = Mathf.Max(StunUntil, Time.time + seconds);
            Anim.PlayOneShot(CharacterPose.Stunned, seconds);
        }

        public void SpeedBuff(float mult, float seconds)
        {
            _speedBuff = mult;
            _speedBuffUntil = Time.time + seconds;
        }

        public void StartCharge(float seconds, float damage, float knock)
        {
            _chargeUntil = Time.time + seconds;
            _chargeDamage = damage;
            _chargeKnock = knock;
            _chargeHits.Clear();
        }

        void GoDown(Fighter by)
        {
            Hp = 0f;
            IsDown = true;
            Downs++;
            if (by != null) by.KOs++;
            RespawnAt = Time.time + Loadout.respawnSeconds;
            Steering.Stop();
            Motor.DesiredMove = Vector3.zero;
            Motor.Frozen = true;
            Anim.CancelOneShot();
            Anim.Pose = CharacterPose.Down;
            Match.OnFighterDown(this, by);
        }

        void Respawn()
        {
            IsDown = false;
            Hp = MaxHp;
            Motor.Teleport(Match.SpawnPoint(Team));
            Motor.Frozen = false;
            Anim.Pose = CharacterPose.Idle;
            InvulnerableUntil = Time.time + 1.5f;
            System.Array.Clear(CooldownUntil, 0, CooldownUntil.Length);
        }

        void Update()
        {
            Anim.Speed = Motor.PlanarSpeed;

            if (IsDown)
            {
                if (Time.time >= RespawnAt && Match.Playing) Respawn();
                return;
            }

            if (Time.time > _speedBuffUntil) _speedBuff = 1f;
            float mult = _speedBuff;
            if (IsBlocking) mult *= 0.45f;
            if (CarryingCrown) mult *= 0.75f;
            if (IsStunned || !Match.Playing) mult = 0f;
            Motor.SpeedMultiplier = mult;

            if (!Anim.IsPlayingOneShot) Anim.Pose = CarryingCrown ? CharacterPose.Carry : CharacterPose.Idle;

            if (Time.time < _chargeUntil)
            {
                foreach (var e in Match.Fighters)
                {
                    if (e.Team == Team || e.IsDown || _chargeHits.Contains(e)) continue;
                    if ((e.transform.position - transform.position).magnitude < 1.3f)
                    {
                        _chargeHits.Add(e);
                        e.TakeHit(this, _chargeDamage, transform.forward * _chargeKnock);
                    }
                }
            }

            // Hide enemy name tags when they're in smoke (from the local player's point of view).
            if (_tag != null) _tag.Hidden = Match.LocalTeam != Team && InSmoke;
        }

        void OnDestroy() => _tag?.Remove();
    }

    static class VectorExt
    {
        public static Vector3 WithY(this Vector3 v, float y) => new(v.x, y, v.z);
    }
}

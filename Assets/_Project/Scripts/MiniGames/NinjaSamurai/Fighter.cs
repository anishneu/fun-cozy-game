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

        /// <summary>The figure: the painted ninja sheet (ninjas, and male samurai wearing it with a
        /// lacquered samurai mask), or the rig in samurai armor (female samurai).</summary>
        public IFigure Visual { get; private set; }
        public IFigureAnimator Anim { get; private set; }
        public CharacterMotor Motor { get; private set; }
        public AgentSteering Steering { get; private set; }

        public float Hp;
        public float MaxHp => Loadout.maxHp;
        public float BlockUntil, StunUntil, InvulnerableUntil;
        public int KOs, Downs;
        public readonly float[] CooldownUntil = new float[4];
        /// <summary>Charges left per skill slot (skills with charges), and hits landed toward the next one.</summary>
        public readonly int[] Charges = new int[4], HitProgress = new int[4];
        /// <summary>The slot whose skill is being used right now (so its hits know where they came from).</summary>
        public int CurrentSlot { get; private set; } = -1;
        /// <summary>When this fighter last swung or threw (bots read it to dodge and guard).</summary>
        public float LastAttackAt = -10f;
        /// <summary>Afterimages are left behind until then (dash, dodge, charge).</summary>
        public float TrailUntil;
        /// <summary>Dodge (Space): a quick hop with a moment untouchable, on a short cooldown.</summary>
        public const float DodgeCooldown = 1.3f;
        /// <summary>The crown is heavy: its carrier moves at this fraction of their speed.</summary>
        public const float CrownCarrySpeed = 0.72f;
        public float DodgeReadyAt { get; private set; }
        public bool Dodging => Time.time < _dodgeUntil;
        public float RespawnAt { get; private set; }

        public bool IsDown { get; private set; }
        public bool IsBlocking => Time.time < BlockUntil;
        public bool IsStunned => Time.time < StunUntil;
        public bool CanAct => !IsDown && !IsStunned && Match.Playing;
        public bool CarryingCrown => Match.Crown != null && Match.Crown.Carrier == this;
        public bool InSmoke => SmokeCloud.Contains(transform.position);
        public bool InBush => BushPatch.Contains(transform.position);
        /// <summary>In smoke or a bush: enemies further than a few meters can't spot this fighter
        /// (unless a samurai war cry has revealed them).</summary>
        public bool Hidden => (InSmoke || InBush) && !Revealed;

        // ---- status effects (the samurai kit leans on these) ----
        /// <summary>Unflinching (a samurai's heavy wind-up, a charge): hits still hurt, but don't knock back or stun.</summary>
        public float ArmorUntil;
        public bool HasArmor => Time.time < ArmorUntil;
        /// <summary>When the guard went up, and how long its opening "perfect parry" window lasts.</summary>
        public float GuardStartedAt = -10f, PerfectWindow = 0.3f;
        /// <summary>Guard raised just now: a sword is countered hard, a thrown star flies back.</summary>
        public bool PerfectGuard => IsBlocking && Time.time - GuardStartedAt <= PerfectWindow;
        /// <summary>A perfect parry readies a riposte: the next swing lands as a heavy counter-cut.</summary>
        public float RiposteUntil;
        /// <summary>A war cry rang out: smoke and bushes don't hide this fighter until then.</summary>
        public float RevealedUntil;
        public bool Revealed => Time.time < RevealedUntil;
        /// <summary>War cry resolve: damage taken is multiplied by ResistMult until then.</summary>
        public float ResistUntil, ResistMult = 1f;
        public bool Resolute => Time.time < ResistUntil;

        /// <summary>The ultimate meter (0..1): fills from damage dealt (and a little from damage taken).</summary>
        public float Ult;
        public bool UltReady => Ult >= 1f;
        public bool UsingUlt { get; private set; }
        /// <summary>The sword combo: which swing comes next and until when the chain holds.</summary>
        public int ComboStep;
        public float ComboUntil;
        /// <summary>Extra recovery the current skill adds to its cooldown (a combo finisher).</summary>
        public float ExtraCooldown;
        public Vector3 Chest => transform.position + Vector3.up * (Visual != null ? Visual.TotalHeight * 0.58f : 1.1f);

        float _speedBuff = 1f, _speedBuffUntil, _chargeUntil, _chargeDamage, _chargeKnock, _chargeStun, _flashUntil, _dodgeUntil, _nextGhost;
        float _slowMult = 1f, _slowUntil, _lastHurtAt = -10f, _chainUntil;
        int _chain;

        /// <summary>Pacing: hits that pile onto one fighter in quick succession (a gang-up, a full
        /// combo) each deal a little less, down to this fraction, so nobody melts in an instant.</summary>
        public const float ChainStep = 0.12f, ChainFloor = 0.55f, ChainWindow = 1.1f;
        /// <summary>Out of the fight for this long: health trickles back (TeamLoadout.regenPerSecond).</summary>
        public const float RegenDelay = 4f;
        /// <summary>Damage dealt (or taken) that fills the ultimate meter once.</summary>
        public const float UltFromDealt = 360f, UltFromTaken = 600f;
        int _chargeSlot = -1;
        readonly HashSet<Fighter> _chargeHits = new();
        WorldLabel _tag, _bar;
        RectTransform _barFill;
        SpriteRenderer _guard;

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

            if (UsesRig(info.appearance, team))
            {
                // female samurai: the rig in samurai armor under the player's painted head
                var body = RigBody.Create(go.transform, RigLook.From(info.appearance, RigOutfit.Samurai, f.Loadout.teamColor));
                var rig = go.AddComponent<RigAnimator>();
                rig.Body = body;
                AddShadow(go.transform);
                f.Visual = body;
                f.Anim = rig;
            }
            else
            {
                // the painted ninja sheet: drawn walks, cuts and throws, with bones for the rest
                var visual = CharacterVisual.Create(go.transform, Costume(info.appearance, team));
                var anim = go.AddComponent<CharacterAnimator>();
                anim.Visual = visual;
                f.Visual = visual;
                f.Anim = anim;
                AddTeamGear(visual, team);
            }
            f.Motor = CharacterMotor.Add(go, f.Visual.TotalHeight, 0.3f);
            f.Motor.walkSpeed = f.Loadout.moveSpeed;
            f.Motor.runSpeed = f.Loadout.moveSpeed;
            f.Motor.turnSpeed = 900f;
            // These fighters cover ground fast: long strides keep a drawn walk at a believable cadence
            // instead of a frantic shuffle. (The ninja sheets' filmed walks step their own measured
            // stride instead, so the planted foot doesn't slide.)
            f.Anim.StrideScale = 2f;
            f.Steering = AgentSteering.Add(go, f.Motor);
            f.Steering.StoppingDistance = 0.35f;
            for (int i = 0; i < f.Loadout.skills.Count && i < 4; i++)
                if (f.Loadout.skills[i] != null) f.Charges[i] = f.Loadout.skills[i].maxCharges;
            f._guard = CombatFx.GuardShield(go.transform);

            // (your own name stays off: the camera is right behind you, so it would float over whoever is ahead)
            if (!isLocal) f._tag = WorldUI.Instance.Add(go.transform, Vector3.up * (f.Visual.TotalHeight + 0.5f), info.displayName, 18, color: team == Team.Samurai ? HudKit.SamuraiRed : HudKit.NinjaBlue, slanted: true);
            // everyone else shows a health bar under the name
            if (!isLocal) f._bar = WorldUI.Instance.AddBar(go.transform, Vector3.up * (f.Visual.TotalHeight + 0.32f), team == Team.Samurai ? HudKit.SamuraiRed : HudKit.NinjaBlue, out f._barFill);
            return f;
        }

        /// <summary>Female samurai fight as the rig in samurai armor; everyone else is painted.</summary>
        public static bool UsesRig(CharacterAppearance look, Team team) =>
            team == Team.Samurai && CharacterOptions.GenderOf(look ?? new CharacterAppearance()) == Gender.Female;

        /// <summary>The player's painted look for the team (fighter and portraits): ninjas in the ninja gi;
        /// male samurai in the same gi with a red lacquered samurai mask and red headband; female
        /// samurai (a rig in the dojo) in their everyday clothes for portraits.</summary>
        public static CharacterAppearance Costume(CharacterAppearance look, Team team)
        {
            var c = (look ?? new CharacterAppearance()).Clone();
            if (team == Team.Ninja)
            {
                c.clothesTop = new Color(0.2f, 0.2f, 0.25f);      // a soft black, so the folds still read
                c.clothesBottom = new Color(0.15f, 0.15f, 0.19f);
                c.outfit = "Ninja";
            }
            else c.outfit = UsesRig(c, team) ? "" : "Ninja/Samurai";
            return c;
        }

        /// <summary>Held blades (and a black headband where the painted gi doesn't draw its own):
        /// a short ninjato for ninjas, a long katana and a crested kabuto for samurai.</summary>
        static void AddTeamGear(CharacterVisual visual, Team team)
        {
            if (team == Team.Ninja)
            {
                var cloth = new Color(0.1f, 0.1f, 0.13f);
                visual.AddHeadLayer(Gear.Headband(PaperView.Front, cloth), Gear.Headband(PaperView.Side, cloth), Gear.Headband(PaperView.Back, cloth), 60);
            }
            else Gear.WearHelmet(visual);
            var blade = Gear.Blade(team == Team.Samurai);
            visual.AttachSprite(visual.HandR, blade, Vector2.zero, blade.bounds.size, Color.white, 77);
        }

        static void AddShadow(Transform parent)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.46f, 0.26f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteKit.ShadowBlob;
            sr.color = new Color(0.1f, 0.16f, 0.16f, 0.3f);
            sr.sortingOrder = -120;
        }

        public bool TryUseSkill(int slot, Vector3 aim)
        {
            if (!CanAct || slot < 0 || slot >= Loadout.skills.Count) return false;
            var skill = Loadout.skills[slot];
            if (skill == null || Time.time < CooldownUntil[slot] || !HasCharge(slot)) return false;
            aim.y = 0;
            if (aim.sqrMagnitude < 0.001f) aim = transform.forward;
            aim.Normalize();
            Motor.FaceNow(aim);
            CurrentSlot = slot;
            bool used = skill.Activate(this, aim);
            CurrentSlot = -1;
            if (!used) return false;
            CooldownUntil[slot] = Time.time + skill.cooldown + ExtraCooldown;
            ExtraCooldown = 0f;
            if (skill.UsesCharges) Charges[slot]--;
            return true;
        }

        public float CooldownRemaining(int slot) => Mathf.Max(0f, CooldownUntil[slot] - Time.time);

        /// <summary>Whether the skill in this slot has a charge left (always true for skills without charges).</summary>
        public bool HasCharge(int slot)
        {
            var s = slot >= 0 && slot < Loadout.skills.Count ? Loadout.skills[slot] : null;
            return s == null || !s.UsesCharges || Charges[slot] > 0;
        }

        /// <summary>Hits still needed for the next charge of this slot's skill (0 when it's full or has no charges).</summary>
        public int HitsToNextCharge(int slot)
        {
            var s = slot >= 0 && slot < Loadout.skills.Count ? Loadout.skills[slot] : null;
            if (s == null || !s.UsesCharges || Charges[slot] >= s.maxCharges) return 0;
            return Mathf.Max(1, s.hitsPerCharge - HitProgress[slot]);
        }

        /// <summary>A hit this fighter landed (from <paramref name="slot"/>): every other skill with
        /// charges moves toward its next one.</summary>
        void LandedHit(int slot)
        {
            for (int i = 0; i < Loadout.skills.Count && i < 4; i++)
            {
                var s = Loadout.skills[i];
                if (i == slot || s == null || !s.UsesCharges || Charges[i] >= s.maxCharges) continue;
                if (++HitProgress[i] < Mathf.Max(1, s.hitsPerCharge)) continue;
                HitProgress[i] = 0;
                Charges[i]++;
                if (IsLocal) Match.OnChargeEarned(i, s);
            }
        }

        /// <summary>The nearest standing enemy within <paramref name="range"/> and <paramref name="angle"/>
        /// degrees of <paramref name="aim"/> (aim help for swings and throws), or null.</summary>
        public Fighter FindTarget(Vector3 aim, float range, float angle)
        {
            aim.y = 0;
            Fighter best = null;
            float bestScore = float.MaxValue;
            foreach (var e in Match.Fighters)
            {
                if (e.Team == Team || e.IsDown) continue;
                var d = e.transform.position - transform.position;
                d.y = 0;
                float dist = d.magnitude;
                if (dist > range) continue;
                float a = dist < 0.01f ? 0f : Vector3.Angle(aim, d);
                if (a > angle) continue;
                float score = dist + a * 0.03f;   // close and near the aim
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        /// <summary>Dodge: a quick hop (the way you're moving, or back) with a moment untouchable.</summary>
        public bool TryDodge(Vector3 dir)
        {
            if (!CanAct || Time.time < DodgeReadyAt || Motor.Bursting) return false;
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            dir.Normalize();
            Motor.Burst(dir * 15f, 0.2f);
            _dodgeUntil = Time.time + 0.32f;
            InvulnerableUntil = Mathf.Max(InvulnerableUntil, _dodgeUntil);
            TrailUntil = Time.time + 0.2f;
            DodgeReadyAt = Time.time + DodgeCooldown;
            Match.PlayNear(Sfx.Dodge, transform.position);
            return true;
        }

        /// <summary>
        /// Take a hit. Returns true if it landed. Dodging or just respawned: it misses. Guarding and
        /// facing the attacker: no damage, a thrown star bounces off, and a sword is parried (its
        /// owner is stunned). Otherwise: damage, a flash, sparks and a number, a stagger and knockback.
        /// </summary>
        public bool TakeHit(Fighter attacker, float damage, Vector3 knock, int slot = -1, bool ranged = false)
        {
            if (IsDown) return false;
            var over = Vector3.up * (Visual.TotalHeight + 0.15f);
            if (Time.time < InvulnerableUntil)
            {
                if (Dodging && (attacker != null && (attacker.IsLocal || IsLocal)))
                    WorldUI.Instance.Pop(transform, over, "Dodged", new Color(0.8f, 0.9f, 1f), 24, 0.7f);
                return false;
            }
            if (IsBlocking && attacker != null)
            {
                var from = ranged ? -knock : attacker.transform.position - transform.position;
                from.y = 0;
                if (Vector3.Dot(transform.forward, from) > 0f)
                {
                    bool perfect = PerfectGuard;
                    bool local = IsLocal || attacker.IsLocal;
                    CombatFx.Hit(Chest + transform.forward * 0.5f, perfect ? new Color(1f, 0.85f, 0.4f) : new Color(0.9f, 0.9f, 0.95f), perfect ? 1.3f : 0.8f);
                    Motor.AddImpulse(knock * 0.25f);
                    var overThem = Vector3.up * (attacker.Visual.TotalHeight + 0.15f);
                    if (!ranged && perfect)
                    {
                        // a perfect parry: the blade is turned aside, the attacker reels, and a riposte is ready
                        attacker.Stun(1.3f);
                        attacker.Motor.AddImpulse(Flat(attacker.transform.position - transform.position).normalized * 7f);
                        RiposteUntil = Time.time + 1.6f;
                        Match.PlayNear(Sfx.Parry, transform.position);
                        WorldUI.Instance.Pop(attacker.transform, overThem, "COUNTERED!", UiKit.GoldColor, 34);
                        CombatFx.FloorRing(transform.position, 2f, new Color(1f, 0.85f, 0.4f, 0.9f), 0.35f);
                        if (local) { Match.Shake(0.22f); Match.HitStop(0.08f); }
                    }
                    else if (!ranged)
                    {
                        // a late guard still holds: the attacker is shoved off and briefly off-balance
                        attacker.Stun(0.45f);
                        attacker.Motor.AddImpulse(Flat(attacker.transform.position - transform.position).normalized * 5f);
                        Match.PlayNear(Sfx.Clang, transform.position);
                        WorldUI.Instance.Pop(attacker.transform, overThem, "Blocked", new Color(0.85f, 0.88f, 0.95f), 26, 0.7f);
                        if (local) Match.Shake(0.12f);
                    }
                    else
                    {
                        WorldUI.Instance.Pop(transform, over, perfect ? "Deflected!" : "Blocked", perfect ? UiKit.GoldColor : new Color(0.85f, 0.88f, 0.95f), perfect ? 28 : 24, 0.7f);
                        Match.PlayNear(perfect ? Sfx.Parry : Sfx.Clang, transform.position);
                        if (local) Match.Shake(0.08f);
                    }
                    return false;
                }
            }
            // pacing: a pile-on deals a little less with each extra hit, and war-cry resolve softens blows
            _chain = Time.time < _chainUntil ? _chain + 1 : 0;
            _chainUntil = Time.time + ChainWindow;
            damage *= Mathf.Max(ChainFloor, 1f - ChainStep * _chain);
            if (Resolute) damage *= ResistMult;
            _lastHurtAt = Time.time;
            if (HasArmor) knock *= 0.15f;   // unflinching: barely moved
            Hp -= damage;
            if (attacker != null) Match.DamageDealt[(int)attacker.Team] += damage;
            if (attacker != null) Match.DamageBySource[(int)attacker.Team, slot >= 0 && slot < 4 ? slot + 1 : 0] += damage;
            Motor.AddImpulse(knock);
            _flashUntil = Time.time + 0.12f;
            Match.PlayNear(damage >= 20f ? Sfx.HitHeavy : Sfx.Hit, transform.position, IsLocal || (attacker != null && attacker.IsLocal) ? 1f : 0.7f);
            // the meter fills from damage dealt (about two knockouts' worth) and a little from damage taken
            Ult = Mathf.Min(1f, Ult + damage / UltFromTaken);
            if (attacker != null && !attacker.UsingUlt) attacker.Ult = Mathf.Min(1f, attacker.Ult + damage / UltFromDealt);
            CombatFx.Hit(Chest + Vector3.up * 0.1f, attacker != null && attacker.Team == Team.Ninja ? new Color(0.75f, 0.85f, 1f) : new Color(1f, 0.72f, 0.5f), damage >= 20f ? 1f : 0.75f);
            var numColor = IsLocal ? new Color(1f, 0.45f, 0.42f) : attacker != null && attacker.IsLocal ? new Color(1f, 0.93f, 0.55f) : new Color(1f, 1f, 1f, 0.85f);
            WorldUI.Instance.Pop(transform, over + new Vector3(Random.Range(-0.25f, 0.25f), 0, 0), Mathf.CeilToInt(damage).ToString(), numColor, damage >= 20f ? 34 : 28);
            if (!HasArmor && (!Anim.IsPlayingOneShot || Anim.Pose != CharacterPose.Attack)) Anim.PlayOneShot(CharacterPose.Stunned, 0.22f);
            if (attacker != null)
            {
                attacker.LandedHit(slot);
                if (attacker.IsLocal) Match.OnLocalHit(this, damage);
            }
            if (IsLocal) Match.OnLocalHurt(damage);
            if (Hp <= 0f) GoDown(attacker);
            return true;
        }

        // ---------------- ultimates ----------------

        /// <summary>Unleash the ultimate (R) when the meter is full. False if there's nobody in reach.</summary>
        public bool TryUseUltimate(Vector3 aim)
        {
            if (!CanAct || !UltReady || UsingUlt) return false;
            if (Team == Team.Ninja)
            {
                var targets = new List<Fighter>();
                foreach (var e in Match.Fighters)
                    if (e.Team != Team && !e.IsDown && (e.transform.position - transform.position).magnitude < 11f) targets.Add(e);
                if (targets.Count == 0) return false;
                targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position - transform.position).sqrMagnitude));
                if (targets.Count > 3) targets.RemoveRange(3, targets.Count - 3);
                Ult = 0f;
                StartCoroutine(ShadowFlurry(targets));
            }
            else
            {
                Ult = 0f;
                StartCoroutine(Iaijutsu());
            }
            return true;
        }

        /// <summary>Ninja ultimate: blink behind each nearby enemy in turn and cut them down.</summary>
        System.Collections.IEnumerator ShadowFlurry(List<Fighter> targets)
        {
            UsingUlt = true;
            if (IsLocal) Match.UltBanner("SHADOW FLURRY!");
            Match.PlayNear(Sfx.Ultimate, transform.position);
            InvulnerableUntil = Time.time + 0.3f + targets.Count * 0.24f;
            foreach (var t in targets)
            {
                if (t == null || t.IsDown || IsDown) continue;
                TrailUntil = Time.time + 0.12f;
                // behind them, but never through a wall or into a pillar: stop where the walkable floor ends
                var behind = t.transform.position - t.transform.forward * 1.3f;
                if (UnityEngine.AI.NavMesh.Raycast(t.transform.position, behind, out var edge, UnityEngine.AI.NavMesh.AllAreas))
                    behind = Vector3.MoveTowards(edge.position, t.transform.position, 0.15f);
                CombatFx.Afterimage(this, new Color(0.4f, 0.5f, 1f, 0.7f));
                Motor.Teleport(behind);
                var dir = t.transform.position - transform.position;
                dir.y = 0f;
                Motor.FaceNow(dir);
                Anim.PlayOneShot(CharacterPose.Attack, 0.2f);
                CombatFx.Slash(this, dir, 2.2f, new Color(0.7f, 0.8f, 1f, 1f), true);
                t.TakeHit(this, 28f, dir.normalized * 7f, -1, false);
                if (IsLocal || t.IsLocal) Match.HitStop(0.06f);
                yield return new WaitForSeconds(0.24f);
            }
            UsingUlt = false;
        }

        /// <summary>Samurai ultimate: a heartbeat in stance, then one great circular cut that stuns.</summary>
        System.Collections.IEnumerator Iaijutsu()
        {
            UsingUlt = true;
            if (IsLocal) Match.UltBanner("IAIJUTSU!");
            Match.PlayNear(Sfx.Ultimate, transform.position);
            InvulnerableUntil = Time.time + 0.75f;
            _stanceUntil = Time.time + 0.45f;
            Anim.PlayOneShot(CharacterPose.Block, 0.45f);
            CombatFx.FloorRing(transform.position, 1.2f, new Color(1f, 0.85f, 0.4f, 0.9f), 0.45f);
            yield return new WaitForSeconds(0.45f);
            if (!IsDown)
            {
                const float radius = 4.8f;
                for (int i = 0; i < 4; i++)
                    CombatFx.Slash(this, Quaternion.Euler(0, i * 90f, 0) * transform.forward, 3.2f, new Color(1f, 0.85f, 0.55f, 1f), true);
                CombatFx.FloorRing(transform.position, radius, new Color(1f, 0.8f, 0.35f, 0.95f), 0.5f);
                bool local = IsLocal;
                foreach (var e in Match.Fighters)
                {
                    if (e.Team == Team || e.IsDown) continue;
                    var d = e.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude > radius) continue;
                    if (e.TakeHit(this, 38f, d.normalized * 10f, -1, false)) e.Stun(1.2f);
                    local |= e.IsLocal;
                }
                if (local) { Match.Shake(0.4f); Match.HitStop(0.08f); }
            }
            UsingUlt = false;
        }

        float _stanceUntil;

        public void Stun(float seconds)
        {
            if (HasArmor || IsDown) return;   // unflinching
            StunUntil = Mathf.Max(StunUntil, Time.time + seconds);
            Anim.PlayOneShot(CharacterPose.Stunned, seconds);
            WorldUI.Instance.Float(transform, Vector3.up * (Visual.TotalHeight + 0.1f), IconKind.Star, UiKit.GoldColor, seconds, 30f);
        }

        public void SpeedBuff(float mult, float seconds)
        {
            _speedBuff = mult;
            _speedBuffUntil = Time.time + seconds;
        }

        /// <summary>Slowed (shaken by a war cry): movement is multiplied by <paramref name="mult"/> for a while.</summary>
        public void Slow(float mult, float seconds)
        {
            _slowMult = mult;
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        /// <summary>Planted in a stance: no walking until then (a heavy wind-up, the iaijutsu draw).</summary>
        public void Stance(float seconds) => _stanceUntil = Mathf.Max(_stanceUntil, Time.time + seconds);

        /// <summary>Heal (war cry, onigiri), with a green number.</summary>
        public void Heal(float amount)
        {
            if (IsDown) return;
            float healed = Mathf.Min(amount, MaxHp - Hp);
            if (healed < 1f) return;
            Hp += healed;
            WorldUI.Instance.Pop(transform, Vector3.up * (Visual.TotalHeight + 0.15f), "+" + Mathf.CeilToInt(healed), new Color(0.5f, 1f, 0.6f), 26, 0.8f);
        }

        /// <summary>A charge: whoever it runs into is hit, stunned, and (if carrying it) loses the crown.</summary>
        public void StartCharge(float seconds, float damage, float knock, int slot = -1, float stun = 0f)
        {
            _chargeUntil = Time.time + seconds;
            _chargeDamage = damage;
            _chargeKnock = knock;
            _chargeStun = stun;
            _chargeSlot = slot;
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
            Match.PlayNear(Sfx.KO, transform.position);
        }

        void Respawn()
        {
            IsDown = false;
            Hp = MaxHp;
            _chain = 0;
            RevealedUntil = ResistUntil = ArmorUntil = RiposteUntil = 0f;
            _slowUntil = 0f;
            Motor.Teleport(Match.SpawnPoint(Team));
            Motor.Frozen = false;
            Anim.Pose = CharacterPose.Idle;
            InvulnerableUntil = Time.time + 1.5f;
            System.Array.Clear(CooldownUntil, 0, CooldownUntil.Length);
            // charges carry over a knockout (they're earned), but nobody comes back empty-handed
            for (int i = 0; i < Loadout.skills.Count && i < 4; i++)
                if (Loadout.skills[i] != null && Loadout.skills[i].UsesCharges) Charges[i] = Mathf.Max(Charges[i], 1);
        }

        void Update()
        {
            Anim.Speed = Motor.Bursting ? 0f : Motor.PlanarSpeed;
            var tint = Time.time < _flashUntil ? new Color(1f, 0.5f, 0.5f) : Time.time < InvulnerableUntil && Time.time >= TrailUntil + 0.1f && !Dodging && !IsDown && !UsingUlt ? new Color(1f, 1f, 1f, 0.55f + 0.35f * Mathf.PingPong(Time.time * 6f, 1f)) : Color.white;
            // a warm glow while unflinching or ready to riposte; a soft golden pulse under war-cry resolve
            if (!IsDown && Time.time >= _flashUntil)
            {
                if (HasArmor || Time.time < RiposteUntil) tint = Color.Lerp(tint, new Color(1f, 0.78f, 0.45f, tint.a), 0.45f + 0.15f * Mathf.Sin(Time.time * 20f));
                else if (Resolute) tint = Color.Lerp(tint, new Color(1f, 0.86f, 0.5f, tint.a), 0.18f + 0.12f * Mathf.Sin(Time.time * 6f));
            }
            // hidden in a bush or smoke: your own side shows see-through; enemies fade out unless you're close
            if (Hidden && !IsDown)
            {
                bool enemyOfViewer = Match.LocalTeam != Team;
                float near = Match.DistanceToLocal(transform.position);
                tint.a *= !enemyOfViewer ? 0.55f : near < 3.5f ? 0.6f : 0.08f;
            }
            Visual.SetTint(tint);
            if (_bar != null)
            {
                _barFill.anchorMax = new Vector2(Mathf.Clamp01(Hp / MaxHp), 1f);
                _bar.Hidden = IsDown || (Match.LocalTeam != Team && Hidden && Match.DistanceToLocal(transform.position) > 3.5f);
            }
            if (_guard != null)
            {
                bool on = IsBlocking && !IsDown;
                _guard.enabled = on;
                if (on)
                {
                    var cam = Camera.main;
                    _guard.transform.position = Chest + transform.forward * 0.45f;
                    if (cam != null) _guard.transform.rotation = cam.transform.rotation;
                    float k = 1.3f + 0.06f * Mathf.Sin(Time.time * 12f);
                    _guard.transform.localScale = Vector3.one * k / Mathf.Max(0.01f, _guard.sprite.bounds.size.x);
                    _guard.color = new Color(1f, 0.85f, 0.55f, 0.75f);
                }
            }
            if (Time.time < TrailUntil && Time.time >= _nextGhost)
            {
                _nextGhost = Time.time + 0.045f;
                var c = Loadout.teamColor;
                CombatFx.Afterimage(this, new Color(c.r, c.g, c.b, 0.55f));
            }

            if (IsDown)
            {
                if (Time.time >= RespawnAt && Match.Playing) Respawn();
                return;
            }

            if (Time.time > _speedBuffUntil) _speedBuff = 1f;
            float mult = _speedBuff;
            if (Time.time < _slowUntil) mult *= _slowMult;
            if (IsBlocking) mult *= 0.45f;
            if (CarryingCrown) mult *= CrownCarrySpeed;
            if (IsStunned || !Match.Playing || Time.time < _stanceUntil) mult = 0f;
            Motor.SpeedMultiplier = mult;

            if (!Anim.IsPlayingOneShot) Anim.Pose = CarryingCrown ? CharacterPose.Carry : CharacterPose.Idle;

            // out of the fight for a moment: health trickles back
            if (Time.time - _lastHurtAt > RegenDelay && Hp < MaxHp && !CarryingCrown && Match.Playing)
                Hp = Mathf.Min(MaxHp, Hp + Loadout.regenPerSecond * Time.deltaTime);

            if (Time.time < _chargeUntil)
            {
                foreach (var e in Match.Fighters)
                {
                    if (e.Team == Team || e.IsDown || _chargeHits.Contains(e)) continue;
                    if ((e.transform.position - transform.position).magnitude < 1.4f)
                    {
                        _chargeHits.Add(e);
                        bool carrier = e.CarryingCrown;
                        if (!e.TakeHit(this, _chargeDamage, transform.forward * _chargeKnock, _chargeSlot, false)) continue;
                        if (_chargeStun > 0f) e.Stun(_chargeStun);
                        CombatFx.Hit(e.Chest, new Color(1f, 0.6f, 0.4f), 1.3f);
                        if (carrier && !e.IsDown) Match.KnockCrownLoose(e, this, transform.forward);
                        if (IsLocal || e.IsLocal) { Match.HitStop(0.06f); Match.Shake(0.25f); }
                    }
                }
            }

            // Hide enemy name tags when they're in smoke (from the local player's point of view).
            if (_tag != null) _tag.Hidden = IsDown || (Match.LocalTeam != Team && Hidden && Match.DistanceToLocal(transform.position) > 3.5f);
        }

        void OnDestroy() { _tag?.Remove(); _bar?.Remove(); }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }

    static class VectorExt
    {

        public static Vector3 WithY(this Vector3 v, float y) => new(v.x, y, v.z);
    }
}

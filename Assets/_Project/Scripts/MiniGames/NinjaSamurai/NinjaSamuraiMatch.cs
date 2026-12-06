using System.Collections.Generic;
using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using CozyGame.MiniGames;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Scene entry for Ninja vs Samurai. Builds the dojo, makes two teams of 3 (player + friends
    /// + bots), runs the round timer, crown pickup/return/escape rules, and the results screen.
    /// Samurai win if the timer runs out; Ninjas win if the crown reaches an escape zone.
    /// </summary>
    public sealed class NinjaSamuraiMatch : MonoBehaviour
    {
        enum Phase { Menu, Intro, Playing, Over }

        public const int TeamSize = 3;
        public float RoundSeconds = 150f;
        public float CageHp = 30f;

        public Dojo Dojo { get; private set; }
        public CrownCage Cage { get; private set; }
        public Crown Crown { get; private set; }
        public readonly List<Fighter> Fighters = new();
        public bool Playing => _phase == Phase.Playing;
        public Team LocalTeam { get; private set; }
        public float TimeLeft { get; private set; }
        /// <summary>The clock ran out with the crown still in play (see UpdateTimeUp).</summary>
        public bool Overtime { get; private set; }
        public const float OvertimeSeconds = 30f;
        float _overtimeLeft;
        /// <summary>Balance stats for the round (logged as "[DojoEnd]" when it ends).</summary>
        public readonly float[] DamageDealt = new float[3];
        /// <summary>Damage by team and source: [team, 0] ultimate/other, [team, 1..4] skill slots.</summary>
        public readonly float[,] DamageBySource = new float[3, 5];
        float _cageBrokenAt = -1f;
        int _crownGrabs, _crownReturns;
        float Elapsed => RoundSeconds - TimeLeft + (Overtime ? OvertimeSeconds - _overtimeLeft : 0f);

        Phase _phase = Phase.Menu;
        GameMenu _menu;
        float _introLeft = 4f;
        Fighter _local;
        MatchRequest _request;
        Camera _cam;
        Banner _banner;
        Text _timer, _objective, _hp;
        RectTransform _feedRoot, _playerPortrait;
        HudKit.SegBar _hpBar;
        readonly HudKit.Slot[] _slots = new HudKit.Slot[4];
        HudKit.Slot _dodge;
        readonly float[] _slotNudgeUntil = new float[4];
        Image _hurt, _crosshair;
        Text _combo, _notice;
        RectTransform _hitMarker, _noticeRoot;
        float _hitMarkerAt = -10f, _hurtAt = -10f, _comboUntil, _noticeUntil;
        int _comboCount;
        Color _hitMarkerColor = Color.white;
        readonly Dictionary<Fighter, CanvasGroup> _rosterPortraits = new();
        readonly List<(GameObject go, float until)> _feedItems = new();
        MatchPauseMenu _pause;
        Canvas _hud;
        HudKit.Slot _ult;
        bool _ultAnnounced;
        float _hitStopUntil, _scaleBeforeStop = 1f;
        Image _koDim;
        Text _koTitle, _koSub;
        WorldLabel _cageBar;
        RectTransform _cageBarFill;
        RectTransform _markerRoot;
        readonly List<(RectTransform root, Image icon, Image arrow, Text label)> _markers = new();

        void OnDestroy()
        {
            Toasts.GameStyle = false;
            if (_hitStopUntil > 0f) Time.timeScale = _scaleBeforeStop;
        }

        void Awake()
        {
            HudKit.Current = HudKit.Crown;
            Audio.PlayMusic(MusicTrack.Crown);
            _request = MatchSetup.GetRequest(MiniGame.NinjaSamurai);
            LocalTeam = _request.localTeam == Team.None ? Team.Ninja : _request.localTeam;
            TimeLeft = RoundSeconds;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = 60f;
            _cam.farClipPlane = 300f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.62f, 0.48f, 0.5f);
            camGo.AddComponent<AudioListener>();
            CozyLook.Apply(_cam, LookPreset.Dusk, transform);

            Dojo = Dojo.Build(transform);
            RuntimeNavMesh.Build(gameObject, Dojo.NavBounds, 0.32f, 1.5f);
            // Built after baking so the NavMesh runs through the cage; the glass still blocks bodies.
            Cage = CrownCage.Build(transform, this, CageHp);
            Crown = Crown.Build(transform, Dojo.PedestalTop);
            DojoExtras.Build(transform, this);

            // the game's menu first (Start game opens "choose your side"), unless it's "Play again"
            if (_request.skipMenu) BeginMatch(LocalTeam);
            else
            {
                _menu = GameMenu.Create(MiniGame.NinjaSamurai, _request, () => SidePicker.Open(_menu, BeginMatch));
                _menu.Seats = TeamSize * 2;
                _menu.DevActions["sides"] = () => SidePicker.Open(_menu, BeginMatch);
                _menu.DevActions["ninja"] = () => BeginMatch(Team.Ninja);
                _menu.DevActions["samurai"] = () => BeginMatch(Team.Samurai);
            }
        }

        /// <summary>Your side is chosen: the teams walk in, the HUD comes up and the intro plays.</summary>
        void BeginMatch(Team team)
        {
            if (_phase != Phase.Menu) return;
            if (_menu != null) { _menu.Close(); _menu = null; }
            LocalTeam = team == Team.None ? Team.Ninja : team;
            _request.localTeam = LocalTeam;   // "Play again" keeps the side
            SpawnTeams();
            BuildHud();
            _phase = Phase.Intro;
            _pause = gameObject.AddComponent<MatchPauseMenu>();
            _pause.LockCursorWhilePlaying = true;
            _pause.BuildLeaveResult = () => new MatchResult { game = MiniGame.NinjaSamurai, headline = "You left the dojo early." };
        }

        void SpawnTeams()
        {
            var rng = new System.Random();
            var other = LocalTeam == Team.Ninja ? Team.Samurai : Team.Ninja;
            var mine = new List<Participant>();
            var theirs = new List<Participant>();
            foreach (var p in _request.participants)
            {
                if (p.isLocal) mine.Insert(0, p);
                else if (theirs.Count <= mine.Count - 1 || mine.Count >= TeamSize) theirs.Add(p);
                else mine.Add(p);
            }
            int bot = 0;
            while (mine.Count < TeamSize) mine.Add(MatchSetup.MakeBot(bot++, rng));
            while (theirs.Count < TeamSize) theirs.Add(MatchSetup.MakeBot(bot++, rng));

            SpawnTeam(mine, LocalTeam);
            SpawnTeam(theirs, other);
        }

        void SpawnTeam(List<Participant> members, Team team)
        {
            var spawns = team == Team.Ninja ? Dojo.NinjaSpawns : Dojo.SamuraiSpawns;
            for (int i = 0; i < members.Count && i < TeamSize; i++)
            {
                var p = members[i];
                p.team = team;
                bool isLocal = p.isLocal;
                var f = Fighter.Spawn(this, p, team, spawns[i % spawns.Count], isLocal);
                Fighters.Add(f);

                if (isLocal && !DevFlags.Autopilot)
                {
                    _local = f;
                    var orbit = _cam.gameObject.AddComponent<OrbitCamera>();
                    orbit.Target = f.transform;
                    orbit.SetYaw(team == Team.Ninja ? 90f : -90f);
                    var pc = f.gameObject.AddComponent<PlayerFighterController>();
                    pc.Fighter = f;
                    pc.Cam = orbit;
                }
                else
                {
                    if (isLocal)
                    {
                        _local = f;
                        var orbit = _cam.gameObject.AddComponent<OrbitCamera>();
                        orbit.Target = f.transform;
                        orbit.SetYaw(team == Team.Ninja ? 90f : -90f);
                    }
                    var bot = f.gameObject.AddComponent<FighterBot>();
                    bot.Fighter = f;
                    bot.Index = i;
                }
            }
        }

        public Vector3 SpawnPoint(Team team)
        {
            var spawns = team == Team.Ninja ? Dojo.NinjaSpawns : Dojo.SamuraiSpawns;
            var p = spawns[Random.Range(0, spawns.Count)] + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));
            return p;
        }

        /// <summary>The dojo HUD in the mini-games' style (HudKit): timer between the two teams'
        /// portraits up top with the objective under it, kill feed top-left, controls top-right,
        /// you (portrait, segmented HP) bottom-left, diamond skill slots bottom-center.</summary>
        void BuildHud()
        {
            var canvas = UiKit.CreateCanvas("DojoHUD", 20, transform);
            _hud = canvas;
            Toasts.GameStyle = true;
            _banner = new Banner(canvas.transform);
            var loadout = TeamLoadout.Load(LocalTeam);
            var teamColor = LocalTeam == Team.Samurai ? HudKit.SamuraiRed : HudKit.NinjaBlue;

            // Top: ninja portraits | timer | samurai portraits; the objective under the timer.
            var top = UiKit.HStack(canvas.transform, "Top", 16, 0, TextAnchor.MiddleCenter);
            top.childForceExpandWidth = false;
            top.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(1000, 80), new Vector2(0.5f, 1f), new Vector2(0, -22));
            Roster(top.transform, Team.Ninja);
            var timer = HudKit.Plate(top.transform, "Timer", HudKit.Ink);
            timer.Size(230, 72);
            var trow = UiKit.HStack(timer.transform, "Row", 10, 0, TextAnchor.MiddleCenter);
            trow.GetComponent<RectTransform>().Stretch();
            UiKit.Icon(trow.transform, IconKind.Clock, 28, HudKit.Hot);
            _timer = HudKit.Text(trow.transform, "2:30", 44, TextAnchor.MiddleLeft, HudKit.Paper);
            Roster(top.transform, Team.Samurai);

            var obj = HudKit.Plate(canvas.transform, "Objective", HudKit.InkSoft);
            obj.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(760, 40), new Vector2(0.5f, 1f), new Vector2(0, -110));
            var orow = UiKit.HStack(obj.transform, "Row", 10, 0, TextAnchor.MiddleCenter);
            orow.GetComponent<RectTransform>().Stretch();
            UiKit.Icon(orow.transform, IconKind.Crown, 22, HudKit.Gold);
            _objective = HudKit.Text(orow.transform, "", 19, TextAnchor.MiddleLeft, HudKit.Paper);

            // Kill feed (top-left).
            var feed = UiKit.VStack(canvas.transform, "Feed", 6, 0, TextAnchor.UpperLeft);
            feed.childForceExpandWidth = false;
            feed.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(560, 320), new Vector2(0, 1), new Vector2(34, -28));
            _feedRoot = feed.GetComponent<RectTransform>();

            // Controls (top-right).
            var hints = UiKit.VStack(canvas.transform, "Hints", 6, 0, TextAnchor.UpperRight);
            hints.childForceExpandWidth = false;
            hints.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(240, 236), new Vector2(1, 1), new Vector2(-34, -30));
            string k1 = GameInput.KeyName(GameInput.Attack), k4 = GameInput.KeyName(GameInput.Skill4);
            HudKit.Hint(hints.transform, GameInput.KeyName(GameInput.Move), "move");
            HudKit.Hint(hints.transform, k1 == "1" && k4 == "4" ? "1-4" : k1 + ".." + k4, "skills");
            HudKit.Hint(hints.transform, GameInput.KeyName(GameInput.Dodge), "dodge");
            HudKit.Hint(hints.transform, GameInput.KeyName(GameInput.Ultimate), "ultimate");
            HudKit.Hint(hints.transform, "Mouse", "look");
            HudKit.Hint(hints.transform, "Esc", "menu");
            hints.gameObject.SetActive(GameSettings.ControlHints);

            // Center: a small aim dot, the hit marker (an X that pops when your hit lands) and the combo count.
            _crosshair = UiKit.Picture(canvas.transform, SpriteKit.Circle, new Color(1f, 1f, 1f, 0.55f), "Crosshair");
            _crosshair.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(7, 7));
            _hitMarker = UiKit.Rect("HitMarker", canvas.transform);
            _hitMarker.Place(new Vector2(0.5f, 0.5f), new Vector2(60, 60));
            for (int k = 0; k < 4; k++)
            {
                var bar = UiKit.Picture(_hitMarker, SpriteKit.Rounded(4), Color.white, "Tick");
                bar.type = Image.Type.Sliced;
                bar.preserveAspect = false;
                float a = 45f + 90f * k;
                var dir = Quaternion.Euler(0, 0, a) * Vector3.right;
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(16, 4), offset: dir * 15f);
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, a);
                bar.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            }
            _hitMarker.gameObject.SetActive(false);
            _combo = HudKit.Text(canvas.transform, "", 34, TextAnchor.MiddleLeft, HudKit.Gold);
            _combo.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(260, 50), new Vector2(0f, 0.5f), new Vector2(46, 30));

            // Getting hurt: the screen's edges flash red.
            _hurt = UiKit.Picture(canvas.transform, Vignette, new Color(0.85f, 0.12f, 0.1f, 0f), "Hurt");
            _hurt.preserveAspect = false;
            _hurt.rectTransform.Stretch();
            _hurt.transform.SetAsFirstSibling();

            // You (bottom-left): portrait in your team's ring, team name, segmented HP.
            var me = UiKit.Rect("Player", canvas.transform);
            me.Place(new Vector2(0, 0), new Vector2(480, 130), new Vector2(0, 0), new Vector2(34, 30));
            var plate = HudKit.Plate(me, "Plate", HudKit.Ink);
            plate.rectTransform.Place(new Vector2(0, 0), new Vector2(420, 92), new Vector2(0, 0), new Vector2(54, 8));
            HudKit.Stripe(plate.rectTransform, teamColor, 8f, new Vector2(-12f, -8f));
            _playerPortrait = CharacterPortrait.Create(me, _local != null ? Fighter.Costume(_local.Info.appearance, _local.Team) : null, 112, new Color(0.86f, 0.9f, 0.95f));
            _playerPortrait.Place(new Vector2(0, 0), new Vector2(112, 112), new Vector2(0, 0), new Vector2(0, 6));
            HudKit.RingOver(_playerPortrait, teamColor);
            var team = HudKit.Text(plate.transform, loadout.displayName.ToUpperInvariant(), 26, TextAnchor.MiddleLeft, teamColor);
            team.rectTransform.Place(new Vector2(0, 1), new Vector2(240, 34), new Vector2(0, 1), new Vector2(84, -6));
            _hp = HudKit.Text(plate.transform, "", 22, TextAnchor.MiddleRight, HudKit.Paper);
            _hp.rectTransform.Place(new Vector2(1, 1), new Vector2(160, 34), new Vector2(1, 1), new Vector2(-30, -6));
            _hpBar = HudKit.Bar(plate.transform, 10, 290, 22, teamColor);
            _hpBar.Root.Place(new Vector2(0, 0), new Vector2(290, 22), new Vector2(0, 0), new Vector2(86, 16));

            // Skills (bottom-center): four diamonds and the dodge.
            var skills = UiKit.HStack(canvas.transform, "Skills", 6, 0, TextAnchor.LowerCenter);
            skills.childForceExpandWidth = false;
            skills.childAlignment = TextAnchor.LowerCenter;
            skills.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(900, 170), new Vector2(0.5f, 0), new Vector2(60, 22));
            string[] keys = { GameInput.KeyName(GameInput.Attack), GameInput.KeyName(GameInput.Secondary), GameInput.KeyName(GameInput.Skill3), GameInput.KeyName(GameInput.Skill4) };
            for (int i = 0; i < 4; i++)
            {
                var skill = i < loadout.skills.Count ? loadout.skills[i] : null;
                _slots[i] = HudKit.SkillSlot(skills.transform, SpriteKit.Icon(skill != null ? skill.Icon : IconKind.Star), keys[i],
                    skill != null ? skill.displayName : "-", skill != null ? skill.maxCharges : 0, teamColor, 92f);
            }
            _dodge = HudKit.SkillSlot(skills.transform, SpriteKit.Icon(IconKind.Bolt), GameInput.KeyName(GameInput.Dodge), "Dodge", 0, HudKit.PaperDim, 66f);
            _ult = HudKit.SkillSlot(skills.transform, SpriteKit.Icon(LocalTeam == Team.Ninja ? IconKind.Star : IconKind.Sword), GameInput.KeyName(GameInput.Ultimate),
                LocalTeam == Team.Ninja ? "Flurry" : "Iaijutsu", 0, HudKit.Gold, 80f);
            _dodge.Icon.transform.localRotation = Quaternion.Euler(0, 0, -90f);

            // Objective markers: where the crown is, who has it, where to run with it.
            _markerRoot = UiKit.Rect("Markers", canvas.transform);
            _markerRoot.Stretch();
            _markerRoot.SetAsFirstSibling();
            for (int i = 0; i < 2; i++)
            {
                var root = UiKit.Rect("Marker", _markerRoot);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                root.sizeDelta = new Vector2(64, 64);
                var arrow = UiKit.Picture(root, HudKit.Diamond, HudKit.Gold, "Arrow");
                arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(26, 26));
                var dia = UiKit.Picture(root, HudKit.Diamond, HudKit.Ink, "Badge");
                dia.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(54, 54));
                var line = UiKit.Picture(dia.transform, HudKit.DiamondLine, HudKit.Gold, "Line");
                line.rectTransform.Stretch();
                var icon = UiKit.Picture(dia.transform, SpriteKit.Icon(IconKind.Crown), HudKit.Gold, "Icon");
                icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(26, 26));
                var label = HudKit.Text(root, "", 16, TextAnchor.UpperCenter, HudKit.Paper);
                label.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(160, 22), new Vector2(0.5f, 1f), new Vector2(0, -2));
                _markers.Add((root, icon, arrow, label));
                root.gameObject.SetActive(false);
            }

            // Knocked out: the screen greys, a countdown until you're back.
            _koDim = UiKit.Picture(canvas.transform, null, new Color(0.1f, 0.1f, 0.14f, 0f), "KO");
            _koDim.preserveAspect = false;
            _koDim.rectTransform.Stretch();
            _koTitle = HudKit.Text(canvas.transform, "", 64, TextAnchor.MiddleCenter, HudKit.Paper);
            _koTitle.rectTransform.Place(new Vector2(0.5f, 0.58f), new Vector2(900, 90));
            _koSub = HudKit.Text(canvas.transform, "", 30, TextAnchor.MiddleCenter, HudKit.Hot);
            _koSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(900, 50));

            // A short notice over the skills ("Dash +1", "Land 2 more hits...").
            var notice = HudKit.Plate(canvas.transform, "Notice", HudKit.Ink);
            _noticeRoot = notice.rectTransform;
            _noticeRoot.Place(new Vector2(0.5f, 0f), new Vector2(520, 44), new Vector2(0.5f, 0f), new Vector2(40, 214));
            _notice = HudKit.Text(notice.transform, "", 20, TextAnchor.MiddleCenter, HudKit.Gold);
            _notice.rectTransform.Stretch();
            notice.gameObject.SetActive(false);
        }

        /// <summary>A red glow around the screen's edges (alpha grows toward the border).</summary>
        static Sprite _vignette;
        static Sprite Vignette
        {
            get
            {
                if (_vignette != null) return _vignette;
                var p = new Painter(128, 72);
                for (int y = 0; y < 72; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        float dx = (x - 63.5f) / 64f, dy = (y - 35.5f) / 36f;
                        float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                        p.Blend(x, y, Color.white, Mathf.Clamp01((d - 0.55f) / 0.5f));
                    }
                return _vignette = p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
            }
        }

        // ---------------- combat feedback for the local player ----------------

        /// <summary>Your hit landed: the hit marker pops, the combo counts up, a small shake.</summary>
        public void OnLocalHit(Fighter target, float damage)
        {
            _hitMarkerAt = Time.time;
            _hitMarkerColor = target.Hp <= 0f ? UiKit.RoseColor : Color.white;
            _comboCount = Time.time < _comboUntil ? _comboCount + 1 : 1;
            _comboUntil = Time.time + 2.2f;
            Shake(damage >= 20f ? 0.1f : 0.06f);
        }

        /// <summary>You got hit: the screen's edges flash red and the camera shakes.</summary>
        public void OnLocalHurt(float damage)
        {
            _hurtAt = Time.time;
            Shake(0.14f);
        }

        /// <summary>A charge came back from the hits you landed.</summary>
        public void OnChargeEarned(int slot, SkillDefinition skill)
        {
            Notice($"{skill.displayName.ToUpperInvariant()} +1   [{slot + 1}]");
            _slotNudgeUntil[slot] = Time.time + 0.35f;
        }

        /// <summary>You pressed a skill with no charges left: say how to get one.</summary>
        public void OnNoCharge(int slot)
        {
            if (_local == null) return;
            int n = _local.HitsToNextCharge(slot);
            Notice($"No {_local.Loadout.skills[slot].displayName} left. Land {n} more hit{(n == 1 ? "" : "s")}!");
            _slotNudgeUntil[slot] = Time.time + 0.35f;
        }

        void Notice(string text)
        {
            _notice.text = text;
            _noticeRoot.gameObject.SetActive(true);
            _noticeUntil = Time.time + 2f;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev (key test): fill the player's ultimate meter.</summary>
        void DevFullUlt() { if (_local != null) _local.Ult = 1f; }

        /// <summary>Dev (key test): knock the player out (to see the knockout screen).</summary>
        void DevKnockOut() { if (_local != null) { _local.InvulnerableUntil = 0f; _local.TakeHit(null, 999f, Vector3.zero); } }

        /// <summary>Dev (key test): stand the player south of the cage looking at it (markers, bushes, onigiri in view).</summary>
        void DevOverview()
        {
            if (_local == null) return;
            _local.Motor.Teleport(new Vector3(-6f, 0f, -16f));
            var orbit = _cam.GetComponent<OrbitCamera>();
            if (orbit != null) orbit.SetYaw(20f);
        }

        /// <summary>Dev (key test): pause the bots and stand the player <paramref name="dist"/> m from a samurai, facing it.</summary>
        void DevFaceEnemy(float dist)
        {
            if (_local == null) return;
            var e = Fighters.FirstOrDefault(f => f.Team != LocalTeam && !f.IsDown);
            if (e == null) return;
            foreach (var b in GetComponentsInChildren<FighterBot>())
            {
                b.enabled = false;
                b.Fighter.Steering.Stop();
                b.Fighter.Motor.DesiredMove = Vector3.zero;
            }
            // open floor south-east of the cage (clear of pillars, crates and screens behind the camera)
            var at = new Vector3(10f, 0f, -5.5f);
            var dir = Vector3.left;
            e.Motor.Teleport(at);
            e.Hp = e.MaxHp;
            _local.Motor.Teleport(at + dir * dist);
            _local.Motor.FaceNow(-dir);
            e.Motor.FaceNow(dir);
            var orbit = _cam.GetComponent<OrbitCamera>();
            if (orbit != null) orbit.SetYaw(Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg);
        }
#endif

        /// <summary>A split-second freeze on a big hit, so it lands with weight.</summary>
        public void HitStop(float realSeconds)
        {
            if (!Playing || !GameSettings.HitPause) return;
            if (_hitStopUntil <= 0f) _scaleBeforeStop = Time.timeScale;
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + realSeconds);
            Time.timeScale = _scaleBeforeStop * 0.05f;
        }

        /// <summary>A sound from somewhere in the dojo: full when it's near you, fading out with distance.</summary>
        public void PlayNear(Sfx s, Vector3 at, float volume = 1f)
        {
            float d = DistanceToLocal(at);
            float k = d <= 4f ? 1f : Mathf.Clamp01(1f - (d - 4f) / 18f);
            if (k > 0.03f) Audio.Play(s, volume * k);
        }

        /// <summary>The local player's ultimate: its name across the screen.</summary>
        public void UltBanner(string name) => _banner.Show(name, 1.1f, 96);

        /// <summary>The ultimate key was pressed with a full meter but nobody's in reach.</summary>
        public void OnUltBlocked() => Notice("Get closer to an enemy to use your ultimate!");

        /// <summary>How far a point is from the local player (for what they can spot).</summary>
        public float DistanceToLocal(Vector3 p)
        {
            if (_local == null) return 999f;
            var d = p - _local.transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        void UpdateMarkers()
        {
            if (_local == null || _cam == null) { foreach (var m in _markers) m.root.gameObject.SetActive(false); return; }
            // what to point at: the crown (or its carrier), and the way out when you carry it
            var targets = new List<(Vector3 pos, IconKind icon, Color color, string text)>();
            if (Crown.Current == Crown.State.Carried && Crown.Carrier != null)
            {
                if (Crown.Carrier == _local)
                {
                    var gate = Dojo.NearestEscape(_local.transform.position);
                    targets.Add((gate + Vector3.up * 2f, IconKind.Gate, new Color(0.45f, 1f, 0.55f), "ESCAPE"));
                }
                else
                {
                    bool ours = Crown.Carrier.Team == LocalTeam;
                    targets.Add((Crown.Carrier.transform.position + Vector3.up * 2.9f, IconKind.Crown, ours ? HudKit.NinjaBlue : HudKit.Hot, ours ? "ESCORT" : "STOP THEM"));
                }
            }
            else
            {
                string what = Crown.Current == Crown.State.Dropped ? (LocalTeam == Team.Ninja ? "GRAB IT" : "RETURN IT") : LocalTeam == Team.Ninja ? (Cage.Intact ? "BREAK THE CAGE" : "GRAB IT") : "GUARD";
                targets.Add((Crown.Position + Vector3.up * 1.6f, IconKind.Crown, HudKit.Gold, what));
            }
            var area = _markerRoot.rect;
            for (int i = 0; i < _markers.Count; i++)
            {
                var m = _markers[i];
                bool on = i < targets.Count && !_local.IsDown && _phase != Phase.Over;
                m.root.gameObject.SetActive(on);
                if (!on) continue;
                var t = targets[i];
                var sp = _cam.WorldToScreenPoint(t.pos);
                bool behind = sp.z < 0f;
                var v = new Vector2(sp.x / Screen.width - 0.5f, sp.y / Screen.height - 0.5f);
                if (behind) v = -v;
                var local = new Vector2(v.x * area.width, v.y * area.height);
                float hx = area.width * 0.5f - 70f, hy = area.height * 0.5f - 90f;
                bool off = behind || Mathf.Abs(local.x) > hx || Mathf.Abs(local.y) > hy;
                if (off)
                {
                    if (local.sqrMagnitude < 1f) local = Vector2.down;
                    float k = Mathf.Min(hx / Mathf.Max(0.01f, Mathf.Abs(local.x)), hy / Mathf.Max(0.01f, Mathf.Abs(local.y)));
                    local *= k;
                }
                m.root.anchoredPosition = local;
                m.arrow.enabled = off;
                if (off)
                {
                    float ang = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
                    m.arrow.rectTransform.anchoredPosition = (Vector2)(Quaternion.Euler(0, 0, ang) * Vector3.right) * 36f;
                    m.arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ang + 45f);
                }
                m.icon.sprite = SpriteKit.Icon(t.icon);
                m.icon.color = t.color;
                m.arrow.color = t.color;
                float dist = Vector3.Distance(_local.transform.position, t.pos - Vector3.up * t.pos.y);
                m.label.text = $"{t.text}  {Mathf.RoundToInt(dist)}m";
                m.root.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.time * 5f));
            }
        }

        /// <summary>Shake the camera a little (when the local player is involved).</summary>
        public void Shake(float amount)
        {
            if (!GameSettings.CameraShake) return;
            var orbit = _cam != null ? _cam.GetComponent<OrbitCamera>() : null;
            if (orbit != null) orbit.Shake(amount);
        }

        void Roster(Transform parent, Team team)
        {
            var color = team == Team.Samurai ? HudKit.SamuraiRed : HudKit.NinjaBlue;
            var box = UiKit.HStack(parent, team + "Roster", 8, 0, TextAnchor.MiddleCenter);
            box.childForceExpandWidth = false;
            foreach (var f in Fighters.Where(f => f.Team == team))
            {
                var p = CharacterPortrait.Create(box.transform, Fighter.Costume(f.Info.appearance, f.Team), 56, new Color(0.86f, 0.9f, 0.95f));
                p.Size(56, 56);
                HudKit.RingOver(p, color);
                _rosterPortraits[f] = p.gameObject.AddComponent<CanvasGroup>();
            }
        }

        void Update()
        {
            // behind the menu: circle slowly over the dojo
            if (_phase == Phase.Menu) { GameMenu.Orbit(_cam, Dojo.PedestalTop, 22f, 11f, 4f, 0.05f); return; }
            _banner.Tick();
            if (_phase == Phase.Intro)
            {
                if (_introLeft >= 3.9f)
                    _banner.Show(LocalTeam == Team.Ninja ? "Break the cage. Steal the crown!" : "Guard the crown!", 3.5f, 72);
                _introLeft -= Time.deltaTime;
                if (_introLeft <= 0f)
                {
                    _phase = Phase.Playing;
                    _banner.Show("Begin!", 1.2f, 120);
                    Audio.Play(Sfx.BeepGo, 1f, 1f, 0f);
                }
            }
            else if (_phase == Phase.Playing)
            {
                TimeLeft -= Time.deltaTime;
                UpdateCrownRules();
                if (_phase == Phase.Playing && TimeLeft <= 0f) UpdateTimeUp();
            }
            UpdateHud();
            for (int i = _feedItems.Count - 1; i >= 0; i--)
                if (Time.time > _feedItems[i].until) { Destroy(_feedItems[i].go); _feedItems.RemoveAt(i); }
        }

        /// <summary>
        /// The clock ran out. With the crown still in play (carried, or on the floor), overtime: the
        /// round goes on until the crown escapes (ninjas win) or is back on its pedestal or the
        /// overtime runs out (samurai win). Otherwise the samurai win now.
        /// </summary>
        void UpdateTimeUp()
        {
            if (!Overtime)
            {
                if (Crown.Current == Crown.State.OnPedestal) { End(Team.Samurai, "Time's up. The crown is safe!"); return; }
                Overtime = true;
                _overtimeLeft = OvertimeSeconds;
                _banner.Show("Overtime!", 1.6f, 110);
                Audio.Play(Sfx.BeepGo, 1f, 0.8f, 0f);
                Announce("Overtime: the crown is still in play!");
                return;
            }
            _overtimeLeft -= Time.deltaTime;
            if (Crown.Current == Crown.State.OnPedestal) End(Team.Samurai, "Overtime: the crown is back on its pedestal!");
            else if (_overtimeLeft <= 0f) End(Team.Samurai, "Overtime ran out. The crown never left the dojo!");
        }

        void UpdateCrownRules()
        {
            if (Crown.Current == Crown.State.Carried)
            {
                var carrier = Crown.Carrier;
                var esc = Dojo.NearestEscape(carrier.transform.position);
                var d = carrier.transform.position - esc;
                d.y = 0;
                if (d.magnitude < Dojo.EscapeRadius) End(Team.Ninja, $"{carrier.Info.displayName} escaped with the crown!");
                return;
            }

            foreach (var f in Fighters)
            {
                if (f.IsDown) continue;
                var d = f.transform.position - Crown.Position;
                d.y = 0;
                if (d.magnitude > 1.7f) continue;
                // (a reeling ninja can't snatch it: a charge that knocks it loose isn't undone in a blink)
                if (f.Team == Team.Ninja && !f.IsStunned && (Crown.Current == Crown.State.Dropped || !Cage.Intact))
                {
                    Crown.PickUp(f);
                    _crownGrabs++;
                    Audio.Play(Sfx.CrownGrab);
                    Announce($"{f.Info.displayName} grabbed the crown!");
                    _banner.Show(f.Team == LocalTeam ? "Run for a gate!" : "Stop the thief!", 2f, 80);
                    return;
                }
                if (f.Team == Team.Samurai && Crown.Current == Crown.State.Dropped)
                {
                    Crown.ReturnToPedestal();
                    _crownReturns++;
                    Announce($"{f.Info.displayName} returned the crown.");
                    // a broken cage partly reseals around the returned crown: the ninjas must crack it again
                    if (!Cage.Intact)
                    {
                        Cage.Reseal(CageResealFraction);
                        _banner.Show(LocalTeam == Team.Samurai ? "The cage reseals!" : "They resealed the cage!", 1.6f, 80);
                    }
                    return;
                }
            }
        }

        /// <summary>A returned crown reseals a broken cage with this share of its strength.</summary>
        public const float CageResealFraction = 0.3f;

        /// <summary>A samurai charge bowled the carrier over: the crown flies a few steps ahead and
        /// lands on the floor (any samurai who touches it sends it home).</summary>
        public void KnockCrownLoose(Fighter carrier, Fighter by, Vector3 dir)
        {
            if (Crown.Carrier != carrier) return;
            dir.y = 0f;
            var at = carrier.transform.position + (dir.sqrMagnitude > 0.01f ? dir.normalized : carrier.transform.forward) * 2.2f;
            if (UnityEngine.AI.NavMesh.Raycast(carrier.transform.position, at, out var edge, UnityEngine.AI.NavMesh.AllAreas)) at = edge.position;
            Crown.Drop(at);
            Audio.Play(Sfx.CrownGrab, 0.8f);
            Announce($"{by.Info.displayName} knocked the crown loose!");
            if (carrier.IsLocal || by.IsLocal) _banner.Show(by.IsLocal ? "Knocked it loose!" : "You lost the crown!", 1.4f, 80);
        }

        public void OnFighterDown(Fighter f, Fighter by)
        {
            Announce(by != null ? $"{by.Info.displayName} knocked out {f.Info.displayName}" : $"{f.Info.displayName} is down");
            if (Crown.Carrier == f)
            {
                Crown.Drop(f.transform.position);
                Announce("The crown was dropped!");
            }
        }

        public void OnCageBroken(Fighter by)
        {
            _cageBrokenAt = Elapsed;
            _banner.Show("The cage is broken!", 2f, 80);
            Audio.Play(Sfx.CageBreak);
            Announce(by != null ? $"{by.Info.displayName} shattered the cage!" : "The cage shattered!");
        }

        void Announce(string line)
        {
            Debug.Log($"[Dojo {RoundSeconds - TimeLeft:0}s] {line}");
            var plate = HudKit.Plate(_feedRoot, "Feed", HudKit.Ink);
            plate.Size(Mathf.Min(560f, line.Length * 10.5f + 70f), 36);
            var t = HudKit.Text(plate.transform, line, 18, TextAnchor.MiddleLeft, HudKit.Paper);
            t.rectTransform.Stretch(); t.rectTransform.offsetMin = new Vector2(28, 0);
            plate.gameObject.AddComponent<CanvasGroup>();
            plate.gameObject.AddComponent<UiPopIn>();
            _feedItems.Add((plate.gameObject, Time.time + 6f));
            while (_feedItems.Count > 5) { Destroy(_feedItems[0].go); _feedItems.RemoveAt(0); }
        }

        void UpdateHud()
        {
            _timer.text = Overtime ? $"OT {Mathf.CeilToInt(Mathf.Max(0f, _overtimeLeft))}" : MatchSetup.FormatTime(Mathf.Max(0, TimeLeft)).Split('.')[0];
            _timer.color = Overtime ? Color.Lerp(HudKit.Hot, HudKit.Gold, Mathf.PingPong(Time.time * 2f, 1f)) : TimeLeft < 20f ? HudKit.Hot : HudKit.Paper;

            string crownState = Crown.Current switch
            {
                Crown.State.OnPedestal => Cage.Intact ? $"Glass cage {Mathf.CeilToInt(Cage.Hp / Cage.MaxHp * 100f)}%" : "The crown is unguarded!",
                Crown.State.Carried => $"{Crown.Carrier.Info.displayName} has the crown!",
                _ => "The crown is on the floor!",
            };
            _objective.text = Overtime
                ? (LocalTeam == Team.Ninja ? "OVERTIME: get the crown out!   /   " : "OVERTIME: put the crown back!   /   ") + crownState
                : (LocalTeam == Team.Ninja ? "Steal it, reach a green gate   /   " : "Guard it until time runs out   /   ") + crownState;

            foreach (var kv in _rosterPortraits)
            {
                var f = kv.Key;
                kv.Value.alpha = f.IsDown ? 0.3f : 1f;
                kv.Value.transform.localScale = Vector3.one * (Crown.Carrier == f ? 1.15f + Mathf.PingPong(Time.time, 0.1f) : 1f);
            }

            if (_local != null)
            {
                _hpBar.Set(_local.Hp / _local.MaxHp);
                _hp.text = _local.IsDown
                    ? $"BACK IN {Mathf.CeilToInt(Mathf.Max(0, _local.RespawnAt - Time.time))}"
                    : $"{Mathf.CeilToInt(_local.Hp)} / {Mathf.CeilToInt(_local.MaxHp)}";
                var teamColor = LocalTeam == Team.Samurai ? HudKit.SamuraiRed : HudKit.NinjaBlue;
                for (int i = 0; i < 4; i++)
                {
                    if (i >= _local.Loadout.skills.Count || _local.Loadout.skills[i] == null) continue;
                    var skill = _local.Loadout.skills[i];
                    var slot = _slots[i];
                    float cd = skill.cooldown;
                    float left = _local.CooldownRemaining(i);
                    bool empty = !_local.HasCharge(i);
                    slot.Shade.fillAmount = empty ? 1f : cd > 0 ? left / cd : 0f;
                    slot.Count.text = !empty && left > 0.25f ? Mathf.CeilToInt(left).ToString() : "";
                    slot.Icon.color = empty ? new Color(1f, 1f, 1f, 0.3f) : HudKit.Paper;
                    slot.Line.color = empty ? HudKit.PaperFaint : left > 0.05f ? new Color(teamColor.r, teamColor.g, teamColor.b, 0.45f) : teamColor;
                    for (int c = 0; c < slot.Ticks.Count; c++)
                        slot.Ticks[c].color = c < _local.Charges[i] ? HudKit.Gold : HudKit.PaperFaint;
                    int need = _local.HitsToNextCharge(i);
                    slot.Name.text = empty ? $"{need} HIT{(need == 1 ? "" : "S")} TO REFILL" : skill.displayName.ToUpperInvariant();
                    slot.Name.color = empty ? HudKit.Hot : HudKit.Paper;
                    float nudge = Mathf.Clamp01((_slotNudgeUntil[i] - Time.time) / 0.35f);
                    slot.Root.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(nudge * Mathf.PI));
                }
                float dLeft = Mathf.Max(0f, _local.DodgeReadyAt - Time.time);
                _dodge.Shade.fillAmount = dLeft / Fighter.DodgeCooldown;
                _dodge.Line.color = dLeft > 0f ? HudKit.PaperFaint : HudKit.Paper;
            }

            // hit-stop ends
            if (_hitStopUntil > 0f && Time.unscaledTime >= _hitStopUntil) { _hitStopUntil = 0f; Time.timeScale = _scaleBeforeStop; }

            // ultimate meter: the diamond fills up; ready, it glows and pulses
            if (_local != null)
            {
                _ult.Shade.fillAmount = 1f - _local.Ult;
                bool ready = _local.UltReady;
                _ult.Line.color = ready ? Color.Lerp(HudKit.Gold, Color.white, Mathf.PingPong(Time.time * 3f, 1f)) : new Color(HudKit.Gold.r, HudKit.Gold.g, HudKit.Gold.b, 0.45f);
                _ult.Count.text = ready ? "" : Mathf.FloorToInt(_local.Ult * 100f) + "%";
                _ult.Count.fontSize = 18;
                _ult.Root.localScale = Vector3.one * (ready ? 1f + 0.06f * Mathf.Sin(Time.time * 6f) : 1f);
                if (ready && !_ultAnnounced) { _ultAnnounced = true; Notice($"ULTIMATE READY  [{GameInput.KeyName(GameInput.Ultimate)}]"); }
                if (!ready) _ultAnnounced = false;

                // knocked out: grey screen, countdown, the camera drifts around
                bool ko = _local.IsDown && _phase == Phase.Playing;
                var dim = _koDim.color;
                dim.a = Mathf.MoveTowards(dim.a, ko ? 0.55f : 0f, Time.deltaTime * 3f);
                _koDim.color = dim;
                _koTitle.text = ko ? "KNOCKED OUT" : "";
                _koSub.text = ko ? $"Back in {Mathf.CeilToInt(Mathf.Max(0, _local.RespawnAt - Time.time))}" : "";
                var orbit = _cam.GetComponent<OrbitCamera>();
                if (orbit != null) orbit.AutoSpin = ko ? 18f : 0f;
            }
            UpdateMarkers();

            // the cage's health over it
            if (_cageBar == null && Cage != null) _cageBar = WorldUI.Instance.AddBar(Cage.transform, Vector3.up * 3.6f, new Color(0.7f, 0.92f, 1f), out _cageBarFill, 120f, 12f);
            if (_cageBar != null)
            {
                _cageBarFill.anchorMax = new Vector2(Mathf.Clamp01(Cage.Hp / Cage.MaxHp), 1f);
                _cageBar.Hidden = !Cage.Intact;
            }

            // hit marker, combo, hurt flash, notice
            float hm = Time.time - _hitMarkerAt;
            _hitMarker.gameObject.SetActive(hm < 0.28f);
            if (hm < 0.28f)
            {
                _hitMarker.localScale = Vector3.one * (1.35f - 0.35f * Mathf.Clamp01(hm / 0.08f));
                var c = _hitMarkerColor;
                c.a = 1f - Mathf.Clamp01((hm - 0.12f) / 0.16f);
                foreach (var img in _hitMarker.GetComponentsInChildren<Image>()) img.color = c;
            }
            _combo.text = _comboCount >= 2 && Time.time < _comboUntil ? $"{_comboCount} HITS" : "";
            float hurt = Time.time - _hurtAt;
            _hurt.color = new Color(0.85f, 0.12f, 0.1f, hurt < 0.45f ? 0.55f * (1f - hurt / 0.45f) : 0f);
            if (_noticeRoot.gameObject.activeSelf && Time.time > _noticeUntil) _noticeRoot.gameObject.SetActive(false);
        }

        string Sources(Team t) => string.Join("/", Enumerable.Range(0, 5).Select(i => DamageBySource[(int)t, i].ToString("0")));

        void End(Team winner, string reason)
        {
            if (_phase == Phase.Over) return;
            _phase = Phase.Over;
            if (_hitStopUntil > 0f) { _hitStopUntil = 0f; Time.timeScale = _scaleBeforeStop; }
            _pause.Enabled = false;
            foreach (var f in Fighters) f.Steering.Stop();

            bool won = winner == LocalTeam;
            int nDowns = Fighters.Where(f => f.Team == Team.Ninja).Sum(f => f.Downs), sDowns = Fighters.Where(f => f.Team == Team.Samurai).Sum(f => f.Downs);
            Debug.Log($"[DojoEnd] winner={winner} t={Elapsed:0} cage={(_cageBrokenAt < 0f ? "held" : _cageBrokenAt.ToString("0"))} grabs={_crownGrabs} returns={_crownReturns} " +
                      $"ninjaDowns={nDowns} samuraiDowns={sDowns} dmgByNinja={DamageDealt[(int)Team.Ninja]:0} dmgBySamurai={DamageDealt[(int)Team.Samurai]:0} reason=\"{reason}\" " +
                      $"ninjaBySource={Sources(Team.Ninja)} samuraiBySource={Sources(Team.Samurai)}");
            var result = new MatchResult
            {
                game = MiniGame.NinjaSamurai,
                localWon = won,
                headline = (winner == Team.Ninja ? "Ninjas win!" : "Samurai win!") + (won ? " You won!" : " You lost."),
                subtitle = reason,
            };
            result.lines.Add(reason);
            result.lines.Add(Cage.Intact ? $"The cage held with {Mathf.CeilToInt(Cage.Hp / Cage.MaxHp * 100f)}% left." : "The cage was broken.");
            result.lines.Add("");
            foreach (var f in Fighters.OrderBy(f => f.Team != LocalTeam).ThenByDescending(f => f.KOs))
            {
                string you = f == _local ? " (you)" : "";
                result.lines.Add($"{f.Team}: {f.Info.displayName}{you}   KOs {f.KOs}   Downs {f.Downs}");
                result.rows.Add(new ResultRow { rank = f.Team == winner ? 1 : 0, name = $"{f.Info.displayName}  ({f.Team})", detail = $"KOs {f.KOs}   Downs {f.Downs}", isLocal = f == _local, appearance = Fighter.Costume(f.Info.appearance, f.Team), team = f.Team });
            }
            foreach (var p in _request.participants) if (p.isFriend) result.friendIds.Add(p.id);

            if (_hud != null) _hud.enabled = false;   // the results take the whole screen
            ResultsScreen.Show(result, transform);
        }
    }
}

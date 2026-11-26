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
        enum Phase { Intro, Playing, Over }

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

        Phase _phase = Phase.Intro;
        float _introLeft = 4f;
        Fighter _local;
        MatchRequest _request;
        Camera _cam;
        Banner _banner;
        Text _timer, _objective, _hp;
        RectTransform _hpFill, _feedRoot, _playerPortrait;
        readonly Text[] _slotTexts = new Text[4];
        readonly Image[] _slotShades = new Image[4];
        readonly Dictionary<Fighter, Image> _rosterPortraits = new();
        readonly List<(GameObject go, float until)> _feedItems = new();
        MatchPauseMenu _pause;

        void Awake()
        {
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

            SpawnTeams();
            BuildHud();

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

        void BuildHud()
        {
            var canvas = UiKit.CreateCanvas("DojoHUD", 20, transform);
            _banner = new Banner(canvas.transform);

            // Top-center: team rosters either side of the timer, crown status below.
            var top = UiKit.HStack(canvas.transform, "Top", 18, 0, TextAnchor.MiddleCenter);
            top.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(1200, 84), new Vector2(0.5f, 1f), new Vector2(0, -24));
            Roster(top.transform, Team.Ninja);
            var timer = UiKit.Pill(top.transform, "2:30", UiKit.PanelColor, IconKind.Clock, 40);
            _timer = timer.GetComponentInChildren<Text>();
            Roster(top.transform, Team.Samurai);

            var crown = UiKit.Pill(canvas.transform, "", new Color(0.12f, 0.09f, 0.15f, 0.8f), IconKind.Crown, 24, UiKit.GoldColor);
            crown.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0.5f, 1f), new Vector2(0, -122));
            _objective = crown.GetComponentInChildren<Text>();

            // Kill feed (top-left).
            var feed = UiKit.VStack(canvas.transform, "Feed", 6, 0, TextAnchor.UpperLeft);
            feed.childForceExpandWidth = false;
            feed.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(560, 320), new Vector2(0, 1), new Vector2(28, -28));
            _feedRoot = feed.GetComponent<RectTransform>();

            // Hints (top-right).
            var hints = UiKit.Panel(canvas.transform, "Hints", new Color(0.12f, 0.09f, 0.15f, 0.6f), false, 20, false);
            hints.rectTransform.Place(new Vector2(1, 1), new Vector2(280, 118), new Vector2(1, 1), new Vector2(-28, -28));
            var hs = UiKit.VStack(hints.transform, "Rows", 8, 14);
            hs.GetComponent<RectTransform>().Stretch();
            HintRow(hs.transform, "Move", "WASD");
            HintRow(hs.transform, "Look", "Mouse");
            HintRow(hs.transform, "Menu", "Esc");

            // Player card + HP (bottom-left).
            var loadout = TeamLoadout.Load(LocalTeam);
            var card = UiKit.Panel(canvas.transform, "PlayerCard", UiKit.PanelColor, false, 26);
            card.rectTransform.Place(new Vector2(0, 0), new Vector2(460, 112), new Vector2(0, 0), new Vector2(28, 28));
            var row = UiKit.HStack(card.transform, "Row", 14, 14, TextAnchor.MiddleLeft);
            row.GetComponent<RectTransform>().Stretch();
            _playerPortrait = CharacterPortrait.Create(row.transform, _local != null ? _local.Info.appearance : null, 84, loadout.teamColor);
            var info = UiKit.VStack(row.transform, "Info", 6, 0, TextAnchor.MiddleLeft);
            info.Size(flexWidth: 1);
            UiKit.Title(info.transform, loadout.displayName, 28, TextAnchor.MiddleLeft, loadout.teamColor).Size(height: 32);
            UiKit.Bar(info.transform, loadout.teamColor, out _hpFill, 18).Size(height: 18);
            _hp = UiKit.Label(info.transform, "", 20, TextAnchor.MiddleLeft, UiKit.MutedText);
            _hp.Size(height: 22);

            // Skill cards (bottom-center).
            var skills = UiKit.HStack(canvas.transform, "Skills", 14, 0, TextAnchor.MiddleCenter);
            skills.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(720, 150), new Vector2(0.5f, 0), new Vector2(0, 26));
            string[] keys = { "LMB", "RMB", "Q", "F" };
            for (int i = 0; i < 4; i++)
            {
                var skill = i < loadout.skills.Count ? loadout.skills[i] : null;
                var slot = UiKit.Panel(skills.transform, "Skill" + i, UiKit.PanelColor, false, 24);
                slot.Size(160, 146);
                var col = UiKit.VStack(slot.transform, "Col", 2, 10, TextAnchor.MiddleCenter);
                col.childForceExpandWidth = false;
                col.GetComponent<RectTransform>().Stretch();
                UiKit.Icon(col.transform, skill != null ? skill.Icon : IconKind.Star, 58, loadout.teamColor);
                var name = UiKit.Label(col.transform, skill != null ? skill.displayName : "-", 20, TextAnchor.MiddleCenter);
                name.fontStyle = FontStyle.Bold;
                name.Size(width: 140, height: 24);
                UiKit.KeyCap(col.transform, keys[i], 16);

                var shade = UiKit.Picture(slot.transform, SpriteKit.Circle, new Color(0.05f, 0.03f, 0.08f, 0.7f), "Cooldown");
                shade.preserveAspect = true;
                shade.type = Image.Type.Filled;
                shade.fillMethod = Image.FillMethod.Radial360;
                shade.fillOrigin = (int)Image.Origin360.Top;
                shade.fillClockwise = false;
                shade.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(120, 120), offset: new Vector2(0, 14));
                _slotShades[i] = shade;
                _slotTexts[i] = UiKit.Title(shade.transform, "", 40, TextAnchor.MiddleCenter, UiKit.TextColor);
                _slotTexts[i].rectTransform.Stretch();
            }
        }

        void Roster(Transform parent, Team team)
        {
            var color = TeamLoadout.Load(team).teamColor;
            var box = UiKit.HStack(parent, team + "Roster", 6, 0, TextAnchor.MiddleCenter);
            foreach (var f in Fighters.Where(f => f.Team == team))
            {
                var p = CharacterPortrait.Create(box.transform, f.Info.appearance, 58, color);
                _rosterPortraits[f] = p.GetComponent<Image>();
            }
        }

        static void HintRow(Transform parent, string label, string key)
        {
            var row = UiKit.HStack(parent, label, 8, 0, TextAnchor.MiddleLeft);
            UiKit.KeyCap(row.transform, key, 18);
            UiKit.Label(row.transform, label, 20, TextAnchor.MiddleLeft, UiKit.MutedText).Size(flexWidth: 1);
            row.Size(height: 28);
        }

        void Update()
        {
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
                }
            }
            else if (_phase == Phase.Playing)
            {
                TimeLeft -= Time.deltaTime;
                UpdateCrownRules();
                if (_phase == Phase.Playing && TimeLeft <= 0f)
                    End(Team.Samurai, "Time's up. The crown is safe!");
            }
            UpdateHud();
            for (int i = _feedItems.Count - 1; i >= 0; i--)
                if (Time.time > _feedItems[i].until) { Destroy(_feedItems[i].go); _feedItems.RemoveAt(i); }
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
                if (f.Team == Team.Ninja && (Crown.Current == Crown.State.Dropped || !Cage.Intact))
                {
                    Crown.PickUp(f);
                    Announce($"{f.Info.displayName} grabbed the crown!");
                    _banner.Show(f.Team == LocalTeam ? "Run for a gate!" : "Stop the thief!", 2f, 80);
                    return;
                }
                if (f.Team == Team.Samurai && Crown.Current == Crown.State.Dropped)
                {
                    Crown.ReturnToPedestal();
                    Announce($"{f.Info.displayName} returned the crown.");
                    return;
                }
            }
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
            _banner.Show("The cage is broken!", 2f, 80);
            Announce(by != null ? $"{by.Info.displayName} shattered the cage!" : "The cage shattered!");
        }

        void Announce(string line)
        {
            Debug.Log($"[Dojo {RoundSeconds - TimeLeft:0}s] {line}");
            var pill = UiKit.Pill(_feedRoot, line, new Color(0.12f, 0.09f, 0.15f, 0.82f), IconKind.Sword, 20);
            pill.gameObject.AddComponent<CanvasGroup>();
            pill.gameObject.AddComponent<UiPopIn>();
            _feedItems.Add((pill.gameObject, Time.time + 6f));
            while (_feedItems.Count > 5) { Destroy(_feedItems[0].go); _feedItems.RemoveAt(0); }
        }

        void UpdateHud()
        {
            _timer.text = MatchSetup.FormatTime(Mathf.Max(0, TimeLeft)).Split('.')[0];
            _timer.color = TimeLeft < 20f ? UiKit.RoseColor : UiKit.TextColor;

            string crownState = Crown.Current switch
            {
                Crown.State.OnPedestal => Cage.Intact ? $"Glass cage {Mathf.CeilToInt(Cage.Hp / Cage.MaxHp * 100f)}%" : "The crown is unguarded!",
                Crown.State.Carried => $"{Crown.Carrier.Info.displayName} has the crown!",
                _ => "The crown is on the floor!",
            };
            _objective.text = (LocalTeam == Team.Ninja ? "Steal it, reach a green gate  |  " : "Guard it until time runs out  |  ") + crownState;

            foreach (var kv in _rosterPortraits)
            {
                var f = kv.Key;
                var baseColor = f.Loadout.teamColor;
                kv.Value.color = f.IsDown ? new Color(0.25f, 0.22f, 0.27f) : baseColor;
                kv.Value.transform.localScale = Vector3.one * (Crown.Carrier == f ? 1.15f + Mathf.PingPong(Time.time, 0.1f) : 1f);
            }

            if (_local != null)
            {
                _hpFill.anchorMax = new Vector2(Mathf.Clamp01(_local.Hp / _local.MaxHp), 1f);
                _hp.text = _local.IsDown
                    ? $"Respawning in {Mathf.CeilToInt(Mathf.Max(0, _local.RespawnAt - Time.time))}..."
                    : $"HP {Mathf.CeilToInt(_local.Hp)} / {Mathf.CeilToInt(_local.MaxHp)}";
                for (int i = 0; i < 4; i++)
                {
                    if (i >= _local.Loadout.skills.Count || _local.Loadout.skills[i] == null) continue;
                    float cd = _local.Loadout.skills[i].cooldown;
                    float left = _local.CooldownRemaining(i);
                    _slotShades[i].fillAmount = cd > 0 ? left / cd : 0f;
                    _slotTexts[i].text = left > 0.05f ? Mathf.CeilToInt(left).ToString() : "";
                }
            }
        }

        void End(Team winner, string reason)
        {
            if (_phase == Phase.Over) return;
            _phase = Phase.Over;
            _pause.Enabled = false;
            foreach (var f in Fighters) f.Steering.Stop();

            bool won = winner == LocalTeam;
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
                result.rows.Add(new ResultRow { rank = f.Team == winner ? 1 : 0, name = $"{f.Info.displayName}  ({f.Team})", detail = $"KOs {f.KOs}   Downs {f.Downs}", isLocal = f == _local, appearance = f.Info.appearance, team = f.Team });
            }
            foreach (var p in _request.participants) if (p.isFriend) result.friendIds.Add(p.id);

            _banner.Show(winner == Team.Ninja ? "Ninjas win!" : "Samurai win!", 3f, 110);
            ResultsScreen.Show(result, transform);
        }
    }
}

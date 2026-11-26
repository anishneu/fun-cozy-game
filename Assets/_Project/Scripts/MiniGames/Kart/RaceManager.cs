using System.Collections.Generic;
using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using CozyGame.MiniGames;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Kart
{
    /// <summary>
    /// Scene entry for Kart. Builds the track, puts the player (+ invited friends + bots) on
    /// the grid, runs countdown, laps, positions and finish, then shows results.
    /// </summary>
    public sealed class RaceManager : MonoBehaviour
    {
        enum Phase { Countdown, Racing, Finishing, Done }

        /// <summary>Karts in the current race (for scenery that reacts, e.g. the crowd).</summary>
        public static readonly List<KartController> ActiveKarts = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ActiveKarts.Clear();

        public KartRaceConfig Config { get; private set; }
        public KartTrack Track { get; private set; }
        public readonly List<KartController> Karts = new();
        public float RaceTime { get; private set; }
        public bool Racing => _phase is Phase.Racing or Phase.Finishing;

        Phase _phase = Phase.Countdown;
        KartController _player;
        MatchRequest _request;
        float _countdown = 3.9f, _finishDeadline;
        int _finishedCount, _lastCountdownShown = -1, _lastLapShown;
        Camera _cam;
        Banner _banner;
        Text _lapText, _posText, _posSuffix, _timeText, _itemKey;
        Image _itemIcon, _itemRing;
        RectTransform _speedFill, _standings;
        float _standingsTimer;
        MatchPauseMenu _pause;

        void Awake()
        {
            Config = KartRaceConfig.Instance;
            _request = MatchSetup.GetRequest(MiniGame.Kart);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = 62f;
            _cam.farClipPlane = 900f;
            _cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            CozyLook.Apply(_cam, LookPreset.Daylight, transform);

            Track = KartTrack.Build(transform, KartTrack.DefaultLayout, Config.trackWidth);
            KartScenery.Build(transform, Track);
            BuildPickups();
            SpawnKarts();
            BuildHud();

            _pause = gameObject.AddComponent<MatchPauseMenu>();
            _pause.BuildLeaveResult = () => new MatchResult { game = MiniGame.Kart, headline = "You left the race early." };
        }

        void BuildPickups()
        {
            var parent = new GameObject("Pickups").transform;
            parent.SetParent(transform, false);
            int n = Track.Count;
            foreach (float f in new[] { 0.22f, 0.62f })
            {
                int i = Mathf.RoundToInt(n * f);
                for (int j = -2; j <= 2; j++)
                    ItemBox.Create(parent, Track.Point(i) + Track.Right(i) * (j * 2.4f));
            }
            foreach (float f in new[] { 0.08f, 0.4f, 0.8f })
            {
                int i = Mathf.RoundToInt(n * f);
                BoostPad.Create(parent, Track.Point(i) + Track.Right(i) * (f > 0.5f ? 2.5f : -2.5f), Quaternion.LookRotation(Track.Tangent(i)));
            }
        }

        void SpawnKarts()
        {
            var rng = new System.Random();
            var racers = new List<Participant>(_request.participants);
            int bot = 0;
            while (racers.Count < Mathf.Max(Config.racers, racers.Count)) racers.Add(MatchSetup.MakeBot(bot++, rng));

            // Local player starts near the back for a fun climb through the pack.
            var local = racers.FirstOrDefault(r => r.isLocal);
            if (local != null) { racers.Remove(local); racers.Add(local); }

            var parent = new GameObject("Karts").transform;
            parent.SetParent(transform, false);
            for (int k = 0; k < racers.Count; k++)
            {
                var p = racers[k];
                int row = k / 2, col = k % 2;
                int idx = -3 - row * 3;
                var pos = Track.Point(idx) + Track.Right(idx) * (col == 0 ? -2.6f : 2.6f);
                var rot = Quaternion.LookRotation(Track.Tangent(idx));

                bool isPlayer = p.isLocal;
                var kart = KartController.Create(parent, p, pos, rot, Track, idx, isPlayer);
                kart.Race = this;
                kart.MaxSpeed = Config.maxSpeed;
                kart.Acceleration = Config.acceleration;
                kart.SteerRate = Config.steerRate;
                kart.Grip = Config.grip;
                kart.Input = isPlayer && !DevFlags.Autopilot ? new PlayerKartInput() : new KartAI((col == 0 ? -1f : 1f) * Random.Range(0.5f, 3f));
                if (!isPlayer) kart.SpeedFactor = Random.Range(Config.aiSkill.x, Config.aiSkill.y);
                Karts.Add(kart);
                if (isPlayer) _player = kart;
            }
            if (_player == null) _player = Karts[0];
            ActiveKarts.Clear();
            ActiveKarts.AddRange(Karts);
        }

        void BuildHud()
        {
            var canvas = UiKit.CreateCanvas("RaceHUD", 20, transform);
            _banner = new Banner(canvas.transform);

            // Lap + timer pills (top-left / top-center).
            var lap = UiKit.Pill(canvas.transform, "LAP 1/3", UiKit.PanelColor, IconKind.Flag, 32);
            lap.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 0), new Vector2(0, 1), new Vector2(28, -28));
            _lapText = lap.GetComponentInChildren<Text>();
            var time = UiKit.Pill(canvas.transform, "0:00.0", UiKit.PanelColor, IconKind.Clock, 32);
            time.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(0, -28));
            _timeText = time.GetComponentInChildren<Text>();

            // Position badge (top-right).
            var badge = UiKit.Panel(canvas.transform, "Position", UiKit.PanelColor, false, 30);
            badge.rectTransform.Place(new Vector2(1, 1), new Vector2(230, 150), new Vector2(1, 1), new Vector2(-28, -28));
            _posText = UiKit.Title(badge.transform, "1", 110, TextAnchor.MiddleRight, UiKit.GoldColor);
            _posText.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0.62f, 1));
            _posSuffix = UiKit.Label(badge.transform, "st\n/6", 34, TextAnchor.MiddleLeft, UiKit.TextColor);
            _posSuffix.fontStyle = FontStyle.Bold;
            _posSuffix.rectTransform.Anchor(new Vector2(0.64f, 0), new Vector2(1, 1));

            // Standings (left).
            var board = UiKit.Panel(canvas.transform, "Standings", new Color(0.12f, 0.09f, 0.15f, 0.65f), false, 22, false);
            board.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(300, 30 + Karts.Count * 52), new Vector2(0, 0.5f), new Vector2(28, 40));
            var list = UiKit.VStack(board.transform, "Rows", 6, 12);
            list.GetComponent<RectTransform>().Stretch();
            _standings = list.GetComponent<RectTransform>();

            // Item slot (bottom-right).
            _itemRing = UiKit.Picture(canvas.transform, SpriteKit.InkCircle, UiKit.PanelColor, "ItemSlot");
            _itemRing.rectTransform.Place(new Vector2(1, 0), new Vector2(150, 150), new Vector2(1, 0), new Vector2(-40, 70));
            _itemIcon = UiKit.Picture(_itemRing.transform, SpriteKit.Icon(IconKind.Star), Color.white, "ItemIcon");
            _itemIcon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(88, 88));
            var key = UiKit.KeyCap(_itemRing.transform, "SPACE", 20);
            key.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(110, 36), new Vector2(0.5f, 0.5f), new Vector2(0, -6));
            _itemKey = key.GetComponentInChildren<Text>();

            // Speed meter (bottom-center).
            var speed = UiKit.Panel(canvas.transform, "Speed", UiKit.PanelColor, false, 22);
            speed.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(420, 56), new Vector2(0.5f, 0), new Vector2(0, 30));
            var srow = UiKit.HStack(speed.transform, "Row", 10, 0, TextAnchor.MiddleCenter);
            srow.padding = new RectOffset(16, 18, 10, 10);
            srow.GetComponent<RectTransform>().Stretch();
            UiKit.Icon(srow.transform, IconKind.Bolt, 30, UiKit.AccentColor);
            UiKit.Bar(srow.transform, UiKit.AccentColor, out _speedFill, 18).Size(330, 18);

            // Controls (bottom-left).
            var hints = UiKit.HStack(canvas.transform, "Hints", 8, 0, TextAnchor.MiddleLeft);
            hints.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(700, 40), new Vector2(0, 0), new Vector2(28, 30));
            Hint(hints.transform, "W/S", "drive");
            Hint(hints.transform, "A/D", "steer");
            Hint(hints.transform, "Space", "item");
            Hint(hints.transform, "Esc", "menu");
        }

        static void Hint(Transform parent, string key, string label)
        {
            UiKit.KeyCap(parent, key, 18);
            UiKit.Label(parent, label, 20, color: UiKit.MutedText).Size(width: 64);
        }

        void RebuildStandings()
        {
            foreach (Transform child in _standings) Destroy(child.gameObject);
            var ordered = Karts.OrderBy(PositionOf).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                var k = ordered[i];
                bool me = k == _player;
                var row = UiKit.Panel(_standings, "Row", me ? new Color(0.5f, 0.36f, 0.4f, 0.95f) : new Color(1, 1, 1, 0.06f), false, 14, false);
                row.Size(height: 46);
                var h = UiKit.HStack(row.transform, "H", 10, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(8, 10, 4, 4);
                h.GetComponent<RectTransform>().Stretch();
                var num = UiKit.Label(h.transform, (i + 1).ToString(), 24, TextAnchor.MiddleCenter, MatchSetup.RankColor(i + 1));
                num.fontStyle = FontStyle.Bold;
                num.Size(width: 28);
                CharacterPortrait.Create(h.transform, k.Driver.appearance, 36);
                var name = UiKit.Label(h.transform, k.Driver.displayName, 22, TextAnchor.MiddleLeft, me ? UiKit.AccentColor : UiKit.TextColor);
                name.fontStyle = me ? FontStyle.Bold : FontStyle.Normal;
                name.Size(flexWidth: 1);
                if (k.Finished) UiKit.Icon(h.transform, IconKind.Flag, 22, UiKit.MintColor);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _banner.Tick();

            if (_phase == Phase.Countdown)
            {
                _countdown -= dt;
                int shown = Mathf.CeilToInt(_countdown - 0.9f);
                if (shown != _lastCountdownShown && shown >= 1 && shown <= 3)
                {
                    _lastCountdownShown = shown;
                    _banner.Show(shown.ToString(), 1f, 160);
                }
                if (_countdown <= 0.9f)
                {
                    _phase = Phase.Racing;
                    _banner.Show("GO!", 1.2f, 180);
                }
            }
            else if (Racing)
            {
                RaceTime += dt;
                foreach (var k in Karts)
                    if (!k.Finished && k.Progress >= Config.laps * Track.Count) OnFinished(k);

                ApplyRubberBand();

                if (!_player.Finished && _player.LapsDone + 1 != _lastLapShown && _player.LapsDone >= 1)
                {
                    _lastLapShown = _player.LapsDone + 1;
                    _banner.Show(_lastLapShown == Config.laps ? "Final lap!" : $"Lap {_lastLapShown}", 1.5f, 90);
                }

                bool allDone = Karts.All(k => k.Finished);
                if (allDone || (_phase == Phase.Finishing && RaceTime > _finishDeadline)) EndRace();
            }

            UpdateHud();
        }

        void LateUpdate()
        {
            if (_player == null) return;
            var t = _player.transform;
            var desired = t.position - t.forward * 6.5f + Vector3.up * 2.8f;
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position == Vector3.zero ? desired : _cam.transform.position, desired, k);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation,
                Quaternion.LookRotation(t.position + t.forward * 4f + Vector3.up * 0.8f - _cam.transform.position), k * 1.5f);
            float targetFov = _player.IsBoosting ? 72f : 62f;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, k);
        }

        void ApplyRubberBand()
        {
            if (_player == null) return;
            foreach (var k in Karts)
            {
                if (k == _player || k.Finished) continue;
                float diff = (k.Progress - _player.Progress) / 20f; // in "20 samples" units (~40 m)
                k.SpeedFactor = Mathf.Clamp(k.SpeedFactor - diff * Config.rubberBand * Time.deltaTime, 0.85f, 1.1f);
            }
        }

        void OnFinished(KartController k)
        {
            k.Finished = true;
            k.FinishTime = RaceTime;
            k.Place = ++_finishedCount;
            if (k == _player)
            {
                _phase = Phase.Finishing;
                _finishDeadline = RaceTime + Config.finishGrace;
                _banner.Show($"You finished {MatchSetup.Ordinal(k.Place)}!", 4f, 100);
            }
            else if (k.Place == 1)
            {
                Toasts.Show($"{k.Driver.displayName} won the race!");
            }
        }

        public int PositionOf(KartController kart)
        {
            int pos = 1;
            foreach (var k in Karts)
            {
                if (k == kart) continue;
                if (k.Finished && (!kart.Finished || k.Place < kart.Place)) pos++;
                else if (!k.Finished && !kart.Finished && k.Progress > kart.Progress) pos++;
            }
            return pos;
        }

        public bool KartAhead(KartController from, float range)
        {
            foreach (var k in Karts)
            {
                if (k == from) continue;
                var d = k.transform.position - from.transform.position;
                if (d.magnitude < range && Vector3.Angle(from.transform.forward, d) < 15f) return true;
            }
            return false;
        }

        void UpdateHud()
        {
            if (_player == null) return;
            int lap = Mathf.Clamp(_player.LapsDone + 1, 1, Config.laps);
            _lapText.text = $"LAP {lap}/{Config.laps}";
            int pos = PositionOf(_player);
            _posText.text = pos.ToString();
            _posText.color = pos <= 3 ? MatchSetup.RankColor(pos) : UiKit.TextColor;
            _posSuffix.text = $"{MatchSetup.Suffix(pos)}\n/{Karts.Count}";
            _timeText.text = MatchSetup.FormatTime(RaceTime);

            var item = _player.HeldItem;
            _itemIcon.sprite = SpriteKit.Icon(item != null ? item.Icon : IconKind.Star);
            _itemIcon.color = item != null ? item.color : new Color(1, 1, 1, 0.12f);
            _itemRing.color = item != null ? Color.Lerp(UiKit.PanelColor, item.color, 0.25f + Mathf.PingPong(Time.time * 2f, 0.25f)) : UiKit.PanelColor;
            _itemKey.color = item != null ? UiKit.DarkText : new Color(UiKit.DarkText.r, UiKit.DarkText.g, UiKit.DarkText.b, 0.4f);

            float speed01 = Mathf.Clamp01(Mathf.Abs(_player.Speed) / (Config.maxSpeed * 1.5f));
            _speedFill.anchorMax = new Vector2(speed01, 1f);
            _speedFill.GetComponent<Image>().color = _player.IsBoosting ? UiKit.GoldColor : UiKit.AccentColor;

            _standingsTimer -= Time.deltaTime;
            if (_standingsTimer <= 0f)
            {
                _standingsTimer = 0.5f;
                RebuildStandings();
            }
        }

        void EndRace()
        {
            if (_phase == Phase.Done) return;
            _phase = Phase.Done;
            _pause.Enabled = false;

            var ordered = Karts.OrderBy(k => k.Finished ? 0 : 1).ThenBy(k => k.Finished ? k.Place : 0).ThenByDescending(k => k.Progress).ToList();
            int playerPlace = ordered.IndexOf(_player) + 1;
            var result = new MatchResult
            {
                game = MiniGame.Kart,
                localWon = playerPlace == 1,
                headline = playerPlace == 1 ? "You won the race!" : $"You finished {MatchSetup.Ordinal(playerPlace)}!",
                subtitle = $"{Config.laps} laps  |  {Karts.Count} racers",
            };
            for (int i = 0; i < ordered.Count; i++)
            {
                var k = ordered[i];
                string time = k.Finished ? MatchSetup.FormatTime(k.FinishTime) : "DNF";
                string you = k == _player ? "  (you)" : "";
                result.lines.Add($"{i + 1}.  {k.Driver.displayName}{you}    {time}");
                result.rows.Add(new ResultRow { rank = i + 1, name = k.Driver.displayName, detail = time, isLocal = k == _player, appearance = k.Driver.appearance });
            }
            foreach (var p in _request.participants) if (p.isFriend) result.friendIds.Add(p.id);

            ResultsScreen.Show(result, transform);
        }
    }
}

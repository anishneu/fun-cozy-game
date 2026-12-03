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
        enum Phase { Menu, Countdown, Racing, Finishing, Done }

        /// <summary>Karts in the current race (for scenery that reacts, e.g. the crowd).</summary>
        public static readonly List<KartController> ActiveKarts = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ActiveKarts.Clear();

        public KartRaceConfig Config { get; private set; }
        public KartTrack Track { get; private set; }
        public readonly List<KartController> Karts = new();
        public float RaceTime { get; private set; }
        public bool Racing => _phase is Phase.Racing or Phase.Finishing;
        /// <summary>The race is over (the results are up); karts cruise on.</summary>
        public bool Over => _phase == Phase.Done;

        Phase _phase = Phase.Menu;
        GameMenu _menu;
        KartController _player;
        MatchRequest _request;
        float _countdown = 3.9f, _finishDeadline;
        int _finishedCount, _lastCountdownShown = -1, _lastLapShown;
        Camera _cam;
        Banner _banner;
        Text _lapText, _posText, _posSuffix, _posOf, _timeText, _speedText, _itemName;
        HudKit.Slot _item;
        HudKit.SegBar _speed;
        RectTransform _map;
        Text _draftText, _lapInfo, _wrongWay, _placeDelta;
        Image[] _lights;
        RectTransform _lightsRoot, _speedLines;
        readonly List<(RectTransform rt, Image img, float angle, float phase)> _lineBits = new();
        float _firstThrottleAt = -1f, _goTime = -1f, _placeDeltaAt = -10f, _lapStart, _bestLap = -1f, _lastLap = -1f, _wrongFor, _rollTick, _itemLandedAt = -10f;
        int _lastPlace = -1, _lapsSeen, _rollIndex;
        bool _hadItem, _itemShowing;
        RectTransform _itemBox;
        CanvasGroup _itemGroup;
        Image _itemGlow;
        float _itemShowAt = -10f, _itemHideAt = -10f;
        static readonly Vector2 ItemHome = new(-94f, -156f);   // under the timer, against the right edge of the screen
        static readonly IconKind[] RollIcons = { IconKind.Bolt, IconKind.Shell, IconKind.Drop, IconKind.Shield };
        float _mapScale, _shake;
        Vector2 _mapCenter;
        readonly List<(KartController kart, RectTransform dot, Text num, Image ring, Image crown, Image halo)> _dots = new();
        readonly List<(KartController kart, RectTransform row, Image dia, Text num, Text detail)> _standings = new();
        const float StandRowH = 46f, StandGap = 6f, StandTop = 30f;

        /// <summary>
        /// The item slot under the timer: pops in when the roulette starts, stays while you hold the
        /// item, and when you fire it, it zooms up and fades away.
        /// </summary>
        void UpdateItemShow(bool has)
        {
            bool show = (has || _player.ItemRolling) && !_player.Finished;
            float t = Time.time;
            if (show && !_itemShowing)
            {
                _itemShowing = true;
                _itemShowAt = t;
                _itemBox.gameObject.SetActive(true);
            }
            else if (!show && _itemShowing)
            {
                _itemShowing = false;
                _itemHideAt = t;
            }
            _itemGroup.interactable = _itemGroup.blocksRaycasts = _itemShowing && has;
            if (_itemShowing)
            {
                float k = Mathf.Clamp01((t - _itemShowAt) / 0.28f);
                float u = k - 1f;
                _itemBox.localScale = Vector3.one * (1f + 2.7f * u * u * u + 1.7f * u * u);   // ease out with a little overshoot
                _itemGroup.alpha = Mathf.Clamp01(k * 3f);
                _itemBox.anchoredPosition = ItemHome;
                // the glow breathes while it's ready to use
                var g = _itemGlow.color;
                g.a = has ? 0.32f + 0.18f * Mathf.Sin(t * 5f) : 0.15f;
                _itemGlow.color = g;
                _itemGlow.rectTransform.localScale = Vector3.one * (has ? 1f + 0.06f * Mathf.Sin(t * 5f) : 0.9f);
            }
            else if (_itemBox.gameObject.activeSelf)
            {
                float k = Mathf.Clamp01((t - _itemHideAt) / 0.35f);
                _itemBox.localScale = Vector3.one * (1f + 0.8f * k);
                _itemGroup.alpha = 1f - k * k;
                _itemBox.anchoredPosition = ItemHome + new Vector2(0f, 46f * k);
                if (k >= 1f) _itemBox.gameObject.SetActive(false);
            }
        }

        void UpdateRaceHud()
        {
            float dt = Time.deltaTime;
            // the lights fade away after GO
            if (_goTime > 0f)
            {
                float k = Mathf.Clamp01((Time.time - _goTime - 0.8f) / 0.5f);
                _lightsRoot.gameObject.SetActive(k < 1f);
                _lightsRoot.localScale = Vector3.one * (1f - 0.2f * k);
            }
            foreach (var l in _lights) l.transform.localScale = Vector3.Lerp(l.transform.localScale, Vector3.one, 1f - Mathf.Exp(-10f * dt));

            // item roulette: icons flick past until the item lands
            if (_player.ItemRolling)
            {
                _rollTick -= dt;
                if (_rollTick <= 0f)
                {
                    _rollTick = Mathf.Lerp(0.05f, 0.16f, 1f - _player.ItemRollLeft / 1.1f);
                    _rollIndex = (_rollIndex + 1) % RollIcons.Length;
                    Audio.Play(Sfx.Roulette, 1f, 1f + _rollIndex * 0.05f, 0f);
                    _item.Icon.sprite = SpriteKit.Icon(RollIcons[_rollIndex]);
                }
                _item.Icon.color = HudKit.Paper;
                _itemName.text = "...";
                _item.Line.color = Color.Lerp(HudKit.Hot, HudKit.Gold, Mathf.PingPong(Time.time * 8f, 1f));
            }
            bool has = _player.HeldItem != null;
            if (has && !_hadItem) { _itemLandedAt = Time.time; Audio.Play(Sfx.ItemReady); }
            _hadItem = has;
            float land = Mathf.Clamp01((Time.time - _itemLandedAt) / 0.3f);
            _item.Root.localScale = Vector3.one * (land < 1f ? 1f + 0.25f * Mathf.Sin(land * Mathf.PI) : has ? 1f + 0.03f * Mathf.Sin(Time.time * 6f) : 1f);
            UpdateItemShow(has);

            // place changes: "+1" in gold when you pass someone, "-1" in red when passed
            int place = PositionOf(_player);
            if (_lastPlace > 0 && place != _lastPlace && Racing)
            {
                int d = _lastPlace - place;
                _placeDelta.text = (d > 0 ? "+" : "") + d;
                _placeDelta.color = d > 0 ? HudKit.Gold : HudKit.Hot;
                _placeDeltaAt = Time.time;
                _posText.transform.localScale = Vector3.one * 1.3f;
            }
            _lastPlace = place;
            float pd = Time.time - _placeDeltaAt;
            _placeDelta.gameObject.SetActive(pd < 1.2f);
            if (pd < 1.2f) _placeDelta.rectTransform.anchoredPosition = new Vector2(330, -40 + pd * 20f);
            _posText.transform.localScale = Vector3.Lerp(_posText.transform.localScale, Vector3.one, 1f - Mathf.Exp(-8f * dt));

            // lap times
            int laps = Mathf.Max(0, _player.LapsDone);
            if (laps > _lapsSeen && Racing)
            {
                _lastLap = RaceTime - _lapStart;
                _lapStart = RaceTime;
                if (_bestLap < 0f || _lastLap < _bestLap) _bestLap = _lastLap;
                _lapsSeen = laps;
            }
            _lapInfo.text = _lastLap > 0f ? $"LAST {MatchSetup.FormatTime(_lastLap)}    BEST {MatchSetup.FormatTime(_bestLap)}" : "";

            // wrong way
            bool backwards = Racing && !_player.Finished && Vector3.Dot(_player.transform.forward, Track.Tangent(_player.TrackIndex)) < -0.4f && Mathf.Abs(_player.Speed) > 3f;
            _wrongFor = backwards ? _wrongFor + dt : 0f;
            _wrongWay.gameObject.SetActive(_wrongFor > 1f);
            if (_wrongFor > 1f) _wrongWay.color = new Color(HudKit.Hot.r, HudKit.Hot.g, HudKit.Hot.b, 0.6f + 0.4f * Mathf.Sin(Time.time * 9f));

            // speed lines
            float want = _player.IsBoosting ? 1f : _player.Draft > 0.5f ? 0.45f : 0f;
            for (int i = 0; i < _lineBits.Count; i++)
            {
                var (rt, img, ang, phase) = _lineBits[i];
                float t = Mathf.Repeat(Time.time * 1.8f + phase, 1f);
                float r = Mathf.Lerp(420f, 900f, t);
                var dir = Quaternion.Euler(0, 0, ang) * Vector3.right;
                rt.anchoredPosition = dir * r;
                rt.localRotation = Quaternion.Euler(0, 0, ang);
                rt.sizeDelta = new Vector2(Mathf.Lerp(60f, 200f, t), 3f);
                var c = img.color;
                c.a = Mathf.MoveTowards(c.a, want * 0.5f * Mathf.Sin(t * Mathf.PI), dt * 3f);
                img.color = c;
            }
        }

        /// <summary>A little camera shake (bumps, crashes).</summary>
        public void Shake(float amount) { if (GameSettings.CameraShake) _shake = Mathf.Max(_shake, amount); }
        Canvas _hud;

        void OnDestroy() => Toasts.GameStyle = false;
        MatchPauseMenu _pause;

        void Awake()
        {
            HudKit.Current = HudKit.Racing;
            Audio.PlayMusic(MusicTrack.Racing);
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

            // the game's menu first (Start game, Customize kart, ...), unless it's "Play again"
            if (_request.skipMenu) BeginRace();
            else
            {
                _menu = GameMenu.Create(MiniGame.Kart, _request, BeginRace);
                _menu.Seats = Mathf.Max(Config.racers, _request.participants.Count);
                _menu.Extras.Add(("Customize kart", IconKind.Kart, () => KartGarage.Open(_menu)));
                _menu.DevActions["garage"] = () => KartGarage.Open(_menu);
            }
        }

        /// <summary>Start game: the karts line up, the HUD comes in and the lights count down.</summary>
        void BeginRace()
        {
            if (_phase != Phase.Menu) return;
            if (_menu != null) { _menu.Close(); _menu = null; }
            SpawnKarts();
            BuildHud();
            _cam.transform.position = Vector3.zero;   // the chase camera snaps behind your kart
            _phase = Phase.Countdown;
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
                // a staggered grid: two columns, the right one half a row back, rows well apart
                int row = k / 2, col = k % 2;
                int idx = -3 - row * 5 - (col == 1 ? 2 : 0);
                var pos = Track.Point(idx) + Track.Right(idx) * (col == 0 ? -2.9f : 2.9f);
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

        /// <summary>The race HUD in the mini-games' style (HudKit): place and lap top-left, time
        /// top-right, standings down the left, speed bottom-center, item slot bottom-right.</summary>
        void BuildHud()
        {
            var canvas = UiKit.CreateCanvas("RaceHUD", 20, transform);
            _hud = canvas;
            Toasts.GameStyle = true;
            _banner = new Banner(canvas.transform);

            // Place: a giant italic number with its suffix, on a slanted plate with an accent stripe.
            var place = HudKit.Plate(canvas.transform, "Place", HudKit.Ink);
            place.rectTransform.Place(new Vector2(0, 1), new Vector2(300, 150), new Vector2(0, 1), new Vector2(34, -26));
            HudKit.Stripe(place.rectTransform, HudKit.Hot, 10f, new Vector2(-14f, -10f));
            _posText = HudKit.Text(place.transform, "1", 128, TextAnchor.MiddleRight, HudKit.Paper);
            _posText.rectTransform.Anchor(new Vector2(0f, 0f), new Vector2(0.55f, 1f));
            _posSuffix = HudKit.Text(place.transform, "ST", 44, TextAnchor.LowerLeft, HudKit.Hot);
            _posSuffix.rectTransform.Anchor(new Vector2(0.57f, 0.5f), new Vector2(1f, 0.92f));
            _posOf = HudKit.Text(place.transform, "/ 6", 30, TextAnchor.UpperLeft, HudKit.PaperDim);
            _posOf.rectTransform.Anchor(new Vector2(0.57f, 0.1f), new Vector2(1f, 0.5f));

            // Lap, under the place.
            var lap = HudKit.Plate(canvas.transform, "Lap", HudKit.InkSolid);
            lap.rectTransform.Place(new Vector2(0, 1), new Vector2(230, 58), new Vector2(0, 1), new Vector2(60, -196));
            var lapRow = UiKit.HStack(lap.transform, "Row", 10, 0, TextAnchor.MiddleCenter);
            lapRow.GetComponent<RectTransform>().Stretch();
            HudKit.Text(lapRow.transform, "LAP", 22, TextAnchor.MiddleRight, HudKit.PaperDim);
            _lapText = HudKit.Text(lapRow.transform, "1/3", 34, TextAnchor.MiddleLeft, HudKit.Paper);

            // Time (top-right).
            var time = HudKit.Plate(canvas.transform, "Time", HudKit.Ink, true);
            time.rectTransform.Place(new Vector2(1, 1), new Vector2(330, 84), new Vector2(1, 1), new Vector2(-34, -30));
            var timeRow = UiKit.HStack(time.transform, "Row", 12, 0, TextAnchor.MiddleCenter);
            timeRow.GetComponent<RectTransform>().Stretch();
            UiKit.Icon(timeRow.transform, IconKind.Clock, 30, HudKit.Hot);
            _timeText = HudKit.Text(timeRow.transform, "0:00.0", 46, TextAnchor.MiddleLeft, HudKit.Paper);

            // Start lights (top-center): three come on, then all go green at GO.
            _lightsRoot = HudKit.Plate(canvas.transform, "Lights", HudKit.Ink).rectTransform;
            _lightsRoot.Place(new Vector2(0.5f, 1f), new Vector2(300, 96), new Vector2(0.5f, 1f), new Vector2(0, -130));
            _lights = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var l = UiKit.Picture(_lightsRoot, SpriteKit.Circle, new Color(0.15f, 0.12f, 0.14f), "Light");
                l.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(60, 60), offset: new Vector2((i - 1) * 84f, 0));
                var ring = UiKit.Picture(l.transform, HudKit.ThinRing, HudKit.InkSolid, "Ring");
                ring.rectTransform.Stretch(-4);
                _lights[i] = l;
            }

            // Last / best lap (under the time).
            _lapInfo = HudKit.Text(canvas.transform, "", 19, TextAnchor.MiddleRight, HudKit.PaperDim);
            _lapInfo.rectTransform.Place(new Vector2(1, 1), new Vector2(360, 28), new Vector2(1, 1), new Vector2(-46, -120));

            // Wrong way (center).
            _wrongWay = HudKit.Text(canvas.transform, "WRONG WAY", 60, TextAnchor.MiddleCenter, HudKit.Hot);
            _wrongWay.rectTransform.Place(new Vector2(0.5f, 0.7f), new Vector2(800, 90));
            _wrongWay.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.03f, 0.05f, 0.85f);
            _wrongWay.gameObject.SetActive(false);

            // "+1" / "-1" next to the place when it changes.
            _placeDelta = HudKit.Text(canvas.transform, "", 40, TextAnchor.MiddleLeft, HudKit.Gold);
            _placeDelta.rectTransform.Place(new Vector2(0, 1), new Vector2(120, 60), new Vector2(0, 1), new Vector2(330, -40));

            // Speed lines streaming out from the middle while boosting or slipstreaming.
            _speedLines = UiKit.Rect("SpeedLines", canvas.transform);
            _speedLines.Stretch();
            _speedLines.SetAsFirstSibling();
            for (int i = 0; i < 22; i++)
            {
                var img = UiKit.Picture(_speedLines, SpriteKit.Rounded(3), new Color(1f, 1f, 1f, 0f), "Line");
                img.type = Image.Type.Sliced;
                img.preserveAspect = false;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                float ang = (i / 22f) * 360f + Random.Range(-6f, 6f);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                _lineBits.Add((img.rectTransform, img, ang, Random.value));
            }

            // Standings (left): everyone in race order. Map (bottom-right): the track from above.
            BuildStandings(canvas.transform);
            BuildMinimap(canvas.transform);

            _draftText = HudKit.Text(canvas.transform, "SLIPSTREAM", 24, TextAnchor.MiddleCenter, HudKit.Paper);
            _draftText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(300, 34), new Vector2(0.5f, 0f), new Vector2(0, 126));
            _draftText.gameObject.SetActive(false);

            // Item (under the timer, against the right edge): only there while you have one (or the
            // roulette is spinning). Click it or press the item key to fire it, and it zooms off and fades.
            _itemBox = UiKit.Rect("ItemShow", canvas.transform);
            _itemBox.Place(new Vector2(1, 1), new Vector2(120, 160), new Vector2(0.5f, 1f), ItemHome);
            _itemGroup = _itemBox.gameObject.AddComponent<CanvasGroup>();
            // a round power-up button: a soft glow, a dark disc with a gold rim, the item in the middle
            _itemGlow = UiKit.Picture(_itemBox, SpriteKit.SoftCircle, new Color(HudKit.Gold.r, HudKit.Gold.g, HudKit.Gold.b, 0.4f), "Glow");
            _itemGlow.raycastTarget = false;
            _itemGlow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(176, 176), new Vector2(0.5f, 0.5f), new Vector2(0, -58));
            var disc = UiKit.Picture(_itemBox, SpriteKit.Circle, new Color(0.08f, 0.09f, 0.12f, 0.95f), "Disc");
            disc.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(104, 104), new Vector2(0.5f, 0.5f), new Vector2(0, -58));
            disc.raycastTarget = true;
            var rim = UiKit.Picture(disc.transform, HudKit.ThinRing, HudKit.Gold, "Rim");
            rim.raycastTarget = false;
            rim.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(116, 116));
            var inner = UiKit.Picture(disc.transform, HudKit.ThinRing, HudKit.PaperFaint, "Inner");
            inner.raycastTarget = false;
            inner.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(88, 88));
            var icon = UiKit.Picture(disc.transform, SpriteKit.Icon(IconKind.Star), HudKit.Paper, "Icon");
            icon.raycastTarget = false;
            icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(52, 52));
            _item = new HudKit.Slot { Root = disc.rectTransform, Fill = disc, Line = rim, Icon = icon };
            var use = disc.gameObject.AddComponent<Button>();
            use.transition = Selectable.Transition.None;
            use.onClick.AddListener(() => { if (_player != null) _player.TryUseItem(); });
            // the name on a small dark tag, so it reads against the sky
            var tag = UiKit.Picture(_itemBox, SpriteKit.Rounded(12), HudKit.Ink, "NameTag");
            tag.type = Image.Type.Sliced;
            tag.preserveAspect = false;
            tag.raycastTarget = false;
            tag.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(116, 28), new Vector2(0.5f, 1f), new Vector2(0, -120));
            _itemName = HudKit.Text(tag.transform, "", 17, TextAnchor.MiddleCenter, HudKit.Paper, false);
            _itemName.rectTransform.Stretch();
            _itemBox.gameObject.SetActive(false);

            // Speed (bottom-center): segments, a number and a small label.
            var speed = UiKit.Rect("Speed", canvas.transform);
            speed.Place(new Vector2(0.5f, 0), new Vector2(560, 90), new Vector2(0.5f, 0), new Vector2(0, 26));
            _speed = HudKit.Bar(speed, 18, 460, 22, HudKit.Hot);
            _speed.Root.Place(new Vector2(0f, 0f), new Vector2(460, 22), new Vector2(0f, 0f), new Vector2(0, 6));
            _speedText = HudKit.Text(speed, "0", 44, TextAnchor.LowerRight, HudKit.Paper);
            _speedText.rectTransform.Place(new Vector2(1f, 0f), new Vector2(160, 60), new Vector2(1f, 0f), new Vector2(0, -4));
            var unit = HudKit.Text(speed, "KM/H", 16, TextAnchor.LowerLeft, HudKit.PaperDim);
            unit.rectTransform.Place(new Vector2(0f, 0f), new Vector2(160, 26), new Vector2(0f, 0f), new Vector2(8, 34));
        }

        const float MapW = 360f, MapH = 256f, MapRight = 30f, MapBottom = 30f;

        /// <summary>
        /// The standings: a row per racer (place, face, name; your row in orange and sticking out a
        /// little; a finish time once they're over the line). Rows slide up and down as places change.
        /// </summary>
        void BuildStandings(Transform canvas)
        {
            const float w = 300f;
            var root = UiKit.Rect("Standings", canvas);
            root.Place(new Vector2(0, 0.5f), new Vector2(w, StandTop + Karts.Count * (StandRowH + StandGap)), new Vector2(0, 0.5f), new Vector2(30, -20));
            var title = HudKit.Text(root, "STANDINGS", 16, TextAnchor.UpperLeft, HudKit.PaperDim);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(200, 22), new Vector2(0, 1), new Vector2(18, 0));
            foreach (var k in Karts)
            {
                bool me = k == _player;
                var plate = HudKit.Plate(root, "Row " + k.Driver.displayName, me ? HudKit.Hot : HudKit.Ink);
                var rt = plate.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(w - 14f, StandRowH);
                rt.anchoredPosition = StandingSpot(k);

                var dia = UiKit.Picture(plate.transform, HudKit.Diamond, HudKit.PaperFaint, "Rank");
                dia.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(40, 40), new Vector2(0.5f, 0.5f), new Vector2(32, 0));
                var num = HudKit.Text(dia.transform, "", 19, TextAnchor.MiddleCenter, HudKit.Paper, false);
                num.rectTransform.Stretch();

                // the face, ringed in their kart's paint (the same color as their dot on the map)
                var paint = k.Driver.appearance != null ? k.Driver.appearance.topColor : HudKit.Paper;
                RectTransform face;
                if (k.Driver.appearance != null) face = CharacterPortrait.Create(plate.transform, k.Driver.appearance, 36, new Color(0.86f, 0.9f, 0.95f));
                else face = UiKit.Picture(plate.transform, SpriteKit.Circle, paint, "Face").rectTransform;
                face.Place(new Vector2(0f, 0.5f), new Vector2(36, 36), new Vector2(0.5f, 0.5f), new Vector2(78, 0));
                HudKit.RingOver(face, paint);

                var name = HudKit.Text(plate.transform, k.Driver.displayName, 20, TextAnchor.MiddleLeft, me ? HudKit.InkSolid : HudKit.Paper, !me);
                name.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(120, 34), new Vector2(0f, 0.5f), new Vector2(104, 0));
                var detail = HudKit.Text(plate.transform, "", 16, TextAnchor.MiddleRight, me ? HudKit.InkSolid : HudKit.PaperDim, false);
                detail.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(76, 30), new Vector2(1f, 0.5f), new Vector2(-16, 0));
                _standings.Add((k, rt, dia, num, detail));
            }
            // yours on top of the others while they slide past
            foreach (var r in _standings) if (r.kart == _player) r.row.SetAsLastSibling();
        }

        Vector2 StandingSpot(KartController k) => new(k == _player ? 0f : 14f, -StandTop - (PositionOf(k) - 1) * (StandRowH + StandGap));

        void UpdateStandings()
        {
            float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
            foreach (var (k, row, dia, num, detail) in _standings)
            {
                int place = PositionOf(k);
                row.anchoredPosition = Vector2.Lerp(row.anchoredPosition, StandingSpot(k), t);
                num.text = place.ToString();
                dia.color = place <= 3 ? MatchSetup.RankColor(place) : HudKit.PaperFaint;
                num.color = place <= 3 ? HudKit.InkSolid : HudKit.Paper;
                detail.text = k.Finished ? MatchSetup.FormatTime(k.FinishTime) : k == _player ? "YOU" : "";
            }
        }

        /// <summary>
        /// The map: a clean dark rectangle with the track drawn from above and a round marker per
        /// racer with their place in it (white on dark, ringed in their kart's paint; yours in orange).
        /// </summary>
        void BuildMinimap(Transform canvas)
        {
            var plate = UiKit.Picture(canvas, SpriteKit.Rounded(10), HudKit.Ink, "MapPlate");
            plate.type = Image.Type.Sliced;
            plate.preserveAspect = false;
            plate.rectTransform.Place(new Vector2(1, 0), new Vector2(MapW, MapH), new Vector2(1, 0), new Vector2(-MapRight, MapBottom));
            var edge = UiKit.Picture(plate.transform, SpriteKit.RoundedOutline(10, 2), new Color(1f, 1f, 1f, 0.16f), "Edge");
            edge.type = Image.Type.Sliced;
            edge.preserveAspect = false;
            edge.raycastTarget = false;
            edge.rectTransform.Stretch();
            var title = HudKit.Text(plate.transform, "TRACK", 15, TextAnchor.MiddleLeft, HudKit.PaperDim, false);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(120, 24), new Vector2(0, 1), new Vector2(14, -6));

            // fit the track (plus room for the markers) into the area under the title
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var pt in Track.Points) { minX = Mathf.Min(minX, pt.x); maxX = Mathf.Max(maxX, pt.x); minZ = Mathf.Min(minZ, pt.z); maxZ = Mathf.Max(maxZ, pt.z); }
            float pad = Track.HalfWidth * 2f + 4f;
            _mapCenter = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
            var area = new Vector2(MapW - 32f, MapH - 52f);
            _mapScale = Mathf.Min(area.x / (maxX - minX + pad), area.y / (maxZ - minZ + pad));

            _map = UiKit.Rect("Map", plate.transform);
            _map.Place(new Vector2(0.5f, 0f), area, new Vector2(0.5f, 0f), new Vector2(0, 16));
            var img = UiKit.Picture(_map, TrackMap(area), Color.white, "Track");
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.rectTransform.Stretch();

            foreach (var k in Karts)
            {
                bool me = k == _player;
                float d = me ? 28f : 24f;
                var paint = k.Driver.appearance != null ? k.Driver.appearance.topColor : HudKit.Paper;
                var dot = UiKit.Rect("Racer " + k.Driver.displayName, _map);
                dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(0.5f, 0.5f);
                dot.sizeDelta = new Vector2(d, d);
                // yours has a soft orange glow that breathes, so it's easy to find
                var halo = UiKit.Picture(dot, SpriteKit.SoftCircle, new Color(HudKit.Hot.r, HudKit.Hot.g, HudKit.Hot.b, 0.5f), "Halo");
                halo.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(d * 2f, d * 2f));
                halo.gameObject.SetActive(me);
                var ring = UiKit.Picture(dot, SpriteKit.Circle, me ? HudKit.Paper : paint, "Ring");
                ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(d + 4f, d + 4f));
                var fill = UiKit.Picture(dot, SpriteKit.Circle, me ? HudKit.Hot : HudKit.InkSolid, "Fill");
                fill.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(d - 2f, d - 2f));
                var num = UiKit.Label(dot, "", me ? 17 : 15, TextAnchor.MiddleCenter, me ? HudKit.InkSolid : Color.white);
                num.fontStyle = FontStyle.Bold;
                num.rectTransform.Stretch();
                var crown = UiKit.Picture(dot, SpriteKit.Icon(IconKind.Crown), HudKit.Gold, "Leader");
                crown.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(18, 18), new Vector2(0.5f, 0f), new Vector2(0, 1));
                foreach (var g in dot.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                _dots.Add((k, dot, num, ring, crown, halo));
            }
        }

        /// <summary>The track from above (drawn at twice the size it's shown, so it stays sharp): a dark edge, the road in paper white, the start line in checks.</summary>
        Sprite TrackMap(Vector2 area)
        {
            int pw = Mathf.RoundToInt(area.x * 2f), ph = Mathf.RoundToInt(area.y * 2f);
            float s = _mapScale * 2f;
            Vector2 P(Vector3 w) => new(pw * 0.5f + (w.x - _mapCenter.x) * s, ph * 0.5f + (w.z - _mapCenter.y) * s);
            var p = new Painter(pw, ph);
            float road = Track.HalfWidth * 2f * s;
            int n = Track.Count;
            for (int i = 0; i < n; i++) { var a = P(Track.Point(i)); var b = P(Track.Point(i + 1)); p.Line(a.x, a.y, b.x, b.y, road + 8f, new Color(0f, 0f, 0f, 0.55f)); }
            for (int i = 0; i < n; i++) { var a = P(Track.Point(i)); var b = P(Track.Point(i + 1)); p.Line(a.x, a.y, b.x, b.y, road, new Color(0.98f, 0.97f, 0.94f, 0.78f)); }
            // the start / finish line
            var c = P(Track.Point(0));
            var r = new Vector2(Track.Right(0).x, Track.Right(0).z);
            for (int k = -3; k < 3; k++)
            {
                var a = c + r * (road * 0.5f) * (k / 3f);
                var b = c + r * (road * 0.5f) * ((k + 1) / 3f);
                p.Line(a.x, a.y, b.x, b.y, 7f, k % 2 == 0 ? HudKit.InkSolid : HudKit.Hot);
            }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 200f);
        }

        void UpdateMinimap()
        {
            var leader = Karts.OrderBy(PositionOf).FirstOrDefault();
            foreach (var (k, dot, num, ring, crown, halo) in _dots)
            {
                var w = k.transform.position;
                // whole units, so the numbers stay sharp
                dot.anchoredPosition = new Vector2(Mathf.Round((w.x - _mapCenter.x) * _mapScale), Mathf.Round((w.z - _mapCenter.y) * _mapScale));
                int place = PositionOf(k);
                num.text = place.ToString();
                crown.enabled = k == leader;
                if (k == _player)
                {
                    halo.color = new Color(HudKit.Hot.r, HudKit.Hot.g, HudKit.Hot.b, 0.35f + 0.25f * Mathf.Sin(Time.time * 5f));
                    dot.SetAsLastSibling();
                }
            }
        }

        void Update()
        {
            if (_phase == Phase.Menu) return;
            float dt = Time.deltaTime;
            _banner.Tick();

            if (_phase == Phase.Countdown)
            {
                _countdown -= dt;
                int shown = Mathf.CeilToInt(_countdown - 0.9f);
                if (shown != _lastCountdownShown && shown >= 1 && shown <= 3)
                {
                    _lastCountdownShown = shown;
                    // the start lights come on one by one
                    for (int i = 0; i < _lights.Length; i++) _lights[i].color = i < 4 - shown ? new Color(1f, 0.25f, 0.2f) : new Color(0.15f, 0.12f, 0.14f);
                    _lights[4 - shown - 1].transform.localScale = Vector3.one * 1.25f;
                    Audio.Play(Sfx.Beep, 1f, 1f, 0f);
                }
                // rocket start: hit the throttle just as the last light comes on (too early stalls you)
                if (_firstThrottleAt < 0f && _player.Input != null && _player.Input.Throttle > 0.5f) _firstThrottleAt = _countdown;
                if (_player.Input != null && _player.Input.Throttle < 0.2f && _firstThrottleAt > 1.9f) _firstThrottleAt = -1f;   // let go: no penalty
                if (_countdown <= 0.9f)
                {
                    _phase = Phase.Racing;
                    _goTime = Time.time;
                    _banner.Show("GO!", 1.2f, 180);
                    Audio.Play(Sfx.BeepGo, 1f, 1f, 0f);
                    foreach (var l in _lights) l.color = new Color(0.35f, 1f, 0.45f);
                    if (_firstThrottleAt > 0.9f && _firstThrottleAt <= 1.5f)
                    {
                        _player.Boost(1.3f, 1.5f);
                        WorldUI.Instance.Pop(_player.transform, Vector3.up * 2.2f, "ROCKET START!", HudKit.Gold, 30, 1f);
                        Audio.Play(Sfx.RocketStart);
                    }
                    else if (_firstThrottleAt > 1.9f)
                    {
                        _player.Stall(1f);
                        WorldUI.Instance.Pop(_player.transform, Vector3.up * 2.2f, "TOO EARLY!", HudKit.Hot, 28, 1f);
                    }
                    foreach (var k in Karts)
                        if (k != _player && Random.value < 0.35f) k.Boost(1f, 1.35f);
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
                    Audio.Play(_lastLapShown == Config.laps ? Sfx.FinalLap : Sfx.Lap, 1f, 1f, 0f);
                }

                bool allDone = Karts.All(k => k.Finished);
                if (allDone || (_phase == Phase.Finishing && RaceTime > _finishDeadline)) EndRace();
            }
            else if (_phase == Phase.Done)
            {
                // behind the results, karts still out there finish their lap and park past the line too
                foreach (var k in Karts)
                    if (!k.Finished && k.Progress >= Config.laps * Track.Count) k.Finished = true;
            }

            UpdateHud();
        }

        void LateUpdate()
        {
            // behind the menu: circle slowly over the start line
            if (_phase == Phase.Menu) { GameMenu.Orbit(_cam, Track.Point(-6), 16f, 6.5f, 5f, 0.1f); return; }
            if (_player == null) return;
            var t = _player.transform;
            var desired = t.position - t.forward * 6.5f + Vector3.up * 2.8f;
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position == Vector3.zero ? desired : _cam.transform.position, desired, k);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation,
                Quaternion.LookRotation(t.position + t.forward * 4f + Vector3.up * 0.8f - _cam.transform.position), k * 1.5f);
            float targetFov = _player.IsBoosting ? 72f : 62f;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, k);
            // bumps and crashes shake the camera a little
            if (_shake > 0.001f)
            {
                _cam.transform.position += _cam.transform.rotation * (Vector3)(Random.insideUnitCircle * _shake);
                _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 1.4f);
            }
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
                Audio.Play(Sfx.Finish, 1f, 1f, 0f);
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

        /// <summary>Another kart close behind this one (for dropping a banana, raising a bubble).</summary>
        public bool KartBehind(KartController from, float range)
        {
            foreach (var k in Karts)
            {
                if (k == from) continue;
                var d = k.transform.position - from.transform.position;
                if (d.magnitude < range && Vector3.Angle(-from.transform.forward, d) < 25f) return true;
            }
            return false;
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
            _lapText.text = $"{lap}/{Config.laps}";
            int pos = PositionOf(_player);
            _posText.text = pos.ToString();
            _posText.color = pos <= 3 ? MatchSetup.RankColor(pos) : HudKit.Paper;
            _posSuffix.text = MatchSetup.Suffix(pos).ToUpperInvariant();
            _posOf.text = $"/ {Karts.Count}";
            _timeText.text = MatchSetup.FormatTime(RaceTime);

            var item = _player.HeldItem;
            _item.Icon.sprite = SpriteKit.Icon(item != null ? item.Icon : IconKind.Star);
            _item.Icon.color = item != null ? Color.Lerp(item.color, HudKit.Paper, 0.35f) : HudKit.PaperFaint;
            if (!_player.ItemRolling) _item.Line.color = item != null ? HudKit.Gold : HudKit.PaperFaint;
            _itemName.text = item != null ? item.displayName.ToUpperInvariant() : "";

            float speed01 = Mathf.Clamp01(Mathf.Abs(_player.Speed) / (Config.maxSpeed * 1.5f));
            _speed.Color = _player.IsBoosting ? HudKit.Gold : HudKit.Hot;
            _speed.Set(speed01);
            _speedText.text = Mathf.RoundToInt(Mathf.Abs(_player.Speed) * 3.6f).ToString();

            UpdateMinimap();
            UpdateStandings();
            UpdateRaceHud();
            bool draft = _player.Draft > 0.5f;
            _draftText.gameObject.SetActive(draft);
            if (draft) _draftText.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(Time.time * 10f));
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

            if (_hud != null) _hud.enabled = false;   // the results take the whole screen
            ResultsScreen.Show(result, transform);
        }
    }
}

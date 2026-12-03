using System.Collections.Generic;
using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Scene entry for the Lobby. Builds the room, bakes the NavMesh, spawns the player and
    /// friends, runs arrivals and departures, and launches mini-games from the TV.
    /// </summary>
    public sealed class LobbyDirector : MonoBehaviour
    {
        public static LobbyDirector Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public LobbyRoom Room { get; private set; }
        public LobbyConfig Config { get; private set; }
        public FriendRoster Roster { get; private set; }
        public LobbyUi Ui { get; private set; }
        public RoomOccupant Player { get; private set; }
        public PlayerLobbyController PlayerController { get; private set; }
        public readonly List<NpcFriendBrain> Friends = new();

        /// <summary>Dev / smoke test: "evening,Weather" pins the time of day and weather, settled at once.</summary>
        void SmokeMood(string arg)
        {
            var p = arg.Split(',');
            RoomLighting.Pin(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture));
            Weather.ForceForTest((Lobby.Weather)System.Enum.Parse(typeof(Lobby.Weather), p[1]));
            Weather.Snap();
            Lighting.Snap();
        }

        /// <summary>Dev / smoke test: flip the lamp switch.</summary>
        void SmokeLamp() => Lamp.Interact(Player);

        System.Collections.IEnumerator HoverSoon()
        {
            yield return new WaitForSecondsRealtime(0.35f);   // after the window has laid out
            var race = GameObject.Find("Button: Race!");
            if (race != null) race.GetComponent<UiButtonFx>()?.OnPointerEnter(null);
        }

        /// <summary>Dev / smoke test: open one of the lobby windows for a screenshot.</summary>
        void SmokeUi(string which)
        {
            switch (which)
            {
                case "tv": Ui.OpenTvMenu(); break;
                case "room": Ui.OpenSettings(2); break;
                case "cropsave":
                    GameObject.Find("Button: Save photo")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke();
                    break;
                case "gi":   // (the profile is open after "cropsave")
                    GameObject.Find("Button: Ninja gi")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke();
                    break;
                case "bubble":
                    Ui.CloseMenu();
                    var talker = Friends.FirstOrDefault(b => !b.IsLeaving);
                    if (talker != null) talker.Occupant.Say("Is it just me, or does the rain make everything feel extra cozy tonight?", 40f);
                    Player.Say("Totally!", 40f);
                    break;
                case "general": Ui.OpenSettings(4); break;
                case "audio": Ui.OpenSettings(3); break;
                case "whoshere": Ui.CloseMenu(); Ui.OpenWhoIsHere(); break;
                case "focuscoffee":   // stand by things: a bubble over them says what E does
                    Ui.CloseMenu();
                    Ui.CloseWhoIsHere();
                    Player.Motor.Teleport(Room.Spots.First(s => s.Kind == SpotKind.Coffee).Approach + new Vector3(0.5f, 0f, -0.2f));
                    break;
                case "focustv":
                    Player.Motor.Teleport(Room.Tv.Front + new Vector3(-0.3f, 0f, 0f));
                    break;
                case "focusseat":
                    Player.Motor.Teleport(Room.Spots.First(s => s.Kind == SpotKind.Seat).Approach + new Vector3(0f, 0f, -0.3f));
                    break;
                case "focuswindow":
                    Player.Motor.Teleport(Room.Spots.First(s => s.Kind == SpotKind.Window).Approach + new Vector3(0f, 0f, -0.4f));
                    break;
                case "focusfriend":
                    var pal = Friends.FirstOrDefault(b => !b.IsLeaving && !b.IsArriving && b.Occupant.Spot == null);
                    if (pal != null) Player.Motor.Teleport(pal.transform.position + new Vector3(-0.9f, 0f, -0.3f));
                    else if (Cat != null) Player.Motor.Teleport(Cat.transform.position + new Vector3(-0.7f, 0f, -0.3f));   // everyone's sitting: the cat
                    break;
                case "crop":
                    // a test picture: a soft gradient with a sun, to see the cropper and the saved avatar
                    var t = new Texture2D(640, 420, TextureFormat.RGBA32, false);
                    for (int y = 0; y < t.height; y++)
                        for (int x = 0; x < t.width; x++)
                        {
                            var c = Color.Lerp(new Color(0.95f, 0.55f, 0.35f), new Color(0.35f, 0.45f, 0.85f), y / (float)t.height);
                            if ((new Vector2(x, y) - new Vector2(400, 230)).magnitude < 80) c = new Color(1f, 0.9f, 0.5f);
                            t.SetPixel(x, y, c);
                        }
                    t.Apply();
                    Ui.OpenCropper(t);
                    break;
                case "hover":
                    Ui.OpenTvMenu();
                    StartCoroutine(HoverSoon());
                    break;
                case "profile": Ui.OpenProfile(0); break;
                case "settings": Ui.OpenSettings(0); break;
                case "controls": Ui.SmokeControls(); break;
                case "drawer": Ui.OpenDrawer(); break;
                case "friends": Ui.SmokeFriends(); break;
                case "exit": Ui.SmokeExit(); break;
            }
        }

        /// <summary>Dev / smoke test: lay the first friend down on the sofa for a nap.</summary>
        void SmokeNap(string gender)
        {
            var f = Friends.FirstOrDefault(b => !b.IsLeaving && CharacterOptions.GenderOf(b.Occupant.Visual.Appearance).ToString() == gender)
                 ?? Friends.FirstOrDefault(b => !b.IsLeaving);
            if (f == null || Room == null || Room.NapSpot == null) return;
            foreach (var other in Friends)
                if (other != f && other.Occupant.Spot != null && (other.Occupant.Spot == Room.NapSpot || Room.NapSpot.NapSeats.Contains(other.Occupant.Spot)))
                    other.Occupant.Vacate();
            // the shot shows just the napper on the sofa (gender switched if no friend of it is here)
            if (CharacterOptions.GenderOf(f.Occupant.Visual.Appearance).ToString() != gender)
            {
                var look = f.Occupant.Visual.Appearance.Clone(); look.gender = gender; f.Occupant.Visual.Apply(look);
            }
            foreach (var other in Friends) other.Occupant.Visual.SetVisible(other == f);
            f.Occupant.Occupy(Room.NapSpot);
        }

        /// <summary>Dev / smoke test: end the nap shots (everyone visible again).</summary>
        void SmokeNapEnd()
        {
            foreach (var b in Friends) { b.Occupant.Visual.SetVisible(true); if (b.Occupant.Spot == Room.NapSpot) b.Occupant.Vacate(); }
        }
        public WindowWeather Weather { get; private set; }
        public LobbyCat Cat { get; private set; }
        public LampSwitch Lamp { get; private set; }
        public string PlayerName => Player != null ? Player.DisplayName : "friend";

        LobbyState _state;
        Camera _cam;
        CozyLookHandle _look;
        public RoomLighting Lighting { get; private set; }
        float _camX;
        float _arrivalTimer;
        bool _leavingScene;
        readonly List<RoomOccupant> _tmp = new();

        void Awake()
        {
            Instance = this;
            HudKit.Current = HudKit.Racing;   // the mini-games each set their own HUD theme; the room uses the default
            Config = LobbyConfig.Instance;
            Roster = FriendRoster.Instance;
            if (!Services.TryGet(out _state)) Services.Register(_state = new LobbyState());
            if (!Services.TryGet<IDialogueService>(out _)) Services.Register<IDialogueService>(new ScriptedDialogueService());
            if (!Services.TryGet<IInviteService>(out _)) Services.Register<IInviteService>(new OfflineInviteService());

            // 2.5D diorama camera: orthographic, tilted down a little, sprites sorted by depth (Z).
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            // Frames the room picture exactly (its height in meters).
            _cam.orthographicSize = 1116f * LobbyRoom.MetersPerPixel * 0.5f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.16f, 0.13f, 0.11f);
            _cam.transparencySortMode = TransparencySortMode.CustomAxis;
            _cam.transparencySortAxis = new Vector3(0f, 0f, 1f);
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 80f;
            PlaceCamera(0f);
            camGo.AddComponent<AudioListener>();
            _look = CozyLook.Apply(_cam, LookPreset.LofiRoom, transform);

            Room = LobbyRoom.Build(transform);
            RuntimeNavMesh.Build(gameObject, Room.NavBounds);
            Room.AddPostBakeColliders();

            Weather = WindowWeather.Build(transform, _look, (Lobby.Weather)_state.weather, _state.weatherNextIn);
            Weather.Changed += OnWeatherChanged;
            Weather.Curtains = Room.Curtains;
            Weather.View = Room.WindowView;
            Weather.DoorView = Room.DoorwayView;
            Lighting = RoomLighting.Build(transform, Room.Lights);
            Lamp = new GameObject("LampSwitch").AddComponent<LampSwitch>();
            Lamp.Highlight = LobbyRoom.LampBox;
            Lamp.transform.SetParent(transform, false);
            Lamp.Lighting = Lighting;
            Lamp.At = new Vector3(-2.75f, 0f, 1.75f);   // in front of the floor lamp, at the sofa's left end

            Ui = gameObject.AddComponent<LobbyUi>();
        }

        void Start()
        {
            Audio.PlayMusic(MusicTrack.Lobby);
            Audio.Warm();
            SpawnPlayer();
            Cat = LobbyCat.Spawn(this, _state.catPosition);
            RestoreFriends(Services.Get<SceneLoader>().GetPayload<MatchResult>());
            Ui.Init(this);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (LobbyDiagnostics.Enabled) gameObject.AddComponent<LobbyDiagnostics>().Dir = this;
#endif
            _arrivalTimer = _state.nextArrivalIn > 0 ? _state.nextArrivalIn : Random.Range(Config.arrivalInterval.x, Config.arrivalInterval.y);
        }

        void SpawnPlayer()
        {
            var profiles = Services.Get<ProfileService>();
            var p = profiles.Current;
            Player = RoomOccupant.Spawn(transform, p?.playerId ?? "local", p?.displayName ?? "You",
                p?.appearance ?? new CharacterAppearance(), Room.PlayerSpawn, Quaternion.Euler(0, 180, 0), true);
            PlayerController = Player.gameObject.AddComponent<PlayerLobbyController>();
            PlayerController.Init(this, Player, _state.drowsiness);
        }

        void RestoreFriends(MatchResult result)
        {
            if (!_state.initialized)
            {
                _state.initialized = true;
                var pick = Roster.friends.Where(f => f != null).OrderBy(_ => Random.value).Take(Config.initialFriends);
                foreach (var f in pick)
                {
                    var brain = SpawnFriend(f, Room.RandomWanderPoint(), RandomStay(), false);
                    var spot = Room.Spots.Where(s => s.IsFree && s.Kind != SpotKind.Nap && s.Kind != SpotKind.Coffee)
                        .OrderBy(s => f.favoriteSpot == s.Kind ? 0 : 1).ThenBy(_ => Random.value).FirstOrDefault();
                    if (spot != null) brain.StartIn(spot);
                }
                return;
            }

            // Back from a game (or a scene change): everyone settles back in around the room, on the
            // sofa, the pillows or wherever they like, instead of standing in a bunch at the TV.
            var used = new List<Vector3>();
            foreach (var rec in _state.present)
            {
                var f = Roster.Get(rec.friendId);
                if (f == null) continue;
                var pos = Room.RandomWanderPoint();
                for (int tries = 0; tries < 8 && used.Any(u => (u - pos).sqrMagnitude < 1f); tries++) pos = Room.RandomWanderPoint();
                used.Add(pos);
                var brain = SpawnFriend(f, pos, rec.stayRemaining, false);
                brain.Occupant.HasCoffee = rec.hasCoffee;
                brain.Occupant.CoffeeUntil = Time.time + 30f;
                brain.InvitedToPlay = rec.invited;
                var spot = Room.Spots.Where(sp => sp.IsFree && sp.Kind != SpotKind.Nap && sp.Kind != SpotKind.Coffee)
                    .OrderBy(sp => f.favoriteSpot == sp.Kind ? 0 : 1).ThenBy(_ => Random.value).FirstOrDefault();
                if (spot != null && Random.value < 0.75f) brain.StartIn(spot);

                if (result != null && _state.lastMatchFriendIds.Contains(f.id))
                {
                    brain.Occupant.SayTopic(result.localWon ? DialogueTopic.AfterWin : DialogueTopic.AfterLoss);
                    if (Random.value < Config.leaveAfterGameChance) brain.LeaveSoon(Random.Range(5f, 12f));
                }
            }
            _state.lastMatchFriendIds.Clear();

            if (result != null && !string.IsNullOrEmpty(result.headline))
                Toasts.Show(result.headline, 4f, UiKit.AccentColor);
        }

        float RandomStay() => Random.Range(Config.stayDuration.x, Config.stayDuration.y);

        NpcFriendBrain SpawnFriend(FriendDefinition f, Vector3 pos, float stay, bool throughDoor)
        {
            var occupant = RoomOccupant.Spawn(transform, f.id, f.displayName, f.appearance, pos, Quaternion.Euler(0, 180, 0), false, f);
            var brain = occupant.gameObject.AddComponent<NpcFriendBrain>();
            brain.Init(this, occupant, stay, throughDoor);
            Friends.Add(brain);
            return brain;
        }

        void Update()
        {
            if (Lighting != null && Weather != null)
            {
                Weather.Evening = Lighting.Evening;
                Lighting.Rain = Weather.RainAmount;
                Lighting.Gloom = Weather.Gloom;
                Lighting.Sun = Weather.Sun;
            }
            if (Friends.Count < Config.maxFriends)
            {
                _arrivalTimer -= Time.deltaTime;
                if (_arrivalTimer <= 0f)
                {
                    _arrivalTimer = Random.Range(Config.arrivalInterval.x, Config.arrivalInterval.y);
                    TryCallFriendOver();
                }
            }

            // Gentle 2.5D camera follow along the room.
            if (Player != null)
            {
                float x = Player.transform.position.x * 0.8f;
                _camX = Mathf.Lerp(_camX, x, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
                PlaceCamera(_camX);
            }
        }

        void PlaceCamera(float x)
        {
            // Never show past the side walls of the room picture.
            float halfWidth = _cam.orthographicSize * _cam.aspect;
            float minX = LobbyRoom.LeftEdge + halfWidth, maxX = LobbyRoom.RightEdge - halfWidth;
            x = minX <= maxX ? Mathf.Clamp(x, minX, maxX) : (LobbyRoom.LeftEdge + LobbyRoom.RightEdge) * 0.5f;
            var rot = Quaternion.Euler(22f, 0f, 0f);
            // Centered on the picture's middle row.
            float centerUp = 3.32f * Mathf.Sin(22f * Mathf.Deg2Rad) + (LobbyRoom.BaseRow - 558f) * LobbyRoom.MetersPerPixel;
            var target = new Vector3(x, (centerUp - 1f * Mathf.Sin(22f * Mathf.Deg2Rad)) / Mathf.Cos(22f * Mathf.Deg2Rad), 1.0f);
            _cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * 30f, rot);
        }

        // ---------- Weather & cat ----------

        void OnWeatherChanged(Lobby.Weather w)
        {
            var (text, icon) = w switch
            {
                Lobby.Weather.Rainy => ("It's starting to rain...", IconKind.Drop),
                Lobby.Weather.Snowy => ("Snow is falling outside!", IconKind.Snow),
                Lobby.Weather.Windy => ("The wind is picking up!", IconKind.Cloud),
                Lobby.Weather.Cloudy => ("Clouds rolled in.", IconKind.Cloud),
                _ => ("The sun came out.", IconKind.Sun),
            };
            Toasts.Show(text, 3f, UiKit.TextColor, icon);
            var talker = Friends.Where(f => !f.IsArriving && !f.IsLeaving).OrderBy(_ => Random.value).FirstOrDefault();
            talker?.Occupant.SayTopic(DialogueTopic.Weather, situation: w.ToString());
        }

        public void OnCatPetted()
        {
            if (Cat == null || Random.value > 0.6f) return;
            var nearest = Friends.Where(f => !f.IsLeaving && !f.IsArriving)
                .OrderBy(f => (f.transform.position - Cat.transform.position).sqrMagnitude).FirstOrDefault();
            if (nearest != null && (nearest.transform.position - Cat.transform.position).sqrMagnitude < 16f)
                nearest.Occupant.SayTopic(DialogueTopic.Cat);
        }

        // ---------- Arrivals & departures ----------

        public bool TryCallFriendOver()
        {
            if (Friends.Count >= Config.maxFriends) return false;
            var present = new HashSet<string>(Friends.Select(b => b.Occupant.Id));
            var candidates = Roster.friends.Where(f => f != null && !present.Contains(f.id)).ToList();
            if (candidates.Count == 0) return false;
            var f = candidates[Random.Range(0, candidates.Count)];
            SpawnFriend(f, Room.Door.Outside, RandomStay(), true);
            Toasts.Show($"{f.displayName} is at the door!");
            return true;
        }

        /// <summary>Ask this friend over (from the friend list). False if they're here or the room is full.</summary>
        public bool TryCallFriend(FriendDefinition f)
        {
            if (f == null || Friends.Count >= Config.maxFriends || Friends.Any(b => b.Occupant.Id == f.id)) return false;
            SpawnFriend(f, Room.Door.Outside, RandomStay(), true);
            Toasts.Show($"{f.displayName} is on the way!");
            return true;
        }

        /// <summary>The saved profile changed (name, look, costume): show it on the player.</summary>
        public void RefreshPlayer()
        {
            var p = Services.Get<ProfileService>().Current;
            if (p == null || Player == null) return;
            Player.Visual.Apply(p.appearance);
            Player.SetName(p.displayName);
        }

        public void OnFriendLeft(NpcFriendBrain brain)
        {
            Friends.Remove(brain);
            Toasts.Show($"{brain.Occupant.DisplayName} went home.");
            Destroy(brain.gameObject);
        }

        // ---------- Spots ----------

        public int NeighborCount(ActivitySpot spot)
        {
            int n = 0;
            foreach (var s in Room.Spots)
                if (s != spot && s.Occupant != null && (s.transform.position - spot.transform.position).sqrMagnitude < 2.5f * 2.5f)
                    n++;
            return n;
        }

        /// <summary>Ask NPCs who are using or heading to this spot to make room.</summary>
        public void ClearSpotFor(RoomOccupant who, ActivitySpot spot)
        {
            _tmp.Clear();
            spot.CollectBlockers(who, _tmp);
            foreach (var o in _tmp)
                if (!o.IsPlayer) o.GetComponent<NpcFriendBrain>()?.RequestYield();
        }

        public void PlayerUseSpot(RoomOccupant who, ActivitySpot spot)
        {
            if (!spot.IsFree) ClearSpotFor(who, spot);
            if (!spot.IsFree && spot.ReservedBy != who)
            {
                Toasts.Show("Someone's using that right now.");
                return;
            }
            spot.TryReserve(who);
            who.Occupy(spot);
            if (who == Player) PlayerController.OnSpotStarted(spot);
        }

        public IInteractable FindInteractable(RoomOccupant who)
        {
            IInteractable best = null;
            float bestDist = float.MaxValue;
            var pos = who.transform.position;

            void Consider(IInteractable i)
            {
                if (!i.CanInteract(who)) return;
                var d = i.InteractPosition - pos;
                d.y = 0;
                float dist = d.magnitude;
                if (dist <= i.InteractRadius && dist < bestDist) { bestDist = dist; best = i; }
            }

            foreach (var s in Room.Spots) Consider(s);
            foreach (var f in Friends) Consider(f);
            Consider(Room.Door);
            Consider(Room.Tv);
            if (Lamp != null) Consider(Lamp);
            if (Cat != null) Consider(Cat);
            return best;
        }

        public RoomOccupant NearestOccupant(RoomOccupant from, float radius)
        {
            RoomOccupant best = null;
            float bestSq = radius * radius;
            void Consider(RoomOccupant o)
            {
                if (o == null || o == from) return;
                float sq = (o.transform.position - from.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = o; }
            }
            Consider(Player);
            foreach (var f in Friends) if (!f.IsArriving && !f.IsLeaving) Consider(f.Occupant);
            return best;
        }

        // ---------- Reactions ----------

        public void OnPlayerEmote(CharacterPose pose)
        {
            foreach (var f in Friends)
                if ((f.transform.position - Player.transform.position).sqrMagnitude < 16f) f.ReactToEmote(pose);
        }

        public void OnPlayerFellAsleep()
        {
            var nearest = Friends.Where(f => !f.IsLeaving && !f.IsArriving)
                .OrderBy(f => (f.transform.position - Player.transform.position).sqrMagnitude).FirstOrDefault();
            nearest?.Occupant.SayTopic(DialogueTopic.PlayerSleeping);
        }

        public void OnPlayerWoke()
        {
            var nearest = Friends.Where(f => !f.IsLeaving && !f.IsArriving)
                .OrderBy(f => (f.transform.position - Player.transform.position).sqrMagnitude).FirstOrDefault();
            nearest?.Occupant.SayTopic(DialogueTopic.WakeUp);
        }

        // ---------- Mini-games ----------

        public void StartMatch(MiniGame game, Team team)
        {
            if (_leavingScene) return;
            var request = new MatchRequest { game = game, localTeam = team };
            request.participants.Add(Participant.FromProfile(Services.Get<ProfileService>().Current));
            _state.lastMatchFriendIds.Clear();
            foreach (var f in Friends)
            {
                if (!f.InvitedToPlay || f.IsLeaving || f.IsArriving) continue;
                var o = f.Occupant;
                request.participants.Add(new Participant
                {
                    id = o.Id, displayName = o.DisplayName, appearance = o.Friend.appearance.Clone(), isFriend = true,
                });
                _state.lastMatchFriendIds.Add(o.Id);
            }
            _leavingScene = Services.Get<SceneLoader>().Load(
                game == MiniGame.Kart ? SceneId.Kart : SceneId.NinjaSamurai, request,
                game == MiniGame.Kart ? "Alpine Racing: start your engines!" : "Covet the Crown: sneak or guard. Protect it... or steal it!");
        }

        void OnEnable()
        {
            if (Services.TryGet<SceneLoader>(out var loader)) loader.LoadStarted += OnSceneLeaving;
        }

        void OnDisable()
        {
            if (Services.TryGet<SceneLoader>(out var loader)) loader.LoadStarted -= OnSceneLeaving;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Snapshot who is over before the scene unloads, so they're still here when we come back.</summary>
        void OnSceneLeaving(SceneId _)
        {
            if (_state == null) return;
            _state.present.Clear();
            foreach (var f in Friends)
            {
                if (f.IsLeaving || f.IsArriving) continue;
                _state.present.Add(new LobbyState.PresentFriend
                {
                    friendId = f.Occupant.Id,
                    stayRemaining = Mathf.Max(20f, f.StayRemaining),
                    hasCoffee = f.Occupant.HasCoffee,
                    invited = f.InvitedToPlay,
                });
            }
            if (PlayerController != null) _state.drowsiness = PlayerController.IsSleeping ? 0.3f : PlayerController.Drowsiness;
            _state.nextArrivalIn = _arrivalTimer;
            if (Weather != null)
            {
                _state.weather = (int)Weather.Current;
                _state.weatherNextIn = Weather.NextChangeIn;
            }
            if (Cat != null)
            {
                var cp = Cat.transform.position;
                _state.catPosition = new Vector3(cp.x, 0f, Mathf.Min(cp.z, 2.5f));
            }
        }
    }
}

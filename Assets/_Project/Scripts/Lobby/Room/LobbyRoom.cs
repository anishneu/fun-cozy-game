using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Builds the living room around the painted room image (Resources/Art/Lobby/LobbyRoom): the
    /// image faces the camera as the backdrop, the window glass is cut out of it so the view behind
    /// (LobbyWindowView, tinted by WindowWeather) and the weather show through, and the coffee table
    /// is its own layer (LobbyTable) so people can walk behind it. Invisible colliders, seats and
    /// activity spots are placed on the furniture in the picture.
    /// Picture pixels map to the world at <see cref="MetersPerPixel"/>; picture row <see cref="BaseRow"/>
    /// is where the back wall meets the floor (z = 3.32). X runs left-right (about -4.3..4.3), Z from
    /// the front (-2) to the back wall.
    /// </summary>
    public sealed class LobbyRoom
    {
        public const float MetersPerPixel = 0.0043f;
        public const float BaseRow = 700f;
        /// <summary>Picture column at world x = 0 (the picture is 2273 px wide: the room, then the front door).</summary>
        const float OriginPx = 1000f, ImageW = 2273f, ImageH = 1116f, WallZ = 3.32f;
        /// <summary>World x of the picture's left and right edges (the room's side walls).</summary>
        public const float LeftEdge = -OriginPx * MetersPerPixel, RightEdge = (ImageW - OriginPx) * MetersPerPixel;
        /// <summary>The door slab's right edge (its hinge) and bottom, in picture pixels (LobbyDoor.png is cut from there).</summary>
        const float DoorSlabRight = 2223f, DoorSlabBottom = 690f;
        /// <summary>The front door (center of the doorway in the picture).</summary>
        public const float DoorX = (2110f - OriginPx) * MetersPerPixel;

        public readonly List<ActivitySpot> Spots = new();
        public readonly List<Curtain> Curtains = new();
        public ActivitySpot NapSpot;
        public FrontDoor Door;
        public TvSet Tv;
        public SpriteRenderer WindowView, DoorwayView;
        public Vector3 PlayerSpawn = new(0, 0, -0.8f);
        public Bounds NavBounds = new(new Vector3(0.6f, 0, 0.6f), new Vector3(10.4f, 4f, 6.4f));
        public Vector3 WindowSill = new(1.05f, 1.48f, 3.08f);
        public Vector3 CatBowl = new(-4.0f, 0f, 3.0f);
        public readonly List<Vector3> WanderPoints = new()
        {
            new(-2.1f, 0, -1.3f), new(0f, 0, -1.3f), new(2f, 0, -0.6f), new(-2.6f, 0, 0.6f), new(1.6f, 0, 0.8f), new(-1.8f, 0, -0.4f), new(3.0f, 0, 0.4f), new(4.5f, 0, 0.9f),
        };

        /// <summary>The walnut sideboard with the espresso machine, on the open floor at the front left.</summary>
        static readonly Vector3 SideboardPos = new(-3.45f, 0f, -0.45f);
        const float SideboardWidth = 1.3f;
        /// <summary>The two floor pillows in front of the TV (orange, green).</summary>
        static readonly Vector3[] PillowPos = { new(2.75f, 0f, 1.8f), new(3.75f, 0f, 1.8f) };
        /// <summary>Pillow pictures are 1066 px per meter (the orange one is 0.7 m wide).</summary>
        const float PillowPpm = 1066f;

        Transform _root, _art;
        SpriteRenderer _sideboard;
        readonly SpriteRenderer[] _pillows = new SpriteRenderer[2];

        public static LobbyRoom Build(Transform root)
        {
            var room = new LobbyRoom { _root = root };
            room._art = new GameObject("Art").transform;
            room._art.SetParent(root, false);
            room.BuildColliders();
            room.BuildArt();
            room.BuildSpots();
            room.BuildLights();
            return room;
        }

        /// <summary>Colliders that must NOT be in the baked NavMesh (door blocker for the player).</summary>
        public void AddPostBakeColliders()
        {
            var blocker = new GameObject("DoorBlocker (player only)");
            blocker.transform.SetParent(_root, false);
            blocker.transform.position = new Vector3(DoorX, 1.1f, 3.35f);
            blocker.AddComponent<BoxCollider>().size = new Vector3(1.1f, 2.2f, 0.3f);
        }

        public Vector3 RandomWanderPoint() => WanderPoints[Random.Range(0, WanderPoints.Count)];

        // ---------------- picture coordinates ----------------

        static readonly float Cos = Mathf.Cos(22f * Mathf.Deg2Rad), Sin = Mathf.Sin(22f * Mathf.Deg2Rad);

        /// <summary>World x of a picture column.</summary>
        static float X(float px) => (px - OriginPx) * MetersPerPixel;

        /// <summary>Height on screen (along the camera's up axis) of a picture row.</summary>
        static float ScreenUp(float py) => WallZ * Sin + (BaseRow - py) * MetersPerPixel;

        /// <summary>A world point at depth z that lands on picture pixel (px, py).</summary>
        static Vector3 OnPicture(float px, float py, float z) => new(X(px), (ScreenUp(py) - z * Sin) / Cos, z);

        /// <summary>A flat box covering picture pixels (px0, py0)-(px1, py1) at depth z (for the interact highlight).</summary>
        public static Bounds PictureBox(float px0, float py0, float px1, float py1, float z = 2.5f)
        {
            var b = new Bounds(OnPicture(px0, py0, z), Vector3.zero);
            b.Encapsulate(OnPicture(px1, py1, z));
            return b;
        }

        /// <summary>
        /// A flat box covering a (tilted) sprite as the camera sees it: its corners slid along the
        /// view direction onto one depth, so the box doesn't grow by the sprite's depth.
        /// </summary>
        static Bounds SpriteBox(SpriteRenderer r)
        {
            var local = r.sprite.bounds;
            var view = Quaternion.Euler(22f, 0f, 0f) * Vector3.forward;
            float z0 = r.transform.position.z;
            var box = new Bounds();
            for (int i = 0; i < 4; i++)
            {
                var p = r.transform.TransformPoint(new Vector3(i % 2 == 0 ? local.min.x : local.max.x, i < 2 ? local.min.y : local.max.y, 0f));
                p += view * ((z0 - p.z) / view.z);
                if (i == 0) box = new Bounds(p, Vector3.zero); else box.Encapsulate(p);
            }
            return box;
        }

        /// <summary>The floor lamp in the picture.</summary>
        public static Bounds LampBox => PictureBox(286f, 296f, 398f, 714f, 3.1f);

        // ---------------- Physics (invisible) ----------------

        void Block(string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var go = new GameObject("Collider: " + name);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<BoxCollider>().size = size;
        }

        void BuildColliders()
        {
            Block("Floor", new Vector3(0.6f, -0.1f, 0.6f), new Vector3(10.4f, 0.2f, 5.8f));
            Block("Porch", new Vector3(DoorX, -0.1f, 4.4f), new Vector3(1.2f, 0.2f, 2f));
            // Back wall, open at the doorway (picture columns 1973..2248).
            Block("BackWallL", new Vector3((LeftEdge - 0.2f + X(1990f)) * 0.5f, 1.6f, 3.45f), new Vector3(X(1990f) - LeftEdge + 0.2f, 3.2f, 0.2f));
            Block("BackWallR", new Vector3((X(2230f) + RightEdge + 0.2f) * 0.5f, 1.6f, 3.45f), new Vector3(RightEdge + 0.2f - X(2230f), 3.2f, 0.2f));
            Block("WallLeft", new Vector3(LeftEdge, 1.6f, 0.6f), new Vector3(0.2f, 3.2f, 6f));
            Block("WallRight", new Vector3(RightEdge, 1.6f, 0.6f), new Vector3(0.2f, 3.2f, 6f));
            Block("Front", new Vector3(0.6f, 1f, -2.1f), new Vector3(10.4f, 2f, 0.2f));
            Block("Sofa", new Vector3(-0.88f, 0.4f, 2.95f), new Vector3(3.66f, 0.8f, 0.8f));
            Block("CoffeeTable", new Vector3(-0.77f, 0.25f, 1.36f), new Vector3(2.05f, 0.5f, 0.5f));
            Block("Bookshelf", new Vector3(-3.67f, 0.9f, 3.05f), new Vector3(1.3f, 1.8f, 0.5f));
            Block("Lamp", new Vector3(-2.82f, 0.8f, 3.05f), new Vector3(0.4f, 1.6f, 0.6f));
            Block("Radiator", new Vector3(1.62f, 0.35f, 3.15f), new Vector3(0.7f, 0.7f, 0.4f));
            Block("Plant", new Vector3(2.16f, 0.4f, 3.05f), new Vector3(0.5f, 0.8f, 0.5f));
            Block("TvCabinet", new Vector3(3.28f, 0.35f, 3.0f), new Vector3(1.7f, 0.7f, 0.6f));
            Block("Sideboard", SideboardPos + new Vector3(0f, 0.43f, 0f), new Vector3(SideboardWidth, 0.86f, 0.45f));
        }

        // ---------------- Art ----------------

        static Texture2D Load(string name)
        {
            var t = Resources.Load<Texture2D>("Art/Lobby/" + name);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary>A camera-facing sprite cut from a picture, placed so it lands on the same pixels of the screen.</summary>
        SpriteRenderer Picture(string name, Texture2D tex, float left, float top, float z, int order)
        {
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 1f / MetersPerPixel, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            var go = new GameObject(name);
            go.transform.SetParent(_art, false);
            go.transform.SetPositionAndRotation(OnPicture(left + tex.width * 0.5f, top + tex.height, z), Quaternion.Euler(22f, 0, 0));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        /// <summary>A painted prop standing on the floor at pos (bottom-center pivot), facing the camera.</summary>
        SpriteRenderer Prop(string name, Texture2D tex, Vector3 pos, float pixelsPerMeter, int order = 0)
        {
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), pixelsPerMeter, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return Put(sprite, pos, order, name);
        }

        SpriteRenderer Put(Sprite sprite, Vector3 pos, int order = 0, string name = null)
        {
            var go = new GameObject(name ?? sprite.name);
            go.transform.SetParent(_art, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(22f, 0, 0));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        void BuildArt()
        {
            // The room picture, with the window glass cut out. Behind the walls and floor of the picture:
            // the weather (rain, snow) and the view through the window. In front: shadows, people, props.
            var room = Load("LobbyRoom");
            if (room != null) Picture("Room", room, 0f, 0f, WallZ, -150);
            var view = Load("LobbyWindowView");
            if (view != null)
            {
                WindowView = Picture("WindowView", view, 1150f, 188f, 3.45f, -404);
                // A sunny garden seen through the open front door (people outside walk in front of it).
                DoorwayView = Put(LobbyArt.DoorwayGarden, OnPicture(2108f, DoorSlabBottom, 3.46f), -402, "DoorwayView");
            }
            var table = Load("LobbyTable");
            if (table != null) Picture("CoffeeTable", table, 578f, 682f, 1.3f, 0);

            // Dark frame past the side walls (wide screens), so nothing outside the room ever shows.
            foreach (float side in new[] { -1f, 1f })
            {
                var edge = Put(SpriteKit.Square, new Vector3(side < 0 ? LeftEdge - 10f : RightEdge + 10f, 1.5f, 0.5f), 300, "EdgeFrame");
                edge.transform.localScale = new Vector3(20f, 30f, 1f);
                edge.color = new Color(0.16f, 0.13f, 0.11f);
            }

            // The front door: its slab is a separate layer hinged on its right edge, over the open
            // doorway in the room picture, so it swings open (and the porch shows) when people come and go.
            var doorRoot = new GameObject("FrontDoor");
            doorRoot.transform.SetParent(_root, false);
            Door = doorRoot.AddComponent<FrontDoor>();
            var doorTex = Load("LobbyDoor");
            if (doorTex != null)
            {
                var sprite = Sprite.Create(doorTex, new Rect(0, 0, doorTex.width, doorTex.height), new Vector2(1f, 0f), 1f / MetersPerPixel, 0, SpriteMeshType.FullRect);
                sprite.name = "DoorPanel";
                var panel = new GameObject("DoorPanel");
                panel.transform.SetParent(doorRoot.transform, false);
                panel.transform.SetPositionAndRotation(OnPicture(DoorSlabRight, DoorSlabBottom, WallZ - 0.01f), Quaternion.Euler(22f, 0, 0));
                var sr = panel.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = -149;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                Door.Panel = panel.transform;
                Door.PanelRenderer = sr;
            }
            else
            {
                Door.Panel = new GameObject("DoorPanel (missing)").transform;
                Door.Panel.SetParent(doorRoot.transform, false);
            }
            Door.Inside = new Vector3(DoorX, 0, 2.7f);
            Door.Highlight = PictureBox(1975f, 158f, 2252f, 692f, 3.3f);
            Door.Outside = new Vector3(DoorX, 0, 4.6f);

            // The sideboard with the espresso machine, steam rising from the spout.
            var sideboard = Load("CoffeeSideboard");
            if (sideboard != null)
            {
                _sideboard = Prop("CoffeeSideboard", sideboard, SideboardPos, sideboard.width / SideboardWidth);
                var machineSteam = new GameObject("CoffeeSteam");
                machineSteam.transform.SetParent(_art, false);
                machineSteam.transform.position = SideboardPos + Quaternion.Euler(22f, 0, 0) * new Vector3(-0.09f, 1.05f, 0f);
                machineSteam.AddComponent<Steam>();
            }

            // Floor pillows in front of the TV.
            _pillows[0] = Prop("FloorPillowOrange", Load("FloorPillowOrange"), PillowPos[0], PillowPpm);
            _pillows[1] = Prop("FloorPillowGreen", Load("FloorPillowGreen"), PillowPos[1], PillowPpm);

            // Steam from the mug and the teapot on the coffee table.
            foreach (var (px, py) in new[] { (678f, 714f), (972f, 688f) })
            {
                var steam = new GameObject("Steam");
                steam.transform.SetParent(_art, false);
                steam.transform.position = OnPicture(px, py, 1.29f);
                steam.AddComponent<Steam>();
            }

            // The lamp's warm glow.
            var lampGlow = Put(SpriteKit.SoftCircle, OnPicture(345f, 355f, 3.1f), 0, "LampGlow");
            lampGlow.transform.localScale = Vector3.one * 0.9f;
            var lampTw = lampGlow.gameObject.AddComponent<Twinkle>();
            lampTw.Target = lampGlow;
            lampTw.BaseColor = new Color(1f, 0.82f, 0.52f, 0.2f);
            lampTw.Amount = 0.12f;

            // The retro TV: a glowing picture over the screen in the image.
            var tvFrame = new GameObject("TV");
            tvFrame.transform.SetParent(_root, false);
            tvFrame.transform.SetPositionAndRotation(new Vector3(3.26f, 0, 3.0f), Quaternion.Euler(0, 180f, 0));
            var screenPos = OnPicture(1750f, 443.5f, 3.0f);
            var screen = Put(LobbyArt.TvScreen, screenPos, -140, "Screen");
            var glow = Put(SpriteKit.SoftCircle, screenPos + new Vector3(0, 0, -0.3f), 1, "ScreenGlow");
            glow.transform.localScale = new Vector3(1.3f, 1.0f, 1f);
            Tv = tvFrame.AddComponent<TvSet>();
            Tv.Screen = screen;
            Tv.Glow = glow;
            Tv.ScreenAlpha = 0.82f;
            Tv.Front = new Vector3(3.2f, 0, 2.0f);
            Tv.ScreenWorld = screenPos;
            Tv.Highlight = PictureBox(1622f, 334f, 1924f, 542f, 3.0f);
        }

        // ---------------- Spots ----------------

        void BuildSpots()
        {
            var tvTarget = Tv.ScreenWorld;

            // Sofa: three seats on the cushions in the picture.
            const float seatZ = 2.45f;
            float seatH = OnPicture(0f, 640f, seatZ).y;
            var seats = new List<ActivitySpot>();
            foreach (float px in new[] { 565f, 800f, 1040f })
            {
                float x = X(px);
                var s = Spot("Sofa seat", SpotKind.Seat, new Vector3(x, 0, seatZ), 180f, new Vector3(x, 0, 1.95f), CharacterPose.Sit, seatH);
                s.Energy = 0.6f; s.Fun = 0.3f; s.Social = 0.5f;
                s.DurationRange = new Vector2(18f, 40f);
                s.LookTarget = tvTarget;
                s.Highlight = PictureBox(px - 118f, 470f, px + 118f, 690f, seatZ);
                seats.Add(s);
            }

            // Nap spans the middle and right seats.
            float napX = (X(800f) + X(1040f)) * 0.5f;
            NapSpot = Spot("Sofa nap", SpotKind.Nap, new Vector3(napX, 0, seatZ), 180f, new Vector3(napX, 0, 1.95f), CharacterPose.Sleep, OnPicture(0f, 650f, seatZ).y);
            NapSpot.Energy = 2f;
            NapSpot.Highlight = PictureBox(682f, 470f, 1218f, 692f, seatZ);
            NapSpot.DurationRange = new Vector2(25f, 45f);
            NapSpot.NapSeats.Add(seats[1]);
            NapSpot.NapSeats.Add(seats[2]);
            // A floor pillow under the napper's head (head at the left end), there only while someone naps.
            var headPillow = Prop("NapPillow", Load("FloorPillowOrange"), new Vector3(napX - 0.7f, NapSpot.SeatHeight - 0.12f, seatZ + 0.08f), PillowPpm * 1.1f);
            if (headPillow != null)
            {
                var show = headPillow.gameObject.AddComponent<NapPillow>();
                show.Spot = NapSpot;
                headPillow.enabled = false;
            }
            seats[1].NapParent = NapSpot;
            seats[2].NapParent = NapSpot;

            // Coffee from the espresso machine on the sideboard.
            var coffeeAt = SideboardPos + new Vector3(-0.05f, 0, -0.7f);
            var coffee = Spot("Coffee machine", SpotKind.Coffee, coffeeAt, 0f, coffeeAt, CharacterPose.Idle, 0f);
            coffee.Coffee = 2f;
            coffee.Highlight = _sideboard != null ? SpriteBox(_sideboard) : new Bounds(SideboardPos + Vector3.up * 0.6f, new Vector3(1.3f, 1.2f, 0.1f));
            coffee.DurationRange = new Vector2(3.5f, 5f);

            var window = Spot("Window", SpotKind.Window, new Vector3(1.29f, 0, 2.7f), 0f, new Vector3(1.29f, 0, 2.7f), CharacterPose.Idle, 0f);
            window.Fun = 0.6f;
            window.Highlight = PictureBox(1188f, 150f, 1400f, 446f, 3.3f);
            window.DurationRange = new Vector2(7f, 14f);

            // Watching TV cross-legged on the floor pillows.
            for (int i = 0; i < PillowPos.Length; i++)
            {
                var p = PillowPos[i];
                var pos = p + new Vector3(0f, 0f, -0.06f);
                var toTv = tvTarget - pos;
                float yaw = Mathf.Atan2(toTv.x, toTv.z) * Mathf.Rad2Deg;
                var spot = Spot("TV pillow", SpotKind.TvCushion, pos, yaw, pos + new Vector3(0f, 0f, -0.45f), CharacterPose.FloorSit, 0.11f);
                spot.Fun = 1f; spot.Energy = 0.3f; spot.Social = 0.3f;
                spot.DurationRange = new Vector2(20f, 40f);
                spot.LookTarget = tvTarget;
                spot.Highlight = _pillows[i] != null ? SpriteBox(_pillows[i]) : new Bounds(p + Vector3.up * 0.1f, new Vector3(0.7f, 0.25f, 0.1f));
            }
        }

        ActivitySpot Spot(string label, SpotKind kind, Vector3 pos, float yaw, Vector3 approach, CharacterPose pose, float seatHeight)
        {
            var go = new GameObject("Spot: " + label);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var s = go.AddComponent<ActivitySpot>();
            s.Kind = kind;
            s.Label = label;
            s.Pose = pose;
            s.SeatHeight = seatHeight;
            s.Approach = approach;
            Spots.Add(s);
            return s;
        }

        // ---------------- Lights ----------------

        /// <summary>Every light source in the room, for RoomLighting's light pools and glows.</summary>
        public readonly List<RoomLighting.LightSource> Lights = new();

        void AddLight(Vector3 pos, float radius, float strength, Color glow = default, float glowSize = 0f, bool flicker = false, RoomLighting.Kind kind = RoomLighting.Kind.Always) =>
            Lights.Add(new RoomLighting.LightSource { Position = pos, Radius = radius, Strength = strength, Glow = glow, GlowSize = glowSize, Flicker = flicker, Type = kind });

        void BuildLights()
        {
            var warm = new Color(1f, 0.76f, 0.45f, 0.32f);
            AddLight(OnPicture(345f, 355f, 3.1f), 2.3f, 1.05f, warm, 2.8f, kind: RoomLighting.Kind.Lamp);   // floor lamp
            AddLight(new Vector3(-2.6f, 0.3f, 2.0f), 1.8f, 0.55f, kind: RoomLighting.Kind.Lamp);            // its pool on the floor
            AddLight(new Vector3(-0.6f, 0.4f, 1.6f), 2.6f, 0.35f, kind: RoomLighting.Kind.Lamp);            // the lamp's spill over the sofa
            AddLight(new Vector3(0.6f, 1.0f, 0.8f), 7.5f, 0.45f, kind: RoomLighting.Kind.Lamp);             // its warm light across the whole room
            AddLight(Tv.ScreenWorld, 1.45f, 0.65f, new Color(0.7f, 0.74f, 1f, 0.16f), 1.8f); // TV
            AddLight(OnPicture(1300f, 298f, 3.3f), 1.6f, 0.9f, kind: RoomLighting.Kind.Daylight);           // window
            AddLight(new Vector3(1.4f, 0.05f, 1.9f), 1.6f, 0.45f, kind: RoomLighting.Kind.Daylight);        // window light on the floor
            AddLight(new Vector3(DoorX, 1.1f, 3.3f), 0.7f, 0.2f);                             // door
            AddLight(SideboardPos + new Vector3(0f, 1.0f, 0f), 0.75f, 0.3f);                 // coffee machine
        }
    }
}

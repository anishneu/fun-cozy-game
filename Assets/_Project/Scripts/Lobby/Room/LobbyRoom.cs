using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Builds the drawing room: invisible colliders for walking/pathfinding, plus the 2D lofi
    /// sprites (painted by LobbyArt) arranged like a paper diorama. The layout is unchanged:
    /// X runs left-right (-6..6), Z from the front (-2) to the back wall (3.3).
    /// Left: kitchen counter, bookshelf, lamp, sofa. Middle: window. Right: armchair, TV on the back wall, front door.
    /// Draw order: outside (behind the wall) &lt; floor &lt; wall &lt; wall decor &lt; furniture
    /// and characters, which are sorted by depth (Z).
    /// </summary>
    public sealed class LobbyRoom
    {
        public readonly List<ActivitySpot> Spots = new();
        public readonly List<Curtain> Curtains = new();
        public ActivitySpot NapSpot;
        public FrontDoor Door;
        public TvSet Tv;
        public Vector3 PlayerSpawn = new(0, 0, -0.8f);
        public Bounds NavBounds = new(new Vector3(0, 0, 1.5f), new Vector3(14f, 4f, 9f));
        public Vector3 WindowSill = new(1.05f, 1.05f, 3.08f);
        public Vector3 CatBowl = new(-4.55f, 0f, 2.3f);
        public readonly List<Vector3> WanderPoints = new()
        {
            new(-3f, 0, -1f), new(0f, 0, -1.3f), new(2f, 0, -0.6f), new(-2.6f, 0, 0.2f), new(1.4f, 0, 0.3f), new(-4.2f, 0, -0.5f),
        };

        Transform _root, _art;

        public static LobbyRoom Build(Transform root)
        {
            var room = new LobbyRoom { _root = root };
            room._art = new GameObject("Art").transform;
            room._art.SetParent(root, false);
            room.BuildColliders();
            room.BuildShellArt();
            room.BuildFurniture();
            return room;
        }

        /// <summary>Colliders that must NOT be in the baked NavMesh (door blocker for the player).</summary>
        public void AddPostBakeColliders()
        {
            var blocker = new GameObject("DoorBlocker (player only)");
            blocker.transform.SetParent(_root, false);
            blocker.transform.position = new Vector3(5.35f, 1.1f, 3.3f);
            blocker.AddComponent<BoxCollider>().size = new Vector3(1.2f, 2.2f, 0.3f);
        }

        public Vector3 RandomWanderPoint() => WanderPoints[Random.Range(0, WanderPoints.Count)];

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
            Block("Floor", new Vector3(0, -0.1f, 0.5f), new Vector3(12.4f, 0.2f, 5.6f));
            Block("Porch", new Vector3(5.35f, -0.1f, 4.4f), new Vector3(2f, 0.2f, 2f));
            Block("BackWallL", new Vector3(-0.7f, 1.6f, 3.4f), new Vector3(11.0f, 3.2f, 0.2f));
            Block("BackWallR", new Vector3(6.1f, 1.6f, 3.4f), new Vector3(0.4f, 3.2f, 0.2f));
            Block("WallLeft", new Vector3(-6.3f, 1.6f, 0.5f), new Vector3(0.2f, 3.2f, 5.8f));
            Block("WallRight", new Vector3(6.3f, 1.6f, 0.5f), new Vector3(0.2f, 3.2f, 5.8f));
            Block("Front", new Vector3(0, 1f, -2.3f), new Vector3(12.6f, 2f, 0.2f));
            Block("Sofa", new Vector3(-1f, 0.4f, 2.6f), new Vector3(3.3f, 0.8f, 0.95f));
            Block("CoffeeTable", new Vector3(-1f, 0.2f, 0.55f), new Vector3(1.8f, 0.4f, 0.75f));
            Block("Armchair", new Vector3(2.0f, 0.4f, 1.65f), new Vector3(1.1f, 0.8f, 0.95f), 120f);
            Block("Counter", new Vector3(-5.75f, 0.5f, 1.0f), new Vector3(0.8f, 1f, 1.6f));
            Block("Bookshelf", new Vector3(-4.1f, 0.9f, 3.05f), new Vector3(1.2f, 1.8f, 0.4f));
            Block("Lamp", new Vector3(-3.15f, 0.8f, 2.75f), new Vector3(0.3f, 1.6f, 0.3f));
            Block("PlantL", new Vector3(-5.65f, 0.4f, 2.8f), new Vector3(0.45f, 0.8f, 0.45f));
            Block("PlantR", new Vector3(2.45f, 0.4f, 3.0f), new Vector3(0.45f, 0.8f, 0.45f));
            Block("TvStand", new Vector3(3.7f, 0.3f, 2.98f), new Vector3(1.8f, 0.6f, 0.5f));
        }

        // ---------------- Art ----------------

        SpriteRenderer Put(Sprite sprite, Vector3 pos, int order = 0, bool flat = false, string name = null, Transform parent = null)
        {
            var go = new GameObject(name ?? sprite.name);
            go.transform.SetParent(parent != null ? parent : _art, false);
            go.transform.position = pos;
            if (flat) go.transform.rotation = Quaternion.Euler(90f, 0, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        void BuildShellArt()
        {
            Put(LobbyArt.Floor, new Vector3(0, 0f, 0.3f), -250, true);
            var front = Put(LobbyArt.Floor, new Vector3(0, -0.001f, -5.7f), -251, true, "FloorFront");
            front.color = new Color(0.85f, 0.8f, 0.82f);
            // Dark frame past the side walls, so nothing outside the room ever shows.
            foreach (float side in new[] { -1f, 1f })
            {
                var edge = Put(SpriteKit.Square, new Vector3(side * 16.25f, 1.5f, 0.5f), 300, name: "EdgeFrame");
                edge.transform.rotation = Quaternion.Euler(22f, 0, 0);
                edge.transform.localScale = new Vector3(20f, 30f, 1f);
                edge.color = new Color(0.1f, 0.07f, 0.12f);
            }
            var ceiling = Put(SpriteKit.SquareBottom, new Vector3(0, 3.28f, 3.34f), -101, name: "CeilingBand");
            ceiling.transform.localScale = new Vector3(13f, 2.5f, 1f);
            ceiling.color = LobbyArt.Hex(0x5A3E34);
            var beam = Put(SpriteKit.SquareBottom, new Vector3(0, 3.22f, 3.33f), -99, name: "CrownMolding");
            beam.transform.localScale = new Vector3(12.6f, 0.12f, 1f);
            beam.color = LobbyArt.Rail;
            Put(LobbyArt.Rug, new Vector3(-1f, 0.002f, 0.55f), -240, true);
            Put(LobbyArt.BackWall, new Vector3(0, 0, 3.32f), -100);

            // Window: frame, rod, swaying curtains.
            Put(LobbyArt.WindowFrame, new Vector3(1.3f, 0.95f, 3.29f), -94);
            Put(LobbyArt.CurtainRod, new Vector3(1.3f, 2.38f, 3.28f), -92);
            foreach (float x in new[] { 0.5f, 2.1f })
            {
                var c = Put(LobbyArt.Curtain, new Vector3(x, 2.36f, 3.27f), -93);
                var curtain = c.gameObject.AddComponent<Curtain>();
                curtain.Side = x < 1.3f ? -1f : 1f;
                Curtains.Add(curtain);
            }

            // Door + trim.
            var doorRoot = new GameObject("FrontDoor");
            doorRoot.transform.SetParent(_root, false);
            var panel = Put(LobbyArt.DoorPanel, new Vector3(4.8f, 0f, 3.3f), -95, name: "DoorPanel", parent: doorRoot.transform);
            Put(LobbyArt.DoorTrim, new Vector3(5.35f, 0f, 3.29f), -93, parent: doorRoot.transform);
            Door = doorRoot.AddComponent<FrontDoor>();
            Door.Panel = panel.transform;
            Door.PanelRenderer = panel;
            Door.Inside = new Vector3(5.35f, 0, 2.55f);
            Door.Outside = new Vector3(5.35f, 0, 4.6f);
            var mat = Put(SpriteKit.Square, new Vector3(5.35f, 0.003f, 2.85f), -235, true, "Doormat");
            mat.transform.localScale = new Vector3(1.0f, 0.5f, 1f);
            mat.color = LobbyArt.Hex(0xC97A6E);

            // Wall clock (real time).
            var clockFace = Put(LobbyArt.ClockFace, new Vector3(-5.1f, 2.0f, 3.3f), -98, name: "Clock");
            var clock = clockFace.gameObject.AddComponent<WallClock>();
            clock.Hour = Hand(clockFace.transform, 0.14f, 0.035f);
            clock.Minute = Hand(clockFace.transform, 0.22f, 0.025f);

            // String lights above the sofa.
            var wire = Put(LobbyArt.LightWire, new Vector3(-1.1f, 2.86f, 3.3f), -97, name: "Wire");
            var bulbColors = new[] { new Color(1f, 0.6f, 0.55f), new Color(1f, 0.86f, 0.5f), new Color(0.6f, 0.85f, 1f), new Color(0.75f, 1f, 0.7f) };
            for (int i = 0; i < 13; i++)
            {
                float x = -3.2f + 0.1f + i * 0.33f;
                float y = 2.86f - 0.04f - Mathf.Sin((x + 3.3f) / 4.4f * Mathf.PI) * 0.3f;
                var col = bulbColors[i % bulbColors.Length];
                var glow = Put(SpriteKit.SoftCircle, new Vector3(x, y - 0.03f, 3.29f), -96, name: "BulbGlow");
                glow.transform.localScale = Vector3.one * 0.32f;
                var tw = glow.gameObject.AddComponent<Twinkle>();
                tw.Target = glow;
                tw.BaseColor = new Color(col.r, col.g, col.b, 0.55f);
                var bulb = Put(SpriteKit.InkCircle, new Vector3(x, y - 0.03f, 3.28f), -95, name: "Bulb");
                bulb.transform.localScale = Vector3.one * 0.07f;
                bulb.color = col;
            }
        }

        static Transform Hand(Transform clock, float length, float width)
        {
            var pivot = new GameObject("Hand").transform;
            pivot.SetParent(clock, false);
            var go = new GameObject("Bar");
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = new Vector3(0, length / 2f, -0.001f);
            go.transform.localScale = new Vector3(width, length, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteKit.Square;
            sr.color = Painter.Ink;
            sr.sortingOrder = -97;
            return pivot;
        }

        void BuildFurniture()
        {
            var tvTarget = new Vector3(3.6f, 1.1f, 2.95f);

            Put(LobbyArt.SofaSprite, new Vector3(-1f, 0, 2.62f));
            var seats = new List<ActivitySpot>();
            foreach (float x in new[] { -2.07f, -1f, 0.07f })
            {
                var s = Spot("Sofa seat", SpotKind.Seat, new Vector3(x, 0, 2.35f), 180f, new Vector3(x, 0, 1.5f), CharacterPose.Sit, 0.66f);
                s.Energy = 0.6f; s.Fun = 0.3f; s.Social = 0.5f;
                s.DurationRange = new Vector2(18f, 40f);
                s.LookTarget = tvTarget;
                seats.Add(s);
            }

            // Nap spans the middle and right seats: feet at the right end, head toward the left.
            NapSpot = Spot("Sofa nap", SpotKind.Nap, new Vector3(0.38f, 0, 2.36f), 180f, new Vector3(-0.5f, 0, 1.5f), CharacterPose.Sleep, 0.58f);
            NapSpot.Energy = 2f;
            NapSpot.DurationRange = new Vector2(25f, 45f);
            NapSpot.NapSeats.Add(seats[1]);
            NapSpot.NapSeats.Add(seats[2]);
            seats[1].NapParent = NapSpot;
            seats[2].NapParent = NapSpot;

            Put(LobbyArt.CoffeeTableSprite, new Vector3(-1f, 0, 0.55f));
            var mugSteam = new GameObject("MugSteam");
            mugSteam.transform.SetParent(_art, false);
            mugSteam.transform.position = new Vector3(-1.59f, 0.78f, 0.5f);
            mugSteam.AddComponent<Steam>();

            Put(LobbyArt.ArmchairSprite, new Vector3(2.0f, 0, 1.68f));
            var chair = new GameObject("ArmchairFrame").transform;
            chair.SetParent(_root, false);
            chair.SetPositionAndRotation(new Vector3(2.0f, 0, 1.6f), Quaternion.Euler(0, 120f, 0));
            var chairSpot = Spot("Armchair", SpotKind.Seat, new Vector3(2.0f, 0, 1.55f), 120f,
                chair.TransformPoint(new Vector3(0, 0, 0.95f)), CharacterPose.Sit, 0.64f);
            chairSpot.Energy = 0.6f; chairSpot.Fun = 0.35f; chairSpot.Social = 0.2f;
            chairSpot.DurationRange = new Vector2(18f, 35f);
            chairSpot.LookTarget = tvTarget;

            Put(LobbyArt.CounterSprite, new Vector3(-5.7f, 0, 1.05f));
            var steam = new GameObject("CoffeeSteam");
            steam.transform.SetParent(_art, false);
            steam.transform.position = new Vector3(-5.72f, 1.2f, 1.0f);
            steam.AddComponent<Steam>();
            var coffee = Spot("Coffee machine", SpotKind.Coffee, new Vector3(-4.95f, 0, 1.0f), -90f, new Vector3(-4.95f, 0, 1.0f), CharacterPose.Idle, 0f);
            coffee.Coffee = 2f;
            coffee.DurationRange = new Vector2(3.5f, 5f);

            var window = Spot("Window", SpotKind.Window, new Vector3(1.3f, 0, 2.75f), 0f, new Vector3(1.3f, 0, 2.75f), CharacterPose.Idle, 0f);
            window.Fun = 0.6f;
            window.DurationRange = new Vector2(7f, 14f);

            Put(LobbyArt.BookshelfSprite, new Vector3(-4.1f, 0, 3.05f));
            Put(LobbyArt.FloorLampSprite, new Vector3(-3.15f, 0, 2.75f));
            var lampGlow = Put(SpriteKit.SoftCircle, new Vector3(-3.15f, 1.62f, 2.74f), 0, name: "LampGlow");
            lampGlow.transform.localScale = Vector3.one * 2.4f;
            var lampTw = lampGlow.gameObject.AddComponent<Twinkle>();
            lampTw.Target = lampGlow;
            lampTw.BaseColor = new Color(1f, 0.8f, 0.5f, 0.38f);
            lampTw.Amount = 0.12f;

            int pv = 0;
            foreach (var p in new[] { new Vector3(-5.65f, 0, 2.8f), new Vector3(2.45f, 0, 3.02f) })
            {
                var plant = Put(LobbyArt.PlantSprite(pv++), p);
                plant.gameObject.AddComponent<Sway>();
            }

            Put(LobbyArt.CatBowl, CatBowl + new Vector3(0, 0, 0.05f));

            // Retro TV (front-facing art; the TV frame transform keeps the old angled interaction points).
            var tvFrame = new GameObject("TV");
            tvFrame.transform.SetParent(_root, false);
            tvFrame.transform.SetPositionAndRotation(new Vector3(3.7f, 0, 2.95f), Quaternion.Euler(0, 180f, 0));
            var tvArt = Put(LobbyArt.TvSprite, new Vector3(3.7f, 0, 2.98f), name: "TvArt");
            var screen = Put(LobbyArt.TvScreen, new Vector3(3.7f - 0.1f, 1.08f, 2.99f), name: "Screen");
            screen.sortingOrder = -1;
            var glow = Put(SpriteKit.SoftCircle, new Vector3(3.6f, 1.08f, 2.7f), 1, name: "ScreenGlow");
            glow.transform.localScale = new Vector3(2.4f, 1.8f, 1f);
            Tv = tvFrame.AddComponent<TvSet>();
            Tv.Screen = screen;
            Tv.Glow = glow;
            Tv.Front = tvFrame.transform.TransformPoint(new Vector3(0, 0, 1.3f));
            Tv.ScreenWorld = new Vector3(3.6f, 1.08f, 2.95f);

            foreach (var local in new[] { new Vector3(-0.45f, 0, 1.75f), new Vector3(0.55f, 0, 1.6f) })
            {
                var pos = tvFrame.transform.TransformPoint(local);
                pos.y = 0;
                var toTv = Tv.ScreenWorld - pos;
                float yaw = Mathf.Atan2(toTv.x, toTv.z) * Mathf.Rad2Deg;
                Put(LobbyArt.FloorCushion, pos + new Vector3(0, 0, 0.06f));
                var cushion = Spot("TV cushion", SpotKind.TvCushion, pos, yaw, pos, CharacterPose.Sit, 0.3f);
                cushion.Fun = 1f; cushion.Energy = 0.2f; cushion.Social = 0.3f;
                cushion.DurationRange = new Vector2(20f, 40f);
                cushion.LookTarget = Tv.ScreenWorld;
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
    }
}

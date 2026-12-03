using System.Collections.Generic;
using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The lobby HUD pieces around the room. The status capsule at the top: the weather and time
    /// of day (just information), and who's over (their faces and the count; click it for a list
    /// of who's in the room and what they're up to). And the interact bubble: when you're next to
    /// something you can use, a little speech bubble pops up over it saying what you can do
    /// ("Make coffee", "Talk to Kai"); E does it.
    /// </summary>
    public sealed partial class LobbyUi
    {
        // ---- status capsule ----
        Image _weatherBadge;
        RectTransform _faces, _friendsButton, _friendsDrop;
        GameObject _dropCatcher;
        string _facesKey, _dropKey;
        readonly List<(NpcFriendBrain friend, Text doing)> _dropRows = new();

        // ---- interact bubble ----
        RectTransform _bubbleLayer, _bubble, _bubbleTail;
        CanvasGroup _bubbleGroup;
        Text _bubbleText;
        object _bubbleTarget;
        string _bubbleShown;
        float _bubbleSince;

        void BuildStatus()
        {
            var cap = UiKit.Panel(_canvas.transform, "Status", UiKit.PanelColor, false, 32);
            cap.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(520, 64), new Vector2(0.5f, 1f), new Vector2(0, -30));
            var edge = UiKit.Picture(cap.transform, SpriteKit.RoundedOutline(32, 2), new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, 0.55f), "Edge");
            edge.type = Image.Type.Sliced;
            edge.preserveAspect = false;
            edge.raycastTarget = false;
            edge.rectTransform.Stretch();
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var row = cap.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(9, 8, 7, 7);
            row.spacing = 12;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childControlWidth = true;
            row.childControlHeight = true;
            var fit = cap.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            // weather (not clickable): a colored badge with the icon, then the words
            _weatherBadge = UiKit.Picture(cap.transform, SpriteKit.Circle, UiKit.GoldColor, "WeatherBadge");
            _weatherBadge.Size(46, 46);
            _weatherIcon = UiKit.Icon(_weatherBadge.transform, IconKind.Sun, 28, UiKit.DarkText);
            _weatherIcon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(28, 28));
            _weatherText = UiKit.Label(cap.transform, "Sunny", 23, TextAnchor.MiddleLeft, UiKit.TextColor);
            _weatherText.fontStyle = FontStyle.Bold;
            _weatherText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var divider = UiKit.Picture(cap.transform, SpriteKit.Rounded(2), new Color(1f, 0.95f, 0.9f, 0.25f), "Divider");
            divider.type = Image.Type.Sliced;
            divider.preserveAspect = false;
            divider.Size(3, 34);

            // who's over (a button): their faces overlapping, the count, and a little arrow
            var friends = UiKit.Panel(cap.transform, "Friends", new Color(1f, 1f, 1f, 0.07f), true, 24, false);
            _friendsButton = friends.rectTransform;
            var fr = friends.gameObject.AddComponent<HorizontalLayoutGroup>();
            fr.padding = new RectOffset(8, 14, 4, 4);
            fr.spacing = 10;
            fr.childAlignment = TextAnchor.MiddleLeft;
            fr.childForceExpandWidth = false;
            fr.childForceExpandHeight = false;
            fr.childControlWidth = true;
            fr.childControlHeight = true;
            _faces = UiKit.Rect("Faces", friends.transform);
            _faces.Size(40, 40);
            _friendsText = UiKit.Label(friends.transform, "", 23, TextAnchor.MiddleLeft, UiKit.TextColor);
            _friendsText.fontStyle = FontStyle.Bold;
            _friendsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var arrow = UiKit.Rect("Arrow", friends.transform);
            arrow.Size(16, 16);
            for (int i = 0; i < 2; i++)
            {
                var bar = UiKit.Picture(arrow, SpriteKit.Rounded(2), UiKit.MutedText, "Bar");
                bar.type = Image.Type.Sliced;
                bar.preserveAspect = false;
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(10, 3), offset: new Vector2(i == 0 ? -3f : 3f, -1f));
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? -45f : 45f);
            }
            var btn = friends.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(2.2f, 2.2f, 2.2f);
            colors.pressedColor = new Color(1.6f, 1.6f, 1.6f);
            colors.colorMultiplier = 2.5f;
            btn.colors = colors;
            btn.onClick.AddListener(() => { Audio.Play(Sfx.UiClick); ToggleWhoIsHere(); });
            friends.gameObject.AddComponent<UiHover>().HoverScale = 1.04f;
        }

        void UpdateStatus()
        {
            if (_dir.Weather != null)
            {
                var w = _dir.Weather.Current;
                // A clear sky reads as "Sunny" by day, "Sunset" at dusk and "Clear night" after dark.
                float ev = _dir.Weather.Evening;
                bool dark = ev > 0.8f, dusk = ev > 0.5f && !dark;
                bool night = w == Weather.Sunny && dark;
                _weatherText.text = w == Weather.Sunny ? (night ? "Clear night" : dusk ? "Sunset" : "Sunny")
                    : dark ? w + " night" : dusk ? w + " evening" : w.ToString();
                var kind = w == Weather.Rainy ? IconKind.RainCloud : w == Weather.Snowy ? IconKind.Snow
                    : w is Weather.Windy or Weather.Cloudy ? IconKind.Cloud : night ? IconKind.Moon : IconKind.Sun;
                _weatherIcon.sprite = SpriteKit.Icon(kind);
                Color badge, ink;
                switch (w)
                {
                    case Weather.Sunny when night: badge = new Color(0.27f, 0.31f, 0.56f); ink = UiKit.GoldColor; break;
                    case Weather.Sunny when dusk: badge = new Color(0.98f, 0.56f, 0.36f); ink = Color.white; break;
                    case Weather.Sunny: badge = UiKit.GoldColor; ink = new Color(0.5f, 0.28f, 0.06f); break;
                    case Weather.Rainy: badge = new Color(0.36f, 0.56f, 0.86f); ink = Color.white; break;
                    case Weather.Snowy: badge = new Color(0.8f, 0.88f, 0.96f); ink = new Color(0.22f, 0.36f, 0.52f); break;
                    default: badge = new Color(0.56f, 0.64f, 0.68f); ink = Color.white; break;
                }
                if (dark && w != Weather.Sunny) badge = Color.Lerp(badge, new Color(0.18f, 0.2f, 0.36f), 0.45f);
                _weatherBadge.color = badge;
                _weatherIcon.color = ink;
            }

            var here = Here();
            int count = here.Count;
            _friendsText.text = count == 0 ? "Nobody's over" : count == 1 ? "1 friend over" : $"{count} friends over";
            string key = string.Join(",", here.Select(f => f.Occupant.Id));
            if (key != _facesKey) BuildFaces(here, key);

            // the list: closes when a window opens, follows who comes and goes, and what they're doing
            if (_friendsDrop != null)
            {
                if (MenuOpen) CloseWhoIsHere();
                else
                {
                    if (key != _dropKey) OpenWhoIsHere();
                    foreach (var (f, doing) in _dropRows) if (f != null && doing != null) doing.text = Doing(f);
                    var p = _friendsDrop.position;
                    _friendsDrop.position = new Vector3(_friendsButton.position.x, p.y, p.z);
                }
            }
        }

        List<NpcFriendBrain> Here() => _dir.Friends.Where(f => !f.IsLeaving && f.Occupant != null).ToList();

        /// <summary>Up to three faces of the friends who are over, overlapping (a "+n" for the rest).</summary>
        void BuildFaces(List<NpcFriendBrain> here, string key)
        {
            _facesKey = key;
            for (int i = _faces.childCount - 1; i >= 0; i--) Destroy(_faces.GetChild(i).gameObject);
            const float size = 40f, step = 26f;
            int shown = Mathf.Min(3, here.Count);
            bool more = here.Count > 3;
            if (shown == 0)
            {
                var empty = UiKit.Picture(_faces, SpriteKit.Circle, new Color(1f, 1f, 1f, 0.12f), "Empty");
                empty.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(size, size), new Vector2(0f, 0.5f));
                var icon = UiKit.Icon(empty.transform, IconKind.Person, 22, UiKit.MutedText);
                icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(22, 22));
                _faces.Size(size, size);
                return;
            }
            for (int i = 0; i < shown; i++)
            {
                var f = here[i];
                var face = CharacterPortrait.Create(_faces, f.Occupant.Friend != null ? f.Occupant.Friend.appearance : null, size, UiKit.PanelLight);
                face.Place(new Vector2(0f, 0.5f), new Vector2(size, size), new Vector2(0f, 0.5f), new Vector2(i * step, 0));
                HudKit.RingOver(face, UiKit.PanelColor);
            }
            float w = size + (shown - 1) * step;
            if (more)
            {
                var plus = UiKit.Picture(_faces, SpriteKit.Circle, UiKit.AccentColor, "More");
                plus.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(size, size), new Vector2(0f, 0.5f), new Vector2(shown * step, 0));
                var t = UiKit.Label(plus.transform, "+" + (here.Count - 3), 17, TextAnchor.MiddleCenter, UiKit.DarkText);
                t.fontStyle = FontStyle.Bold;
                t.rectTransform.Stretch();
                w += step;
            }
            _faces.Size(w, size);
        }

        // ---------------- who's here (the list under the capsule) ----------------

        void ToggleWhoIsHere()
        {
            if (_friendsDrop != null) CloseWhoIsHere();
            else OpenWhoIsHere();
        }

        /// <summary>Open (or rebuild) the list of who's in the room, under the friends part of the capsule.</summary>
        public void OpenWhoIsHere()
        {
            bool reopen = _friendsDrop != null;
            CloseWhoIsHere();
            var here = Here();
            _dropKey = string.Join(",", here.Select(f => f.Occupant.Id));

            // clicking anywhere else closes it
            var catcher = UiKit.Rect("CloseWhoIsHere", _canvas.transform);
            catcher.Stretch();
            catcher.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            catcher.gameObject.AddComponent<Button>().onClick.AddListener(CloseWhoIsHere);
            _dropCatcher = catcher.gameObject;

            var drop = UiKit.Panel(_canvas.transform, "WhoIsHere", UiKit.PanelColor, true, 22);
            _friendsDrop = drop.rectTransform;
            _friendsDrop.Place(new Vector2(0.5f, 1f), new Vector2(400, 100), new Vector2(0.5f, 1f), new Vector2(0, -104));
            var edge = UiKit.Picture(drop.transform, SpriteKit.RoundedOutline(22, 2), new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, 0.45f), "Edge");
            edge.type = Image.Type.Sliced;
            edge.preserveAspect = false;
            edge.raycastTarget = false;
            edge.rectTransform.Stretch();
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var col = drop.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(20, 20, 16, 18);
            col.spacing = 8;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;
            col.childControlWidth = true;
            col.childControlHeight = true;
            var fit = drop.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = UiKit.HStack(drop.transform, "Head", 8, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.Size(height: 30);
            UiKit.Icon(head.transform, IconKind.Home, 22, UiKit.AccentColor);
            var title = UiKit.Label(head.transform, "In the room", 21, TextAnchor.MiddleLeft, UiKit.TextColor);
            title.fontStyle = FontStyle.Bold;

            _dropRows.Clear();
            if (here.Count == 0)
                UiKit.Label(drop.transform, "Nobody's over yet. Call a friend from the front door!", 18, TextAnchor.MiddleLeft, UiKit.MutedText).Size(height: 48);
            foreach (var f in here)
            {
                var row = UiKit.HStack(drop.transform, "Friend", 12, 0, TextAnchor.MiddleLeft);
                row.childForceExpandWidth = false;
                row.Size(height: 52);
                var face = CharacterPortrait.Create(row.transform, f.Occupant.Friend != null ? f.Occupant.Friend.appearance : null, 46, UiKit.PanelLight);
                face.Size(46, 46);
                HudKit.RingOver(face, UiKit.AccentColor);
                var names = UiKit.VStack(row.transform, "Names", 0, 0, TextAnchor.MiddleLeft);
                names.Size(width: 280, height: 48);
                var n = UiKit.Label(names.transform, f.Occupant.DisplayName, 21, TextAnchor.MiddleLeft, UiKit.TextColor);
                n.fontStyle = FontStyle.Bold;
                n.Size(height: 26);
                var doing = UiKit.Label(names.transform, Doing(f), 17, TextAnchor.MiddleLeft, UiKit.MutedText);
                doing.Size(height: 22);
                _dropRows.Add((f, doing));
            }
            if (!reopen)
            {
                drop.gameObject.AddComponent<CanvasGroup>();
                drop.gameObject.AddComponent<UiPopIn>().Duration = 0.16f;
            }
        }

        public void CloseWhoIsHere()
        {
            if (_dropCatcher != null) Destroy(_dropCatcher);
            if (_friendsDrop != null) Destroy(_friendsDrop.gameObject);
            _dropCatcher = null;
            _friendsDrop = null;
            _dropRows.Clear();
        }

        static string Doing(NpcFriendBrain f)
        {
            if (f.IsArriving) return "Just got here";
            var s = f.Occupant.Spot;
            if (s == null) return "Hanging out";
            return s.Kind switch
            {
                SpotKind.Seat => "On the sofa",
                SpotKind.Nap => "Napping",
                SpotKind.Coffee => "Making coffee",
                SpotKind.Window => "Looking outside",
                SpotKind.TvCushion => "Watching TV",
                _ => "Hanging out",
            };
        }

        // ---------------- interact bubble ----------------

        // plain black and white: a near-solid black pill, crisp white text, a small pointer
        static readonly Color BubbleInk = new(0.04f, 0.04f, 0.05f, 0.9f);
        const float BubbleTailH = 10f;
        static Sprite _bubblePointer;
        /// <summary>A small, even, downward triangle that fills its top row completely (so it joins the pill without a seam).</summary>
        static Sprite BubblePointer
        {
            get
            {
                if (_bubblePointer != null) return _bubblePointer;
                var p = new Painter(20, 12);
                p.Polygon(Color.white, new Vector2(-2, 14), new Vector2(22, 14), new Vector2(10, 0));
                return _bubblePointer = p.ToSprite(new Vector2(0.5f, 1f), 100f);
            }
        }

        void BuildBubble()
        {
            _bubbleLayer = UiKit.Rect("Interact", _canvas.transform);
            _bubbleLayer.Stretch();
            _bubbleLayer.SetSiblingIndex(1);   // just over the player card, under everything else

            var bg = UiKit.Picture(_bubbleLayer, SpriteKit.Rounded(20), BubbleInk, "Bubble");
            bg.type = Image.Type.Sliced;
            bg.preserveAspect = false;
            bg.raycastTarget = false;
            _bubble = bg.rectTransform;
            _bubble.pivot = new Vector2(0.5f, 0f);
            _bubbleGroup = bg.gameObject.AddComponent<CanvasGroup>();
            _bubbleGroup.blocksRaycasts = false;
            var row = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(20, 20, 8, 9);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = bg.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _bubbleText = UiKit.Label(_bubble, "", 20, TextAnchor.MiddleCenter, Color.white);
            _bubbleText.fontStyle = FontStyle.Bold;
            _bubbleText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // the pointer tucks 1px up into the pill, so there's no seam between them
            var tail = UiKit.Picture(_bubble, BubblePointer, BubbleInk, "Pointer");
            tail.preserveAspect = false;
            tail.raycastTarget = false;
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _bubbleTail = tail.rectTransform;
            _bubbleTail.anchorMin = _bubbleTail.anchorMax = new Vector2(0.5f, 0f);
            _bubbleTail.pivot = new Vector2(0.5f, 1f);
            _bubbleTail.sizeDelta = new Vector2(20, BubbleTailH + 1f);
            _bubbleTail.anchoredPosition = new Vector2(0f, 1f);
            _bubbleLayer.gameObject.SetActive(false);
        }

        void HideBubble()
        {
            _bubbleLayer.gameObject.SetActive(false);
            _bubbleTarget = null;
        }

        /// <summary>
        /// Pop the bubble up over <paramref name="target"/> (something in the room, a friend, the
        /// cat, or you) saying <paramref name="text"/>. False if there's nothing to point it at.
        /// </summary>
        bool ShowBubble(object target, string text)
        {
            var cam = Camera.main;
            if (cam == null || string.IsNullOrEmpty(text)) { HideBubble(); return false; }
            Bounds b;
            bool tagged;   // people have a name tag over their head: the bubble goes above it
            if (target is RoomOccupant o && o.Visual != null && o.Visual.FrameRenderer != null) { b = o.Visual.FrameRenderer.bounds; tagged = true; }
            else if (target is IHighlight h) { b = h.HighlightBounds; tagged = h.IsCreature && target is not LobbyCat; }
            else { HideBubble(); return false; }

            if (!ReferenceEquals(target, _bubbleTarget) || text != _bubbleShown)
            {
                _bubbleTarget = target;
                _bubbleShown = text;
                _bubbleSince = Time.unscaledTime;
                _bubbleText.text = text;
            }
            _bubbleLayer.gameObject.SetActive(true);

            // where the thing is on screen (from the camera's viewport, so any resolution works)
            var layer = _bubbleLayer.rect;
            var thing = ScreenBox(cam, b, layer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
            var size = _bubble.rect.size;
            const float topBar = 110f, margin = 16f, tailRoom = 22f;
            float tipX = thing.center.x;
            var at = new Vector2(tipX, thing.yMax + (tagged ? 42f : 8f) + BubbleTailH);   // the pill's bottom-middle
            at.y = Mathf.Min(at.y, layer.yMax - topBar - size.y);

            // don't sit on your own head: slide sideways off you (the pointer still points at the thing)
            if (!ReferenceEquals(target, _dir.Player) && _dir.Player != null && _dir.Player.Visual != null && _dir.Player.Visual.FrameRenderer != null)
            {
                // the sprite frame has empty margins: take your body as a narrow column over your feet
                var frame = ScreenBox(cam, _dir.Player.Visual.FrameRenderer.bounds, layer);
                var feet = cam.WorldToViewportPoint(_dir.Player.transform.position);
                float bodyX = (feet.x - 0.5f) * layer.width, half = frame.width * 0.32f;   // the drawn body is about the middle 2/3 of the frame
                var you = Rect.MinMaxRect(bodyX - half, frame.yMin, bodyX + half, frame.yMax);
                var box = new Rect(at.x - size.x * 0.5f, at.y - BubbleTailH, size.x, size.y + BubbleTailH);
                if (box.Overlaps(you))
                {
                    float shift = tipX <= bodyX ? you.xMin - 10f - box.xMax : you.xMax + 10f - box.xMin;
                    float most = size.x * 0.5f - tailRoom;
                    at.x += Mathf.Clamp(shift, -most, most);
                    // still on you (a long label, or the thing right at your feet): go up over your head
                    box.x = at.x - size.x * 0.5f;
                    if (box.Overlaps(you)) at.y = Mathf.Min(you.yMax + 10f + BubbleTailH, layer.yMax - topBar - size.y);
                }
            }
            at.x = Mathf.Clamp(at.x, layer.xMin + margin + size.x * 0.5f, layer.xMax - margin - size.x * 0.5f);

            // fades and rises in a touch when it appears or changes; no bobbing (keeps the text crisp)
            float k = Mathf.Clamp01((Time.unscaledTime - _bubbleSince) / 0.16f);
            _bubbleGroup.alpha = k;
            // placed by fractions of the screen, so it stays put if the screen size changes
            at = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y - 6f * (1f - k)));
            _bubble.anchorMin = _bubble.anchorMax = new Vector2(at.x / layer.width + 0.5f, at.y / layer.height + 0.5f);
            _bubble.anchoredPosition = Vector2.zero;
            _bubble.localScale = Vector3.one;
            float tailX = Mathf.Clamp(tipX - at.x, -(size.x * 0.5f - tailRoom), size.x * 0.5f - tailRoom);
            _bubbleTail.anchoredPosition = new Vector2(Mathf.Round(tailX), 1f);
            return true;
        }

        /// <summary>A world box's outline on screen, in the HUD layer's units (origin at the center).</summary>
        static Rect ScreenBox(Camera cam, Bounds b, Rect layer)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var v = cam.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                float x = (v.x - 0.5f) * layer.width, y = (v.y - 0.5f) * layer.height;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
    }
}

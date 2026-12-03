using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The player's profile picture: the photo they uploaded and cropped (saved as a PNG in the save
    /// folder) or, without one, their character's head. Round, like every avatar in the game.
    /// </summary>
    public static class AvatarView
    {
        static readonly Dictionary<string, Texture2D> Cache = new();

        public static string FolderPath => Application.persistentDataPath;

        public static Texture2D Load(PlayerProfile p)
        {
            if (p == null || string.IsNullOrEmpty(p.avatar)) return null;
            var path = Path.Combine(FolderPath, p.avatar);
            if (Cache.TryGetValue(path, out var t) && t != null) return t;
            if (!File.Exists(path)) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (!t.LoadImage(File.ReadAllBytes(path))) return null;
            Cache[path] = t;
            return t;
        }

        /// <summary>A round avatar of the player, <paramref name="size"/> UI units across.</summary>
        public static RectTransform Create(Transform parent, PlayerProfile p, float size, Color background)
        {
            var tex = Load(p);
            if (tex == null) return CharacterPortrait.Create(parent, p?.appearance, size, background);
            // the photo cut round with a soft edge (no stencil mask: that left a jagged white rim)
            var img = new GameObject("Portrait", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(parent, false);
            img.texture = Round(tex);
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img.rectTransform;
        }

        static readonly Dictionary<Texture2D, Texture2D> RoundCache = new();

        /// <summary>
        /// A copy of the photo with everything outside a circle made clear, the edge anti-aliased.
        /// The circle is a little inside the square so the portrait ring covers its edge.
        /// </summary>
        static Texture2D Round(Texture2D src)
        {
            if (RoundCache.TryGetValue(src, out var done) && done != null) return done;
            Color32[] px;
            try { px = src.GetPixels32(); }
            catch (UnityException) { return src; }   // not readable: show it square rather than not at all
            int w = src.width, h = src.height;
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f, r = Mathf.Min(w, h) * 0.5f * 0.92f;
            float feather = Mathf.Max(1.2f, Mathf.Min(w, h) / 220f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01((r - d) / feather + 0.5f);
                    int i = y * w + x;
                    px[i].a = (byte)(px[i].a * a);
                }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = src.name + "_round" };
            t.SetPixels32(px);
            t.Apply();
            RoundCache[src] = t;
            return t;
        }

        /// <summary>Save a cropped picture as the player's avatar (replacing the old one).</summary>
        public static void Save(PlayerProfile p, Texture2D cropped)
        {
            var name = "avatar_" + DateTime.Now.Ticks + ".png";
            File.WriteAllBytes(Path.Combine(FolderPath, name), cropped.EncodeToPNG());
            Clear(p, false);
            p.avatar = name;
            Cache[Path.Combine(FolderPath, name)] = cropped;
        }

        /// <summary>Back to the character's head (deletes the uploaded picture).</summary>
        public static void Clear(PlayerProfile p, bool resetField = true)
        {
            if (p == null || string.IsNullOrEmpty(p.avatar)) return;
            var path = Path.Combine(FolderPath, p.avatar);
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { }
            Cache.Remove(path);
            if (resetField) p.avatar = "";
        }
    }

    /// <summary>Picks a picture file from the computer: the editor's file dialog, or Windows' own.</summary>
    public static class FilePicker
    {
        /// <summary>The chosen file's path, or null if cancelled (or there's no dialog on this platform).</summary>
        public static string PickImage()
        {
#if UNITY_EDITOR
            var path = UnityEditor.EditorUtility.OpenFilePanelWithFilters("Choose a picture", "", new[] { "Pictures", "png,jpg,jpeg" });
            return string.IsNullOrEmpty(path) ? null : path;
#elif UNITY_STANDALONE_WIN
            return Win32.Open("Choose a picture", "Pictures (*.png, *.jpg)\0*.png;*.jpg;*.jpeg\0\0");
#else
            return null;
#endif
        }

        public static bool Available
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                return true;
#else
                return false;
#endif
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static class Win32
        {
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            sealed class OpenFileName
            {
                public int lStructSize = Marshal.SizeOf(typeof(OpenFileName));
                public IntPtr hwndOwner = IntPtr.Zero;
                public IntPtr hInstance = IntPtr.Zero;
                public string lpstrFilter;
                public string lpstrCustomFilter;
                public int nMaxCustFilter;
                public int nFilterIndex;
                public string lpstrFile;
                public int nMaxFile;
                public string lpstrFileTitle;
                public int nMaxFileTitle;
                public string lpstrInitialDir;
                public string lpstrTitle;
                public int Flags;
                public short nFileOffset;
                public short nFileExtension;
                public string lpstrDefExt;
                public IntPtr lCustData = IntPtr.Zero;
                public IntPtr lpfnHook = IntPtr.Zero;
                public string lpTemplateName;
                public IntPtr pvReserved = IntPtr.Zero;
                public int dwReserved;
                public int FlagsEx;
            }

            [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

            public static string Open(string title, string filter)
            {
                var ofn = new OpenFileName
                {
                    lpstrFilter = filter,
                    lpstrFile = new string('\0', 1024),
                    lpstrFileTitle = new string('\0', 256),
                    lpstrTitle = title,
                    Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008,   // explorer, file + path must exist, keep the folder
                };
                ofn.nMaxFile = ofn.lpstrFile.Length;
                ofn.nMaxFileTitle = ofn.lpstrFileTitle.Length;
                return GetOpenFileName(ofn) ? ofn.lpstrFile.TrimEnd('\0') : null;
            }
        }
#endif
    }

    /// <summary>
    /// Fit a picture into the round profile frame, like LinkedIn's photo editor: drag it to move,
    /// zoom with the slider or the mouse wheel, turn it a quarter at a time. The part outside the
    /// circle shows dimmed; two small previews show how it'll look. Save renders the crop.
    /// </summary>
    public sealed class AvatarCropper : MonoBehaviour, IDragHandler, IScrollHandler
    {
        const float D = 380f;   // the circle, in UI units

        Texture2D _src;
        RawImage _dim, _bright;
        readonly List<RawImage> _previews = new();
        UnityEngine.UI.Slider _zoom;
        Vector2 _offset;
        float _minScale, _scale;
        int _rot;
        Canvas _canvas;

        public static AvatarCropper Build(RectTransform panel, Texture2D src, Action<Texture2D> onSave, Action onCancel)
        {
            var head = UiKit.HStack(panel, "Title", 12, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(700, 56), new Vector2(0f, 1f), new Vector2(46, -30));
            UiKit.Icon(head.transform, IconKind.Person, 34, UiKit.AccentColor);
            UiKit.Title(head.transform, "Edit photo", 38);
            UiKit.Label(panel, "Drag to move it, zoom with the slider or the mouse wheel.", 19, TextAnchor.MiddleLeft, UiKit.MutedText)
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(700, 28), new Vector2(0f, 1f), new Vector2(50, -86));

            // the editing area: the picture (dimmed), the circle (bright), a ring
            var view = UiKit.Picture(panel, SpriteKit.Rounded(18), new Color(0.02f, 0.05f, 0.06f, 0.9f), "Viewport");
            view.type = Image.Type.Sliced;
            view.preserveAspect = false;
            view.raycastTarget = true;
            view.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(460, 460), new Vector2(0f, 0.5f), new Vector2(50, -30));
            view.gameObject.AddComponent<RectMask2D>();
            var c = view.gameObject.AddComponent<AvatarCropper>();
            c._src = src;
            c._canvas = panel.GetComponentInParent<Canvas>();
            c._dim = Raw(view.transform, src, new Color(0.32f, 0.33f, 0.36f, 1f));   // outside the circle: dimmed
            var circle = UiKit.Picture(view.transform, SpriteKit.Circle, Color.white, "Circle");
            circle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(D, D));
            circle.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            c._bright = Raw(circle.transform, src, Color.white);
            var ring = UiKit.Picture(view.transform, HudKit.ThinRing, UiKit.AccentColor, "Ring");
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(D + 8, D + 8));

            // the controls and previews
            var side = UiKit.VStack(panel, "Side", 14, 0, TextAnchor.UpperLeft);
            side.childForceExpandWidth = false;
            side.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), new Vector2(400, 460), new Vector2(1f, 0.5f), new Vector2(-50, -30));
            UiKit.Label(side.transform, "Zoom", 20, TextAnchor.MiddleLeft, UiKit.TextColor).Size(height: 26);
            c._zoom = UiKit.MakeSlider(side.transform, 0f, _ => c.Apply(), 380f);
            var row = UiKit.HStack(side.transform, "Turn", 12, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 52);
            UiKit.Button(row.transform, "Turn", () => { c._rot = (c._rot + 1) % 4; c.Fit(); }, 19, UiKit.ButtonColor, IconKind.Play).Size(140, 48);
            UiKit.Button(row.transform, "Reset", () => { c._rot = 0; c._zoom.value = 0f; c._offset = Vector2.zero; c.Fit(); }, 19, UiKit.ButtonColor, IconKind.Clock).Size(150, 48);
            UiKit.Label(side.transform, "Preview", 20, TextAnchor.MiddleLeft, UiKit.TextColor).Size(height: 30);
            var prev = UiKit.HStack(side.transform, "Previews", 18, 0, TextAnchor.MiddleLeft);
            prev.childForceExpandWidth = false;
            prev.Size(height: 130);
            foreach (var s in new[] { 120f, 72f, 44f })
            {
                var bg = UiKit.Picture(prev.transform, SpriteKit.Circle, Color.white, "Preview");
                bg.Size(s, s);
                bg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var holder = UiKit.Rect("Holder", bg.transform);
                holder.Place(new Vector2(0.5f, 0.5f), new Vector2(D, D));
                holder.localScale = Vector3.one * (s / D);
                c._previews.Add(Raw(holder, src, Color.white));
            }

            var buttons = UiKit.HStack(panel, "Buttons", 14, 0, TextAnchor.MiddleRight);
            buttons.childForceExpandWidth = false;
            buttons.GetComponent<RectTransform>().Place(new Vector2(1f, 0f), new Vector2(600, 60), new Vector2(1f, 0f), new Vector2(-50, 34));
            UiKit.Button(buttons.transform, "Cancel", () => onCancel(), 20, UiKit.ButtonColor).Size(150, 52);
            UiKit.Button(buttons.transform, "Save photo", () => onSave(c.Export(256)), 20, UiKit.AccentColor, IconKind.Star).Size(210, 52);
            c.Fit();
            return c;
        }

        static RawImage Raw(Transform parent, Texture tex, Color color)
        {
            var r = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            r.transform.SetParent(parent, false);
            r.texture = tex;
            r.color = color;
            r.raycastTarget = false;
            r.rectTransform.anchorMin = r.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return r;
        }

        bool Sideways => _rot % 2 == 1;

        /// <summary>Smallest zoom that still fills the circle, for the current turn.</summary>
        void Fit()
        {
            float ew = Sideways ? _src.height : _src.width, eh = Sideways ? _src.width : _src.height;
            _minScale = D / Mathf.Max(1f, Mathf.Min(ew, eh));
            Apply();
        }

        void Apply()
        {
            _scale = _minScale * (1f + 3f * _zoom.value);
            float ew = (Sideways ? _src.height : _src.width) * _scale, eh = (Sideways ? _src.width : _src.height) * _scale;
            float mx = Mathf.Max(0f, (ew - D) * 0.5f), my = Mathf.Max(0f, (eh - D) * 0.5f);
            _offset = new Vector2(Mathf.Clamp(_offset.x, -mx, mx), Mathf.Clamp(_offset.y, -my, my));
            var size = new Vector2(_src.width * _scale, _src.height * _scale);
            var rot = Quaternion.Euler(0, 0, -90f * _rot);
            foreach (var r in new List<RawImage>(_previews) { _dim, _bright })
            {
                r.rectTransform.sizeDelta = size;
                r.rectTransform.localRotation = rot;
                r.rectTransform.anchoredPosition = _offset;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            float k = _canvas != null ? _canvas.scaleFactor : 1f;
            _offset += e.delta / Mathf.Max(0.01f, k);
            Apply();
        }

        public void OnScroll(PointerEventData e) => _zoom.value = Mathf.Clamp01(_zoom.value + e.scrollDelta.y * 0.05f);

        /// <summary>Render what's inside the circle into a square picture.</summary>
        public Texture2D Export(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float w = _src.width, h = _src.height;
            var unturn = Quaternion.Euler(0, 0, 90f * _rot);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(((x + 0.5f) / size - 0.5f) * D, ((y + 0.5f) / size - 0.5f) * D) - _offset;
                    var q = (Vector2)(unturn * p);
                    float u = q.x / _scale / w + 0.5f, v = q.y / _scale / h + 0.5f;
                    px[y * size + x] = u < 0f || v < 0f || u > 1f || v > 1f ? Color.clear : _src.GetPixelBilinear(u, v);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }

    /// <summary>Calls back on a double click (single clicks just select).</summary>
    public sealed class DoubleClick : MonoBehaviour, IPointerClickHandler
    {
        public Action OnSingle, OnDouble;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.clickCount >= 2) OnDouble?.Invoke();
            else OnSingle?.Invoke();
        }
    }
}

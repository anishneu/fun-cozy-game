using System;
using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using CozyGame.MiniGames;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyGame.Kart
{
    /// <summary>
    /// Alpine Racing's garage, a page of the game menu: paint, trim and number, with the kart
    /// turning on a little turntable (the same model as on the track). Save keeps it in your
    /// profile and in this race.
    /// </summary>
    public static class KartGarage
    {
        static readonly List<Color> Paints = new()
        {
            CharacterOptions.Hex(0xE2533F), CharacterOptions.Hex(0xF08A3C), CharacterOptions.Hex(0xF2C94C), CharacterOptions.Hex(0x8CC084),
            CharacterOptions.Hex(0x3FA58C), CharacterOptions.Hex(0x4FA3D9), CharacterOptions.Hex(0x3D5FC4), CharacterOptions.Hex(0x9C7BC9),
            CharacterOptions.Hex(0xE597B2), CharacterOptions.Hex(0xF4EDE1), CharacterOptions.Hex(0x5A5F6B), CharacterOptions.Hex(0x23262E),
        };

        static readonly List<Color> Trims = new()
        {
            CharacterOptions.Hex(0xFFFFFF), CharacterOptions.Hex(0xF2D16B), CharacterOptions.Hex(0xF08A3C), CharacterOptions.Hex(0xE2533F),
            CharacterOptions.Hex(0x8CC084), CharacterOptions.Hex(0x6BA8D9), CharacterOptions.Hex(0xE597B2), CharacterOptions.Hex(0x23262E),
        };

        public static void Open(GameMenu menu)
        {
            var profiles = Services.Get<ProfileService>();
            var profile = profiles.Current;
            var draft = (profile?.appearance ?? new CharacterAppearance()).Clone();
            if (draft.kartNumber <= 0) draft.kartNumber = 1 + Mathf.Abs((profile?.displayName ?? "you").GetHashCode()) % 6;

            var content = menu.ShowPage("Customize kart", "Your colors show on the track and on the race map.", menu.ShowMain);

            // the live preview
            var stage = KartPreviewStage.Create(new Vector2Int(1200, 900));
            content.gameObject.AddComponent<DestroyWith>().Target = stage.gameObject;
            var view = GameMenu.Card(content, "Preview");
            view.rectTransform.Place(new Vector2(0f, 1f), new Vector2(760, 560), new Vector2(0f, 1f), new Vector2(10, 0));
            var raw = UiKit.Rect("Kart", view.rectTransform);
            raw.Stretch(6);
            raw.gameObject.AddComponent<RawImage>().texture = stage.Texture;
            raw.gameObject.AddComponent<KartPreviewDrag>().Stage = stage;
            var hint = UiKit.Label(view.transform, "Drag to turn it around", 17, TextAnchor.MiddleCenter, HudKit.PaperDim);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(400, 26), new Vector2(0.5f, 0f), new Vector2(0, 14));
            void Rebuild() => stage.Show(draft.topColor, draft.accentColor, draft.kartNumber);
            Rebuild();

            // the options
            var card = GameMenu.Card(content, "Options");
            card.rectTransform.Place(new Vector2(0f, 1f), new Vector2(520, 560), new Vector2(0f, 1f), new Vector2(800, 0));
            var opts = UiKit.VStack(card.transform, "Options", 10, 30, TextAnchor.UpperLeft);
            opts.childForceExpandWidth = false;
            opts.GetComponent<RectTransform>().Stretch();
            SettingsRows.Heading(opts.transform, "Paint", IconKind.Drop);
            ColorGrid(opts.transform, Paints, 6, () => draft.topColor, c => { draft.topColor = c; Rebuild(); });
            SettingsRows.Heading(opts.transform, "Trim", IconKind.Star);
            ColorGrid(opts.transform, Trims, 8, () => draft.accentColor, c => { draft.accentColor = c; Rebuild(); });
            SettingsRows.Heading(opts.transform, "Number", IconKind.Flag);
            var numRow = UiKit.HStack(opts.transform, "Numbers", 10, 0, TextAnchor.MiddleLeft);
            numRow.childForceExpandWidth = false;
            numRow.Size(height: 52);
            var numButtons = new List<Button>();
            for (int i = 1; i <= 6; i++)
            {
                int n = i;
                var b = UiKit.Button(numRow.transform, n.ToString(), null, 22, n == draft.kartNumber ? UiKit.AccentColor : UiKit.ButtonColor);
                b.Size(60, 46);
                numButtons.Add(b);
                b.onClick.AddListener(() =>
                {
                    draft.kartNumber = n;
                    for (int j = 0; j < numButtons.Count; j++) UiKit.SetButtonStyle(numButtons[j], j + 1 == n ? UiKit.AccentColor : UiKit.ButtonColor);
                    Rebuild();
                });
            }

            var page = content.parent;
            var save = HudKit.Button(page, "Save kart", () =>
            {
                if (profile != null)
                {
                    profile.appearance.topColor = draft.topColor;
                    profile.appearance.accentColor = draft.accentColor;
                    profile.appearance.kartNumber = draft.kartNumber;
                    profiles.Save(profile);
                }
                // this race too
                if (menu.Request != null)
                    foreach (var p in menu.Request.participants)
                        if (p.isLocal && p.appearance != null)
                        {
                            p.appearance.topColor = draft.topColor;
                            p.appearance.accentColor = draft.accentColor;
                            p.appearance.kartNumber = draft.kartNumber;
                        }
                Audio.Play(Sfx.Save);
                Toasts.Show("Kart saved. See you on the track!", 2.2f, HudKit.Hot);
                menu.ShowMain();
            }, true, IconKind.Star, 26);
            save.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(320, 70), new Vector2(0f, 0f), new Vector2(370, 50));
        }

        /// <summary>Round color swatches in rows; the chosen one gets an orange ring.</summary>
        static void ColorGrid(Transform parent, List<Color> colors, int perRow, Func<Color> current, Action<Color> pick)
        {
            var rings = new List<(Image ring, Color col)>();
            void Mark()
            {
                var cur = current();
                foreach (var (ring, col) in rings)
                    ring.enabled = Mathf.Abs(cur.r - col.r) + Mathf.Abs(cur.g - col.g) + Mathf.Abs(cur.b - col.b) < 0.03f;
            }
            HorizontalLayoutGroup row = null;
            for (int i = 0; i < colors.Count; i++)
            {
                if (i % perRow == 0)
                {
                    row = UiKit.HStack(parent, "Swatches", 12, 0, TextAnchor.MiddleLeft);
                    row.childForceExpandWidth = false;
                    row.Size(height: 52);
                }
                var col = colors[i];
                var sw = UiKit.Picture(row.transform, SpriteKit.Circle, col, "Swatch");
                sw.raycastTarget = true;
                sw.Size(42, 42);
                var ring = UiKit.Picture(sw.transform, HudKit.ThinRing, HudKit.Hot, "Selected");
                ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(54, 54));
                ring.raycastTarget = false;
                rings.Add((ring, col));
                var b = sw.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { pick(col); Mark(); Audio.Play(Sfx.UiClick); });
                sw.gameObject.AddComponent<UiHover>().HoverScale = 1.1f;
            }
            Mark();
        }
    }

    /// <summary>Destroys another object along with this one (the preview stage with its page).</summary>
    public sealed class DestroyWith : MonoBehaviour
    {
        public GameObject Target;
        void OnDestroy() { if (Target != null) Destroy(Target); }
    }

    /// <summary>
    /// A little turntable far below the track: the kart model, three lights and a camera that
    /// renders into a texture shown in the garage.
    /// </summary>
    public sealed class KartPreviewStage : MonoBehaviour
    {
        public RenderTexture Texture { get; private set; }
        public float Yaw = 210f;
        public float LastDragAt = -10f;
        Transform _turntable, _kart;

        public static KartPreviewStage Create(Vector2Int size)
        {
            var root = new GameObject("[KartPreview]");
            root.transform.position = new Vector3(0f, -400f, 0f);
            var s = root.AddComponent<KartPreviewStage>();
            s._turntable = new GameObject("Turntable").transform;
            s._turntable.SetParent(root.transform, false);

            MaterialKit.Prim(PrimitiveType.Cylinder, "Floor", s._turntable, new Vector3(0f, -0.03f, 0f), new Vector3(3.4f, 0.03f, 3.4f), new Color(0.16f, 0.3f, 0.31f), false);
            MaterialKit.Prim(PrimitiveType.Cylinder, "Rim", s._turntable, new Vector3(0f, -0.06f, 0f), new Vector3(3.6f, 0.03f, 3.6f), new Color(0.95f, 0.55f, 0.24f), false);
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);

            AddLight(root.transform, new Vector3(2.6f, 3.2f, 2.4f), new Color(1f, 0.93f, 0.82f), 9f, 14f);
            AddLight(root.transform, new Vector3(-3f, 2.2f, 1.2f), new Color(0.6f, 0.75f, 1f), 4f, 12f);
            AddLight(root.transform, new Vector3(0.5f, 2.6f, -3.4f), new Color(1f, 0.7f, 0.45f), 6f, 12f);

            s.Texture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32) { name = "KartPreview", antiAliasing = 4 };
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 2.4f, 5.6f);
            camGo.transform.LookAt(root.transform.position + new Vector3(0f, 0.35f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.09f, 0.13f, 1f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.depth = -5;
            cam.targetTexture = s.Texture;
            return s;
        }

        static void AddLight(Transform parent, Vector3 at, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        /// <summary>Rebuild the kart with these colors and number.</summary>
        public void Show(Color paint, Color trim, int number)
        {
            if (_kart != null) Destroy(_kart.gameObject);
            _kart = new GameObject("Kart").transform;
            _kart.SetParent(_turntable, false);
            KartVisual.Build(_kart, null, paint, trim, number);
            foreach (var c in _kart.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        void Update()
        {
            if (Time.unscaledTime - LastDragAt > 1.5f) Yaw += Time.unscaledDeltaTime * 28f;
            _turntable.localRotation = Quaternion.Euler(0f, Yaw, 0f);
        }

        void OnDestroy()
        {
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
        }
    }

    /// <summary>Drag across the preview to turn the kart.</summary>
    public sealed class KartPreviewDrag : MonoBehaviour, IDragHandler
    {
        public KartPreviewStage Stage;

        public void OnDrag(PointerEventData e)
        {
            if (Stage == null) return;
            Stage.Yaw -= e.delta.x * 0.4f;
            Stage.LastDragAt = Time.unscaledTime;
        }
    }
}

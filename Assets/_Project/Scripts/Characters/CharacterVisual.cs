using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Characters
{
    public enum CharacterProp { None, Cup }

    /// <summary>
    /// An illustrated person (PeopleArt frames) standing in the world as a camera-facing sprite.
    /// CharacterAnimator picks the frame each tick; this shows it with its overlays:
    ///   blink (closed eyes) and talking mouth at the frame's head point, team head gear in the
    ///   matching view, and anything attached to <see cref="HandR"/> (weapons) at the frame's hand
    ///   point, turned to the frame's hand angle.
    /// PaperBillboard keeps it facing the camera (fully in the orthographic lobby, upright in the 3D
    /// games) and mirrors it to the walking direction.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class CharacterVisual : MonoBehaviour
    {
        public Transform Paper { get; private set; }
        public PaperBillboard Billboard { get; private set; }
        /// <summary>Holds the frame sprite; raised to the seat height when sitting.</summary>
        public Transform Body { get; private set; }
        /// <summary>Head point of the current frame (head gear, labels).</summary>
        public Transform Head { get; private set; }
        /// <summary>Right hand of the current frame (held items), turned to the frame's hand angle.</summary>
        public Transform HandR { get; private set; }

        public PeopleArt People { get; private set; }
        /// <summary>Close-up resolution (character creator preview).</summary>
        public bool HiRes { get; private set; }
        public CharacterAppearance Appearance { get; private set; }
        public PaperView View => Billboard != null ? Billboard.View : PaperView.Front;

        /// <summary>Visual scale (sprites are authored at real size).</summary>
        public float Scale => 1f;
        /// <summary>Top of the head in meters when standing.</summary>
        public float TotalHeight => People != null ? People.Height : 1.45f;
        /// <summary>Seat point (where seated frames rest) above the feet, in meters.</summary>
        public float HipHeight => People != null ? People.HipHeight : 0.44f;
        public float HeadRadius => People != null ? People.HeadRadius : 0.16f;

        SortingGroup _group;
        SpriteRenderer _sprite, _blink, _mouth, _shadow;
        readonly List<(SpriteRenderer r, Sprite front, Sprite side, Sprite back)> _gear = new();
        PeopleArt.Frame _frame;
        bool _blinking, _talking;

        public static CharacterVisual Create(Transform parent, CharacterAppearance look, string name = "Visual", bool hiRes = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CharacterVisual>();
            v.HiRes = hiRes;
            v.Apply(look ?? new CharacterAppearance());
            return v;
        }

        public int SortingOrder
        {
            get => _group != null ? _group.sortingOrder : 0;
            set { if (_group != null) _group.sortingOrder = value; }
        }

        public void Apply(CharacterAppearance look)
        {
            Appearance = look.Clone();
            var next = PeopleArt.For(Appearance, HiRes);
            // Close-up previews are regenerated on every change; free the old one.
            if (People != null && People != next && People.HiRes) People.Dispose();
            People = next;
            if (Paper == null) Build();
            Show(People.Get("idle").For(View)[0], false, false);
        }

        void Build()
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0, 0.01f, 0);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            _shadow = shadowGo.AddComponent<SpriteRenderer>();
            _shadow.sprite = SpriteKit.ShadowBlob;
            _shadow.color = new Color(0.1f, 0.16f, 0.16f, 0.3f);
            _shadow.sortingOrder = -120;
            shadowGo.transform.localScale = new Vector3(0.46f, 0.26f, 1f);

            Paper = new GameObject("Paper").transform;
            Paper.SetParent(transform, false);
            _group = Paper.gameObject.AddComponent<SortingGroup>();
            Billboard = Paper.gameObject.AddComponent<PaperBillboard>();
            Billboard.Owner = transform;

            Body = Node("Body", Paper);
            Head = Node("Head", Body);
            HandR = Node("HandR", Body);
            _sprite = Part(Body, "Frame", 50);
            _blink = Part(Head, "Blink", 52);
            _mouth = Part(Head, "Mouth", 52);
            _blink.enabled = _mouth.enabled = false;
            Billboard.Refresh();
        }

        static Transform Node(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static SpriteRenderer Part(Transform parent, string name, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Show a frame (from People.Anims) with optional closed eyes / open mouth.</summary>
        public void Show(PeopleArt.Frame frame, bool blink, bool talking)
        {
            if (frame == null || _sprite == null) return;
            _frame = frame;
            _blinking = blink;
            _talking = talking;
            _sprite.sprite = frame.Sprite;
            Head.localPosition = frame.Head;
            HandR.localPosition = frame.Hand;
            HandR.localRotation = Quaternion.Euler(0f, 0f, frame.HandAngle);
            var v = View;
            bool face = v != PaperView.Back;
            _blink.enabled = blink && face;
            if (_blink.enabled) _blink.sprite = v == PaperView.Side ? People.BlinkSide : People.BlinkFront;
            _mouth.enabled = talking && face;
            if (_mouth.enabled) _mouth.sprite = v == PaperView.Side ? People.MouthSide : People.MouthFront;
            foreach (var g in _gear) g.r.sprite = v == PaperView.Side ? g.side : v == PaperView.Back ? g.back : g.front;
        }

        /// <summary>The renderer showing the current frame (for afterimages).</summary>
        public SpriteRenderer FrameRenderer => _sprite;

        /// <summary>Tint the character (white = as painted); used for a quick flash when hit.</summary>
        public void SetTint(Color c)
        {
            if (_sprite != null) _sprite.color = c;
            foreach (var g in _gear) if (g.r != null) g.r.color = c;
        }

        /// <summary>Raise the body (seated poses rest the frame's seat point on the seat).</summary>
        public void SetOffset(float height) => Body.localPosition = new Vector3(0f, height, 0f);

        /// <summary>Breathing: a slight stretch of the frame from its base (0 = none, 0.01 = 1% taller).</summary>
        public void SetBreath(float amount)
        {
            if (_sprite != null) _sprite.transform.localScale = new Vector3(1f - amount * 0.35f, 1f + amount, 1f);
        }

        public void SetVisible(bool visible)
        {
            if (Paper != null) Paper.gameObject.SetActive(visible);
            if (_shadow != null) _shadow.enabled = visible;
        }

        public void ShowShadow(bool on)
        {
            if (_shadow != null) _shadow.gameObject.SetActive(on);
        }

        /// <summary>Head gear (front / side / back views, pivot at the head center) that follows the head.</summary>
        public SpriteRenderer AddHeadLayer(Sprite front, Sprite side, Sprite back, int order)
        {
            var sr = Part(Head, "HeadGear", order);
            _gear.Add((sr, front, side, back));
            if (_frame != null) Show(_frame, _blinking, _talking);
            return sr;
        }

        /// <summary>Attach an extra sprite (weapon, prop) to a bone. Size in meters; order within the character.</summary>
        public SpriteRenderer AttachSprite(Transform bone, Sprite sprite, Vector2 localPos, Vector2 size, Color color, int order, float rotZ = 0f)
        {
            var sr = Part(bone, "Attachment", order);
            sr.sprite = sprite;
            sr.color = color;
            sr.transform.localPosition = localPos;
            var b = sprite.bounds.size;
            sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, rotZ);
            return sr;
        }

        void LateUpdate()
        {
            if (Paper == null) return;
            // Keep overlays in step with view changes made by the billboard this frame.
            if (_frame != null && _gear.Count > 0) foreach (var g in _gear) g.r.sprite = View == PaperView.Side ? g.side : View == PaperView.Back ? g.back : g.front;
            Paper.localPosition = Vector3.zero;
        }
    }
}

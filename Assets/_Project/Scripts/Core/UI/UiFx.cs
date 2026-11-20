using UnityEngine;
using UnityEngine.EventSystems;

namespace CozyGame.Core
{
    /// <summary>Hover grow + press squish for buttons and cards.</summary>
    public sealed class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float HoverScale = 1.05f;
        float _target = 1f;
        bool _hover;

        public void OnPointerEnter(PointerEventData e) { _hover = true; _target = HoverScale; }
        public void OnPointerExit(PointerEventData e) { _hover = false; _target = 1f; }
        public void OnPointerDown(PointerEventData e) => _target = 0.94f;
        public void OnPointerUp(PointerEventData e) => _target = _hover ? HoverScale : 1f;

        void OnDisable() { _target = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, _target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Pops a window in (scale + fade) when it appears.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPopIn : MonoBehaviour
    {
        public float Duration = 0.22f;
        public float From = 0.86f;
        float _t;
        CanvasGroup _group;

        void Awake() => _group = GetComponent<CanvasGroup>();

        void OnEnable()
        {
            _t = 0f;
            Apply();
        }

        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Duration);
            Apply();
        }

        void Apply()
        {
            float e = 1f - Mathf.Pow(1f - _t, 3f);
            float overshoot = Mathf.Sin(_t * Mathf.PI) * 0.04f;
            float s = Mathf.Lerp(From, 1f, e) + overshoot;
            transform.localScale = new Vector3(s, s, 1f);
            if (_group != null) _group.alpha = Mathf.Clamp01(_t * 2f);
        }
    }

    /// <summary>Gentle up/down bob (prompts, icons).</summary>
    public sealed class UiBob : MonoBehaviour
    {
        public float Amplitude = 6f;
        public float Speed = 2.5f;
        Vector2 _base;
        RectTransform _rt;

        void Start()
        {
            _rt = (RectTransform)transform;
            _base = _rt.anchoredPosition;
        }

        void Update() => _rt.anchoredPosition = _base + Vector2.up * (Mathf.Sin(Time.unscaledTime * Speed) * Amplitude);
    }
}

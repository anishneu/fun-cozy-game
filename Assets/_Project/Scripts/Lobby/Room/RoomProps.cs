using System;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>The front door. Swings open (2D squash toward the hinge) for arrivals and departures; opens the invite menu.</summary>
    public sealed class FrontDoor : MonoBehaviour, IInteractable, IHighlight
    {
        public Bounds Highlight;
        public Bounds HighlightBounds => Highlight;
        public bool IsCreature => false;
        public Transform Panel;
        public SpriteRenderer PanelRenderer;
        public Vector3 Inside, Outside;
        float _openUntil, _open;

        public void OpenFor(float seconds)
        {
            if (Time.time >= _openUntil) Audio.Play(Sfx.Door, 0.8f);
            _openUntil = Mathf.Max(_openUntil, Time.time + seconds);
        }

        void Update()
        {
            float target = Time.time < _openUntil ? 1f : 0f;
            _open = Mathf.MoveTowards(_open, target, Time.deltaTime * 3.5f);
            float e = Mathf.SmoothStep(0, 1, _open);
            Panel.localScale = new Vector3(Mathf.Lerp(1f, 0.16f, e), 1f, 1f);
            if (PanelRenderer != null) PanelRenderer.color = Color.Lerp(Color.white, new Color(0.7f, 0.65f, 0.7f), e);
        }

        public string Prompt(RoomOccupant who) => "Front door: invite friends";
        public Vector3 InteractPosition => Inside;
        public float InteractRadius => 1.3f;
        public bool CanInteract(RoomOccupant who) => who.Spot == null;
        public void Interact(RoomOccupant who) => LobbyDirector.Instance.Ui.OpenDoorMenu();
    }

    /// <summary>The retro TV: the screen glows through cozy colors, and it's where you pick a mini-game.</summary>
    public sealed class TvSet : MonoBehaviour, IInteractable, IHighlight
    {
        public Bounds Highlight;
        public Bounds HighlightBounds => Highlight;
        public bool IsCreature => false;
        public SpriteRenderer Screen;
        public SpriteRenderer Glow;
        public Vector3 Front;
        public Vector3 ScreenWorld;
        /// <summary>How opaque the glowing picture is over the TV in the room image.</summary>
        public float ScreenAlpha = 1f;

        static readonly Color[] Shows =
        {
            new(0.55f, 0.75f, 1f), new(1f, 0.65f, 0.5f), new(0.6f, 1f, 0.75f), new(1f, 0.85f, 0.45f), new(0.85f, 0.6f, 1f),
        };

        float _next, _blend;
        Color _from = Shows[0], _to = Shows[1];

        public Vector3 ScreenPosition => ScreenWorld;

        void Update()
        {
            if (Time.time > _next)
            {
                _next = Time.time + UnityEngine.Random.Range(1.5f, 4f);
                _from = Color.Lerp(_from, _to, _blend);
                _to = Shows[UnityEngine.Random.Range(0, Shows.Length)];
                _blend = 0;
            }
            _blend = Mathf.Min(1f, _blend + Time.deltaTime * 2f);
            var c = Color.Lerp(_from, _to, _blend) * (0.85f + Mathf.PerlinNoise(Time.time * 4f, 0f) * 0.3f);
            c.a = ScreenAlpha;
            if (Screen != null) Screen.color = c;
            if (Glow != null) Glow.color = new Color(c.r, c.g, c.b, 0.16f);
        }

        public string Prompt(RoomOccupant who) => "TV: play a game";
        public Vector3 InteractPosition => Front;
        public float InteractRadius => 1.4f;
        public bool CanInteract(RoomOccupant who) => who.Spot == null;
        public void Interact(RoomOccupant who) => LobbyDirector.Instance.Ui.OpenTvMenu();
    }

    /// <summary>Wall clock showing the real local time.</summary>
    public sealed class WallClock : MonoBehaviour
    {
        public Transform Hour, Minute;

        void Update()
        {
            var now = DateTime.Now;
            float m = now.Minute + now.Second / 60f;
            float h = now.Hour % 12 + m / 60f;
            Minute.localRotation = Quaternion.Euler(0, 0, -m * 6f);
            Hour.localRotation = Quaternion.Euler(0, 0, -h * 30f);
        }
    }

    /// <summary>A window curtain: gently sways, and billows and swooshes when the wind picks up.</summary>
    public sealed class Curtain : MonoBehaviour
    {
        /// <summary>-1 for the left curtain, +1 for the right (which way it swings out).</summary>
        public float Side = -1f;
        /// <summary>0 calm .. 1 gale, set by WindowWeather.</summary>
        public float Wind;
        float _phase, _smoothed;

        void Start() => _phase = UnityEngine.Random.value * 10f;

        void Update()
        {
            _smoothed = Mathf.Lerp(_smoothed, Wind, Time.deltaTime * 1.5f);
            float t = Time.time + _phase;
            float gust = Mathf.Clamp01(0.55f + 0.45f * Mathf.Sin(t * 1.3f) + 0.3f * Mathf.PerlinNoise(t * 0.9f, _phase));
            float swing = Mathf.Sin(t * 0.6f) * 1.2f + _smoothed * (8f + gust * 12f) + Mathf.Sin(t * 9f) * 2.5f * _smoothed;
            // Billow outward, away from the middle of the window.
            // Keep facing the tilted lobby camera; a calm curtain hangs still so its pixels stay crisp.
            if (_smoothed < 0.02f) swing = 0f;
            transform.localRotation = Quaternion.Euler(LobbyArt.Tilt, 0, 0) * Quaternion.Euler(0, 0, swing * Side);
            float billow = 1f + _smoothed * gust * 0.3f + Mathf.Sin(t * 7f) * 0.04f * _smoothed;
            transform.localScale = new Vector3(billow, 1f - _smoothed * 0.08f * gust, 1f);
        }
    }

    /// <summary>Gentle sway (plants, curtains).</summary>
    public sealed class Sway : MonoBehaviour
    {
        public float Degrees = 2f, Speed = 0.8f;
        float _phase;
        void Start() => _phase = UnityEngine.Random.value * 10f;
        void Update() => transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * Speed + _phase) * Degrees);
    }

    /// <summary>Twinkling string-light bulb / flickering lamp glow.</summary>
    public sealed class Twinkle : MonoBehaviour
    {
        public SpriteRenderer Target;
        public Color BaseColor = Color.white;
        public float Amount = 0.35f, Speed = 1.5f;
        float _phase;
        void Start() => _phase = UnityEngine.Random.value * 10f;
        void Update()
        {
            float k = 1f - Amount + Amount * Mathf.PerlinNoise(Time.time * Speed, _phase);
            Target.color = new Color(BaseColor.r, BaseColor.g, BaseColor.b, BaseColor.a * k);
        }
    }

    /// <summary>Little puffs of steam rising (coffee machine, mugs).</summary>
    public sealed class Steam : MonoBehaviour
    {
        readonly SpriteRenderer[] _puffs = new SpriteRenderer[3];

        void Start()
        {
            for (int i = 0; i < _puffs.Length; i++)
            {
                var go = new GameObject("Puff");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LobbyArt.SteamPuff;
                sr.sortingOrder = 1;
                _puffs[i] = sr;
            }
            transform.rotation = Quaternion.Euler(LobbyArt.Tilt, 0, 0);
        }

        void Update()
        {
            for (int i = 0; i < _puffs.Length; i++)
            {
                float t = (Time.time * 0.45f + i / 3f) % 1f;
                var p = new Vector3(Mathf.Sin(t * 6f + i) * 0.04f, t * 0.4f, -0.01f);
                _puffs[i].transform.localPosition = new Vector3(Mathf.Round(p.x * LobbyArt.Ppu) / LobbyArt.Ppu, Mathf.Round(p.y * LobbyArt.Ppu) / LobbyArt.Ppu, p.z);
                _puffs[i].transform.localScale = Vector3.one * (t < 0.45f ? 0.6f : 1f);
                _puffs[i].color = new Color(1f, 1f, 1f, (t < 0.7f ? 0.55f : 0.3f) * (1f - t * 0.6f));
            }
        }
    }

    /// <summary>Shows a pillow only while someone is napping at the spot.</summary>
    public sealed class NapPillow : MonoBehaviour
    {
        public ActivitySpot Spot;
        SpriteRenderer _sr;

        void Awake() => _sr = GetComponent<SpriteRenderer>();

        void LateUpdate()
        {
            if (_sr != null && Spot != null) _sr.enabled = Spot.Occupant != null;
        }
    }

    /// <summary>The floor lamp's switch: turn the lamp on or off (it goes back to automatic at sunrise / sunset).</summary>
    public sealed class LampSwitch : MonoBehaviour, IInteractable, IHighlight
    {
        public RoomLighting Lighting;
        public Vector3 At;
        public Bounds Highlight;
        public Bounds HighlightBounds => Highlight;
        public bool IsCreature => false;

        public string Prompt(RoomOccupant who) => Lighting != null && Lighting.LampIsOn ? "Turn the lamp off" : "Turn the lamp on";
        public Vector3 InteractPosition => At;
        public float InteractRadius => 1.5f;
        public bool CanInteract(RoomOccupant who) => Lighting != null && who.Spot == null;
        public void Interact(RoomOccupant who)
        {
            bool on = !Lighting.LampIsOn;
            Lighting.SetLamp(on);
            Audio.Play(Sfx.Lamp, 1f, on ? 1.1f : 0.9f);
            Toasts.Show(on ? "Click. The lamp is on." : "Click. The lamp is off.", 2f, UiKit.TextColor);
        }
    }
}

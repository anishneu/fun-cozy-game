using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Toast, the lobby cat: an illustrated orange tabby (CatArt) with a little life of its own.
    /// Naps curled up in the sunbeam or on the rug, hops onto the windowsill to watch the weather,
    /// eats, grooms, and follows you for a while after you pet it. Press E nearby to pet.
    /// </summary>
    public sealed class LobbyCat : MonoBehaviour, IInteractable, IHighlight
    {
        enum State { Deciding, Walking, Napping, Grooming, Sill, Eating, Following }

        public string CatName = "Toast";

        LobbyDirector _dir;
        CharacterMotor _motor;
        AgentSteering _steer;
        PaperBillboard _paper;
        SpriteRenderer _sprite;
        bool _curled;
        State _state;
        State _after;
        float _timer, _followUntil, _nextPurr, _blinkUntil, _nextBlink, _phase;
        bool _onSill;
        Vector3 _hopFrom, _hopTo;
        float _hopT = -1f, _hopTime = 0.45f;
        bool _climbUp, _climbDown;
        float _holdUntil;   // dev screenshots: keep the climb frozen until this (unscaled) time
        WorldLabel _zzz;

        public static LobbyCat Spawn(LobbyDirector dir, Vector3 position)
        {
            var go = new GameObject("Cat: Toast");
            go.transform.SetParent(dir.transform, false);
            go.transform.position = position;
            var cat = go.AddComponent<LobbyCat>();
            cat._dir = dir;
            cat._motor = CharacterMotor.Add(go, 0.45f, 0.18f);
            cat._motor.walkSpeed = 0.9f;
            cat._motor.runSpeed = 2.2f;
            cat._steer = AgentSteering.Add(go, cat._motor);
            cat.BuildArt();
            cat._state = State.Deciding;
            cat._timer = 1f;
            cat._nextBlink = Time.time + 2f;
            return cat;
        }

        void BuildArt()
        {
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0, 0.01f, 0);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            shadow.sprite = SpriteKit.ShadowBlob;
            shadow.color = new Color(0.1f, 0.05f, 0.12f, 0.3f);
            shadow.sortingOrder = -120;

            var paper = new GameObject("Paper").transform;
            paper.SetParent(transform, false);
            paper.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            _paper = paper.gameObject.AddComponent<PaperBillboard>();
            _paper.Owner = transform;

            _sprite = new GameObject("Cat").AddComponent<SpriteRenderer>();
            _sprite.transform.SetParent(paper, false);
            _sprite.sprite = CatArt.Sit[0];
            _sprite.sortingOrder = 2;
        }

        // ---------------- Brain ----------------

        void Update()
        {
            float dt = Time.deltaTime;
            _timer -= dt;

            if (_hopT >= 0f)
            {
                if (Time.unscaledTime >= _holdUntil) _hopT += dt / _hopTime;
                float t = Mathf.Clamp01(_hopT);
                if (_climbUp)
                {
                    // Walk to the wall under the sill, then climb straight up it.
                    var foot = new Vector3(_hopTo.x, _hopFrom.y, _hopTo.z);
                    float a = Mathf.Clamp01(t / 0.15f), b = Mathf.Clamp01((t - 0.15f) / 0.85f);
                    transform.position = Vector3.Lerp(Vector3.Lerp(_hopFrom, foot, a), _hopTo, b);
                }
                else if (_climbDown)
                {
                    // Climb down the wall head first, then step away from it.
                    var foot = new Vector3(_hopFrom.x, _hopTo.y, _hopFrom.z);
                    float a = Mathf.Clamp01(t / 0.85f), b = Mathf.Clamp01((t - 0.85f) / 0.15f);
                    transform.position = Vector3.Lerp(Vector3.Lerp(_hopFrom, foot, a), _hopTo, b);
                }
                else transform.position = Vector3.Lerp(_hopFrom, _hopTo, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.45f;
                if (t >= 1f) { _hopT = -1f; _climbUp = _climbDown = false; }
                Animate(dt, 0f);
                return;
            }

            switch (_state)
            {
                case State.Deciding:
                    if (_timer <= 0f) Decide();
                    break;
                case State.Walking:
                    if (_steer.Arrived) Arrive();
                    break;
                case State.Following:
                    var player = _dir.Player != null ? _dir.Player.transform.position : transform.position;
                    if ((player - transform.position).magnitude > 1.1f) _steer.SetDestination(player + Vector3.right * 0.6f);
                    else _steer.Stop();
                    if (Time.time > _followUntil) GoDecide(0.5f);
                    break;
                case State.Napping:
                    if (_zzz != null) _zzz.SetText(new string('z', 1 + (int)(Time.time * 1.5f) % 3));
                    if (_timer <= 0f || (_dir.Weather != null && _after == State.Napping && _dir.Weather.Current != Weather.Sunny && IsInSunbeam())) WakeUp();
                    break;
                case State.Grooming:
                case State.Eating:
                    if (_timer <= 0f) GoDecide(0.5f);
                    break;
                case State.Sill:
                    if (_timer <= 0f) HopDown();
                    break;
            }

            if (_state != State.Napping && Time.time > _nextPurr && _dir.Player != null && (_dir.Player.transform.position - transform.position).sqrMagnitude < 0.8f && Random.value < 0.002f)
            {
                _nextPurr = Time.time + 10f;
                WorldUI.Instance.Say(transform, Vector3.up * 0.6f, "mrrp?", 1.5f);
            }

            Animate(dt, _motor.PlanarSpeed);
        }

        void Decide()
        {
            float r = Random.value;
            bool sunny = _dir.Weather != null && _dir.Weather.Current == Weather.Sunny;
            if (sunny && r < 0.35f) Go(new Vector3(1.05f, 0, 1.1f), State.Napping);              // sunbeam
            else if (r < 0.5f) Go(_dir.Room.WindowSill + new Vector3(0, 0, -0.45f), State.Sill);     // watch the weather
            else if (r < 0.62f) Go(_dir.Room.CatBowl + new Vector3(0.3f, 0, -0.2f), State.Eating);
            else if (r < 0.78f) Go(new Vector3(-2.3f, 0, 0.1f), State.Napping);                       // rug
            else if (r < 0.88f) { _state = State.Grooming; _timer = Random.Range(4f, 7f); }
            else Go(_dir.Room.RandomWanderPoint(), State.Deciding);
        }

        void Go(Vector3 target, State then)
        {
            _after = then;
            _state = State.Walking;
            _steer.SetDestination(target);
        }

        void GoDecide(float delay)
        {
            _state = State.Deciding;
            _timer = delay;
            _steer.Stop();
        }

        /// <summary>Dev / smoke test: start climbing up to the sill from where the cat is.</summary>
        void SmokeClimb()
        {
            _steer.Stop();
            _onSill = false;
            var floor = _dir.Room.WindowSill + new Vector3(0f, 0f, -0.45f);
            floor.y = 0f;
            transform.position = floor;
            _after = State.Sill;
            Arrive();
            _hopT = 0.55f;   // part way up the wall, for the screenshot
            _holdUntil = Time.unscaledTime + 1f;
        }

        void Arrive()
        {
            switch (_after)
            {
                case State.Napping:
                    _state = State.Napping;
                    _timer = Random.Range(20f, 40f);
                    SetCurled(true);
                    _zzz = WorldUI.Instance.Add(transform, new Vector3(0.25f, 0.45f, 0), "z", 22, color: new Color(0.85f, 0.88f, 1f), pill: false);
                    break;
                case State.Sill:
                    _state = State.Sill;
                    _timer = Random.Range(12f, 22f);
                    _onSill = true;
                    _motor.SetCollision(false);
                    _motor.Frozen = true;
                    transform.rotation = Quaternion.LookRotation(Vector3.forward);
                    Climb(_dir.Room.WindowSill, true);
                    break;
                case State.Eating:
                    _state = State.Eating;
                    _timer = Random.Range(4f, 7f);
                    transform.rotation = Quaternion.LookRotation(Vector3.left);
                    break;
                default:
                    GoDecide(Random.Range(1f, 4f));
                    break;
            }
        }

        void Hop(Vector3 to)
        {
            _hopFrom = transform.position;
            _hopTo = to;
            _hopT = 0f;
            _hopTime = 0.45f;
            _climbUp = _climbDown = false;
        }

        /// <summary>Climb the wall up to the sill (or back down), with the climbing frames.</summary>
        void Climb(Vector3 to, bool up)
        {
            _hopFrom = transform.position;
            _hopTo = to;
            _hopT = 0f;
            _hopTime = up ? 1.6f : 1.3f;
            _climbUp = up;
            _climbDown = !up;
        }

        void HopDown()
        {
            _onSill = false;
            var down = _dir.Room.WindowSill + new Vector3(0.3f, 0, -0.5f);
            down.y = 0f;
            Climb(down, false);
            _state = State.Deciding;
            _timer = 0.8f;
            Invoke(nameof(Land), 1.35f);   // after climbing down
        }

        void Land()
        {
            _motor.Frozen = false;
            _motor.SetCollision(true);
            _motor.Teleport(transform.position);
        }

        void WakeUp()
        {
            SetCurled(false);
            _zzz?.Remove();
            _zzz = null;
            GoDecide(0.5f);
        }

        bool IsInSunbeam() => (transform.position - new Vector3(1.05f, 0, 1.1f)).sqrMagnitude < 0.5f;

        void SetCurled(bool curled) => _curled = curled;

        /// <summary>Walk cycle while moving, a hop frame mid-air, a pose per activity otherwise.</summary>
        void Animate(float dt, float speed)
        {
            float t = Time.time;
            Sprite[] frames;
            int i;
            if (_hopT >= 0f)
            {
                if (_climbUp || _climbDown)
                {
                    var climb = _climbUp ? CatArt.ClimbUp : CatArt.ClimbDown;
                    _sprite.sprite = climb[(int)(_hopT * _hopTime * 7f) % climb.Length];
                }
                else _sprite.sprite = CatArt.Hop;
                return;
            }
            if (_curled) { frames = CatArt.Nap; i = (int)(t * 0.6f) % 2; }
            else if (speed > 0.1f)
            {
                _phase += dt * (4f + speed * 6f);
                frames = CatArt.Walk;
                i = (int)_phase % frames.Length;
            }
            else
            {
                _phase = 0f;
                switch (_state)
                {
                    case State.Grooming: frames = CatArt.Groom; i = (int)(t * 3f) % 2; break;
                    case State.Eating: frames = CatArt.Eat; i = (int)(t * 4f) % 2; break;
                    default: frames = CatArt.Sit; i = Mathf.Repeat(t, 3.4f) < 0.5f ? 1 : 0; break;   // tail flick now and then
                }
            }
            _sprite.sprite = frames[i];
        }

        // ---------------- Petting ----------------

        public string Prompt(RoomOccupant who) => _state == State.Napping ? $"Pet {CatName} (sleeping)" : $"Pet {CatName}";
        public Vector3 InteractPosition => transform.position;
        public Bounds HighlightBounds => _sprite != null ? _sprite.bounds : new Bounds(transform.position + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.1f));
        public bool IsCreature => true;
        public float InteractRadius => 1.2f;
        public bool CanInteract(RoomOccupant who) => who.Spot == null && !_onSill && _hopT < 0f;

        public void Interact(RoomOccupant who)
        {
            who.Motor.FaceNow(transform.position - who.transform.position);
            who.Anim.PlayOneShot(CharacterPose.Wave, 1f);
            Audio.Play(_state == State.Napping ? Sfx.Purr : Sfx.Meow);
            if (_state != State.Napping) Audio.Play(Sfx.Purr, 0.7f);
            for (int i = 0; i < 3; i++)
                WorldUI.Instance.Float(transform, new Vector3(Random.Range(-0.2f, 0.2f), 0.45f + i * 0.08f, 0), IconKind.Heart, UiKit.RoseColor, 1.2f + i * 0.2f, 28f);
            WorldUI.Instance.Say(transform, Vector3.up * 0.7f, _state == State.Napping ? "prrr... zz" : "prrrrr~", 2f);
            if (_state == State.Napping) return;
            _state = State.Following;
            _followUntil = Time.time + 15f;
            _dir.OnCatPetted();
        }

        void OnDestroy() => _zzz?.Remove();
    }
}

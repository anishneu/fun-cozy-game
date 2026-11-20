using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Toast, the lobby cat. A 2D paper-cutout cat with a little life of its own: wanders,
    /// naps (in the sunbeam when it's sunny), hops onto the windowsill to watch the weather,
    /// eats, grooms, and follows you for a while after you pet it. Press E nearby to pet.
    /// </summary>
    public sealed class LobbyCat : MonoBehaviour, IInteractable
    {
        enum State { Deciding, Walking, Napping, Grooming, Sill, Eating, Following }

        public string CatName = "Toast";

        LobbyDirector _dir;
        CharacterMotor _motor;
        AgentSteering _steer;
        PaperBillboard _paper;
        Transform _body, _head, _tail, _sleepy;
        Transform[] _legs, _tailSegs;
        Transform _eyes;
        State _state;
        State _after;
        float _timer, _followUntil, _nextPurr, _blinkUntil, _nextBlink, _phase;
        bool _onSill;
        Vector3 _hopFrom, _hopTo;
        float _hopT = -1f;
        WorldLabel _zzz;

        static readonly Color Fur = new(0.96f, 0.68f, 0.42f);
        static readonly Color FurDark = new(0.86f, 0.52f, 0.3f);
        static readonly Color Belly = new(1f, 0.93f, 0.84f);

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

            _body = Node("Body", paper, new Vector3(0, 0.17f, 0));
            _legs = new Transform[4];
            float[] lx = { -0.12f, -0.06f, 0.08f, 0.14f };
            for (int i = 0; i < 4; i++)
            {
                _legs[i] = Node("Leg", _body, new Vector3(lx[i], -0.02f, 0));
                Part(_legs[i], SpriteKit.InkLimb, new Vector2(0, 0), new Vector2(0.06f, 0.16f), i % 2 == 0 ? FurDark : Fur, i % 2 == 0 ? 0 : 3);
            }

            _tail = Node("Tail", _body, new Vector3(-0.18f, 0.04f, 0));
            _tailSegs = new Transform[4];
            var parent = _tail;
            for (int i = 0; i < 4; i++)
            {
                _tailSegs[i] = Node("Seg", parent, i == 0 ? Vector3.zero : new Vector3(0, 0.07f, 0));
                Part(_tailSegs[i], SpriteKit.InkCircle, new Vector2(0, 0.035f), new Vector2(0.07f - i * 0.006f, 0.09f), i == 3 ? FurDark : Fur, 1);
                parent = _tailSegs[i];
            }

            Part(_body, SpriteKit.InkCircle, new Vector2(0, 0.02f), new Vector2(0.42f, 0.24f), Fur, 2);
            Part(_body, SpriteKit.Dot, new Vector2(0.06f, -0.03f), new Vector2(0.2f, 0.1f), Belly, 3);
            for (int i = 0; i < 3; i++) Part(_body, SpriteKit.Dot, new Vector2(-0.1f + i * 0.07f, 0.11f), new Vector2(0.035f, 0.06f), FurDark, 3);

            _head = Node("Head", _body, new Vector3(0.18f, 0.12f, 0));
            Part(_head, SpriteKit.InkTriangle, new Vector2(-0.07f, 0.06f), new Vector2(0.1f, 0.11f), FurDark, 4).transform.localRotation = Quaternion.Euler(0, 0, 12);
            Part(_head, SpriteKit.InkTriangle, new Vector2(0.06f, 0.06f), new Vector2(0.1f, 0.11f), FurDark, 4).transform.localRotation = Quaternion.Euler(0, 0, -12);
            Part(_head, SpriteKit.InkCircle, Vector2.zero, new Vector2(0.24f, 0.21f), Fur, 5);
            Part(_head, SpriteKit.Dot, new Vector2(0.02f, -0.045f), new Vector2(0.12f, 0.08f), Belly, 6);
            _eyes = Node("Eyes", _head, new Vector3(0.015f, 0.01f, 0));
            Part(_eyes, SpriteKit.Dot, new Vector2(-0.045f, 0), new Vector2(0.04f, 0.05f), Painter.Ink, 7);
            Part(_eyes, SpriteKit.Dot, new Vector2(0.06f, 0), new Vector2(0.04f, 0.05f), Painter.Ink, 7);
            Part(_head, SpriteKit.Dot, new Vector2(0.025f, -0.035f), new Vector2(0.03f, 0.022f), new Color(0.95f, 0.5f, 0.55f), 7);

            _sleepy = Node("Curled", paper, Vector3.zero);
            Part(_sleepy, SpriteKit.InkCircle, new Vector2(0, 0.12f), new Vector2(0.42f, 0.25f), Fur, 2);
            Part(_sleepy, SpriteKit.InkCircle, new Vector2(0.13f, 0.12f), new Vector2(0.2f, 0.17f), Fur, 3);
            Part(_sleepy, SpriteKit.InkTriangle, new Vector2(0.1f, 0.18f), new Vector2(0.08f, 0.08f), FurDark, 2);
            Part(_sleepy, SpriteKit.InkTriangle, new Vector2(0.19f, 0.18f), new Vector2(0.08f, 0.08f), FurDark, 2);
            Part(_sleepy, SpriteKit.InkLimb, new Vector2(-0.04f, 0.05f), new Vector2(0.07f, 0.34f), FurDark, 4).transform.localRotation = Quaternion.Euler(0, 0, 80);
            for (int i = 0; i < 2; i++) Part(_sleepy, SpriteKit.Dot, new Vector2(0.1f + i * 0.06f, 0.12f), new Vector2(0.035f, 0.008f), Painter.Ink, 5);
            _sleepy.gameObject.SetActive(false);
        }

        static Transform Node(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static SpriteRenderer Part(Transform bone, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(sprite.name);
            go.transform.SetParent(bone, false);
            go.transform.localPosition = pos;
            var b = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        // ---------------- Brain ----------------

        void Update()
        {
            float dt = Time.deltaTime;
            _timer -= dt;

            if (_hopT >= 0f)
            {
                _hopT += dt / 0.45f;
                float t = Mathf.Clamp01(_hopT);
                transform.position = Vector3.Lerp(_hopFrom, _hopTo, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.45f;
                if (t >= 1f) _hopT = -1f;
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
            if (sunny && r < 0.35f) Go(new Vector3(1.6f, 0, 1.9f), State.Napping);              // sunbeam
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
                    Hop(_dir.Room.WindowSill);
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
        }

        void HopDown()
        {
            _onSill = false;
            var down = _dir.Room.WindowSill + new Vector3(0.3f, 0, -0.5f);
            down.y = 0f;
            Hop(down);
            _state = State.Deciding;
            _timer = 0.8f;
            Invoke(nameof(Land), 0.5f);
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

        bool IsInSunbeam() => (transform.position - new Vector3(1.6f, 0, 1.9f)).sqrMagnitude < 0.5f;

        void SetCurled(bool curled)
        {
            _sleepy.gameObject.SetActive(curled);
            _body.gameObject.SetActive(!curled);
        }

        void Animate(float dt, float speed)
        {
            float t = Time.time;
            if (speed > 0.1f)
            {
                _phase += dt * (8f + speed * 6f);
                for (int i = 0; i < 4; i++) _legs[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_phase + (i % 2) * Mathf.PI + (i / 2) * 1.2f) * 32f);
                _body.localPosition = new Vector3(0, 0.17f + Mathf.Abs(Mathf.Sin(_phase)) * 0.015f, 0);
            }
            else
            {
                for (int i = 0; i < 4; i++) _legs[i].localRotation = Quaternion.identity;
                bool sitting = _state is State.Grooming or State.Sill or State.Eating;
                _body.localRotation = Quaternion.Euler(0, 0, sitting ? 18f : 0f);
                _body.localPosition = new Vector3(0, sitting ? 0.14f : 0.17f, 0);
            }

            float wag = _state == State.Sill ? 30f : 14f;
            for (int i = 0; i < _tailSegs.Length; i++)
                _tailSegs[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? 35f : 0f) + Mathf.Sin(t * (_state == State.Sill ? 4f : 2f) + i * 0.7f) * wag);

            float headBob = _state == State.Grooming ? Mathf.Sin(t * 8f) * 14f - 20f : _state == State.Eating ? -35f + Mathf.Sin(t * 10f) * 6f : Mathf.Sin(t * 0.8f) * 4f;
            _head.localRotation = Quaternion.Euler(0, 0, headBob);

            if (Time.time > _nextBlink) { _blinkUntil = Time.time + 0.14f; _nextBlink = Time.time + Random.Range(2f, 6f); }
            bool closed = Time.time < _blinkUntil || _state == State.Grooming;
            _eyes.localScale = new Vector3(1f, closed ? 0.15f : 1f, 1f);
        }

        // ---------------- Petting ----------------

        public string Prompt(RoomOccupant who) => _state == State.Napping ? $"Pet {CatName} (sleeping)" : $"Pet {CatName}";
        public Vector3 InteractPosition => transform.position;
        public float InteractRadius => 1.2f;
        public bool CanInteract(RoomOccupant who) => who.Spot == null && !_onSill && _hopT < 0f;

        public void Interact(RoomOccupant who)
        {
            who.Motor.FaceNow(transform.position - who.transform.position);
            who.Anim.PlayOneShot(CharacterPose.Wave, 1f);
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

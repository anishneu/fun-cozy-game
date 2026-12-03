using CozyGame.Characters;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Small utility AI for an NPC friend. Four needs (energy, fun, coffee, social) slowly
    /// drop; the friend picks the free spot that helps most, walks there, uses it, chats,
    /// and eventually heads home through the front door.
    /// </summary>
    public sealed class NpcFriendBrain : MonoBehaviour, IInteractable, IHighlight
    {
        enum State { Arriving, Deciding, Walking, Using, Wandering, Leaving }

        public RoomOccupant Occupant { get; private set; }
        public float StayRemaining;
        public bool InvitedToPlay = true;

        public bool IsLeaving => _state == State.Leaving;
        public bool IsArriving => _state == State.Arriving;
        /// <summary>Current activity (for diagnostics).</summary>
        public string StateName => _state.ToString();
        /// <summary>How many times a walk to a spot was blocked and given up (diagnostics).</summary>
        public int BlockedWalks { get; private set; }

        LobbyDirector _dir;
        State _state;
        ActivitySpot _target, _avoid;
        float _avoidUntil, _timer, _chatTimer, _lookUntil;
        bool _lookOverride;
        bool _exiting;
        float _energy, _fun, _coffee, _social;

        public void Init(LobbyDirector dir, RoomOccupant occupant, float stay, bool arriveThroughDoor)
        {
            _dir = dir;
            Occupant = occupant;
            StayRemaining = stay;
            _energy = Random.Range(0.4f, 0.9f);
            _fun = Random.Range(0.3f, 0.8f);
            _coffee = Random.Range(0.3f, 0.9f);
            _social = Random.Range(0.3f, 0.8f);
            _chatTimer = Random.Range(6f, 15f);

            if (arriveThroughDoor)
            {
                _state = State.Arriving;
                Occupant.Ghost(true);
                _dir.Room.Door.OpenFor(2.5f);
                Occupant.Steering.SetDestination(_dir.Room.Door.Inside);
            }
            else
            {
                _state = State.Deciding;
                _timer = Random.Range(0.2f, 1.5f);
            }
        }

        /// <summary>Put the friend straight into a spot (used when the room is first populated).</summary>
        public void StartIn(ActivitySpot spot)
        {
            if (!spot.TryReserve(Occupant)) return;
            _target = spot;
            Occupant.Occupy(spot);
            _state = State.Using;
            _timer = Random.Range(spot.DurationRange.x, spot.DurationRange.y);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            StayRemaining -= dt;
            _energy = Mathf.Clamp01(_energy - 0.004f * dt);
            _fun = Mathf.Clamp01(_fun - 0.008f * dt);
            _coffee = Mathf.Clamp01(_coffee - 0.006f * dt);
            _social = Mathf.Clamp01(_social - 0.006f * dt);
            if (_lookOverride && Time.time > _lookUntil)
            {
                // Glance over: return to what the spot looks at (the TV, the window) or straight ahead.
                _lookOverride = false;
                Occupant.Anim.LookAt = Occupant.Spot != null ? Occupant.Spot.LookTarget : null;
            }

            switch (_state)
            {
                case State.Arriving:
                    if (Occupant.Steering.Arrived)
                    {
                        Occupant.Ghost(false);
                        Occupant.SayTopic(DialogueTopic.Greeting);
                        _state = State.Deciding;
                        _timer = 1.2f;
                    }
                    break;

                case State.Deciding:
                    _timer -= dt;
                    if (_timer > 0) break;
                    if (StayRemaining <= 0) { BeginLeaving(); break; }
                    Decide();
                    break;

                case State.Walking:
                    if (_target == null || _target.ReservedBy != Occupant)
                    {
                        Occupant.Steering.Stop();
                        _state = State.Deciding;
                        _timer = 0.5f;
                        break;
                    }
                    if (Occupant.Steering.Arrived && Occupant.Steering.GaveUp
                        && Vector3.Distance(transform.position, _target.Approach) > 0.7f)
                    {
                        // Blocked on the way: don't pop into the seat from across the room. Pick something else.
                        BlockedWalks++;
                        _target.CancelReservation(Occupant);
                        _avoid = _target;
                        _avoidUntil = Time.time + 12f;
                        _target = null;
                        _state = State.Deciding;
                        _timer = Random.Range(0.3f, 0.8f);
                        break;
                    }
                    if (Occupant.Steering.Arrived)
                    {
                        Occupant.Occupy(_target);
                        _state = State.Using;
                        _timer = Random.Range(_target.DurationRange.x, _target.DurationRange.y);
                        OnStartUsing(_target);
                    }
                    break;

                case State.Using:
                    if (Occupant.Spot == null) { _state = State.Deciding; break; }
                    Satisfy(Occupant.Spot, dt);
                    _timer -= dt;
                    MaybeChat(dt);
                    if (_timer <= 0 || StayRemaining <= 0) FinishUsing();
                    break;

                case State.Wandering:
                    MaybeChat(dt);
                    if (Occupant.Steering.Arrived)
                    {
                        _timer -= dt;
                        if (_timer <= 0) _state = State.Deciding;
                    }
                    break;

                case State.Leaving:
                    if (!_exiting && Occupant.Steering.Arrived)
                    {
                        _exiting = true;
                        Occupant.Ghost(true);
                        _dir.Room.Door.OpenFor(2.5f);
                        Occupant.Steering.SetDestination(_dir.Room.Door.Outside);
                    }
                    else if (_exiting && Occupant.Steering.Arrived)
                    {
                        _dir.OnFriendLeft(this);
                    }
                    break;
            }
        }

        void Decide()
        {
            ActivitySpot best = null;
            float bestScore = 0.05f;
            foreach (var s in _dir.Room.Spots)
            {
                float score = Score(s);
                if (score > bestScore) { bestScore = score; best = s; }
            }

            if (best != null && best.TryReserve(Occupant))
            {
                _target = best;
                Occupant.Steering.SetDestination(best.Approach);
                _state = State.Walking;
            }
            else
            {
                Occupant.Steering.SetDestination(_dir.Room.RandomWanderPoint());
                _state = State.Wandering;
                _timer = Random.Range(3f, 7f);
            }
        }

        float Score(ActivitySpot s)
        {
            if (!s.IsFree) return -1f;
            if (s == _avoid && Time.time < _avoidUntil) return -1f;
            if (s.Kind == SpotKind.Coffee && Occupant.HasCoffee) return -1f;
            if (s.Kind == SpotKind.Nap && _energy > 0.3f) return -1f;

            float score = (1 - _energy) * s.Energy + (1 - _fun) * s.Fun + (1 - _coffee) * s.Coffee
                          + (1 - _social) * (s.Social + 0.4f * _dir.NeighborCount(s));
            if (Occupant.Friend != null && Occupant.Friend.favoriteSpot == s.Kind) score += 0.25f;
            score += Random.value * 0.2f;
            score -= Vector3.Distance(transform.position, s.Approach) * 0.02f;
            return score;
        }

        void Satisfy(ActivitySpot s, float dt)
        {
            const float rate = 0.03f;
            _energy = Mathf.Clamp01(_energy + s.Energy * rate * dt);
            _fun = Mathf.Clamp01(_fun + s.Fun * rate * dt);
            _coffee = Mathf.Clamp01(_coffee + s.Coffee * rate * 4f * dt);
            _social = Mathf.Clamp01(_social + (s.Social + 0.3f * _dir.NeighborCount(s)) * rate * dt);
        }

        void OnStartUsing(ActivitySpot s)
        {
            if (Random.value > (s.Kind == SpotKind.Window ? 0.8f : 0.35f)) return;
            switch (s.Kind)
            {
                case SpotKind.Coffee: Occupant.SayTopic(DialogueTopic.Coffee); break;
                case SpotKind.TvCushion: Occupant.SayTopic(DialogueTopic.Tv); break;
                case SpotKind.Window: Occupant.SayTopic(DialogueTopic.Weather, situation: _dir.Weather != null ? _dir.Weather.Current.ToString() : null); break;
            }
        }

        void FinishUsing()
        {
            var s = Occupant.Spot;
            if (s != null && s.Kind == SpotKind.Coffee)
            {
                Occupant.HasCoffee = true;
                Occupant.CoffeeUntil = Time.time + 45f;
                _coffee = 1f;
            }
            Occupant.Vacate();
            _avoid = s;
            _avoidUntil = Time.time + 20f;
            _target = null;
            _state = State.Deciding;
            _timer = Random.Range(0.3f, 1.2f);
        }

        void MaybeChat(float dt)
        {
            _chatTimer -= dt;
            if (_chatTimer > 0) return;
            float chattiness = Occupant.Friend != null ? Occupant.Friend.chattiness : 0.5f;
            _chatTimer = Random.Range(12f, 30f) / (0.5f + chattiness);

            var other = _dir.NearestOccupant(Occupant, 2.8f);
            if (other == null) return;
            if (other.IsPlayer && _dir.PlayerController.IsSleeping)
            {
                Occupant.SayTopic(DialogueTopic.PlayerSleeping);
                return;
            }
            LookAt(other.transform.position + Vector3.up, 3f);
            Occupant.SayTopic(other.IsPlayer ? DialogueTopic.SmallTalk : DialogueTopic.Chat, other.DisplayName);
            _social = Mathf.Clamp01(_social + 0.2f);
        }

        public void LookAt(Vector3 point, float seconds)
        {
            Occupant.Anim.LookAt = point;
            _lookUntil = Time.time + seconds;
            _lookOverride = true;
        }

        /// <summary>Someone (usually the player) needs this friend's spot.</summary>
        public void RequestYield()
        {
            if (_state == State.Using)
            {
                Occupant.SayTopic(DialogueTopic.Yield);
                FinishUsing();
            }
            else if (_target != null)
            {
                _target.CancelReservation(Occupant);
                _target = null;
                Occupant.Steering.Stop();
                _state = State.Deciding;
                _timer = 0.5f;
            }
        }

        public void LeaveSoon(float seconds) => StayRemaining = Mathf.Min(StayRemaining, seconds);

        void BeginLeaving()
        {
            if (Occupant.Spot != null) Occupant.Vacate();
            if (_target != null) { _target.CancelReservation(Occupant); _target = null; }
            Occupant.SayTopic(DialogueTopic.Goodbye);
            Occupant.Steering.SetDestination(_dir.Room.Door.Inside);
            _state = State.Leaving;
            _exiting = false;
        }

        public void ReactToEmote(CharacterPose pose)
        {
            if (Random.value < 0.5f) return;
            if (Occupant.Spot == null || Occupant.Anim.Pose is CharacterPose.Sit or CharacterPose.FloorSit)
                Occupant.Anim.PlayOneShot(pose == CharacterPose.Dance && Occupant.Spot == null ? CharacterPose.Dance : CharacterPose.Wave, 1.6f);
            if (Random.value < 0.4f) Occupant.SayTopic(DialogueTopic.Emote);
        }

        // ---- IInteractable (talk to this friend) ----

        public string Prompt(RoomOccupant who) => $"Talk to {Occupant.DisplayName}";
        public Vector3 InteractPosition => transform.position;
        public Bounds HighlightBounds => Occupant != null && Occupant.Visual != null && Occupant.Visual.FrameRenderer != null
            ? Occupant.Visual.FrameRenderer.bounds : new Bounds(transform.position + Vector3.up * 0.8f, new Vector3(0.6f, 1.6f, 0.1f));
        public bool IsCreature => true;
        public float InteractRadius => 1.6f;
        public bool CanInteract(RoomOccupant who) => _state != State.Leaving && _state != State.Arriving && who.Spot == null;
        public void Interact(RoomOccupant who) => _dir.Ui.OpenFriendMenu(this);
    }
}

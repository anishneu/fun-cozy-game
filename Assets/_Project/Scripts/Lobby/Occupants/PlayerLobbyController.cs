using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Local player in the lobby: walking, interacting, emotes, and drowsiness.
    /// Staying in the lobby makes you sleepy (faster when sitting or idle). When drowsiness
    /// reaches 1 the character walks to the sofa and naps. Any input wakes them up.
    /// </summary>
    public sealed class PlayerLobbyController : MonoBehaviour
    {
        public float Drowsiness;
        public IInteractable Focus { get; private set; }
        public bool IsSleeping => _me.Spot != null && _me.Spot.Kind == SpotKind.Nap;
        public bool IsDozingOff => _autoWalking;

        RoomOccupant _me;
        LobbyDirector _dir;
        LobbyConfig _cfg;
        bool _yawned, _autoWalking;
        float _coffeeTimer;
        WorldLabel _zzz;

        public void Init(LobbyDirector dir, RoomOccupant me, float drowsiness)
        {
            _dir = dir;
            _me = me;
            _cfg = dir.Config;
            Drowsiness = drowsiness;
            _yawned = drowsiness >= _cfg.yawnAt;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var move = GameInput.MoveValue;
            bool pressedInteract = GameInput.Pressed(GameInput.Interact);
            bool anyInput = move.sqrMagnitude > 0.05f || pressedInteract
                            || GameInput.Pressed(GameInput.Emote1) || GameInput.Pressed(GameInput.Emote2) || GameInput.Pressed(GameInput.Emote3);
            Focus = null;

            if (IsSleeping)
            {
                Drowsiness = Mathf.Max(0f, Drowsiness - dt / Mathf.Max(1f, _cfg.sleepRecoverSeconds));
                if (_zzz != null) _zzz.SetText(new string('z', 1 + (int)(Time.time * 2f) % 3) + "Z");
                if (anyInput) WakeUp();
                return;
            }

            if (_autoWalking)
            {
                if (anyInput)
                {
                    _autoWalking = false;
                    _me.Steering.Stop();
                    _dir.Room.NapSpot.CancelReservation(_me);
                    Drowsiness = _cfg.yawnAt;
                    _yawned = false;
                    Toasts.Show("You shake off the sleepiness... for now.");
                }
                else if (_me.Steering.Arrived)
                {
                    _autoWalking = false;
                    FallAsleep();
                }
                return;
            }

            if (_me.Spot != null)
            {
                if (_me.Spot.Kind == SpotKind.Coffee)
                {
                    _coffeeTimer -= dt;
                    if (_coffeeTimer <= 0f)
                    {
                        _me.HasCoffee = true;
                        _me.CoffeeUntil = Time.time + 60f;
                        _me.Vacate();
                        Toasts.Show("You made a warm cup of coffee. Sit down to sip it.");
                    }
                }
                else if (move.sqrMagnitude > 0.3f || pressedInteract)
                {
                    _me.Vacate();
                }
            }
            else
            {
                _me.Motor.DesiredMove = new Vector3(move.x, 0, move.y);
                _me.Motor.Run = GameInput.GameplayAllowed && GameInput.Sprint.IsPressed();
                Focus = _dir.FindInteractable(_me);
                if (pressedInteract && Focus != null) Focus.Interact(_me);
            }

            if (GameInput.Pressed(GameInput.Emote1)) Emote(CharacterPose.Wave);
            if (GameInput.Pressed(GameInput.Emote2)) Emote(CharacterPose.Cheer);
            if (GameInput.Pressed(GameInput.Emote3) && _me.Spot == null) Emote(CharacterPose.Dance);

            UpdateDrowsiness(dt, move);
        }

        void UpdateDrowsiness(float dt, Vector2 move)
        {
            if (GameInput.GameplayBlockers > 0) return; // menus don't make you sleepy
            float mult = _me.Spot != null ? _cfg.sittingMultiplier
                : move.sqrMagnitude > 0.05f ? _cfg.walkingMultiplier
                : _cfg.idleMultiplier;
            Drowsiness += dt / Mathf.Max(10f, _cfg.secondsUntilSleepy) * mult;

            if (!_yawned && Drowsiness >= _cfg.yawnAt)
            {
                _yawned = true;
                _me.Say("*yaaawn* ...getting sleepy.");
            }
            if (Drowsiness >= 1f) StartDozingOff();
        }

        public void OnSpotStarted(ActivitySpot spot)
        {
            if (spot.Kind == SpotKind.Coffee) { _coffeeTimer = 3f; Audio.Play(Sfx.Coffee); }
            if (spot.Kind == SpotKind.Nap) BeginSleepVisuals();
        }

        void StartDozingOff()
        {
            var nap = _dir.Room.NapSpot;
            if (_me.Spot != null) _me.Vacate();
            _dir.ClearSpotFor(_me, nap);
            nap.TryReserve(_me);
            _me.Steering.SetDestination(nap.Approach);
            _autoWalking = true;
            _me.Say("So... sleepy...");
        }

        void FallAsleep()
        {
            var nap = _dir.Room.NapSpot;
            _dir.ClearSpotFor(_me, nap);
            if (nap.ReservedBy != _me && !nap.TryReserve(_me))
            {
                Drowsiness = _cfg.yawnAt; // someone grabbed the sofa; try again later
                _yawned = false;
                return;
            }
            _me.Occupy(nap);
            BeginSleepVisuals();
        }

        void BeginSleepVisuals()
        {
            _zzz?.Remove();
            _zzz = WorldUI.Instance.Add(_me.transform, new Vector3(0.6f, 1.3f, 0), "zZ", 30, color: new Color(0.8f, 0.85f, 1f), pill: false);
            _dir.OnPlayerFellAsleep();
        }

        void WakeUp()
        {
            _me.Vacate();
            _zzz?.Remove();
            _zzz = null;
            Drowsiness = Mathf.Min(Drowsiness, 0.2f);
            _yawned = false;
            _me.Anim.PlayOneShot(CharacterPose.Cheer, 0.7f);
            _dir.OnPlayerWoke();
        }

        void Emote(CharacterPose pose)
        {
            _me.Anim.PlayOneShot(pose, pose == CharacterPose.Dance ? 3f : 1.6f);
            _dir.OnPlayerEmote(pose);
        }

        void OnDestroy() => _zzz?.Remove();
    }
}

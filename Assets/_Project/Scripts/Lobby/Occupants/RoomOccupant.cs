using System;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Anyone in the drawing room: the local player, an NPC friend, or (Phase 5) a remote player.
    /// Owns the character body and handles sitting down and getting up.
    /// </summary>
    public sealed class RoomOccupant : MonoBehaviour
    {
        public string Id;
        public string DisplayName;
        public bool IsPlayer;
        public FriendDefinition Friend;

        public CharacterVisual Visual { get; private set; }
        public CharacterAnimator Anim { get; private set; }
        public CharacterMotor Motor { get; private set; }
        public AgentSteering Steering { get; private set; }
        public ActivitySpot Spot { get; private set; }

        public bool HasCoffee;
        public float CoffeeUntil;

        WorldLabel _nameTag;

        /// <summary>Rename (the player changed their name in Settings).</summary>
        public void SetName(string name)
        {
            DisplayName = name;
            _nameTag?.SetText(name);
        }

        public static RoomOccupant Spawn(Transform parent, string id, string displayName, CharacterAppearance look,
            Vector3 position, Quaternion rotation, bool isPlayer, FriendDefinition friend = null)
        {
            var go = new GameObject((isPlayer ? "Player: " : "Friend: ") + displayName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);

            var o = go.AddComponent<RoomOccupant>();
            o.Id = id;
            o.DisplayName = displayName;
            o.IsPlayer = isPlayer;
            o.Friend = friend;
            o.Visual = CharacterVisual.Create(go.transform, look);
            o.Anim = go.AddComponent<CharacterAnimator>();
            o.Anim.Visual = o.Visual;
            o.Motor = CharacterMotor.Add(go, o.Visual.TotalHeight, 0.28f);
            o.Motor.walkSpeed = 1.8f;   // an easy stroll: about 3 steps a second
            o.Motor.runSpeed = 3.8f;
            o.Steering = AgentSteering.Add(go, o.Motor);
            o._nameTag = WorldUI.Instance.Add(go.transform, Vector3.up * (o.Visual.TotalHeight + 0.25f), displayName, 16, color: Color.white);
            return o;
        }

        void Update()
        {
            Anim.Speed = Motor.PlanarSpeed;
            if (HasCoffee && Time.time > CoffeeUntil)
            {
                HasCoffee = false;
                if (Anim.Pose == CharacterPose.Drink) Anim.Pose = CharacterPose.Sit;
            }
            if (_nameTag != null) _nameTag.Offset = Vector3.up * (HeadHeight + 0.25f);
            // Outside the back wall (on the porch) draw behind the wall so you only see them through the doorway.
            Visual.SortingOrder = transform.position.z > 3.3f ? -200 : 0;
        }

        float HeadHeight
        {
            get
            {
                if (Spot == null) return Visual.TotalHeight;
                if (Spot.Kind == SpotKind.Nap) return Spot.SeatHeight + 0.55f;
                // on the sofa the body sinks into the cushion a little: without this the name hung well above the head
                if (Spot.Pose is CharacterPose.Sit) return Visual.TotalHeight - Visual.HipHeight + Spot.SeatHeight - 0.12f;
                if (Spot.Pose is CharacterPose.FloorSit) return Visual.TotalHeight - Visual.HipHeight + Spot.SeatHeight;
                return Visual.TotalHeight;
            }
        }

        public void Occupy(ActivitySpot spot)
        {
            if (Spot != null) Vacate();
            Steering.Stop();
            Spot = spot;
            spot.SetOccupant(this);
            Motor.Frozen = true;
            Motor.SetCollision(false);
            transform.SetPositionAndRotation(spot.transform.position, spot.transform.rotation);
            Anim.SeatHeight = spot.SeatHeight;
            Anim.Pose = spot.Pose == CharacterPose.Sit && HasCoffee ? CharacterPose.Drink : spot.Pose;
            Anim.LookAt = spot.LookTarget;
        }

        public void Vacate()
        {
            if (Spot == null) return;
            var s = Spot;
            s.ClearOccupant(this);
            Spot = null;
            RuntimeNavMesh.Snap(s.Approach, out var standAt);
            transform.position = standAt;
            Motor.SetCollision(true);
            Motor.Frozen = false;
            Anim.Pose = CharacterPose.Idle;
            Anim.LookAt = null;
        }

        /// <summary>Turn collision off/on, e.g. to walk through the front doorway.</summary>
        public void Ghost(bool on)
        {
            Motor.SetCollision(!on);
            Motor.Frozen = false;
        }

        public void Say(string text, float seconds = 3.5f)
        {
            if (string.IsNullOrEmpty(text)) return;
            WorldUI.Instance.Say(transform, Vector3.up * (HeadHeight + 0.55f), text, seconds);
            // Mouth moves for about as long as it takes to say the line.
            float talk = Mathf.Clamp(0.4f + text.Length * 0.055f, 0.6f, seconds);
            Anim?.Talk(talk);
            // Friends nearby turn to look at whoever is speaking.
            var dir = LobbyDirector.Instance;
            if (dir == null) return;
            var head = transform.position + Vector3.up * HeadHeight;
            foreach (var f in dir.Friends)
            {
                if (f == null || f.Occupant == null || f.Occupant == this) continue;
                if ((f.Occupant.transform.position - transform.position).sqrMagnitude > 9f) continue;
                f.LookAt(head, talk + 0.8f);
            }
        }

        public async void SayTopic(DialogueTopic topic, string listener = null, string situation = null)
        {
            try
            {
                var service = Services.Get<IDialogueService>();
                var line = await service.GetLineAsync(new DialogueRequest
                {
                    friend = Friend,
                    speakerName = DisplayName,
                    listenerName = listener ?? LobbyDirector.Instance?.PlayerName,
                    topic = topic,
                    situation = situation,
                });
                if (this != null) Say(line);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Dialogue] {DisplayName}: {e.Message}");
            }
        }

        void OnDestroy()
        {
            if (Spot != null) Spot.ClearOccupant(this);
            _nameTag?.Remove();
        }
    }
}

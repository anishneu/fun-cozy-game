using System.Collections.Generic;
using CozyGame.Characters;
using UnityEngine;

namespace CozyGame.Lobby
{
    public enum SpotKind { Seat, Nap, Coffee, Window, TvCushion }

    /// <summary>Something in the room a player or NPC can walk up to and press E on.</summary>
    public interface IInteractable
    {
        string Prompt(RoomOccupant who);
        Vector3 InteractPosition { get; }
        float InteractRadius { get; }
        bool CanInteract(RoomOccupant who);
        void Interact(RoomOccupant who);
    }

    /// <summary>
    /// Something the interact highlight can frame when you're next to it: its world bounds, and
    /// whether it's a creature (a ring at its feet, the prompt beside it) or furniture (corners
    /// around it, the prompt above it).
    /// </summary>
    public interface IHighlight
    {
        Bounds HighlightBounds { get; }
        bool IsCreature { get; }
    }

    /// <summary>
    /// A "smart object" spot: sofa seat, nap, coffee machine, window, TV cushion.
    /// Holds capacity (one occupant or reservation), the pose to play, how long NPCs
    /// stay, and which needs it restores. A Nap spot spans two sofa seats.
    /// </summary>
    public sealed class ActivitySpot : MonoBehaviour, IInteractable, IHighlight
    {
        public SpotKind Kind;
        /// <summary>Where the spot's furniture is (the highlight frames it).</summary>
        public Bounds Highlight;
        public Bounds HighlightBounds => Highlight;
        public bool IsCreature => false;
        public string Label;
        public CharacterPose Pose = CharacterPose.Sit;
        public float SeatHeight = 0.48f;
        public Vector3 Approach;
        public Vector2 DurationRange = new(15f, 30f);
        public Vector3? LookTarget;

        [Header("Needs restored (weights)")]
        public float Energy, Fun, Coffee, Social;

        public ActivitySpot NapParent;
        public readonly List<ActivitySpot> NapSeats = new();

        public RoomOccupant Occupant { get; private set; }
        public RoomOccupant ReservedBy { get; private set; }

        public bool IsTaken => Occupant != null || ReservedBy != null;

        public bool IsFree
        {
            get
            {
                if (IsTaken) return false;
                if (NapParent != null && NapParent.IsTaken) return false;
                foreach (var s in NapSeats) if (s.IsTaken) return false;
                return true;
            }
        }

        public bool TryReserve(RoomOccupant who)
        {
            if (!IsFree) return false;
            ReservedBy = who;
            return true;
        }

        public void CancelReservation(RoomOccupant who)
        {
            if (ReservedBy == who) ReservedBy = null;
        }

        public void SetOccupant(RoomOccupant who)
        {
            Occupant = who;
            ReservedBy = null;
        }

        public void ClearOccupant(RoomOccupant who)
        {
            if (Occupant == who) Occupant = null;
            if (ReservedBy == who) ReservedBy = null;
        }

        /// <summary>Everyone who would have to move so that <paramref name="who"/> can use this spot.</summary>
        public void CollectBlockers(RoomOccupant who, List<RoomOccupant> into)
        {
            void Add(ActivitySpot s)
            {
                if (s == null) return;
                if (s.Occupant != null && s.Occupant != who && !into.Contains(s.Occupant)) into.Add(s.Occupant);
                if (s.ReservedBy != null && s.ReservedBy != who && !into.Contains(s.ReservedBy)) into.Add(s.ReservedBy);
            }
            Add(this);
            Add(NapParent);
            foreach (var s in NapSeats) Add(s);
        }

        // ---- IInteractable ----

        public Vector3 InteractPosition => Approach;
        public float InteractRadius => 1.1f;

        public string Prompt(RoomOccupant who)
        {
            var blockers = new List<RoomOccupant>();
            CollectBlockers(who, blockers);
            if (blockers.Count > 0 && !blockers[0].IsPlayer)
                return $"Ask {blockers[0].DisplayName} to scoot over";
            return Kind switch
            {
                SpotKind.Seat => "Sit down",
                SpotKind.Nap => "Take a nap",
                SpotKind.Coffee => "Make coffee",
                SpotKind.Window => "Look outside",
                SpotKind.TvCushion => "Sit by the TV",
                _ => Label,
            };
        }

        public bool CanInteract(RoomOccupant who) => who.Spot == null;

        public void Interact(RoomOccupant who) => LobbyDirector.Instance.PlayerUseSpot(who, this);
    }
}

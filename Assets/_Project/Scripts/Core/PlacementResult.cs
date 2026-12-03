using UnityEngine;

namespace StackReplica
{
    public enum PlacementKind
    {
        Placed,   // landed with an overhang that was cut off
        Perfect,  // landed inside the tolerance and snapped
        Missed    // did not overlap the tower: game over
    }

    /// <summary>
    /// What happened when the player tapped. Sent to every feedback system
    /// (audio, camera, colour, UI) through GameManager.BlockPlaced.
    /// </summary>
    public readonly struct PlacementResult
    {
        public readonly PlacementKind Kind;
        public readonly int Combo;          // perfects in a row, 0 if not perfect
        public readonly Vector3 Position;   // centre of the slab after placing
        public readonly Vector3 Size;       // scale of the slab after placing
        public readonly float TowerTopY;    // height of the tower top after placing

        public PlacementResult(PlacementKind kind, int combo, Vector3 position, Vector3 size, float towerTopY)
        {
            Kind = kind;
            Combo = combo;
            Position = position;
            Size = size;
            TowerTopY = towerTopY;
        }

        public bool Perfect => Kind == PlacementKind.Perfect;
        public bool Missed => Kind == PlacementKind.Missed;
    }
}

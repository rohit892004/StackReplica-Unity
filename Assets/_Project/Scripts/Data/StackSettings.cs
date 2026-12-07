using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Every tuning number in the game lives here, so feel can be changed in the
    /// Inspector without touching code. No logic except tiny pure helpers.
    /// </summary>
    [CreateAssetMenu(fileName = "StackSettings", menuName = "Stack Replica/Stack Settings")]
    public class StackSettings : ScriptableObject
    {
        [Header("Block size (metres)")]
        [Tooltip("Width (x) and depth (z) of the first slab. Slabs never regrow past this.")]
        public Vector2 baseSize = new Vector2(3f, 3f);
        public float blockHeight = 0.3f;
        [Tooltip("Height of the pillar the tower stands on (purely visual).")]
        public float basePillarHeight = 6f;

        [Header("Movement")]
        [Tooltip("How far from the tower centre a new slab starts and turns around.")]
        public float spawnDistance = 5f;
        // Source of truth for base slab speed; LevelConfig multiplies this per level via speedMultiplier.
        [Tooltip("Slab speed at score 0, in metres per second.")]
        public float startSpeed = 2.6f;
        [Tooltip("Extra speed added for every block placed.")]
        public float speedPerBlock = 0.03f;
        public float maxSpeed = 5f;

        [Header("Placement rules")]
        // Source of truth for base (Level 1) perfect tolerance; LevelConfig scales this via toleranceMultiplier.
        [Tooltip("If the slab lands within this distance of the one below, it snaps: a PERFECT.")]
        public float perfectTolerance = 0.08f;
        [Tooltip("Overlap smaller than this counts as a miss (avoids paper-thin slabs).")]
        public float minOverlap = 0.02f;
        [Tooltip("Perfects in a row needed before the slab starts growing back.")]
        public int regrowAfterPerfects = 6;
        [Tooltip("How much the slab grows on each perfect after the threshold.")]
        public float regrowAmount = 0.1f;

        [Header("Colour")]
        [Range(0f, 0.1f)] public float hueStepPerBlock = 4f / 360f;
        [Range(0f, 1f)] public float blockSaturation = 0.55f;
        [Range(0f, 1f)] public float blockValue = 0.95f;
        [Range(0f, 1f)] public float backgroundHueOffset = 0.08f;
        [Range(0f, 1f)] public float backgroundSaturation = 0.35f;
        [Range(0f, 1f)] public float backgroundValue = 0.85f;
        public float colourBlendTime = 0.4f;

        [Header("Camera")]
        [Tooltip("World units visible left and right of the tower centre (portrait).")]
        public float cameraHalfWidth = 4.2f;
        [Tooltip("Smallest orthographic size, used on wide (landscape/PC) screens.")]
        public float cameraMinSize = 5f;
        [Tooltip("How far above the tower top the camera aims while playing.")]
        public float cameraLookAhead = 1.5f;
        public float cameraFollowTime = 0.25f;
        public float gameOverZoomTime = 0.8f;
        public float gameOverPadding = 2f;

        [Header("Feedback")]
        [Tooltip("How far the perfect ring expands, in metres.")]
        public float ringGrow = 0.6f;
        public float ringDuration = 0.35f;
        public float popupDuration = 0.7f;
        [Tooltip("Seconds before a falling piece is returned to the pool.")]
        public float debrisLifetime = 3f;
        [Tooltip("Ignore taps for this long after game over, so a late tap does not restart instantly.")]
        public float restartDelay = 0.6f;

        [Header("Audio")]
        [Tooltip("Frequency of the first perfect note (C5).")]
        public float perfectBaseFrequency = 523.25f;
        [Tooltip("Notes in the rising scale; after the last one the top note repeats.")]
        public int perfectNoteCount = 15;
        [Range(0f, 1f)] public float volume = 0.6f;

        /// <summary>Slab speed for the given number of placed blocks.</summary>
        public float SpeedFor(int placedBlocks)
        {
            return Mathf.Min(startSpeed + speedPerBlock * placedBlocks, maxSpeed);
        }
    }
}

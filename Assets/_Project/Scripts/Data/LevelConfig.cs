using System;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Tuning data for endless levels: score thresholds, speed multipliers,
    /// perfect tolerances, and the hue jump on level up.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Stack Replica/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Serializable]
        public struct LevelEntry
        {
            public int scoreToReach;
            // Multiplies StackSettings.SpeedFor() (StackSettings.startSpeed/maxSpeed is the source of truth).
            public float speedMultiplier;
            // Multiplies StackSettings.perfectTolerance (StackSettings is the Level 1 source of truth).
            public float toleranceMultiplier;
        }

        [Header("Defined levels")]
        public LevelEntry[] levels =
        {
            new LevelEntry { scoreToReach = 0,  speedMultiplier = 1.00f, toleranceMultiplier = 1.00f },
            new LevelEntry { scoreToReach = 10, speedMultiplier = 1.15f, toleranceMultiplier = 0.875f },
            new LevelEntry { scoreToReach = 25, speedMultiplier = 1.30f, toleranceMultiplier = 0.75f },
            new LevelEntry { scoreToReach = 45, speedMultiplier = 1.45f, toleranceMultiplier = 0.625f },
        };

        [Header("Endless scaling past last defined level")]
        [Tooltip("Blocks needed per level after the last entry in levels.")]
        public int stepAfterLast = 25;
        public float extraSpeedMultiplierPerLevel = 0.1f;
        public float toleranceMultiplierStepPerLevel = 0.0625f;
        public float minToleranceMultiplier = 0.3125f;

        [Header("Feedback")]
        [Range(0f, 0.5f)]
        [Tooltip("Extra hue jump applied to blocks and background on each level up.")]
        public float levelUpHueShift = 0.08f;

        /// <summary>Returns the 1-based level for a given score.</summary>
        public int LevelForScore(int score)
        {
            if (levels == null || levels.Length == 0) return 1;

            int level = 1;
            for (int i = 0; i < levels.Length; i++)
            {
                if (score >= levels[i].scoreToReach) level = i + 1;
                else break;
            }

            LevelEntry last = levels[levels.Length - 1];
            if (level == levels.Length && score > last.scoreToReach)
            {
                int step = Mathf.Max(1, stepAfterLast);
                level += (score - last.scoreToReach) / step;
            }

            return level;
        }

        /// <summary>Outputs speed multiplier and scaled perfect tolerance from a StackSettings base tolerance.</summary>
        public void DifficultyForLevel(int level, float baseTolerance, out float speedMultiplier, out float perfectTolerance)
        {
            if (levels == null || levels.Length == 0)
            {
                speedMultiplier = 1f;
                perfectTolerance = baseTolerance;
                return;
            }

            int clamped = Mathf.Max(1, level);
            if (clamped <= levels.Length)
            {
                LevelEntry entry = levels[clamped - 1];
                speedMultiplier = entry.speedMultiplier > 0f ? entry.speedMultiplier : 1f;
                float mult = clamped == 1 ? 1f : (entry.toleranceMultiplier > 0f ? entry.toleranceMultiplier : 1f);
                perfectTolerance = baseTolerance * mult;
                return;
            }

            int extra = clamped - levels.Length;
            LevelEntry last = levels[levels.Length - 1];
            float lastSpeed = last.speedMultiplier > 0f ? last.speedMultiplier : 1f;
            float lastMult = last.toleranceMultiplier > 0f ? last.toleranceMultiplier : 1f;
            speedMultiplier = lastSpeed + extra * extraSpeedMultiplierPerLevel;
            float endlessMult = Mathf.Max(minToleranceMultiplier, lastMult - extra * toleranceMultiplierStepPerLevel);
            perfectTolerance = baseTolerance * endlessMult;
        }
    }
}

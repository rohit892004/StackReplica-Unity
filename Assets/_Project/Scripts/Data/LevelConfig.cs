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
            public float speedMultiplier;
            public float perfectTolerance;
        }

        [Header("Defined levels")]
        public LevelEntry[] levels =
        {
            new LevelEntry { scoreToReach = 0,  speedMultiplier = 1.00f, perfectTolerance = 0.08f },
            new LevelEntry { scoreToReach = 10, speedMultiplier = 1.15f, perfectTolerance = 0.07f },
            new LevelEntry { scoreToReach = 25, speedMultiplier = 1.30f, perfectTolerance = 0.06f },
            new LevelEntry { scoreToReach = 45, speedMultiplier = 1.45f, perfectTolerance = 0.05f },
        };

        [Header("Endless scaling past last defined level")]
        [Tooltip("Blocks needed per level after the last entry in levels.")]
        public int stepAfterLast = 25;
        public float extraSpeedMultiplierPerLevel = 0.1f;
        public float toleranceStepPerLevel = 0.005f;
        public float minPerfectTolerance = 0.025f;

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

        /// <summary>Outputs speed multiplier and perfect tolerance for a 1-based level.</summary>
        public void DifficultyForLevel(int level, out float speedMultiplier, out float perfectTolerance)
        {
            if (levels == null || levels.Length == 0)
            {
                speedMultiplier = 1f;
                perfectTolerance = 0.08f;
                return;
            }

            int clamped = Mathf.Max(1, level);
            if (clamped <= levels.Length)
            {
                LevelEntry entry = levels[clamped - 1];
                speedMultiplier = entry.speedMultiplier;
                perfectTolerance = entry.perfectTolerance;
                return;
            }

            int extra = clamped - levels.Length;
            LevelEntry last = levels[levels.Length - 1];
            speedMultiplier = last.speedMultiplier + extra * extraSpeedMultiplierPerLevel;
            perfectTolerance = Mathf.Max(minPerfectTolerance, last.perfectTolerance - extra * toleranceStepPerLevel);
        }
    }
}

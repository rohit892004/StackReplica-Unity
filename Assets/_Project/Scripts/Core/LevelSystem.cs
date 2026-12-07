using System;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Tracks the current level during a run from GameManager score events,
    /// pushes speed/tolerance difficulty to StackBuilder, and raises LevelChanged.
    /// </summary>
    public class LevelSystem : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] LevelConfig config;
        [SerializeField] GameManager game;
        [SerializeField] StackBuilder stack;

        public int CurrentLevel { get; private set; } = 1;

        public event Action<int> LevelChanged;

        void Awake()
        {
            if (settings == null && stack != null) settings = stack.Settings;
            if (settings == null || config == null || game == null || stack == null)
            {
                Debug.LogError("LevelSystem: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            if (game == null) return;
            game.ScoreChanged += HandleScoreChanged;
            game.RunReset += HandleRunReset;
        }

        void OnDisable()
        {
            if (game == null) return;
            game.ScoreChanged -= HandleScoreChanged;
            game.RunReset -= HandleRunReset;
        }

        void HandleRunReset()
        {
            CurrentLevel = 1;
            ApplyDifficulty();
            LevelChanged?.Invoke(CurrentLevel);
        }

        void HandleScoreChanged(int score)
        {
            int newLevel = config.LevelForScore(score);
            if (newLevel == CurrentLevel) return;

            bool leveledUp = newLevel > CurrentLevel;
            CurrentLevel = newLevel;
            SaveSystem.SubmitLevel(CurrentLevel);
            ApplyDifficulty();

            if (leveledUp)
            {
                stack.ShiftHue(config.levelUpHueShift);
            }

            LevelChanged?.Invoke(CurrentLevel);
        }

        void ApplyDifficulty()
        {
            config.DifficultyForLevel(CurrentLevel, settings.perfectTolerance, out float speedMultiplier, out float tolerance);
            stack.SetDifficulty(speedMultiplier, tolerance);
        }
    }
}

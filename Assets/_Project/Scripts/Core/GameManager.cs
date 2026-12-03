using System;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// The referee. Owns the game state, score and pause, turns taps into actions,
    /// and announces what happened through events. It does not draw, play sounds
    /// or move the camera: other components listen to its events and do that.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] StackBuilder stack;
        [SerializeField] TapInput input;
        [SerializeField] MonoBehaviour adServiceComponent;

        public GameState State { get; private set; } = GameState.Menu;
        public bool IsPaused { get; private set; }
        public bool IsInputBlocked { get; private set; }
        public int Score { get; private set; }
        public bool LastRunWasBest { get; private set; }
        public bool CanContinue { get; private set; }
        public bool IsRewardedReady => CanContinue && ads != null && ads.IsRewardedReady;
        public int BestScore => SaveSystem.BestScore;
        public StackBuilder Stack => stack;

        public event Action<GameState> StateChanged;
        public event Action<int> ScoreChanged;
        public event Action<PlacementResult> BlockPlaced;
        public event Action<bool> PauseChanged;
        public event Action<bool> InputBlockedChanged;
        /// <summary>The tower was cleared and a new start colour picked.</summary>
        public event Action RunReset;

        IAdService ads;
        float gameOverTime;

        void Awake()
        {
            if (settings == null || stack == null || input == null)
            {
                Debug.LogError("GameManager: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            ads = adServiceComponent as IAdService ?? new NullAdService();
            Application.targetFrameRate = 60; // Android defaults to 30 fps, which feels sluggish
            SaveSystem.Load();
        }

        void OnEnable()
        {
            if (input == null) return;
            input.Tapped += HandleTap;
            input.BackPressed += HandleBack;
        }

        void OnDisable()
        {
            if (input == null) return;
            input.Tapped -= HandleTap;
            input.BackPressed -= HandleBack;
        }

        void Start()
        {
            GoToMenu();
        }

        // ---------- Input ----------

        void HandleTap()
        {
            if (IsPaused || IsInputBlocked) return;

            switch (State)
            {
                case GameState.Menu:
                case GameState.GameOver:
                    StartGame();
                    break;
                case GameState.Playing:
                    DropBlock();
                    break;
            }
        }

        /// <summary>Android back button (Escape on PC).</summary>
        void HandleBack()
        {
            if (IsInputBlocked) return;

            switch (State)
            {
                case GameState.Playing:
                    TogglePause();
                    break;
                case GameState.GameOver:
                    GoToMenu();
                    break;
                case GameState.Menu:
                    Application.Quit();
                    break;
            }
        }

        // ---------- Flow ----------

        /// <summary>Starts from the menu, or restarts after game over once the delay has passed.</summary>
        public void StartGame()
        {
            if (IsPaused || IsInputBlocked) return;

            if (State == GameState.Menu)
            {
                StartRun();
            }
            else if (State == GameState.GameOver && Time.unscaledTime - gameOverTime >= settings.restartDelay)
            {
                ResetRun();
                StartRun();
            }
        }

        public void GoToMenu()
        {
            SetPaused(false);
            ResetRun();
            SetState(GameState.Menu);
        }

        public void TogglePause()
        {
            if (State != GameState.Playing) return;
            SetPaused(!IsPaused);
        }

        void ResetRun()
        {
            stack.ResetTower();
            RunReset?.Invoke();
        }

        void StartRun()
        {
            Score = 0;
            CanContinue = true;
            ScoreChanged?.Invoke(Score);
            SetState(GameState.Playing);
            stack.SpawnNext();
        }

        /// <summary>Triggers a rewarded ad and continues the run if the user finishes watching it.</summary>
        public void WatchAdToContinue()
        {
            if (State != GameState.GameOver || IsInputBlocked || !CanContinue || ads == null || !ads.IsRewardedReady) return;
            SetInputBlocked(true);
            ads.ShowRewarded(rewarded =>
            {
                SetInputBlocked(false);
                if (rewarded) ContinueRun();
            });
        }

        /// <summary>Blocks taps and Game Over UI while a full-screen ad is showing.</summary>
        public void SetInputBlocked(bool blocked)
        {
            if (IsInputBlocked == blocked) return;
            IsInputBlocked = blocked;
            InputBlockedChanged?.Invoke(blocked);
        }

        /// <summary>Resumes the run after a rewarded ad: clears the missed slab and spawns a new one.</summary>
        public void ContinueRun()
        {
            if (State != GameState.GameOver || !CanContinue) return;
            CanContinue = false;
            SetPaused(false);
            stack.PrepareContinue();
            SetState(GameState.Playing);
            stack.SpawnNext();
        }

        void DropBlock()
        {
            PlacementResult result = stack.PlaceCurrent();
            BlockPlaced?.Invoke(result);

            if (result.Missed)
            {
                EndRun();
                return;
            }

            Score++;
            ScoreChanged?.Invoke(Score);
            stack.SpawnNext();
        }

        void EndRun()
        {
            gameOverTime = Time.unscaledTime;
            LastRunWasBest = SaveSystem.SubmitScore(Score) && Score > 0;
            SetState(GameState.GameOver);
        }

        void SetState(GameState newState)
        {
            State = newState;
            StateChanged?.Invoke(newState);
        }

        void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            PauseChanged?.Invoke(paused);
        }

        // ---------- Android lifecycle ----------

        void OnApplicationPause(bool pausedByOS)
        {
            if (pausedByOS && State == GameState.Playing) SetPaused(true);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && State == GameState.Playing) SetPaused(true);
        }
    }
}
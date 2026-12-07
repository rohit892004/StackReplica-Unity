using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StackReplica
{
    /// <summary>
    /// Shows the right panel for each game state and updates text only when
    /// something changes (event-driven, never polled in Update).
    /// </summary>
    public class UIController : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] UISkin skin;
        [SerializeField] GameManager game;
        [SerializeField] LevelSystem levels;

        [Header("Panels")]
        [SerializeField] GameObject menuPanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject gameOverPanel;

        [Header("Menu")]
        [SerializeField] Text menuBestText;
        [SerializeField] Text menuBestLevelText;
        [SerializeField] Button startButton;
        [SerializeField] Button soundButton;
        [SerializeField] Image soundButtonImage;

        [Header("HUD")]
        [SerializeField] Text scoreText;
        [SerializeField] Text hudLevelText;
        [SerializeField] Button pauseButton;
        [SerializeField] CanvasGroup perfectPopup;
        [SerializeField] Text perfectText;
        [SerializeField] CanvasGroup levelPopup;
        [SerializeField] Text levelPopupText;

        [Header("Pause")]
        [SerializeField] Button resumeButton;
        [SerializeField] Button menuButton;

        [Header("Game over")]
        [SerializeField] CanvasGroup gameOverGroup;
        [SerializeField] Text finalScoreText;
        [SerializeField] Text finalBestText;
        [SerializeField] GameObject newBestLabel;
        [SerializeField] Text finalLevelText;
        [SerializeField] Button continueButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button homeButton;

        Coroutine popupRoutine;
        Coroutine levelPopupRoutine;

        void Awake()
        {
            if (settings == null || skin == null || game == null || levels == null)
            {
                Debug.LogError("UIController: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            startButton.onClick.AddListener(game.StartGame);
            soundButton.onClick.AddListener(ToggleSound);
            pauseButton.onClick.AddListener(game.TogglePause);
            resumeButton.onClick.AddListener(game.TogglePause);
            menuButton.onClick.AddListener(game.GoToMenu);
            continueButton.onClick.AddListener(game.WatchAdToContinue);
            restartButton.onClick.AddListener(game.StartGame);
            homeButton.onClick.AddListener(game.GoToMenu);
            perfectPopup.alpha = 0f;
            levelPopup.alpha = 0f;
            pausePanel.SetActive(false);
        }

        void Start()
        {
            // Sync after GameManager.Awake() has loaded SaveSystem.
            UpdateSoundIcon();
        }

        void OnEnable()
        {
            if (game != null)
            {
                game.StateChanged += HandleStateChanged;
                game.ScoreChanged += HandleScoreChanged;
                game.BlockPlaced += HandleBlockPlaced;
                game.PauseChanged += HandlePauseChanged;
                game.InputBlockedChanged += HandleInputBlockedChanged;
            }
            if (levels != null) levels.LevelChanged += HandleLevelChanged;
        }

        void OnDisable()
        {
            if (game != null)
            {
                game.StateChanged -= HandleStateChanged;
                game.ScoreChanged -= HandleScoreChanged;
                game.BlockPlaced -= HandleBlockPlaced;
                game.PauseChanged -= HandlePauseChanged;
                game.InputBlockedChanged -= HandleInputBlockedChanged;
            }
            if (levels != null) levels.LevelChanged -= HandleLevelChanged;
        }

        void HandleStateChanged(GameState state)
        {
            menuPanel.SetActive(state == GameState.Menu);
            hudPanel.SetActive(state == GameState.Playing);
            gameOverPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.Menu)
            {
                menuBestText.text = game.BestScore > 0 ? "BEST " + game.BestScore : "";
                menuBestLevelText.text = "BEST LEVEL " + SaveSystem.BestLevel;
                UpdateSoundIcon();
            }
            else if (state == GameState.GameOver)
            {
                finalScoreText.text = game.Score.ToString();
                finalBestText.text = "BEST " + game.BestScore;
                newBestLabel.SetActive(game.LastRunWasBest);
                finalLevelText.text = "LEVEL " + levels.CurrentLevel;
                continueButton.gameObject.SetActive(game.IsRewardedReady);
                HandleInputBlockedChanged(game.IsInputBlocked);
            }

            HidePopups();
        }

        void HandleScoreChanged(int score)
        {
            scoreText.text = score.ToString();
        }

        void HandleLevelChanged(int level)
        {
            hudLevelText.text = "LEVEL " + level;
            if (level <= 1 || game.State != GameState.Playing) return;

            levelPopupText.text = "LEVEL " + level;
            RestartFade(levelPopup, ref levelPopupRoutine, () => levelPopupRoutine = null);
        }

        void HandlePauseChanged(bool paused)
        {
            pausePanel.SetActive(paused);
        }

        void HandleInputBlockedChanged(bool blocked)
        {
            if (gameOverGroup == null) return;
            gameOverGroup.interactable = !blocked;
            gameOverGroup.blocksRaycasts = !blocked;
        }

        void HandleBlockPlaced(PlacementResult result)
        {
            if (!result.Perfect) return;
            perfectText.text = result.Combo > 1 ? "PERFECT x" + result.Combo : "PERFECT";
            RestartFade(perfectPopup, ref popupRoutine, () => popupRoutine = null);
        }

        void RestartFade(CanvasGroup group, ref Coroutine routine, Action onDone)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(FadeGroup(group, onDone));
        }

        IEnumerator FadeGroup(CanvasGroup group, Action onDone)
        {
            float duration = Mathf.Max(settings.popupDuration, 0.01f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                group.alpha = 1f - (t / duration);
                yield return null;
            }
            group.alpha = 0f;
            onDone?.Invoke();
        }

        void ToggleSound()
        {
            SaveSystem.SetSoundEnabled(!SaveSystem.SoundEnabled);
            UpdateSoundIcon();
        }

        void UpdateSoundIcon()
        {
            if (soundButtonImage == null || skin == null) return;
            soundButtonImage.sprite = SaveSystem.SoundEnabled ? skin.soundOn : skin.soundOff;
        }

        void HidePopups()
        {
            StopFade(perfectPopup, ref popupRoutine);
            StopFade(levelPopup, ref levelPopupRoutine);
        }

        void StopFade(CanvasGroup group, ref Coroutine routine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
            group.alpha = 0f;
        }
    }
}

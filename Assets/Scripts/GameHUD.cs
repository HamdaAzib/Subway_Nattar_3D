using UnityEngine;
using UnityEngine.UI;

namespace SubwayRunner
{
    /// <summary>
    /// Manages the in-game HUD (Coins counter with pickup bounce, Score, Best, Distance,
    /// fading Controls hint, Pause panel, and Game Over summary panel).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("HUD Text")]
        public Text coinsText;
        public Text scoreText;
        public Text distanceText;
        public Text speedText;
        public Text muteLabel;
        public RectTransform coinBadgeTransform;

        [Header("Controls Hint")]
        public CanvasGroup controlsHintGroup;
        public float hintVisibleDuration = 5.5f;

        [Header("Overlays")]
        public GameObject pausePanel;
        public GameObject gameOverPanel;

        [Header("Game Over Text")]
        public Text finalScoreText;
        public Text finalCoinsText;
        public Text totalCoinsText;
        public Text bestScoreText;
        public Text newBestBadge;

        private float hintTimer;
        private float coinBounceTimer;
        private int bestBeforeRun;

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            if (GameManager.Instance != null)
            {
                bestBeforeRun = GameManager.Instance.HighScore;
                GameManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                HandleCoinsChanged(GameManager.Instance.CurrentCoins);
            }

            UpdateMuteLabel();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            if (scoreText != null)
                scoreText.text = GameManager.Instance.Score.ToString("N0");

            if (distanceText != null)
                distanceText.text = Mathf.FloorToInt(GameManager.Instance.Distance) + " m";

            if (speedText != null && GameManager.Instance.Player != null)
                speedText.text = Mathf.RoundToInt(GameManager.Instance.Player.CurrentSpeed * 3.6f) + " km/h";

            // Coin badge bounce juice
            if (coinBadgeTransform != null)
            {
                if (coinBounceTimer > 0f)
                {
                    coinBounceTimer -= Time.unscaledDeltaTime * 5.5f;
                    float scale = 1f + Mathf.Sin(Mathf.Clamp01(coinBounceTimer) * Mathf.PI) * 0.24f;
                    coinBadgeTransform.localScale = Vector3.one * scale;
                }
                else
                {
                    coinBadgeTransform.localScale = Vector3.one;
                }
            }

            // Fade out controls reminder gently after first seconds
            if (controlsHintGroup != null && GameManager.Instance.State == GameState.Playing)
            {
                hintTimer += Time.deltaTime;
                if (hintTimer > hintVisibleDuration)
                {
                    controlsHintGroup.alpha = Mathf.MoveTowards(controlsHintGroup.alpha, 0f, Time.deltaTime * 0.9f);
                }
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coinsText != null)
                coinsText.text = coins.ToString("N0");
            coinBounceTimer = 1f;
        }

        private void HandleStateChanged(GameState state)
        {
            if (pausePanel != null)
                pausePanel.SetActive(state == GameState.Paused);

            if (gameOverPanel != null)
                gameOverPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.GameOver && GameManager.Instance != null)
            {
                int score = GameManager.Instance.Score;
                if (finalScoreText != null) finalScoreText.text = score.ToString("N0");
                if (finalCoinsText != null) finalCoinsText.text = GameManager.Instance.CurrentCoins.ToString("N0");
                if (totalCoinsText != null) totalCoinsText.text = GameManager.Instance.TotalCoins.ToString("N0");
                if (bestScoreText != null) bestScoreText.text = GameManager.Instance.HighScore.ToString("N0");
                if (newBestBadge != null) newBestBadge.gameObject.SetActive(score > bestBeforeRun && score > 0);
            }
        }

        public void OnPauseClicked() => GameManager.Instance?.TogglePause();
        public void OnResumeClicked() => GameManager.Instance?.TogglePause();
        public void OnRestartClicked() => GameManager.Instance?.RestartGame();
        public void OnMainMenuClicked() => GameManager.Instance?.ReturnToMainMenu();

        public void OnMuteClicked()
        {
            GameManager.Instance?.ToggleMute();
            UpdateMuteLabel();
        }

        private void UpdateMuteLabel()
        {
            if (muteLabel == null) return;
            bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            muteLabel.text = muted ? "SOUND: OFF" : "SOUND: ON";
        }
    }
}

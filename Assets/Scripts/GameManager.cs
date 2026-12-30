using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SubwayRunner
{
    public enum GameState
    {
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Central game state, coin counter, distance/score tracker, and PlayerPrefs persistence.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string HighScoreKey = "Subway_HighScore";
        public const string TotalCoinsKey = "Subway_TotalCoins";

        [SerializeField] private PlayerController player;
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private float gameOverDelay = 0.85f;

        public GameState State { get; private set; } = GameState.Playing;
        public PlayerController Player => player;
        public int CurrentCoins { get; private set; }
        public int TotalCoins { get; private set; }
        public int HighScore { get; private set; }
        public float Distance { get; private set; }
        public int Score => Mathf.FloorToInt(Distance) + CurrentCoins * 10;

        public event Action<int> OnCoinsChanged;
        public event Action<GameState> OnStateChanged;

        private float startZ;
        private bool gameOverRoutineRunning;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            TotalCoins = PlayerPrefs.GetInt(TotalCoinsKey, 0);
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        }

        private void Start()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();

            CurrentCoins = 0;
            Distance = 0f;
            State = GameState.Playing;

            if (player != null)
            {
                startZ = player.transform.position.z;
                player.BeginRun();
            }

            OnCoinsChanged?.Invoke(CurrentCoins);
            OnStateChanged?.Invoke(State);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            {
                if (State == GameState.Playing || State == GameState.Paused)
                    TogglePause();
            }

            if (State == GameState.Playing && player != null)
            {
                Distance = Mathf.Max(Distance, player.transform.position.z - startZ);
            }
        }

        public void AddCoin(int amount)
        {
            if (State != GameState.Playing) return;
            CurrentCoins += amount;
            OnCoinsChanged?.Invoke(CurrentCoins);
        }

        public void OnPlayerCrash()
        {
            if (gameOverRoutineRunning) return;
            gameOverRoutineRunning = true;
            StartCoroutine(GameOverSequence());
        }

        private IEnumerator GameOverSequence()
        {
            yield return new WaitForSecondsRealtime(gameOverDelay);

            TotalCoins += CurrentCoins;
            PlayerPrefs.SetInt(TotalCoinsKey, TotalCoins);

            int finalScore = Score;
            if (finalScore > HighScore)
            {
                HighScore = finalScore;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
            }
            PlayerPrefs.Save();

            State = GameState.GameOver;
            OnStateChanged?.Invoke(State);
        }

        public void TogglePause()
        {
            if (State == GameState.GameOver) return;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                if (player != null) player.SetPaused(true);
            }
            else
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                if (player != null) player.SetPaused(false);
            }

            OnStateChanged?.Invoke(State);
        }

        public void RestartGame()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenu()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void ToggleMute()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.ToggleMute();
                AudioManager.Instance.PlayButtonClick();
            }
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubwayRunner
{
    /// <summary>
    /// Main Menu controller with the three required entries:
    /// Play, Instructions, and Exit — plus Best Score & Total Coins summary.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        public string gameSceneName = "GameScene";

        [Header("Panels")]
        public GameObject mainButtonsPanel;
        public GameObject instructionsPanel;

        [Header("Stats")]
        public Text bestScoreText;
        public Text totalCoinsText;
        public Text muteLabel;

        private void Start()
        {
            Time.timeScale = 1f;
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
            if (instructionsPanel != null) instructionsPanel.SetActive(false);

            int best = PlayerPrefs.GetInt(GameManager.HighScoreKey, 0);
            int totalCoins = PlayerPrefs.GetInt(GameManager.TotalCoinsKey, 0);

            if (bestScoreText != null) bestScoreText.text = best.ToString("N0");
            if (totalCoinsText != null) totalCoinsText.text = totalCoins.ToString("N0");

            UpdateMuteLabel();
        }

        public void OnPlayClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();
            SceneManager.LoadScene(gameSceneName);
        }

        public void OnInstructionsClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (instructionsPanel != null) instructionsPanel.SetActive(true);
        }

        public void OnBackFromInstructionsClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();
            if (instructionsPanel != null) instructionsPanel.SetActive(false);
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
        }

        public void OnExitClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnMuteClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.ToggleMute();
                AudioManager.Instance.PlayButtonClick();
            }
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

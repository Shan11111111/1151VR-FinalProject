
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

namespace ForestAdventure
{
    public class GameUIController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject startPanel;
        public GameObject hudPanel;
        public GameObject pausePanel;
        public GameObject resultPanel;

        [Header("Buttons")]
        public Button startButton;
        public Button pauseButton;
        public Button resumeButton;
        public Button restartButton;

        [Header("HUD Text")]
        public TMP_Text timerText;
        public TMP_Text phaseText;
        public TMP_Text killsText;
        public TMP_Text gemsText;

        [Header("Result Text")]
        public TMP_Text resultTitle;
        public TMP_Text resultStats;

        [Header("Player")]
        public PlayerController playerController;
        public PlayerCombat playerCombat;

        [Header("Audio")]
        public AudioSource sfxSource;
        public AudioSource musicSource;

        public AudioClip backgroundMusic;
        public AudioClip clickSound;
        public AudioClip startSound;
        public AudioClip pauseSound;
        public AudioClip winSound;
        public AudioClip loseSound;

        private GameManager gm;

        private bool gameStarted;
        private bool isPaused;
        private bool gameEnded;

        private void Awake()
        {
            Time.timeScale = 0f;
            Debug.Log("[GameUI] Awake：顯示開始畫面並暫停遊戲");

            if (startPanel != null)
                startPanel.SetActive(true);

            if (hudPanel != null)
                hudPanel.SetActive(false);

            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (resultPanel != null)
                resultPanel.SetActive(false);
        }

        private void Start()
        {
            gm = GameManager.Instance;

            if (playerController == null)
                playerController =
                    FindFirstObjectByType<PlayerController>();

            if (playerCombat == null)
                playerCombat =
                    FindFirstObjectByType<PlayerCombat>();

            if (gm != null)
                gm.PhaseChanged += OnPhaseChanged;

            if (startButton != null)
                startButton.onClick.AddListener(StartGame);

            if (pauseButton != null)
                pauseButton.onClick.AddListener(PauseGame);

            if (resumeButton != null)
                resumeButton.onClick.AddListener(ResumeGame);

            if (restartButton != null)
                restartButton.onClick.AddListener(RestartGame);

            SetPlayerControls(false);
            SetCursorVisible(true);

            if (musicSource != null && backgroundMusic != null)
            {
                musicSource.clip = backgroundMusic;
                musicSource.loop = true;
                musicSource.Play();
            }

            SelectButton(startButton);

            UpdateHUD();
        }

        private void Update()
        {
            bool keyboardPause =
                Keyboard.current != null &&
                Keyboard.current.escapeKey.wasPressedThisFrame;

            bool gamepadPause =
                Gamepad.current != null &&
                Gamepad.current.startButton.wasPressedThisFrame;

            bool confirm =
                Gamepad.current != null &&
                Gamepad.current.buttonSouth.wasPressedThisFrame;

            if (!gameStarted)
            {
                // 開始畫面可用手把 A 開始
                if (confirm)
                    StartGame();

                return;
            }

            if (gameEnded)
                return;

            // ESC / 手把 Start 暫停與繼續
            if (keyboardPause || gamepadPause)
            {
                if (isPaused)
                    ResumeGame();
                else
                    PauseGame();
            }

            // 暫停時先不處理全域 A 鍵，
            // 交由 UI EventSystem 控制目前選取的按鈕。

            UpdateHUD();
        }

        public void StartGame()
        {
            if (gameStarted)
                return;

            gameStarted = true;
            isPaused = false;
            gameEnded = false;

            // 必須先恢復遊戲並解鎖玩家，再載入 Additive Scene。
            // 否則 LevelSceneManager 會記住 Locked=true，載入後再次鎖住玩家。
            Time.timeScale = 1f;

            if (startPanel != null)
                startPanel.SetActive(false);

            if (hudPanel != null)
                hudPanel.SetActive(true);

            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (resultPanel != null)
                resultPanel.SetActive(false);

            SetPlayerControls(true);
            SetCursorVisible(false);

            Debug.Log($"[GameUI] StartGame 已啟動 | Locked={playerController?.Locked} | TimeScale={Time.timeScale}");

            LevelSceneManager levelManager = FindFirstObjectByType<LevelSceneManager>();
            if (levelManager != null)
                levelManager.BeginGame();
            else
                Debug.LogWarning("[GameUI] 找不到 LevelSceneManager，無法載入第一關");

            PlaySound(startSound);
            UpdateHUD();

            Debug.Log("[GameUI] 遊戲開始");
        }

        public void PauseGame()
        {
            if (!gameStarted || gameEnded || isPaused)
                return;

            isPaused = true;

            Time.timeScale = 0f;

            if (pausePanel != null)
                pausePanel.SetActive(true);

            SetPlayerControls(false);
            SetCursorVisible(true);

            SelectButton(resumeButton);
            PlaySound(pauseSound);

            Debug.LogWarning($"[GameUI] 遊戲暫停 | TimeScale={Time.timeScale}\n{System.Environment.StackTrace}");
        }

        public void ResumeGame()
        {
            if (!gameStarted || gameEnded || !isPaused)
                return;

            isPaused = false;

            Time.timeScale = 1f;

            if (pausePanel != null)
                pausePanel.SetActive(false);

            SetPlayerControls(true);
            SetCursorVisible(false);

            PlaySound(clickSound);

            Debug.Log($"[GameUI] 繼續遊戲 | TimeScale={Time.timeScale}");
        }

        public void RestartGame()
        {
            Debug.Log("[GameUI] 重新開始");

            Time.timeScale = 1f;

            Scene currentScene = SceneManager.GetActiveScene();

            SceneManager.LoadScene(currentScene.name);
        }

        private void OnPhaseChanged(GamePhase newPhase)
        {
            UpdateHUD();

            if (newPhase == GamePhase.Won ||
                newPhase == GamePhase.Lost)
            {
                ShowResult(newPhase);
            }
        }

        private void ShowResult(GamePhase phase)
        {
            if (gameEnded)
                return;

            gameEnded = true;
            isPaused = false;

            Time.timeScale = 0f;

            SetPlayerControls(false);
            SetCursorVisible(true);

            if (startPanel != null)
                startPanel.SetActive(false);

            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (hudPanel != null)
                hudPanel.SetActive(false);

            if (resultPanel != null)
                resultPanel.SetActive(true);

            bool won = phase == GamePhase.Won;

            if (resultTitle != null)
            {
                resultTitle.text = won
                    ? "冒險成功！"
                    : "挑戰失敗";
            }

            if (resultStats != null && gm != null)
            {
                resultStats.text =
                    "擊敗動物：" + gm.Kills + " / " +
                    gm.requiredKills + "\n" +
                    "收集寶石：" + gm.GemsCollectedTotal +
                    " / " + gm.requiredCollectedGems;
            }

            if (musicSource != null)
                musicSource.Stop();

            PlaySound(won ? winSound : loseSound);

            // 結算畫面的重新開始按鈕
            // 可以在 Inspector 指定 On Click -> RestartGame()
            if (resultPanel != null)
            {
                Button[] buttons =
                    resultPanel.GetComponentsInChildren<Button>(true);

                if (buttons.Length > 0)
                    SelectButton(buttons[0]);
            }

            Debug.LogWarning($"[GameUI] 遊戲結束：{phase} | TimeScale={Time.timeScale}\n{System.Environment.StackTrace}");
        }

        private void UpdateHUD()
        {
            if (gm == null)
                return;

            int totalSeconds =
                Mathf.CeilToInt(Mathf.Max(0f, gm.TimeLeft));

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            if (timerText != null)
                timerText.text =
                    $"{minutes:00}:{seconds:00}";

            if (phaseText != null)
            {
                switch (gm.Phase)
                {
                    case GamePhase.Explore:
                        phaseText.text = "第一關｜森林探索";
                        break;

                    case GamePhase.Hunting:
                        phaseText.text = "第二關｜森林狩獵";
                        break;

                    case GamePhase.Boss:
                        phaseText.text = "第三關｜熊王挑戰";
                        break;

                    case GamePhase.Won:
                        phaseText.text = "冒險成功";
                        break;

                    case GamePhase.Lost:
                        phaseText.text = "挑戰失敗";
                        break;
                }
            }

            if (killsText != null)
            {
                killsText.text =
                    "擊殺：" + gm.Kills +
                    "/" + gm.requiredKills;
            }

            if (gemsText != null)
            {
                gemsText.text =
                    "寶石：" + gm.GemsCollectedTotal +
                    "/" + gm.requiredCollectedGems;
            }
        }

        private void SetPlayerControls(bool enabled)
        {
            if (playerController != null)
            {
                playerController.enabled = true;
                playerController.SetLocked(!enabled);
            }

            if (playerCombat != null)
                playerCombat.enabled = enabled;
        }

        private void SetCursorVisible(bool visible)
        {
            Cursor.visible = visible;

            Cursor.lockState = visible
                ? CursorLockMode.None
                : CursorLockMode.Locked;
        }

        private void SelectButton(Button button)
        {
            if (EventSystem.current == null || button == null)
                return;

            EventSystem.current.SetSelectedGameObject(
                button.gameObject
            );
        }

        private void PlaySound(AudioClip clip)
        {
            if (sfxSource == null || clip == null)
                return;

            sfxSource.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            if (gm != null)
                gm.PhaseChanged -= OnPhaseChanged;

            if (startButton != null)
                startButton.onClick.RemoveListener(StartGame);

            if (pauseButton != null)
                pauseButton.onClick.RemoveListener(PauseGame);

            if (resumeButton != null)
                resumeButton.onClick.RemoveListener(ResumeGame);

            if (restartButton != null)
                restartButton.onClick.RemoveListener(RestartGame);

            Time.timeScale = 1f;
        }
    }
}

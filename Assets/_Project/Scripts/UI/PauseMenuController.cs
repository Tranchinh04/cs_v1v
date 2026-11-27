using UnityEngine;
using UnityEngine.UI;
using FightingGame3D.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FightingGame3D.UI
{
    /// <summary>
    /// Menu tạm dừng trong trận đấu (nhấn ESC hoặc nút Start trên tay cầm).
    /// Cho phép Tiếp tục, Đấu lại nhanh (Rematch), Đổi nhân vật hoặc Về màn hình chính.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button rematchButton;
        [SerializeField] private Button characterSelectButton;
        [SerializeField] private Button mainMenuButton;

        public bool IsPaused { get; private set; }

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (rematchButton != null) rematchButton.onClick.AddListener(RematchFromPause);
            if (characterSelectButton != null) characterSelectButton.onClick.AddListener(() => GameSessionData.LoadCharacterSelect(GameSessionData.IsTrainingMode));
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GameSessionData.LoadMainMenu);
        }

        private void Update()
        {
            if (WasPausePressed())
            {
                if (IsPaused) ResumeGame();
                else PauseGame();
            }
        }

        public void PauseGame()
        {
            if (matchManager != null && matchManager.CurrentPhase == MatchPhase.MatchEnd) return;
            IsPaused = true;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void ResumeGame()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        private void RematchFromPause()
        {
            ResumeGame();
            if (matchManager != null) matchManager.StartNewMatch();
        }

        private bool WasPausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool start = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            return esc || start;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using FightingGame3D.Core;

namespace FightingGame3D.UI
{
    /// <summary>
    /// Điều khiển màn hình chính: Local 1v1 Versus, Training Mode và Thoát game.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button versus1v1Button;
        [SerializeField] private Button trainingModeButton;
        [SerializeField] private Button quitButton;

        private void Start()
        {
            if (versus1v1Button != null)
            {
                versus1v1Button.onClick.AddListener(() => GameSessionData.LoadCharacterSelect(trainingMode: false));
            }

            if (trainingModeButton != null)
            {
                trainingModeButton.onClick.AddListener(() => GameSessionData.LoadCharacterSelect(trainingMode: true));
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(QuitGame);
            }
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

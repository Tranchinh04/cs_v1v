using UnityEngine;
using UnityEngine.SceneManagement;
using FightingGame3D.Data;

namespace FightingGame3D.Core
{
    /// <summary>
    /// Lưu lựa chọn nhân vật P1/P2 và chế độ chơi xuyên suốt quá trình chuyển Scene
    /// (MainMenu -> CharacterSelect -> BattleArena).
    /// </summary>
    public static class GameSessionData
    {
        public static CharacterDataSO SelectedP1Character { get; set; }
        public static CharacterDataSO SelectedP2Character { get; set; }
        public static bool IsTrainingMode { get; set; }

        public static string MainMenuSceneName { get; set; } = "01_MainMenu";
        public static string CharacterSelectSceneName { get; set; } = "02_CharacterSelect";
        public static string BattleSceneName { get; set; } = "03_BattleArena";

        public static void SetSelectedCharacters(CharacterDataSO p1, CharacterDataSO p2)
        {
            SelectedP1Character = p1;
            SelectedP2Character = p2;
        }

        public static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuSceneName);
        }

        public static void LoadCharacterSelect(bool trainingMode = false)
        {
            Time.timeScale = 1f;
            IsTrainingMode = trainingMode;
            SceneManager.LoadScene(CharacterSelectSceneName);
        }

        public static void LoadBattleArena()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(BattleSceneName);
        }
    }
}

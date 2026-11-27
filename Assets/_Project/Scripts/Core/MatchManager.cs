using System;
using System.Collections;
using UnityEngine;
using FightingGame3D.Fighter;

namespace FightingGame3D.Core
{
    public enum MatchPhase
    {
        RoundIntro,
        Fighting,
        RoundEnd,
        MatchEnd
    }

    /// <summary>
    /// Quản lý vòng lặp trận đấu Local 1v1: Best of 3, đồng hồ 99 giây, KO, Time Over và Rematch nhanh.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        [Header("Tham chiếu đấu sĩ & Vị trí xuất phát")]
        [SerializeField] private FighterController player1;
        [SerializeField] private FighterController player2;
        [SerializeField] private Transform p1SpawnPoint;
        [SerializeField] private Transform p2SpawnPoint;

        [Header("Luật đấu")]
        [SerializeField] private int roundsToWin = 2;
        [SerializeField] private float roundDurationSeconds = 99f;
        [SerializeField] private float introDelaySeconds = 1.6f;
        [SerializeField] private float roundEndDelaySeconds = 2.2f;

        [Header("Giới hạn sàn đấu (Trục X)")]
        [SerializeField] private float stageMinX = -8f;
        [SerializeField] private float stageMaxX = 8f;

        public MatchPhase CurrentPhase { get; private set; } = MatchPhase.RoundIntro;
        public int CurrentRound { get; private set; } = 1;
        public int P1Wins { get; private set; }
        public int P2Wins { get; private set; }
        public float RemainingTime { get; private set; }

        public FighterController Player1 => player1;
        public FighterController Player2 => player2;

        public event Action<string> OnBannerChanged;
        public event Action<float> OnTimerUpdated;
        public event Action<int, int> OnRoundScoreUpdated;
        public event Action<int> OnMatchFinished; // 1 = P1 thắng, 2 = P2 thắng, 0 = Hòa

        private Coroutine _flowRoutine;

        private void Start()
        {
            if (player1 == null || player2 == null)
            {
                Debug.LogError("[MatchManager] Chưa gán Player1 hoặc Player2 trong Inspector!");
                return;
            }

            // Tự động nạp nhân vật đã chọn từ màn hình Character Select (nếu có)
            if (GameSessionData.SelectedP1Character != null)
            {
                player1.ApplyCharacterData(GameSessionData.SelectedP1Character);
            }
            if (GameSessionData.SelectedP2Character != null)
            {
                player2.ApplyCharacterData(GameSessionData.SelectedP2Character);
            }

            player1.SetTrainingMode(GameSessionData.IsTrainingMode);
            player2.SetTrainingMode(GameSessionData.IsTrainingMode);

            player1.SetupMatchContext(player2, stageMinX, stageMaxX);
            player2.SetupMatchContext(player1, stageMinX, stageMaxX);

            player1.OnKO += HandlePlayerKO;
            player2.OnKO += HandlePlayerKO;

            StartNewMatch();
        }

        private void OnDestroy()
        {
            if (player1 != null) player1.OnKO -= HandlePlayerKO;
            if (player2 != null) player2.OnKO -= HandlePlayerKO;
        }

        public void StartNewMatch()
        {
            if (_flowRoutine != null) StopCoroutine(_flowRoutine);

            P1Wins = 0;
            P2Wins = 0;
            CurrentRound = 1;
            OnRoundScoreUpdated?.Invoke(P1Wins, P2Wins);

            _flowRoutine = StartCoroutine(BeginRoundRoutine());
        }

        private IEnumerator BeginRoundRoutine()
        {
            CurrentPhase = MatchPhase.RoundIntro;
            RemainingTime = roundDurationSeconds;
            OnTimerUpdated?.Invoke(RemainingTime);

            if (HitstopManager.Instance != null) HitstopManager.Instance.ClearHitstop();

            Vector3 p1Pos = p1SpawnPoint != null ? p1SpawnPoint.position : new Vector3(-3f, 0f, 0f);
            Vector3 p2Pos = p2SpawnPoint != null ? p2SpawnPoint.position : new Vector3(3f, 0f, 0f);
            p1Pos.z = 0f;
            p2Pos.z = 0f;

            player1.ResetForNewRound(p1Pos, facingDir: 1);
            player2.ResetForNewRound(p2Pos, facingDir: -1);

            if (GameSessionData.IsTrainingMode)
            {
                CurrentPhase = MatchPhase.Fighting;
                SetFightersControlEnabled(true);
                OnBannerChanged?.Invoke("TRAINING MODE");
                yield return new WaitForSeconds(1.0f);
                if (CurrentPhase == MatchPhase.Fighting) OnBannerChanged?.Invoke(string.Empty);
                yield break;
            }

            SetFightersControlEnabled(false);

            OnBannerChanged?.Invoke($"ROUND {CurrentRound}");
            yield return new WaitForSeconds(introDelaySeconds * 0.65f);

            OnBannerChanged?.Invoke("FIGHT!");
            CurrentPhase = MatchPhase.Fighting;
            SetFightersControlEnabled(true);

            yield return new WaitForSeconds(introDelaySeconds * 0.35f);
            if (CurrentPhase == MatchPhase.Fighting)
            {
                OnBannerChanged?.Invoke(string.Empty);
            }
        }

        private void FixedUpdate()
        {
            if (CurrentPhase != MatchPhase.Fighting || GameSessionData.IsTrainingMode) return;
            if (HitstopManager.Instance != null && HitstopManager.Instance.IsFrozen) return;

            RemainingTime = Mathf.Max(0f, RemainingTime - Time.fixedDeltaTime);
            OnTimerUpdated?.Invoke(RemainingTime);

            if (RemainingTime <= 0f)
            {
                ResolveTimeOver();
            }
        }

        private void HandlePlayerKO(FighterController defeatedFighter)
        {
            if (CurrentPhase != MatchPhase.Fighting) return;

            int winner = 0;
            if (player1.CurrentHealth > 0 && player2.CurrentHealth <= 0) winner = 1;
            else if (player2.CurrentHealth > 0 && player1.CurrentHealth <= 0) winner = 2;

            string banner = winner == 0 ? "DOUBLE K.O.!" : "K.O.!";
            if (_flowRoutine != null) StopCoroutine(_flowRoutine);
            _flowRoutine = StartCoroutine(EndRoundRoutine(winner, banner));
        }

        private void ResolveTimeOver()
        {
            float p1Percent = player1.HealthNormalized;
            float p2Percent = player2.HealthNormalized;

            int winner = 0;
            if (p1Percent > p2Percent) winner = 1;
            else if (p2Percent > p1Percent) winner = 2;

            if (_flowRoutine != null) StopCoroutine(_flowRoutine);
            _flowRoutine = StartCoroutine(EndRoundRoutine(winner, "TIME OVER!"));
        }

        private IEnumerator EndRoundRoutine(int roundWinner, string bannerText)
        {
            CurrentPhase = MatchPhase.RoundEnd;
            SetFightersControlEnabled(false);
            OnBannerChanged?.Invoke(bannerText);

            // Hiệu ứng Slow-Motion ngắn khi kết liễu
            Time.timeScale = 0.35f;
            yield return new WaitForSecondsRealtime(0.8f);
            Time.timeScale = 1f;

            if (roundWinner == 1) P1Wins++;
            else if (roundWinner == 2) P2Wins++;
            OnRoundScoreUpdated?.Invoke(P1Wins, P2Wins);

            yield return new WaitForSeconds(roundEndDelaySeconds - 0.8f);

            if (P1Wins >= roundsToWin || P2Wins >= roundsToWin)
            {
                CurrentPhase = MatchPhase.MatchEnd;
                int matchWinner = P1Wins > P2Wins ? 1 : (P2Wins > P1Wins ? 2 : 0);
                string winText = matchWinner == 1
                    ? $"{player1.DisplayName} WINS!"
                    : (matchWinner == 2 ? $"{player2.DisplayName} WINS!" : "DRAW!");

                OnBannerChanged?.Invoke(winText);
                OnMatchFinished?.Invoke(matchWinner);
            }
            else
            {
                CurrentRound++;
                _flowRoutine = StartCoroutine(BeginRoundRoutine());
            }
        }

        private void SetFightersControlEnabled(bool enabled)
        {
            player1.SetControlEnabled(enabled);
            player2.SetControlEnabled(enabled);
        }
    }
}

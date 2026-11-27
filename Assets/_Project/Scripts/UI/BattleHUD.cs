using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FightingGame3D.Core;
using FightingGame3D.Data;
using FightingGame3D.Fighter;

namespace FightingGame3D.UI
{
    /// <summary>
    /// Giao diện trận đấu: Thanh máu 2 lớp (có vệt tụt chậm), Cooldown Chiêu 3, Timer, Điểm hiệp và nút Rematch.
    /// </summary>
    public class BattleHUD : MonoBehaviour
    {
        [Header("Tham chiếu MatchManager")]
        [SerializeField] private MatchManager matchManager;

        [Header("Player 1 UI")]
        [SerializeField] private TMP_Text p1NameText;
        [SerializeField] private Slider p1HealthSlider;
        [SerializeField] private Slider p1DelayedHealthSlider;
        [SerializeField] private Image p1Skill3CooldownOverlay;
        [SerializeField] private TMP_Text p1Skill3CooldownText;
        [SerializeField] private TMP_Text p1ComboText;
        [SerializeField] private Image[] p1RoundIcons;

        [Header("Player 2 UI")]
        [SerializeField] private TMP_Text p2NameText;
        [SerializeField] private Slider p2HealthSlider;
        [SerializeField] private Slider p2DelayedHealthSlider;
        [SerializeField] private Image p2Skill3CooldownOverlay;
        [SerializeField] private TMP_Text p2Skill3CooldownText;
        [SerializeField] private TMP_Text p2ComboText;
        [SerializeField] private Image[] p2RoundIcons;

        [Header("Center & End Match UI")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private GameObject rematchPanel;
        [SerializeField] private Button rematchButton;

        [Header("Cấu hình hiệu ứng UI")]
        [SerializeField] private float delayedBarLerpSpeed = 2.5f;
        [SerializeField] private Color roundWonColor = Color.yellow;
        [SerializeField] private Color roundEmptyColor = new Color(0.25f, 0.25f, 0.25f, 1f);

        private float _p1TargetHealth = 1f;
        private float _p2TargetHealth = 1f;
        private float _p1ComboHideTimer;
        private float _p2ComboHideTimer;

        private void Start()
        {
            if (matchManager == null) return;

            if (rematchPanel != null) rematchPanel.SetActive(false);
            if (rematchButton != null) rematchButton.onClick.AddListener(HandleRematchClicked);

            matchManager.OnBannerChanged += HandleBannerChanged;
            matchManager.OnTimerUpdated += HandleTimerUpdated;
            matchManager.OnRoundScoreUpdated += HandleRoundScoreUpdated;
            matchManager.OnMatchFinished += HandleMatchFinished;

            BindFighter(matchManager.Player1, isP1: true);
            BindFighter(matchManager.Player2, isP1: false);
        }

        private void OnDestroy()
        {
            if (matchManager == null) return;

            matchManager.OnBannerChanged -= HandleBannerChanged;
            matchManager.OnTimerUpdated -= HandleTimerUpdated;
            matchManager.OnRoundScoreUpdated -= HandleRoundScoreUpdated;
            matchManager.OnMatchFinished -= HandleMatchFinished;

            UnbindFighter(matchManager.Player1, isP1: true);
            UnbindFighter(matchManager.Player2, isP1: false);
        }

        private void Update()
        {
            UpdateDelayedBar(p1DelayedHealthSlider, _p1TargetHealth);
            UpdateDelayedBar(p2DelayedHealthSlider, _p2TargetHealth);
            TickComboDisplay(ref _p1ComboHideTimer, p1ComboText);
            TickComboDisplay(ref _p2ComboHideTimer, p2ComboText);
        }

        private void BindFighter(FighterController fighter, bool isP1)
        {
            if (fighter == null) return;

            if (isP1)
            {
                if (p1NameText != null) p1NameText.text = fighter.DisplayName;
                fighter.OnHealthChanged += HandleP1Health;
                fighter.OnCooldownUpdated += HandleP1Cooldown;
                fighter.OnComboHitTaken += HandleP2ComboDealt; // P1 bị dính đòn -> hiện số combo của P2
                HandleP1Health(fighter.CurrentHealth, fighter.MaxHealth);
                HandleP1Cooldown(MoveSlot.Skill3_Special, 0f, 1f);
            }
            else
            {
                if (p2NameText != null) p2NameText.text = fighter.DisplayName;
                fighter.OnHealthChanged += HandleP2Health;
                fighter.OnCooldownUpdated += HandleP2Cooldown;
                fighter.OnComboHitTaken += HandleP1ComboDealt; // P2 bị dính đòn -> hiện số combo của P1
                HandleP2Health(fighter.CurrentHealth, fighter.MaxHealth);
                HandleP2Cooldown(MoveSlot.Skill3_Special, 0f, 1f);
            }
        }

        private void UnbindFighter(FighterController fighter, bool isP1)
        {
            if (fighter == null) return;

            if (isP1)
            {
                fighter.OnHealthChanged -= HandleP1Health;
                fighter.OnCooldownUpdated -= HandleP1Cooldown;
                fighter.OnComboHitTaken -= HandleP2ComboDealt;
            }
            else
            {
                fighter.OnHealthChanged -= HandleP2Health;
                fighter.OnCooldownUpdated -= HandleP2Cooldown;
                fighter.OnComboHitTaken -= HandleP1ComboDealt;
            }
        }

        private void HandleP1Health(int current, int max)
        {
            _p1TargetHealth = max > 0 ? (float)current / max : 0f;
            if (p1HealthSlider != null) p1HealthSlider.value = _p1TargetHealth;
            if (_p1TargetHealth >= 0.999f && p1DelayedHealthSlider != null) p1DelayedHealthSlider.value = 1f;
        }

        private void HandleP2Health(int current, int max)
        {
            _p2TargetHealth = max > 0 ? (float)current / max : 0f;
            if (p2HealthSlider != null) p2HealthSlider.value = _p2TargetHealth;
            if (_p2TargetHealth >= 0.999f && p2DelayedHealthSlider != null) p2DelayedHealthSlider.value = 1f;
        }

        private void HandleP1Cooldown(MoveSlot slot, float remaining, float total)
        {
            if (slot != MoveSlot.Skill3_Special) return;
            UpdateCooldownWidget(p1Skill3CooldownOverlay, p1Skill3CooldownText, remaining, total);
        }

        private void HandleP2Cooldown(MoveSlot slot, float remaining, float total)
        {
            if (slot != MoveSlot.Skill3_Special) return;
            UpdateCooldownWidget(p2Skill3CooldownOverlay, p2Skill3CooldownText, remaining, total);
        }

        private void UpdateCooldownWidget(Image overlay, TMP_Text label, float remaining, float total)
        {
            float ratio = (total > 0f && remaining > 0f) ? Mathf.Clamp01(remaining / total) : 0f;
            if (overlay != null) overlay.fillAmount = ratio;

            if (label != null)
            {
                label.text = remaining > 0.05f ? $"{remaining:0.0}s" : "READY";
            }
        }

        private void HandleP1ComboDealt(int hits)
        {
            if (hits < 2 || p1ComboText == null) return;
            p1ComboText.gameObject.SetActive(true);
            p1ComboText.text = $"{hits} HITS!";
            _p1ComboHideTimer = 1.4f;
        }

        private void HandleP2ComboDealt(int hits)
        {
            if (hits < 2 || p2ComboText == null) return;
            p2ComboText.gameObject.SetActive(true);
            p2ComboText.text = $"{hits} HITS!";
            _p2ComboHideTimer = 1.4f;
        }

        private void HandleBannerChanged(string text)
        {
            if (bannerText == null) return;
            bannerText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            bannerText.text = text;
        }

        private void HandleTimerUpdated(float remainingSeconds)
        {
            if (timerText == null) return;
            timerText.text = Mathf.CeilToInt(remainingSeconds).ToString("00");
        }

        private void HandleRoundScoreUpdated(int p1Wins, int p2Wins)
        {
            UpdateRoundIcons(p1RoundIcons, p1Wins);
            UpdateRoundIcons(p2RoundIcons, p2Wins);
        }

        private void HandleMatchFinished(int winner)
        {
            if (rematchPanel != null) rematchPanel.SetActive(true);
        }

        private void HandleRematchClicked()
        {
            if (rematchPanel != null) rematchPanel.SetActive(false);
            matchManager.StartNewMatch();
        }

        private void UpdateDelayedBar(Slider delayedSlider, float target)
        {
            if (delayedSlider == null) return;
            if (delayedSlider.value > target)
            {
                delayedSlider.value = Mathf.MoveTowards(delayedSlider.value, target, delayedBarLerpSpeed * Time.deltaTime);
            }
            else
            {
                delayedSlider.value = target;
            }
        }

        private void TickComboDisplay(ref float timer, TMP_Text label)
        {
            if (timer <= 0f || label == null) return;
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                label.gameObject.SetActive(false);
            }
        }

        private void UpdateRoundIcons(Image[] icons, int wins)
        {
            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = i < wins ? roundWonColor : roundEmptyColor;
                }
            }
        }
    }
}

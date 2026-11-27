using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FightingGame3D.Core;
using FightingGame3D.Data;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FightingGame3D.UI
{
    /// <summary>
    /// Màn hình chọn nhân vật Local 1v1:
    /// - P1: A/D đổi nhân vật, F xác nhận, G/S hủy chọn.
    /// - P2: Trái/Phải đổi nhân vật, J xác nhận, K/Xuống hủy chọn.
    /// Hiển thị trước Model 3D xoay nhẹ + tên & thông số 3 chiêu thức của từng nhân vật.
    /// </summary>
    public class CharacterSelectController : MonoBehaviour
    {
        [Header("Danh sách nhân vật có thể chọn (4 nhân vật)")]
        [SerializeField] private CharacterDataSO[] roster;

        [Header("Điểm đặt Model 3D xem trước (Preview)")]
        [SerializeField] private Transform p1PreviewMount;
        [SerializeField] private Transform p2PreviewMount;
        [SerializeField] private float previewRotateSpeed = 28f;

        [Header("Player 1 UI")]
        [SerializeField] private TMP_Text p1NameText;
        [SerializeField] private TMP_Text p1DescText;
        [SerializeField] private TMP_Text p1SkillsText;
        [SerializeField] private Image p1PortraitImage;
        [SerializeField] private TMP_Text p1StatusText;

        [Header("Player 2 UI")]
        [SerializeField] private TMP_Text p2NameText;
        [SerializeField] private TMP_Text p2DescText;
        [SerializeField] private TMP_Text p2SkillsText;
        [SerializeField] private Image p2PortraitImage;
        [SerializeField] private TMP_Text p2StatusText;

        [Header("Thông báo & Điều hướng")]
        [SerializeField] private TMP_Text centerBannerText;
        [SerializeField] private Button backToMenuButton;
        [SerializeField] private float startBattleDelay = 1.2f;

        private int _p1Index;
        private int _p2Index;
        private bool _p1Locked;
        private bool _p2Locked;
        private bool _isStartingMatch;

        private GameObject _p1PreviewInstance;
        private GameObject _p2PreviewInstance;

        private void Start()
        {
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(GameSessionData.LoadMainMenu);
            }

            if (roster == null || roster.Length == 0)
            {
                Debug.LogError("[CharacterSelectController] Chưa gán danh sách Roster (CharacterDataSO)!");
                return;
            }

            _p1Index = 0;
            _p2Index = roster.Length > 1 ? 1 : 0;

            RefreshPlayerDisplay(isP1: true);
            RefreshPlayerDisplay(isP1: false);
            UpdateCenterBanner();
        }

        private void Update()
        {
            RotatePreviews();
            if (_isStartingMatch || roster == null || roster.Length == 0) return;

            HandlePlayerSelectInput(isP1: true);
            HandlePlayerSelectInput(isP1: false);
        }

        private void RotatePreviews()
        {
            float angle = previewRotateSpeed * Time.deltaTime;
            if (_p1PreviewInstance != null) _p1PreviewInstance.transform.Rotate(0f, angle, 0f, Space.Self);
            if (_p2PreviewInstance != null) _p2PreviewInstance.transform.Rotate(0f, -angle, 0f, Space.Self);
        }

        private void HandlePlayerSelectInput(bool isP1)
        {
            bool leftPressed = false;
            bool rightPressed = false;
            bool confirmPressed = false;
            bool cancelPressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (isP1)
                {
                    leftPressed = kb.aKey.wasPressedThisFrame;
                    rightPressed = kb.dKey.wasPressedThisFrame;
                    confirmPressed = kb.fKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                    cancelPressed = kb.gKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                }
                else
                {
                    leftPressed = kb.leftArrowKey.wasPressedThisFrame;
                    rightPressed = kb.rightArrowKey.wasPressedThisFrame;
                    confirmPressed = kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                    cancelPressed = kb.kKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                }
            }

            int padIdx = isP1 ? 0 : 1;
            if (Gamepad.all.Count > padIdx)
            {
                Gamepad pad = Gamepad.all[padIdx];
                leftPressed |= pad.dpad.left.wasPressedThisFrame;
                rightPressed |= pad.dpad.right.wasPressedThisFrame;
                confirmPressed |= pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
                cancelPressed |= pad.buttonEast.wasPressedThisFrame;
            }
#else
            if (isP1)
            {
                leftPressed = Input.GetKeyDown(KeyCode.A);
                rightPressed = Input.GetKeyDown(KeyCode.D);
                confirmPressed = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space);
                cancelPressed = Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.S);
            }
            else
            {
                leftPressed = Input.GetKeyDown(KeyCode.LeftArrow);
                rightPressed = Input.GetKeyDown(KeyCode.RightArrow);
                confirmPressed = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Keypad1);
                cancelPressed = Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Keypad2);
            }
#endif

            ref int index = ref (isP1 ? ref _p1Index : ref _p2Index);
            ref bool locked = ref (isP1 ? ref _p1Locked : ref _p2Locked);

            if (!locked)
            {
                if (leftPressed)
                {
                    index = (index - 1 + roster.Length) % roster.Length;
                    RefreshPlayerDisplay(isP1);
                }
                else if (rightPressed)
                {
                    index = (index + 1) % roster.Length;
                    RefreshPlayerDisplay(isP1);
                }
                else if (confirmPressed)
                {
                    locked = true;
                    RefreshPlayerDisplay(isP1);
                    CheckBothReady();
                }
            }
            else if (cancelPressed)
            {
                locked = false;
                RefreshPlayerDisplay(isP1);
                UpdateCenterBanner();
            }
        }

        private void RefreshPlayerDisplay(bool isP1)
        {
            CharacterDataSO data = roster[isP1 ? _p1Index : _p2Index];
            bool locked = isP1 ? _p1Locked : _p2Locked;

            TMP_Text nameTxt = isP1 ? p1NameText : p2NameText;
            TMP_Text descTxt = isP1 ? p1DescText : p2DescText;
            TMP_Text skillsTxt = isP1 ? p1SkillsText : p2SkillsText;
            Image portraitImg = isP1 ? p1PortraitImage : p2PortraitImage;
            TMP_Text statusTxt = isP1 ? p1StatusText : p2StatusText;

            if (data != null)
            {
                if (nameTxt != null) nameTxt.text = data.characterName;
                if (descTxt != null) descTxt.text = data.description;
                if (skillsTxt != null) skillsTxt.text = FormatSkillsSummary(data);
                if (portraitImg != null)
                {
                    portraitImg.sprite = data.portrait;
                    portraitImg.enabled = data.portrait != null;
                }
            }

            if (statusTxt != null)
            {
                statusTxt.text = locked
                    ? "<color=#4CFF7A>READY!</color>"
                    : (isP1 ? "A/D: Chọn | F: Chốt" : "←/→: Chọn | J: Chốt");
            }

            SpawnPreviewModel(isP1, data);
        }

        private string FormatSkillsSummary(CharacterDataSO data)
        {
            string s1 = FormatOneSkill("1 [Nhanh]", data.skill1Light);
            string s2 = FormatOneSkill("2 [Mạnh]", data.skill2Heavy);
            string s3 = FormatOneSkill("3 [Đặc Biệt]", data.skill3Special);
            return $"{s1}\n{s2}\n{s3}";
        }

        private string FormatOneSkill(string label, MoveDataSO move)
        {
            if (move == null) return $"• {label}: ---";
            string cd = move.cooldownSeconds > 0f ? $" (CD: {move.cooldownSeconds:0.#}s)" : "";
            string tag = move.breaksGuard ? " [Phá Đỡ]" : (move.causesKnockdown ? " [Hất Ngã]" : "");
            return $"• {label}: <b>{move.moveName}</b> — DMG {move.damage}{tag}{cd}";
        }

        private void SpawnPreviewModel(bool isP1, CharacterDataSO data)
        {
            Transform mount = isP1 ? p1PreviewMount : p2PreviewMount;
            if (mount == null) return;

            ref GameObject instance = ref (isP1 ? ref _p1PreviewInstance : ref _p2PreviewInstance);
            if (instance != null) Destroy(instance);

            if (data != null && data.modelPrefab != null)
            {
                instance = Instantiate(data.modelPrefab, mount);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.Euler(0f, isP1 ? 155f : -155f, 0f);
            }
        }

        private void CheckBothReady()
        {
            UpdateCenterBanner();
            if (_p1Locked && _p2Locked)
            {
                StartCoroutine(StartBattleRoutine());
            }
        }

        private void UpdateCenterBanner()
        {
            if (centerBannerText == null) return;
            if (_p1Locked && _p2Locked)
            {
                centerBannerText.text = "VS — GET READY!";
            }
            else
            {
                string modeLabel = GameSessionData.IsTrainingMode ? "TRAINING MODE" : "LOCAL 1V1 VERSUS";
                centerBannerText.text = modeLabel;
            }
        }

        private IEnumerator StartBattleRoutine()
        {
            _isStartingMatch = true;
            GameSessionData.SetSelectedCharacters(roster[_p1Index], roster[_p2Index]);
            yield return new WaitForSeconds(startBattleDelay);
            GameSessionData.LoadBattleArena();
        }
    }
}

using UnityEngine;
using FightingGame3D.Data;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FightingGame3D.Fighter
{
    public enum PlayerSlot
    {
        Player1 = 0,
        Player2 = 1
    }

    /// <summary>
    /// Đọc Input cho Local 1v1 (2 người chơi trên 1 bàn phím + tự hỗ trợ tay cầm nếu cắm vào).
    /// Tích hợp Input Buffer (8 frame) để bấm chiêu/nhảy cực kỳ mượt và nhạy.
    /// Tự động tương thích cả Unity New Input System lẫn Legacy Input.
    /// </summary>
    public class FighterInput : MonoBehaviour
    {
        [Header("Cấu hình người chơi")]
        [SerializeField] private PlayerSlot playerSlot = PlayerSlot.Player1;
        [Tooltip("Số frame lưu nhớ nút bấm (8 frame ~ 0.13 giây ở 60FPS)")]
        [SerializeField] private int inputBufferFrames = 8;

        public PlayerSlot Slot => playerSlot;
        public float Horizontal { get; private set; }
        public bool IsHoldingBlock { get; private set; }

        private int _jumpBuffer;
        private int _skill1Buffer;
        private int _skill2Buffer;
        private int _skill3Buffer;

        private void Update()
        {
            ReadRawInputs();
        }

        public void TickBuffer()
        {
            if (_jumpBuffer > 0) _jumpBuffer--;
            if (_skill1Buffer > 0) _skill1Buffer--;
            if (_skill2Buffer > 0) _skill2Buffer--;
            if (_skill3Buffer > 0) _skill3Buffer--;
        }

        public void ClearBuffers()
        {
            _jumpBuffer = 0;
            _skill1Buffer = 0;
            _skill2Buffer = 0;
            _skill3Buffer = 0;
        }

        public bool ConsumeJump()
        {
            if (_jumpBuffer <= 0) return false;
            _jumpBuffer = 0;
            return true;
        }

        /// <summary>
        /// Ưu tiên kiểm tra chiêu mạnh hơn nếu người chơi bấm sát nhau (Skill3 -> Skill2 -> Skill1).
        /// </summary>
        public bool TryConsumeAttack(out MoveSlot slot)
        {
            if (_skill3Buffer > 0)
            {
                _skill3Buffer = 0;
                slot = MoveSlot.Skill3_Special;
                return true;
            }
            if (_skill2Buffer > 0)
            {
                _skill2Buffer = 0;
                slot = MoveSlot.Skill2_Heavy;
                return true;
            }
            if (_skill1Buffer > 0)
            {
                _skill1Buffer = 0;
                slot = MoveSlot.Skill1_Light;
                return true;
            }

            slot = MoveSlot.Skill1_Light;
            return false;
        }

        public bool TryConsumeCancelAttack(out MoveSlot slot)
        {
            if (_skill3Buffer > 0)
            {
                _skill3Buffer = 0;
                slot = MoveSlot.Skill3_Special;
                return true;
            }
            if (_skill2Buffer > 0)
            {
                _skill2Buffer = 0;
                slot = MoveSlot.Skill2_Heavy;
                return true;
            }

            slot = MoveSlot.Skill2_Heavy;
            return false;
        }

        private void ReadRawInputs()
        {
            float moveX = 0f;
            bool blockHeld = false;
            bool jumpPressed = false;
            bool s1Pressed = false;
            bool s2Pressed = false;
            bool s3Pressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (playerSlot == PlayerSlot.Player1)
                {
                    if (kb.aKey.isPressed) moveX -= 1f;
                    if (kb.dKey.isPressed) moveX += 1f;
                    blockHeld |= kb.sKey.isPressed;
                    jumpPressed |= kb.wKey.wasPressedThisFrame;
                    s1Pressed |= kb.fKey.wasPressedThisFrame;
                    s2Pressed |= kb.gKey.wasPressedThisFrame;
                    s3Pressed |= kb.hKey.wasPressedThisFrame;
                }
                else
                {
                    if (kb.leftArrowKey.isPressed) moveX -= 1f;
                    if (kb.rightArrowKey.isPressed) moveX += 1f;
                    blockHeld |= kb.downArrowKey.isPressed;
                    jumpPressed |= kb.upArrowKey.wasPressedThisFrame;
                    s1Pressed |= kb.jKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                    s2Pressed |= kb.kKey.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                    s3Pressed |= kb.lKey.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame;
                }
            }

            // Hỗ trợ thêm tay cầm tự động (Gamepad 0 cho P1, Gamepad 1 cho P2)
            int padIndex = (int)playerSlot;
            if (Gamepad.all.Count > padIndex)
            {
                Gamepad pad = Gamepad.all[padIndex];
                float stickX = pad.leftStick.x.ReadValue();
                float dpadX = pad.dpad.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.25f) moveX = Mathf.Sign(stickX);
                else if (Mathf.Abs(dpadX) > 0.25f) moveX = Mathf.Sign(dpadX);

                blockHeld |= pad.leftShoulder.isPressed;
                jumpPressed |= pad.buttonSouth.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame;
                s1Pressed |= pad.buttonWest.wasPressedThisFrame;
                s2Pressed |= pad.buttonNorth.wasPressedThisFrame;
                s3Pressed |= pad.buttonEast.wasPressedThisFrame;
            }
#else
            if (playerSlot == PlayerSlot.Player1)
            {
                if (Input.GetKey(KeyCode.A)) moveX -= 1f;
                if (Input.GetKey(KeyCode.D)) moveX += 1f;
                blockHeld = Input.GetKey(KeyCode.S);
                jumpPressed = Input.GetKeyDown(KeyCode.W);
                s1Pressed = Input.GetKeyDown(KeyCode.F);
                s2Pressed = Input.GetKeyDown(KeyCode.G);
                s3Pressed = Input.GetKeyDown(KeyCode.H);
            }
            else
            {
                if (Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
                if (Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
                blockHeld = Input.GetKey(KeyCode.DownArrow);
                jumpPressed = Input.GetKeyDown(KeyCode.UpArrow);
                s1Pressed = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Keypad1);
                s2Pressed = Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Keypad2);
                s3Pressed = Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Keypad3);
            }
#endif

            Horizontal = Mathf.Clamp(moveX, -1f, 1f);
            IsHoldingBlock = blockHeld;

            if (jumpPressed) _jumpBuffer = inputBufferFrames;
            if (s1Pressed) _skill1Buffer = inputBufferFrames;
            if (s2Pressed) _skill2Buffer = inputBufferFrames;
            if (s3Pressed) _skill3Buffer = inputBufferFrames;
        }
    }
}

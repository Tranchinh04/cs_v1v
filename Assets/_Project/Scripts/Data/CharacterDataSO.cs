using UnityEngine;

namespace FightingGame3D.Data
{
    [CreateAssetMenu(fileName = "NewCharacterData", menuName = "FightingGame/Character Data")]
    public class CharacterDataSO : ScriptableObject
    {
        [Header("Nhận diện nhân vật")]
        public string characterName = "Warrior";
        [TextArea(2, 4)]
        public string description = "Nhân vật cân bằng, dễ làm quen.";
        public Sprite portrait;
        public GameObject modelPrefab;
        [Tooltip("AnimatorOverrideController thay thế clip Idle/Move/Skill1/2/3 riêng cho nhân vật")]
        public AnimatorOverrideController animatorOverride;

        [Header("Chỉ số cơ bản")]
        [Min(10)] public int maxHealth = 100;
        public float forwardWalkSpeed = 6.0f;
        public float backWalkSpeed = 4.5f;
        public float jumpForce = 13.5f;
        public float gravity = -34f;
        [Tooltip("Tăng trọng lực lúc rơi xuống để nhảy dứt khoát, không bị trôi")]
        public float fallGravityMultiplier = 1.45f;

        [Header("Bộ 3 Chiêu Thức")]
        public MoveDataSO skill1Light;
        public MoveDataSO skill2Heavy;
        public MoveDataSO skill3Special;

        public MoveDataSO GetMove(MoveSlot slot)
        {
            return slot switch
            {
                MoveSlot.Skill1_Light => skill1Light,
                MoveSlot.Skill2_Heavy => skill2Heavy,
                MoveSlot.Skill3_Special => skill3Special,
                _ => null
            };
        }
    }
}

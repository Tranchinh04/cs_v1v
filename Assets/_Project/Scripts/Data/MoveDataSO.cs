using UnityEngine;

namespace FightingGame3D.Data
{
    public enum MoveSlot
    {
        Skill1_Light = 0,
        Skill2_Heavy = 1,
        Skill3_Special = 2
    }

    [CreateAssetMenu(fileName = "NewMoveData", menuName = "FightingGame/Move Data")]
    public class MoveDataSO : ScriptableObject
    {
        [Header("Thông tin chiêu thức")]
        public string moveName = "Light Attack";
        public MoveSlot slot = MoveSlot.Skill1_Light;
        [Tooltip("Tên State trong Animator Controller (VD: Skill1, Skill2, Skill3)")]
        public string animatorStateName = "Skill1";

        [Header("Frame Data (Chuẩn 60 FPS: 1 giây = 60 frames)")]
        [Min(1)] public int startupFrames = 6;
        [Min(1)] public int activeFrames = 4;
        [Min(1)] public int recoveryFrames = 12;

        public int TotalFrames => startupFrames + activeFrames + recoveryFrames;

        [Header("Sát thương & Phòng thủ")]
        [Min(0)] public int damage = 10;
        [Min(0)] public int chipDamage = 2;
        [Tooltip("Bật true nếu chiêu này phá vỡ thế đỡ (phù hợp cho Chiêu 2 Heavy)")]
        public bool breaksGuard = false;
        [Tooltip("Bật true nếu đánh trúng sẽ làm đối thủ ngã (Knockdown)")]
        public bool causesKnockdown = false;

        [Header("Stun, Hitstop & Đẩy lùi")]
        [Min(1)] public int hitstunFrames = 16;
        [Min(1)] public int blockstunFrames = 10;
        [Min(0)] public int hitstopFrames = 5;
        public Vector2 knockbackOnHit = new Vector2(4.5f, 0f);
        public Vector2 knockbackOnBlock = new Vector2(2.5f, 0f);
        [Tooltip("Lực lao nhẹ về phía trước khi ra đòn (tùy chọn)")]
        public float forwardLungeSpeed = 0f;

        [Header("Cooldown & Combo Cancel")]
        [Min(0f)] public float cooldownSeconds = 0f;
        [Tooltip("Cho phép hủy animation sang Chiêu 2 hoặc Chiêu 3 khi đánh trúng")]
        public bool canCancelOnHit = false;

        [Header("Hitbox (Tọa độ tương đối theo hướng nhìn nhân vật)")]
        public Vector3 hitboxOffset = new Vector3(1.0f, 1.1f, 0f);
        public Vector3 hitboxSize = new Vector3(1.1f, 0.8f, 0.8f);

        [Header("Đạn / Kiếm khí (Tùy chọn cho Chiêu 3 tầm xa)")]
        public GameObject projectilePrefab;
        public Vector3 projectileSpawnOffset = new Vector3(1.0f, 1.1f, 0f);
        public float projectileSpeed = 14f;
        public float projectileLifetime = 2.0f;

        [Header("VFX & SFX")]
        public GameObject hitVfxPrefab;
        public GameObject blockVfxPrefab;
        public AudioClip swingSfx;
        public AudioClip hitSfx;
        public AudioClip blockSfx;
    }
}

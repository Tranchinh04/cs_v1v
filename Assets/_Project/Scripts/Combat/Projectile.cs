using UnityEngine;
using FightingGame3D.Data;
using FightingGame3D.Fighter;

namespace FightingGame3D.Combat
{
    /// <summary>
    /// Đạn / Kiếm khí di chuyển trên mặt phẳng 2.5D (trục X) theo chuẩn FixedUpdate 60Hz.
    /// Dùng cho các nhân vật có Chiêu 3 bắn tầm xa.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private Vector3 hitSize = new Vector3(0.8f, 0.8f, 0.8f);
        [SerializeField] private LayerMask hurtboxLayer = ~0;

        private FighterController _owner;
        private MoveDataSO _moveData;
        private int _direction;
        private float _speed;
        private float _remainingLifetime;
        private bool _hasHit;

        public void Initialize(FighterController owner, MoveDataSO moveData, int facingDirection)
        {
            _owner = owner;
            _moveData = moveData;
            _direction = facingDirection >= 0 ? 1 : -1;
            _speed = moveData.projectileSpeed;
            _remainingLifetime = moveData.projectileLifetime;
            _hasHit = false;

            transform.rotation = Quaternion.Euler(0f, _direction > 0 ? 90f : -90f, 0f);
        }

        private void FixedUpdate()
        {
            if (_hasHit || _moveData == null) return;
            if (Core.HitstopManager.Instance != null && Core.HitstopManager.Instance.IsFrozen) return;

            float dt = Time.fixedDeltaTime;
            Vector3 pos = transform.position;
            pos.x += _direction * _speed * dt;
            pos.z = 0f;
            transform.position = pos;

            CheckHit();

            _remainingLifetime -= dt;
            if (_remainingLifetime <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void CheckHit()
        {
            Collider[] hits = Physics.OverlapBox(
                transform.position,
                hitSize * 0.5f,
                Quaternion.identity,
                hurtboxLayer,
                QueryTriggerInteraction.Collide);

            foreach (Collider col in hits)
            {
                if (!col.TryGetComponent(out Hurtbox hurtbox)) continue;
                if (hurtbox.Owner == null || hurtbox.Owner == _owner) continue;

                _hasHit = true;
                hurtbox.Owner.ReceiveHit(_owner, _moveData, transform.position);
                Destroy(gameObject);
                return;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.5f);
            Gizmos.DrawWireCube(transform.position, hitSize);
        }
    }
}

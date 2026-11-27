using UnityEngine;
using FightingGame3D.Fighter;

namespace FightingGame3D.Combat
{
    /// <summary>
    /// Gắn lên Collider cơ thể của nhân vật (nên đặt Layer là "Hurtbox").
    /// Hitbox sẽ dùng Physics.OverlapBox tìm component này để xác định đối thủ bị trúng đòn.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour
    {
        [SerializeField] private FighterController owner;

        public FighterController Owner => owner;

        private void Reset()
        {
            owner = GetComponentInParent<FighterController>();
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void SetOwner(FighterController fighter)
        {
            owner = fighter;
        }
    }
}

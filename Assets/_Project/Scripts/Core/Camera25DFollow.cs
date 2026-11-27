using UnityEngine;

namespace FightingGame3D.Core
{
    /// <summary>
    /// Camera 2.5D tự động căn giữa 2 nhân vật và zoom ra/vào theo khoảng cách.
    /// Dùng được ngay từ Tuần 1 (sau này bạn có thể thay bằng Cinemachine Target Group nếu muốn thêm hiệu ứng nâng cao).
    /// </summary>
    public class Camera25DFollow : MonoBehaviour
    {
        [Header("2 Đấu sĩ cần bám theo")]
        [SerializeField] private Transform target1;
        [SerializeField] private Transform target2;

        [Header("Cấu hình góc nhìn 2.5D")]
        [SerializeField] private float heightOffset = 1.7f;
        [SerializeField] private float minDistanceZ = -6.5f;
        [SerializeField] private float maxDistanceZ = -11.5f;
        [SerializeField] private float zoomFactor = 0.7f;
        [SerializeField] private float smoothSpeed = 8f;
        [SerializeField] private float minCameraX = -4.5f;
        [SerializeField] private float maxCameraX = 4.5f;

        private void LateUpdate()
        {
            if (target1 == null || target2 == null) return;

            Vector3 midPoint = (target1.position + target2.position) * 0.5f;
            float fighterDistance = Mathf.Abs(target1.position.x - target2.position.x);

            float desiredX = Mathf.Clamp(midPoint.x, minCameraX, maxCameraX);
            float desiredY = midPoint.y * 0.45f + heightOffset;
            float desiredZ = Mathf.Clamp(minDistanceZ - fighterDistance * zoomFactor, maxDistanceZ, minDistanceZ);

            Vector3 desiredPos = new Vector3(desiredX, desiredY, desiredZ);
            transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
            transform.LookAt(new Vector3(desiredX, desiredY - 0.35f, 0f));
        }
    }
}

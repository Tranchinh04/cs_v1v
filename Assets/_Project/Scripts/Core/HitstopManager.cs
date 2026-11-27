using System;
using UnityEngine;

namespace FightingGame3D.Core
{
    /// <summary>
    /// Quản lý Hitstop (đóng băng khung hình chuẩn 60Hz khi đánh trúng / đỡ đòn).
    /// Tách biệt hoàn toàn khỏi Time.timeScale để Particle VFX và UI vẫn chạy mượt trong lúc khựng đòn.
    /// </summary>
    public class HitstopManager : MonoBehaviour
    {
        public static HitstopManager Instance { get; private set; }

        public bool IsFrozen => _remainingFreezeFrames > 0;
        public event Action<bool> OnFreezeStateChanged;

        private int _remainingFreezeFrames;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void TriggerHitstop(int frames)
        {
            if (frames <= 0) return;

            bool wasFrozen = IsFrozen;
            _remainingFreezeFrames = Mathf.Max(_remainingFreezeFrames, frames);

            if (!wasFrozen)
            {
                OnFreezeStateChanged?.Invoke(true);
            }
        }

        public void ClearHitstop()
        {
            if (!IsFrozen) return;
            _remainingFreezeFrames = 0;
            OnFreezeStateChanged?.Invoke(false);
        }

        private void FixedUpdate()
        {
            if (_remainingFreezeFrames <= 0) return;

            _remainingFreezeFrames--;
            if (_remainingFreezeFrames <= 0)
            {
                OnFreezeStateChanged?.Invoke(false);
            }
        }
    }
}

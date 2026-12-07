using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Zero-allocation rolling FPS and frame-time tracker for WebGL performance monitoring.
    /// </summary>
    public sealed class PerformanceMonitor : MonoBehaviour
    {
        [SerializeField] private float sampleWindowSeconds = 0.5f;

        private float _accumulatedTime;
        private int _frameCount;
        private float _worstFrameMs;

        public float CurrentFps { get; private set; }
        public float AverageFrameMs { get; private set; }
        public float WorstFrameMs { get; private set; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            float dtMs = dt * 1000f;
            if (dtMs > _worstFrameMs)
            {
                _worstFrameMs = dtMs;
            }

            _accumulatedTime += dt;
            _frameCount++;

            if (_accumulatedTime >= sampleWindowSeconds)
            {
                CurrentFps = _frameCount / _accumulatedTime;
                AverageFrameMs = (_accumulatedTime / _frameCount) * 1000f;
                WorstFrameMs = _worstFrameMs;

                _accumulatedTime = 0f;
                _frameCount = 0;
                _worstFrameMs = 0f;
            }
        }
    }
}

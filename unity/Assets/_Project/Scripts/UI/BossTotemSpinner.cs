using UnityEngine;

namespace TezosArena.UI
{
    /// <summary>
    /// Animates the Milestone 2 Captain Scrapbeard Prototype Boss Totem (rotating energy ring & pulsing core).
    /// </summary>
    public sealed class BossTotemSpinner : MonoBehaviour
    {
        public Transform ringTransform;
        public Transform coreTransform;
        public float ringSpeed = 48f;

        private Vector3 _baseCoreScale = Vector3.one;

        private void Awake()
        {
            if (coreTransform != null) _baseCoreScale = coreTransform.localScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (ringTransform != null)
            {
                ringTransform.Rotate(Vector3.up, ringSpeed * dt, Space.Self);
            }
            if (coreTransform != null)
            {
                float pulse = 1f + 0.10f * Mathf.Sin(Time.time * 3.8f);
                coreTransform.localScale = _baseCoreScale * pulse;
            }
        }
    }
}

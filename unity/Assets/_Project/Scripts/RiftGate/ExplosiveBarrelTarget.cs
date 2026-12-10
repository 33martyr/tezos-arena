using UnityEngine;

namespace TezosArena.RiftGate
{
    public sealed class ExplosiveBarrelTarget : MonoBehaviour
    {
        public float blastRadius = 10.5f;
        public float bossDamage = 210f;
        public float respawnTime = 22f;
        public bool IsIntact => _intact;

        private bool _intact = true;
        private float _respawnTimer;
        private Renderer[] _renderers;
        private Collider[] _colliders;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        public bool Detonate()
        {
            if (!_intact) return false;
            _intact = false;
            _respawnTimer = respawnTime;
            SetVisuals(false);
            return true;
        }

        private void Update()
        {
            if (_intact) return;
            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                _intact = true;
                SetVisuals(true);
            }
        }

        private void SetVisuals(bool on)
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null) _renderers[i].enabled = on;
            }
            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                    if (_colliders[i] != null) _colliders[i].enabled = on;
            }
        }
    }
}

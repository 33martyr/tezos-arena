using UnityEngine;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Gently hovers surrounding battleplex spectator barges and pulses their thruster jets.
    /// </summary>
    public sealed class FloatingSpectatorBarge : MonoBehaviour
    {
        public Transform[] thrusterFlames;
        public float bobAmplitude = 0.55f;
        public float bobFrequency = 1.15f;
        public float phaseOffset;

        private Vector3 _basePos;
        private Vector3[] _baseFlameScales;

        private void Awake()
        {
            _basePos = transform.position;
            if (thrusterFlames != null)
            {
                _baseFlameScales = new Vector3[thrusterFlames.Length];
                for (int i = 0; i < thrusterFlames.Length; i++)
                {
                    _baseFlameScales[i] = thrusterFlames[i] != null ? thrusterFlames[i].localScale : Vector3.one;
                }
            }
        }

        private void Update()
        {
            float t = Time.time * bobFrequency + phaseOffset;
            float yOff = Mathf.Sin(t) * bobAmplitude;
            transform.position = new Vector3(_basePos.x, _basePos.y + yOff, _basePos.z);

            if (thrusterFlames != null)
            {
                for (int i = 0; i < thrusterFlames.Length; i++)
                {
                    Transform fl = thrusterFlames[i];
                    if (fl == null) continue;
                    float flicker = 0.88f + 0.22f * Mathf.Sin(Time.time * 16f + phaseOffset + i * 1.7f);
                    Vector3 b = _baseFlameScales[i];
                    fl.localScale = new Vector3(b.x, b.y * flicker, b.z);
                }
            }
        }
    }
}

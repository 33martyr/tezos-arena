using UnityEngine;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Animates Captain Scrapbeard (or the active Chaos Rift Boss variant) inside the Pirate Battleplex Arena:
    /// tracks the hero smoothly, sways mechanical anchor & cannon arms, and pulses the vulnerable energy core.
    /// (Full 4-phase attack AI & combat damage state machine lands in Milestones 3 & 5.)
    /// </summary>
    public sealed class BossArenaPresence : MonoBehaviour
    {
        public Transform heroTarget;
        public Transform upperBodyPivot;
        public Transform cannonArmPivot;
        public Transform anchorArmPivot;
        public Transform energyCore;
        public Transform rotatingRing;

        private Vector3 _baseCoreScale = Vector3.one;
        private Vector3 _basePos;

        private void Awake()
        {
            _basePos = transform.position;
            if (energyCore != null) _baseCoreScale = energyCore.localScale;
        }

        private void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            // Menacing heavy mechanical breathing
            transform.position = new Vector3(_basePos.x, _basePos.y + Mathf.Sin(t * 2.1f) * 0.12f, _basePos.z);

            if (upperBodyPivot != null && heroTarget != null)
            {
                Vector3 toHero = heroTarget.position - upperBodyPivot.position;
                toHero.y = 0f;
                if (toHero.sqrMagnitude > 0.25f)
                {
                    Quaternion look = Quaternion.LookRotation(toHero.normalized, Vector3.up);
                    upperBodyPivot.rotation = Quaternion.Slerp(upperBodyPivot.rotation, look, 3.2f * dt);
                }
            }

            if (cannonArmPivot != null)
            {
                cannonArmPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f) * 10f, 0f, 0f);
            }
            if (anchorArmPivot != null)
            {
                anchorArmPivot.localRotation = Quaternion.Euler(-8f + Mathf.Sin(t * 1.4f + 1.1f) * 14f, 0f, 8f);
            }
            if (rotatingRing != null)
            {
                rotatingRing.Rotate(Vector3.up, 55f * dt, Space.Self);
            }
            if (energyCore != null)
            {
                float pulse = 1f + 0.14f * Mathf.Sin(t * 4.4f);
                energyCore.localScale = _baseCoreScale * pulse;
            }
        }
    }
}

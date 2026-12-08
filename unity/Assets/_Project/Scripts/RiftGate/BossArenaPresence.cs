using UnityEngine;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Animates the active Battleplex Boss inside the arena:
    /// - Arachnid mode (1A Jumping Spider Monster 3D PBR model): stalks & faces the hero,
    ///   crouches with predatory coil squash/stretch, performs periodic telegraphed leap-slams,
    ///   and triggers an expanding energy shockwave ring upon landing.
    /// - Mech Pirate mode (1B Captain Scrapbeard): tracks the hero with upper torso, sways cannon & anchor arms,
    ///   and pulses its vulnerable energy core.
    /// (Full multi-phase combat AI & HP damage logic lands in Milestones 3 & 5.)
    /// </summary>
    public sealed class BossArenaPresence : MonoBehaviour
    {
        public Transform heroTarget;
        public bool isJumpingSpiderMode = false;

        [Header("Mech Pirate Rig (1B)")]
        public Transform upperBodyPivot;
        public Transform cannonArmPivot;
        public Transform anchorArmPivot;
        public Transform energyCore;
        public Transform rotatingRing;

        [Header("Jumping Spider Rig (1A)")]
        public Transform spiderModelPivot;
        public Transform shockwaveRing;
        public Renderer spiderMeshRenderer;

        private Vector3 _baseCoreScale = Vector3.one;
        private Vector3 _baseSpiderScale = Vector3.one;
        private Vector3 _basePos;
        private MaterialPropertyBlock _spiderMpb;
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _basePos = transform.position;
            if (energyCore != null) _baseCoreScale = energyCore.localScale;
            if (spiderModelPivot != null) _baseSpiderScale = spiderModelPivot.localScale;
            _spiderMpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            if (isJumpingSpiderMode)
            {
                UpdateJumpingSpiderBoss(t, dt);
                return;
            }

            // Menacing heavy mechanical breathing (1B Captain Scrapbeard)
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

        private void UpdateJumpingSpiderBoss(float t, float dt)
        {
            // Smoothly turn the spider's glowing eyes to face the hero across the Battleplex
            if (heroTarget != null)
            {
                Vector3 toHero = heroTarget.position - transform.position;
                toHero.y = 0f;
                if (toHero.sqrMagnitude > 0.25f)
                {
                    Quaternion look = Quaternion.LookRotation(toHero.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 3.6f * dt);
                }
            }

            // 5.2s cycle: 0..2.8s stalking idle/sway, 2.8..3.55s predatory crouch charge,
            // 3.55..4.35s high jumping-spider pounce leap, 4.35..5.2s heavy slam + shockwave ring!
            const float cycle = 5.2f;
            float phase = t % cycle;

            float jumpY = 0f;
            float pitchDeg = 0f;
            float rollDeg = Mathf.Sin(t * 3.4f) * 2.2f;
            float sx = 1f;
            float sy = 1f;
            float sz = 1f;
            float eyeBoost = 1.65f + 0.35f * Mathf.Sin(t * 5.0f);
            float ringScale = 0.01f;

            if (phase < 2.8f)
            {
                // Predatory side-to-side stalk breathing
                float breathe = Mathf.Sin(t * 3.6f);
                sy = 1f + breathe * 0.045f;
                sx = 1f - breathe * 0.025f;
                sz = 1f - breathe * 0.025f;
                pitchDeg = Mathf.Sin(t * 2.2f) * 3.5f;
            }
            else if (phase < 3.55f)
            {
                // Deep spider coil crouch + glowing eye charge telegraph
                float u = (phase - 2.8f) / 0.75f;
                float ease = u * u * (3f - 2f * u);
                sy = Mathf.Lerp(1f, 0.74f, ease);
                sx = Mathf.Lerp(1f, 1.13f, ease);
                sz = Mathf.Lerp(1f, 1.11f, ease);
                pitchDeg = Mathf.Lerp(0f, 10f, ease);
                eyeBoost = Mathf.Lerp(1.8f, 3.6f, ease);
            }
            else if (phase < 4.35f)
            {
                // Explosive jumping-spider vertical arc leap
                float u = (phase - 3.55f) / 0.80f;
                jumpY = Mathf.Sin(u * Mathf.PI) * 2.75f;
                float stretch = Mathf.Sin(u * Mathf.PI);
                sy = 1f + stretch * 0.14f;
                sx = 1f - stretch * 0.07f;
                sz = 1f + stretch * 0.06f;
                pitchDeg = Mathf.Lerp(-16f, 14f, u);
                rollDeg = 0f;
                eyeBoost = 3.2f;
            }
            else
            {
                // Heavy landing squash + expanding floor energy shockwave ring
                float u = (phase - 4.35f) / 0.85f;
                float bounce = Mathf.Exp(-u * 6.5f) * Mathf.Cos(u * Mathf.PI * 3f);
                sy = 1f - 0.18f * Mathf.Exp(-u * 5f) + bounce * 0.06f;
                sx = 1f + 0.12f * Mathf.Exp(-u * 5f);
                sz = 1f + 0.12f * Mathf.Exp(-u * 5f);
                ringScale = Mathf.Lerp(1.2f, 9.5f, u);
                eyeBoost = Mathf.Lerp(3.0f, 1.7f, u);
            }

            transform.position = new Vector3(_basePos.x, _basePos.y + jumpY, _basePos.z);

            if (spiderModelPivot != null)
            {
                spiderModelPivot.localScale = new Vector3(_baseSpiderScale.x * sx, _baseSpiderScale.y * sy, _baseSpiderScale.z * sz);
                spiderModelPivot.localRotation = Quaternion.Euler(pitchDeg, 0f, rollDeg);
            }

            if (rotatingRing != null)
            {
                rotatingRing.Rotate(Vector3.up, 42f * dt, Space.Self);
            }

            if (shockwaveRing != null)
            {
                bool activeRing = ringScale > 0.1f;
                if (shockwaveRing.gameObject.activeSelf != activeRing)
                {
                    shockwaveRing.gameObject.SetActive(activeRing);
                }
                if (activeRing)
                {
                    shockwaveRing.localScale = new Vector3(ringScale, 0.08f, ringScale);
                }
            }

            if (spiderMeshRenderer != null)
            {
                spiderMeshRenderer.GetPropertyBlock(_spiderMpb);
                _spiderMpb.SetColor(PropEmissionColor, new Color(1.0f, 0.62f, 0.25f, 1f) * eyeBoost);
                spiderMeshRenderer.SetPropertyBlock(_spiderMpb);
            }
        }
    }
}

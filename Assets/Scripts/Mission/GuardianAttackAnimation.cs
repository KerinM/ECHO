using UnityEngine;

namespace Echo.Mission
{
    [DisallowMultipleComponent]
    public sealed class GuardianAttackAnimation : MonoBehaviour
    {
        [SerializeField] private GuardianEnemy guardian;
        [SerializeField] private CharacterController body;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform leftShoulder;
        [SerializeField] private Transform rightShoulder;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private LineRenderer warningRing;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip slamClip;
        public bool HasAnimatedAttack { get; private set; }
        private float attackStarted = float.NegativeInfinity;
        private float struck = float.NegativeInfinity;
        private float hitUntil;
        private bool preparing;
        private void Awake()
        {
            if (guardian != null && body != null && torso != null && leftShoulder != null && rightShoulder != null &&
                leftLeg != null && rightLeg != null && warningRing != null && source != null && slamClip != null)
            {
                warningRing.enabled = false;
                return;
            }
            Debug.LogError("GuardianAttackAnimation: faltan pivotes, Guardian, Controller, anillo o audio.", this);
            enabled = false;
        }
        private void OnEnable()
        {
            if (guardian == null) return;
            guardian.AttackStarted += BeginAttack;
            guardian.AttackStruck += Strike;
            guardian.AttackCancelled += Cancel;
            guardian.Damaged += Flinch;
        }
        private void OnDisable()
        {
            if (guardian != null)
            {
                guardian.AttackStarted -= BeginAttack;
                guardian.AttackStruck -= Strike;
                guardian.AttackCancelled -= Cancel;
                guardian.Damaged -= Flinch;
            }
            if (warningRing != null) warningRing.enabled = false;
        }
        private void BeginAttack() { preparing = true; attackStarted = Time.time; HasAnimatedAttack = true; }
        private void Strike() { preparing = false; struck = Time.time; source.PlayOneShot(slamClip, 0.22f); }
        private void Cancel() { preparing = false; struck = float.NegativeInfinity; }
        private void Flinch() => hitUntil = Time.time + 0.13f;
        private void LateUpdate()
        {
            float speed = new Vector2(body.velocity.x, body.velocity.z).magnitude;
            float walk = Mathf.Sin(Time.time * 7f) * Mathf.Clamp01(speed / 2f);
            float armAngle = walk * 12f;
            float torsoAngle = 0f;
            if (preparing)
            {
                float t = Mathf.SmoothStep(0f, 1f, (Time.time - attackStarted) / guardian.WindupDuration);
                armAngle = Mathf.Lerp(0f, -155f, t);
                torsoAngle = -18f * t;
            }
            else if (Time.time - struck < 0.42f)
            {
                float t = (Time.time - struck) / 0.42f;
                armAngle = t < 0.2f ? Mathf.Lerp(-155f, -65f, t / 0.2f) : Mathf.Lerp(-65f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.8f));
                torsoAngle = Mathf.Lerp(24f, 0f, t);
            }
            if (Time.time < hitUntil) torsoAngle -= 12f;
            torso.localRotation = Quaternion.Euler(torsoAngle, 0f, -walk * 2f);
            leftShoulder.localRotation = Quaternion.Euler(armAngle, 0f, -5f);
            rightShoulder.localRotation = Quaternion.Euler(preparing || Time.time - struck < 0.42f ? armAngle : -armAngle, 0f, 5f);
            leftLeg.localRotation = Quaternion.Euler(walk * 18f, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-walk * 18f, 0f, 0f);
            warningRing.enabled = preparing || Time.time - struck < 0.16f;
            warningRing.widthMultiplier = preparing ? Mathf.Lerp(0.025f, 0.08f, (Time.time - attackStarted) / guardian.WindupDuration) : 0.13f;
        }
    }
}

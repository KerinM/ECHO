using UnityEngine;

namespace Echo.Player
{
    // IK humanoide sobre la locomoción: preparación, extensión y vuelta a guardia.
    // Debe estar en el mismo objeto que Animator; no mueve al Player ni usa root motion.
    [DisallowMultipleComponent]
    public sealed class PlayerAttackAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerController player;
        [SerializeField] private TrailRenderer leftTrail;
        [SerializeField] private TrailRenderer rightTrail;
        [SerializeField] private int ikLayer;
        [SerializeField, Min(0.1f)] private float duration = 0.48f;
        public bool HasAnimatedAttack { get; private set; }
        public float PoseWeight { get; private set; }
        public float MaxHandDisplacement { get; private set; }
        private Transform leftUpperArm, rightUpperArm, leftHand, rightHand, leftElbow, rightElbow;
        private float armLength;
        private float started = float.NegativeInfinity;
        private bool left;
        private Vector3 handStart;
        private Transform chest;
        private PlayerBow bow;
        private PlayerMantle mantle;
        public bool HasAnimatedMantle {get;private set;}
        public bool HasAnimatedBow {get;private set;}
        public float BowPoseWeight {get;private set;}

        private void Awake()
        {
            if (animator == null || !animator.isHuman || combat == null || player == null || leftTrail == null || rightTrail == null)
            {
                Debug.LogError("PlayerAttackAnimation: requiere Animator humanoide, Combat, Player y ambos trails; ejecuta Polish Gameplay.", this);
                enabled = false;
                return;
            }
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (leftUpperArm == null || rightUpperArm == null || leftElbow == null || rightElbow == null || leftHand == null || rightHand == null)
            {
                Debug.LogError("PlayerAttackAnimation: faltan huesos de los brazos en el Avatar.", this);
                enabled = false;
                return;
            }
            armLength = Vector3.Distance(rightUpperArm.position, rightElbow.position) + Vector3.Distance(rightElbow.position, rightHand.position);
            bow=player.GetComponent<PlayerBow>();
            mantle=player.GetComponent<PlayerMantle>();
            leftTrail.emitting = rightTrail.emitting = false;
        }
        private void OnEnable() { if (combat != null) combat.Attacked += BeginAttack; }
        private void OnDisable()
        {
            if (combat != null) combat.Attacked -= BeginAttack;
            if (leftTrail != null) leftTrail.emitting = false;
            if (rightTrail != null) rightTrail.emitting = false;
        }
        private void BeginAttack()
        {
            started = Time.time;
            left = !left;
            handStart = player.transform.InverseTransformPoint((left ? leftHand : rightHand).position);
            leftTrail.Clear();
            rightTrail.Clear();
        }

        private float pickupStarted = float.NegativeInfinity;
        public bool HasAnimatedPickup { get; private set; }
        public void BeginPickup() { pickupStarted = Time.time; }

        private void ApplyPickupPose()
        {
            float t = (Time.time - pickupStarted) / 0.34f;
            if (t < 0f || t >= 1f || !player.IsControlEnabled) return;
            HasAnimatedPickup = true;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.18f, (1f - t) / 0.45f));
            Vector3 target = rightUpperArm.position + player.transform.forward * armLength * 0.8f - Vector3.up * armLength * 0.25f;
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            animator.SetIKPosition(AvatarIKGoal.RightHand, target);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, weight * 0.6f);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightUpperArm.position + player.transform.right * armLength * 0.5f - Vector3.up * armLength * 0.35f);
            if (chest != null) animator.SetBoneLocalRotation(HumanBodyBones.Chest, chest.localRotation * Quaternion.Euler(7f * weight, -5f * weight, 0f));
        }
        private void OnAnimatorIK(int layerIndex)
        {
            if (!enabled || layerIndex != ikLayer) return;
            float t = (Time.time - started) / duration;
            bool active = t >= 0f && t < 1f && player.IsControlEnabled;
            PoseWeight = active ? Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.12f, (1f - t) / 0.4f)) : 0f;
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            leftTrail.emitting = active && left && t > 0.18f && t < 0.55f;
            rightTrail.emitting = active && !left && t > 0.18f && t < 0.55f;
            if(mantle!=null&&mantle.IsMantling){
                HasAnimatedMantle=true;leftTrail.emitting=rightTrail.emitting=false;
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand,.85f);animator.SetIKPosition(AvatarIKGoal.LeftHand,leftUpperArm.position+player.transform.forward*.35f+Vector3.up*.25f);
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand,.85f);animator.SetIKPosition(AvatarIKGoal.RightHand,rightUpperArm.position+player.transform.forward*.35f+Vector3.up*.25f);return;
            }
            if(bow!=null&&bow.Equipped&&player.IsControlEnabled){
                leftTrail.emitting=rightTrail.emitting=false;
                BowPoseWeight=Mathf.MoveTowards(BowPoseWeight,1,Time.deltaTime*6);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand,BowPoseWeight);animator.SetIKPosition(AvatarIKGoal.LeftHand,bow.GripPosition);
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand,BowPoseWeight);animator.SetIKPosition(AvatarIKGoal.RightHand,bow.StringPosition+player.transform.right*.05f);
                animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow,BowPoseWeight*.8f);animator.SetIKHintPosition(AvatarIKHint.RightElbow,rightUpperArm.position+player.transform.right*.45f-bow.AimDirection*.18f);
                animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow,BowPoseWeight*.6f);animator.SetIKHintPosition(AvatarIKHint.LeftElbow,leftUpperArm.position-player.transform.right*.25f-Vector3.up*.3f);
                HasAnimatedBow=BowPoseWeight>.5f;return;
            }
            BowPoseWeight=0;
            if (!active) { ApplyPickupPose(); return; }
            HasAnimatedAttack = true;
            Vector3 forward = player.transform.forward;
            Vector3 side = player.transform.right * (left ? -1f : 1f);
            Transform shoulder = left ? leftUpperArm : rightUpperArm;
            AvatarIKGoal goal = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            AvatarIKHint hint = left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
            Vector3 windup = shoulder.position - forward * armLength * 0.28f + side * armLength * 0.25f + Vector3.up * 0.08f;
            Vector3 extended = shoulder.position + forward * armLength * 0.96f - side * armLength * 0.08f;
            float extension = t < 0.22f ? 0f : t < 0.43f ? Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.21f) : 1f;
            Vector3 target = Vector3.Lerp(windup, extended, extension);
            animator.SetIKPositionWeight(goal, PoseWeight);
            animator.SetIKPosition(goal, target);
            animator.SetIKHintPositionWeight(hint, PoseWeight * 0.8f);
            animator.SetIKHintPosition(hint, shoulder.position + side * armLength * 0.65f - Vector3.up * armLength * 0.25f);
            AvatarIKGoal guardGoal = left ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
            Transform guardShoulder = left ? rightUpperArm : leftUpperArm;
            animator.SetIKPositionWeight(guardGoal, PoseWeight * 0.8f);
            animator.SetIKPosition(guardGoal, guardShoulder.position + forward * armLength * 0.4f + Vector3.up * 0.05f);
            if (chest != null)
                animator.SetBoneLocalRotation(HumanBodyBones.Chest, chest.localRotation * Quaternion.Euler(0f, (left ? 1f : -1f) * Mathf.Lerp(-12f, 16f, extension) * PoseWeight, 0f));
        }
        private void LateUpdate()
        {
            if (Time.time - started < duration && player.IsControlEnabled)
            {
                Vector3 position = player.transform.InverseTransformPoint((left ? leftHand : rightHand).position);
                MaxHandDisplacement = Mathf.Max(MaxHandDisplacement, Vector3.Distance(position, handStart));
            }
        }
    }
}

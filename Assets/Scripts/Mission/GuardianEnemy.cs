using Echo.Interactions;
using Echo.Player;
using TMPro;
using UnityEngine;

namespace Echo.Mission
{
    [RequireComponent(typeof(CharacterController)), DisallowMultipleComponent]
    public sealed class GuardianEnemy : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private MissionManager mission;
        [SerializeField] private InteractionLock seal;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private TMP_Text healthLabel;
        [SerializeField] private Transform viewCamera;
        [SerializeField, Min(1f)] private float maxHealth = 75f;
        [SerializeField, Min(0f)] private float moveSpeed = 2.5f;
        [SerializeField, Min(1f)] private float awarenessRadius = 10f;
        [SerializeField, Min(1f)] private float leashRadius = 11f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.85f;
        [SerializeField, Min(0.1f)] private float attackCooldown = 1.7f;
        [SerializeField, Min(0.1f)] private float windupTime = 0.6f;
        [SerializeField, Min(1f)] private float damage = 18f;
        public event System.Action Defeated;
        public event System.Action AttackStarted;
        public event System.Action AttackStruck;
        public event System.Action AttackCancelled;
        public event System.Action Damaged;
        public float WindupDuration => windupTime;
        public float Health { get; private set; }
        public float MaxHealth => maxHealth;
        public float DifficultyDamage { get; set; } = 1f;
        public float DifficultySpeed { get; set; } = 1f;
        public float IncomingDamage { get; set; } = 1f;
        public bool IsDefeated => Health <= 0f;
        private CharacterController body;
        private MaterialPropertyBlock colorBlock;
        private Vector3 home;
        private Vector3 restingScale;
        private float fallingSpeed;
        private float nextAttack;
        private float strikeTime;
        private float hitFlashUntil;
        private bool windingUp;
        private bool returningHome;
        private readonly RaycastHit[] groundHits = new RaycastHit[16];

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            if (player == null || vitals == null || mission == null || seal == null || bodyRenderer == null ||
                visualRoot == null || healthLabel == null || viewCamera == null)
            {
                Debug.LogError($"GuardianEnemy '{name}': faltan referencias. Ejecuta Setup Challenges.", this);
                enabled = false;
                return;
            }
            Health = maxHealth;
            home = transform.position;
            restingScale = visualRoot.localScale;
            colorBlock = new MaterialPropertyBlock();
            RefreshHealth();
        }

        private void Update()
        {
            if (IsDefeated) return;
            bool activePlayer = !vitals.IsDead && player.IsControlEnabled && !mission.IsCompleted;
            Vector3 toPlayer = player.transform.position - transform.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(toPlayer, Vector3.up);
            float homeDistance = Vector3.ProjectOnPlane(transform.position - home, Vector3.up).magnitude;
            if (homeDistance > leashRadius) returningHome = true;
            if (homeDistance < 0.7f) returningHome = false;
            bool pursuing = activePlayer && !returningHome && horizontal.magnitude <= awarenessRadius &&
                Mathf.Abs(toPlayer.y) < 3f && Vector3.Distance(player.transform.position, home) <= leashRadius + 2f;
            Vector3 move = Vector3.zero;

            if (windingUp)
            {
                if (!pursuing)
                {
                    windingUp = false;
                    AttackCancelled?.Invoke();
                }
                else if (Time.time >= strikeTime)
                {
                    windingUp = false;
                    nextAttack = Time.time + attackCooldown;
                    AttackStruck?.Invoke();
                    if (horizontal.magnitude <= attackRange + 0.2f && Mathf.Abs(toPlayer.y) < 1.2f && CanSeePlayer())
                        vitals.ApplyDamage(damage * DifficultyDamage);
                }
            }
            else if (pursuing)
            {
                Face(horizontal);
                if (horizontal.magnitude <= attackRange && CanSeePlayer())
                {
                    if (Time.time >= nextAttack)
                    {
                        windingUp = true;
                        strikeTime = Time.time + windupTime;
                        AttackStarted?.Invoke();
                    }
                }
                else move = AvoidObstacles(horizontal.normalized) * moveSpeed * DifficultySpeed;
            }
            else
            {
                Vector3 toHome = Vector3.ProjectOnPlane(home - transform.position, Vector3.up);
                if (toHome.magnitude > 0.3f)
                {
                    Face(toHome);
                    move = AvoidObstacles(toHome.normalized) * moveSpeed;
                }
            }
            if (move != Vector3.zero && !HasSafeGround(move.normalized)) move = Vector3.zero;
            fallingSpeed = body.isGrounded && fallingSpeed < 0f ? -2f : fallingSpeed - 20f * Time.deltaTime;
            body.Move((move + Vector3.up * fallingSpeed) * Time.deltaTime);
            float pulse = windingUp ? Mathf.Sin(Time.time * 22f) * 0.04f : Mathf.Sin(Time.time * 3f) * 0.015f;
            visualRoot.localScale = restingScale * (1f + pulse);
            Color emission = windingUp ? new Color(2f, 0.18f, 0.03f) : new Color(0.3f, 0.08f, 0.6f);
            if (Time.time < hitFlashUntil) emission = new Color(0.2f, 2f, 2f);
            colorBlock.SetColor("_EmissionColor", emission);
            bodyRenderer.SetPropertyBlock(colorBlock);
        }

        private void LateUpdate()
        {
            if (healthLabel != null && viewCamera != null) healthLabel.transform.rotation = viewCamera.rotation;
        }

        private bool CanSeePlayer()
        {
            Vector3 origin = transform.position + Vector3.up;
            Vector3 target = player.transform.position + Vector3.up;
            return !Physics.Linecast(origin, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<PlayerController>() == player;
        }

        private Vector3 AvoidObstacles(Vector3 direction)
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            if (!Physics.SphereCast(origin, 0.3f, direction, out RaycastHit hit, 1.1f, ~0, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<PlayerController>() == player) return direction;
            Vector3 tangent = Vector3.Cross(Vector3.up, hit.normal).normalized;
            if (Vector3.Dot(tangent, direction) < 0f) tangent = -tangent;
            if (tangent.sqrMagnitude < 0.01f) tangent = Vector3.Cross(Vector3.up, direction);
            return tangent;
        }

        private bool HasSafeGround(Vector3 direction)
        {
            Vector3 origin = transform.position + direction * 0.7f + Vector3.up * 0.8f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 2.2f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider candidate = groundHits[i].collider;
                if (candidate == body || candidate.GetComponentInParent<PlayerController>() != null ||
                    candidate.GetComponentInParent<GuardianEnemy>() != null) continue;
                if (groundHits[i].normal.y > 0.6f) return true;
            }
            return false;
        }

        private void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 240f * Time.deltaTime);
        }

        public bool TakeDamage(float amount)
        {
            if (!enabled || IsDefeated || mission.IsCompleted || amount <= 0f) return false;
            Health = Mathf.Max(0f, Health - amount * IncomingDamage);
            hitFlashUntil = Time.time + 0.14f;
            Damaged?.Invoke();
            RefreshHealth();
            if (IsDefeated)
            {
                seal.Release();
                Defeated?.Invoke();
                body.enabled = false;
                gameObject.SetActive(false);
            }
            return true;
        }

        private void RefreshHealth() => healthLabel.text = $"Guardián  {Mathf.CeilToInt(Health)}/{Mathf.CeilToInt(maxHealth)}";
    }
}

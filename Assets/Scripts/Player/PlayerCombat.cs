using System.Collections;
using System.Collections.Generic;
using Echo.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private PlayerAnimator playerAnimator;
        [SerializeField] private LineRenderer attackArc;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip swingClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField, Min(1f)] private float damage = 25f;
        [SerializeField, Min(0.1f)] private float reach = 2.8f;
        [SerializeField, Min(0f)] private float staminaCost = 20f;
        [SerializeField, Min(0.1f)] private float cooldown = 0.55f;
        [SerializeField, Min(0f)] private float strikeDelay = 0.19f;
        [SerializeField] private bool useInteractGesture = true;
        public event System.Action Attacked;
        public event System.Action<Vector3> HitConfirmed;
        public bool IsAttacking => attackRoutine != null;
        private PlayerBow bow;
        private float nextAttack;
        private readonly Collider[] hits = new Collider[64];
        private readonly HashSet<GuardianEnemy> damaged = new HashSet<GuardianEnemy>();
        private Coroutine arcRoutine;
        private Coroutine attackRoutine;

        private void Awake()
        {
            if (player != null && vitals != null && playerAnimator != null && attackArc != null &&
                source != null && swingClip != null && hitClip != null)
            {
                attackArc.enabled = false;
                return;
            }
            Debug.LogError("PlayerCombat: faltan referencias a Player, Vitals, Animator, arco o audio.", this);
            enabled = false;
        }

        private void Update()
        {
            if(bow!=null&&bow.Equipped)return;
            if (PlayerInputReader.Attack)
                TryAttack();
        }

        private void OnDisable()
        {
            if (arcRoutine != null) StopCoroutine(arcRoutine);
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            if (attackArc != null) attackArc.enabled = false;
            arcRoutine = null;
            attackRoutine = null;
        }

        public bool TryAttack()
        {
            if (!enabled || !player.IsControlEnabled || vitals.IsDead || attackRoutine != null || Time.time < nextAttack ||
                !vitals.TrySpendStamina(staminaCost)) return false;
            nextAttack = Time.time + cooldown;
            if (useInteractGesture) playerAnimator.PlayInteract();
            Attacked?.Invoke();
            attackRoutine = StartCoroutine(AttackSequence());
            return true;
        }

        private IEnumerator AttackSequence()
        {
            yield return new WaitForSeconds(strikeDelay);
            if (!player.IsControlEnabled || vitals.IsDead)
            {
                attackRoutine = null;
                yield break;
            }
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(swingClip, 0.18f);
            ResolveHit();
            if (arcRoutine != null) StopCoroutine(arcRoutine);
            arcRoutine = StartCoroutine(ShowArc());
            yield return new WaitForSeconds(0.28f);
            attackRoutine = null;
        }

        private void ResolveHit()
        {
            damaged.Clear();
            Vector3 origin = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, reach, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                GuardianEnemy enemy = hits[i].GetComponentInParent<GuardianEnemy>();
                if (enemy == null || enemy.IsDefeated || damaged.Contains(enemy)) continue;
                Vector3 direction = enemy.transform.position + Vector3.up - origin;
                if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up)) > 65f) continue;
                if (Physics.Linecast(origin, enemy.transform.position + Vector3.up, out RaycastHit obstruction,
                        ~0, QueryTriggerInteraction.Ignore) && obstruction.collider.GetComponentInParent<GuardianEnemy>() != enemy)
                    continue;
                damaged.Add(enemy);
                if (enemy.TakeDamage(damage))
                {
                    source.PlayOneShot(hitClip, 0.28f);
                    HitConfirmed?.Invoke(enemy.transform.position + Vector3.up * 1.3f);
                }
            }
        }

        private IEnumerator ShowArc()
        {
            attackArc.enabled = true;
            for (int i = 0; i < attackArc.positionCount; i++)
            {
                float angle = Mathf.Lerp(-65f, 65f, (float)i / (attackArc.positionCount - 1));
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                attackArc.SetPosition(i, Vector3.up + direction * (reach - 0.3f));
            }
            yield return new WaitForSeconds(0.15f);
            attackArc.enabled = false;
            arcRoutine = null;
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Interactions
{
    /// <summary>
    /// Va en el Player. Detecta qué Interactable tiene el jugador dentro de su zona
    /// y lo ejecuta al pulsar E (una vez por pulsación).
    /// </summary>
    public class InteractionController : MonoBehaviour
    {
        [Header("Detección")]
        [Tooltip("Capa(s) donde están las zonas de interacción. Debe ser 'Interactable'.")]
        [SerializeField] private LayerMask interactableMask;
        [Tooltip("Radio de la esfera que representa al jugador al detectar zonas.")]
        [SerializeField] private float detectionRadius = 0.5f;
        [Tooltip("Desplazamiento local del centro de detección (aprox. el torso).")]
        [SerializeField] private Vector3 detectionOffset = new Vector3(0f, 0.9f, 0f);

        private const int BufferSize = 16;
        private readonly Collider[] hits = new Collider[BufferSize];
        private Interactable current;
        private bool interactionEnabled = true;
        private Coroutine pendingInteraction;

        public void SetInteractionEnabled(bool value)
        {
            interactionEnabled = value;
            if (!value) CancelPendingInteraction();
            if (!value && current != null)
            {
                current = null;
                FocusChanged?.Invoke(null);
            }
        }

        /// <summary>Interactable actualmente enfocado (puede ser null).</summary>
        public Interactable CurrentTarget => current;

        /// <summary>Se dispara solo cuando cambia el objetivo enfocado (incluye null).</summary>
        public event Action<Interactable> FocusChanged;

        /// <summary>Se dispara después de que el jugador ejecuta una interacción válida (etapa 2).</summary>
        public event Action<Interactable> Interacted;
        public event Action<Interactable> InteractionStarted;

        private void Awake()
        {
            if (interactableMask.value == 0)
            {
                Debug.LogError("InteractionController: 'Interactable Mask' está vacío. " +
                               "Selecciona la capa 'Interactable' en el Inspector.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            CancelPendingInteraction();
            if (current != null)
            {
                current = null;
                FocusChanged?.Invoke(null);
            }
        }

        private void Update()
        {
            if (!interactionEnabled) return;
            Interactable best = FindBestInteractable();
            if (best != current)
            {
                current = best;
                FocusChanged?.Invoke(current);
            }

            if (current != null && Echo.Player.PlayerInputReader.Interact)
            {
                TryInteract(current);
            }
        }

        public bool TryInteract(Interactable target)
        {
            if (!isActiveAndEnabled || !interactionEnabled || pendingInteraction != null ||
                target == null || !target.isActiveAndEnabled || !target.CanInteract(gameObject)) return false;
            InteractionStarted?.Invoke(target);
            if (target.PreparationSeconds > 0f)
                pendingInteraction = StartCoroutine(CompletePreparedInteraction(target, target.PreparationSeconds));
            else CompleteInteraction(target);
            return true;
        }

        private IEnumerator CompletePreparedInteraction(Interactable target, float delay)
        {
            yield return new WaitForSeconds(delay);
            pendingInteraction = null;
            if (interactionEnabled && target != null && target.isActiveAndEnabled && target.CanInteract(gameObject))
                CompleteInteraction(target);
        }

        private void CompleteInteraction(Interactable target)
        {
            target.Interact(gameObject);
            Interacted?.Invoke(target);
        }

        private void CancelPendingInteraction()
        {
            if (pendingInteraction != null) StopCoroutine(pendingInteraction);
            pendingInteraction = null;
        }

        private Interactable FindBestInteractable()
        {
            Vector3 center = transform.TransformPoint(detectionOffset);
            int count = Physics.OverlapSphereNonAlloc(
                center, detectionRadius, hits, interactableMask, QueryTriggerInteraction.Collide);

            Interactable best = null;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Interactable candidate = hits[i].GetComponentInParent<Interactable>();
                if (candidate == null || !candidate.isActiveAndEnabled) continue;
                if (!candidate.CanInteract(gameObject)) continue;

                float sqrDistance = (candidate.transform.position - center).sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    best = candidate;
                }
            }

            return best;
        }
    }
}

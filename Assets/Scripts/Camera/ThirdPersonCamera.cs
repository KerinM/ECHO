using UnityEngine;
using Echo.Player;
using UnityEngine.InputSystem;

namespace Echo.CameraSystem
{
    /// <summary>
    /// Cámara en tercera persona con órbita de ratón, límites verticales,
    /// seguimiento suave y prevención básica de que atraviese paredes.
    /// Esc libera o recupera el cursor.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Objetivo")]
        [Tooltip("Punto que la cámara mira, normalmente CameraTarget (hijo del Player).")]
        [SerializeField] private Transform target;

        [Header("Distancia")]
        [SerializeField] private float distance = 5f;
        [SerializeField] private float minDistance = 1f;

        [Header("Ratón")]
        [SerializeField] private float sensitivity = 0.12f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float initialPitch = 15f;

        [Header("Suavizado")]
        [Tooltip("Tiempo de suavizado del seguimiento. 0 = sin suavizado.")]
        [SerializeField] private float followSmoothTime = 0.05f;

        [Header("Colisión de cámara")]
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("Cursor")]
        [SerializeField] private bool lockCursorOnStart = true;

        [SerializeField] private float gamepadLookSpeed = 140f;
        private Vector2 stickLook;
        private float yaw;
        private float pitch;
        private float currentDistance;
        private Vector3 smoothedPivot;
        private Vector3 pivotVelocity;
        private bool cursorLocked;
        private bool inputEnabled = true;

        public float Yaw => yaw;
        public bool FirstPerson { get; private set; }
        private PlayerBow bow;
        private Camera view;
        private float normalFov;
        private float shoulderBlend;
        public bool ShoulderAimActive=>bow!=null&&bow.IsAiming&&!FirstPerson;
        private SkinnedMeshRenderer[] bodyRenderers;
        public void SetFirstPerson(bool value)
        {
            FirstPerson=value;
            if(bodyRenderers==null && target!=null)bodyRenderers=target.GetComponentInParent<PlayerController>().GetComponentsInChildren<SkinnedMeshRenderer>();
            if(bodyRenderers!=null)foreach(var r in bodyRenderers)r.shadowCastingMode=value?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
            if(target!=null){smoothedPivot=target.position;pivotVelocity=Vector3.zero;}
        }

        private void Start()
        {
            if (target == null)
            {
                Debug.LogError("ThirdPersonCamera: falta asignar el 'Target' (CameraTarget) en el Inspector.", this);
                enabled = false;
                return;
            }

            yaw = target.eulerAngles.y;
            pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            currentDistance = distance;
            smoothedPivot = target.position;
            bow=target.GetComponentInParent<PlayerController>().GetComponent<PlayerBow>();view=GetComponent<Camera>();normalFov=view.fieldOfView;

            SetCursorLocked(lockCursorOnStart);
        }

        private void Update()
        {
            if (!inputEnabled) return;
            if((Keyboard.current!=null&&Keyboard.current.vKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.rightStickButton.wasPressedThisFrame))SetFirstPerson(!FirstPerson);

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(!cursorLocked);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (inputEnabled && cursorLocked && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                float aimScale=bow!=null&&bow.IsAiming?.65f:1f;
                yaw += delta.x * sensitivity * aimScale;
                pitch -= delta.y * sensitivity * aimScale;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Vector2 stick = inputEnabled && Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
            stickLook = Vector2.Lerp(stickLook, stick, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (inputEnabled) {
                float aimScale=bow!=null&&bow.IsAiming?.65f:1f;
                yaw += stickLook.x * gamepadLookSpeed * aimScale * Time.unscaledDeltaTime;
                pitch = Mathf.Clamp(pitch - stickLook.y * gamepadLookSpeed * .75f * aimScale * Time.unscaledDeltaTime, minPitch, maxPitch);
            }
            smoothedPivot = followSmoothTime > 0f
                ? Vector3.SmoothDamp(smoothedPivot, target.position, ref pivotVelocity, followSmoothTime)
                : target.position;

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            bool aiming=bow!=null&&bow.IsAiming;
            shoulderBlend=Mathf.MoveTowards(shoulderBlend,ShoulderAimActive?1:0,Time.unscaledDeltaTime*6);
            if(view!=null)view.fieldOfView=Mathf.Lerp(view.fieldOfView,aiming?(FirstPerson?55:48):normalFov,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
            if(FirstPerson){transform.SetPositionAndRotation(target.GetComponentInParent<PlayerController>().transform.position+Vector3.up*1.65f,rotation);return;}
            Vector3 direction = rotation * Vector3.back;

            Vector3 pivot=smoothedPivot;
            if(shoulderBlend>.001f){Vector3 offset=(rotation*Vector3.right*.7f+Vector3.up*.12f)*shoulderBlend;if(Physics.SphereCast(pivot,collisionRadius,offset.normalized,out RaycastHit sideHit,offset.magnitude,collisionMask,QueryTriggerInteraction.Ignore))offset=offset.normalized*Mathf.Max(0,sideHit.distance-.05f);pivot+=offset;}
            float desiredDistance=Mathf.Lerp(distance,3.1f,shoulderBlend);
            float targetDistance = desiredDistance;
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit,
                    desiredDistance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                targetDistance = Mathf.Max(minDistance, hit.distance);
            }

            // Se acerca de inmediato si hay un obstáculo; se aleja de forma gradual.
            currentDistance = targetDistance < currentDistance
                ? targetDistance
                : Mathf.MoveTowards(currentDistance, targetDistance, 10f * Time.deltaTime);

            transform.SetPositionAndRotation(pivot + direction * currentDistance, rotation);
        }

        /// <summary>
        /// Coloca la cámara de inmediato detrás del objetivo con un giro horizontal dado.
        /// Se usa después de un teletransporte para evitar que el suavizado arrastre la cámara.
        /// </summary>
        public void SnapTo(float newYaw)
        {
            if (target == null) return;

            yaw = newYaw;
            stickLook = Vector2.zero;
            smoothedPivot = target.position;
            pivotVelocity = Vector3.zero;
            currentDistance = distance;
            shoulderBlend=0;
        }

        public void SnapTo(float newYaw, float newPitch)
        {
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            SnapTo(newYaw);
        }

        /// <summary>
        /// Activa o bloquea el control de la cámara por el jugador.
        /// Al bloquear, también libera el cursor (necesario para pulsar botones de la interfaz).
        /// </summary>
        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            SetCursorLocked(value);
        }

        private void SetCursorLocked(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

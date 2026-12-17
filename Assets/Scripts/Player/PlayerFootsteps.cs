using Echo.Portals;
using UnityEngine;

namespace Echo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;
        [SerializeField] private PlayerController player;
        [SerializeField] private PortalTraveler traveler;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips;
        [SerializeField, Min(0.1f)] private float walkInterval = 0.48f;
        [SerializeField, Min(0.1f)] private float runInterval = 0.29f;
        [SerializeField, Range(0f, 1f)] private float volume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float runningVolume = 0.16f;
        private float elapsed;
        private int lastClip = -1;

        private void Awake()
        {
            if (controller == null || player == null || traveler == null || source == null ||
                clips == null || clips.Length == 0 || System.Array.Exists(clips, clip => clip == null))
            {
                Debug.LogError("PlayerFootsteps: asigna Controller, Player, Traveler, Source y clips de pasos válidos.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            Vector3 velocity = controller.velocity;
            velocity.y = 0f;
            if (!controller.enabled || !controller.isGrounded || traveler.IsTraveling || velocity.sqrMagnitude < 0.09f)
            {
                elapsed = 0f;
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed < (player.IsRunning ? runInterval : walkInterval)) return;
            elapsed = 0f;
            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && index == lastClip) index = (index + 1) % clips.Length;
            lastClip = index;
            source.pitch = Random.Range(0.96f, 1.025f);
            source.PlayOneShot(clips[index], player.IsRunning ? runningVolume : volume);
        }
    }
}

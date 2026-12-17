using System.Collections;
using Echo.Portals;
using Echo.World;
using UnityEngine;

namespace Echo.Mission
{
    [DisallowMultipleComponent]
    public sealed class SfxOnEvents : MonoBehaviour
    {
        [SerializeField] private MissionManager mission;
        [SerializeField] private PortalTraveler traveler;
        [SerializeField] private VictoryController victory;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip fragmentClip;
        [SerializeField] private AudioClip portalStartClip;
        [SerializeField] private AudioClip portalEndClip;
        [SerializeField] private AudioClip coreClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip restartClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.45f;
        private AmbientAudio ambience;

        private void Awake()
        {
            if (mission == null || traveler == null || victory == null || source == null ||
                fragmentClip == null || portalStartClip == null || portalEndClip == null ||
                coreClip == null || victoryClip == null || restartClip == null)
            {
                Debug.LogError("SfxOnEvents: faltan referencias o clips; ejecuta Setup Audio con todos los recursos disponibles.", this);
                enabled = false;
            }
        }

        private void Start() => ambience = FindAnyObjectByType<AmbientAudio>();

        private void OnEnable()
        {
            if (mission == null || traveler == null || victory == null) return;
            mission.FragmentCollected += HandleFragment;
            mission.MissionCompleted += HandleCompleted;
            traveler.TravelStarted += HandleTravelStarted;
            traveler.TravelCompleted += HandleTravelCompleted;
            victory.RestartRequested += HandleRestart;
        }

        private void OnDisable()
        {
            if (mission != null)
            {
                mission.FragmentCollected -= HandleFragment;
                mission.MissionCompleted -= HandleCompleted;
            }
            if (traveler != null)
            {
                traveler.TravelStarted -= HandleTravelStarted;
                traveler.TravelCompleted -= HandleTravelCompleted;
            }
            if (victory != null) victory.RestartRequested -= HandleRestart;
            StopAllCoroutines();
        }

        private void HandleFragment(int count, int total) => Play(fragmentClip);
        private void HandleTravelStarted() => Play(portalStartClip);
        private void HandleTravelCompleted() => Play(portalEndClip);
        private void HandleCompleted() => StartCoroutine(PlayCompletion());
        private IEnumerator PlayCompletion()
        {
            Play(coreClip);
            yield return new WaitForSecondsRealtime(0.6f);
            Play(victoryClip);
        }
        private void HandleRestart()
        {
            if (ambience != null) ambience.PlayUiOneShot(restartClip);
            else Debug.LogWarning("SfxOnEvents: falta AmbientAudio persistente para conservar el clic durante el reinicio.", this);
        }
        private void Play(AudioClip clip) => source.PlayOneShot(clip, volume);
    }
}

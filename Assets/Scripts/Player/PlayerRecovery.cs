using System.Collections;
using Echo.CameraSystem;
using Echo.Interactions;
using Echo.Mission;
using Echo.Portals;
using Echo.UI;
using UnityEngine;

namespace Echo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerRecovery : MonoBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private PlayerController player;
        [SerializeField] private InteractionController interactions;
        [SerializeField] private ThirdPersonCamera cameraRig;
        [SerializeField] private PortalTraveler traveler;
        [SerializeField] private MissionManager mission;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private Transform spawnA;
        [SerializeField] private Transform spawnB;
        public event System.Action Respawned;
        private bool recovering;

        private void Awake()
        {
            if (vitals != null && player != null && interactions != null && cameraRig != null &&
                traveler != null && mission != null && fader != null && spawnA != null && spawnB != null) return;
            Debug.LogError("PlayerRecovery: faltan referencias a jugador, misión, cámara, portales, fundido o puntos de reaparición.", this);
            enabled = false;
        }
        private void OnEnable()
        {
            if (vitals == null || traveler == null || mission == null) return;
            vitals.Died += HandleDeath;
            traveler.TravelStarted += HandleTravelStarted;
            traveler.TravelCompleted += HandleTravelCompleted;
            mission.MissionCompleted += HandleVictory;
        }
        private void OnDisable()
        {
            if (vitals != null) vitals.Died -= HandleDeath;
            if (traveler != null)
            {
                traveler.TravelStarted -= HandleTravelStarted;
                traveler.TravelCompleted -= HandleTravelCompleted;
            }
            if (mission != null) mission.MissionCompleted -= HandleVictory;
        }
        private void HandleTravelStarted() => interactions.SetInteractionEnabled(false);
        private void HandleTravelCompleted() => interactions.SetInteractionEnabled(!recovering && !mission.IsCompleted);
        private void HandleVictory()
        {
            vitals.SetInvulnerable(true);
            interactions.SetInteractionEnabled(false);
        }
        private void HandleDeath()
        {
            if (recovering || mission.IsCompleted) return;
            Transform spawn = transform.position.x < 100f ? spawnA : spawnB;
            recovering = true;
            player.SetControlEnabled(false);
            interactions.SetInteractionEnabled(false);
            cameraRig.SetInputEnabled(false);
            StartCoroutine(Recover(spawn));
        }
        private IEnumerator Recover(Transform spawn)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            yield return fader.FadeTo(1f, 0.3f);
            player.Teleport(spawn.position, spawn.rotation);
            cameraRig.SnapTo(spawn.eulerAngles.y);
            vitals.RestoreAll();
            yield return fader.FadeTo(0f, 0.3f);
            recovering = false;
            if (!mission.IsCompleted)
            {
                player.SetControlEnabled(true);
                interactions.SetInteractionEnabled(true);
                cameraRig.SetInputEnabled(true);
            }
            Respawned?.Invoke();
        }
    }
}

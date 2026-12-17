using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    // Persiste solo el audio entre reinicios. No utiliza una instancia estática.
    [DisallowMultipleComponent]
    public sealed class AmbientAudio : MonoBehaviour
    {
        [SerializeField] private TimeOfDayController timeOfDay;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource dayAmbience;
        [SerializeField] private AudioSource nightAmbience;
        [SerializeField] private AudioSource uiSource;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.15f;
        private bool initialized;

        private void Awake()
        {
            foreach (AmbientAudio other in FindObjectsByType<AmbientAudio>(FindObjectsInactive.Include))
            {
                if (other != this && other.initialized)
                {
                    gameObject.SetActive(false);
                    Destroy(gameObject);
                    return;
                }
            }

            if (transform.parent != null || timeOfDay == null || music == null || dayAmbience == null ||
                nightAmbience == null || uiSource == null || music.clip == null ||
                dayAmbience.clip == null || nightAmbience.clip == null)
            {
                Debug.LogError("AmbientAudio: requiere un objeto raíz con Time Of Day, cuatro AudioSource y tres clips de loop asignados.", this);
                enabled = false;
                return;
            }

            initialized = true;
            DontDestroyOnLoad(gameObject);
            StartLoop(music, musicVolume);
            StartLoop(dayAmbience, 0f);
            StartLoop(nightAmbience, 0f);
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!initialized) return;
            timeOfDay = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                timeOfDay = root.GetComponentInChildren<TimeOfDayController>(true);
                if (timeOfDay != null) break;
            }
            if (timeOfDay == null)
                Debug.LogError("AmbientAudio: la escena cargada no contiene TimeOfDayController.", this);
        }

        private void Update()
        {
            if (!initialized) return;
            float night = timeOfDay != null ? Mathf.Clamp01(timeOfDay.NightFactor) : 0f;
            float blend = 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime);
            dayAmbience.volume = Mathf.Lerp(dayAmbience.volume, ambienceVolume * (1f - night), blend);
            nightAmbience.volume = Mathf.Lerp(nightAmbience.volume, ambienceVolume * night, blend);
        }

        public void PlayUiOneShot(AudioClip clip)
        {
            if (initialized && clip != null) uiSource.PlayOneShot(clip, 0.35f);
        }

        private static void StartLoop(AudioSource source, float volume)
        {
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.Play();
        }
    }
}

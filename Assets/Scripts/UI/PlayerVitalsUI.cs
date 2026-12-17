using Echo.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    public sealed class PlayerVitalsUI : MonoBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image staminaFill;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text staminaText;
        [SerializeField] private TMP_Text statusText;
        private float lastHealth;
        private float hurtUntil;
        private void Awake()
        {
            if (vitals != null && healthFill != null && staminaFill != null && healthText != null &&
                staminaText != null && statusText != null) return;
            Debug.LogError("PlayerVitalsUI: faltan Vitals, barras o textos.", this);
            enabled = false;
        }
        private void OnEnable()
        {
            if (vitals == null) return;
            vitals.HealthChanged += HandleHealth;
            vitals.StaminaChanged += HandleStamina;
        }
        private void Start()
        {
            lastHealth = vitals.Health;
            HandleHealth(vitals.Health, vitals.MaxHealth);
            HandleStamina(vitals.Stamina, vitals.MaxStamina);
        }
        private void OnDisable()
        {
            if (vitals == null) return;
            vitals.HealthChanged -= HandleHealth;
            vitals.StaminaChanged -= HandleStamina;
        }
        private void Update()
        {
            statusText.text = vitals.IsDead ? "Has caído. Reapareciendo…" :
                Time.time < hurtUntil ? "¡Daño recibido! Aléjate o salta." :
                vitals.Stamina < 12f ? "Descansa para recuperar estamina" :
                vitals.IsRegeneratingHealth ? "Recuperando vida\nESPACIO Saltar · CLIC Atacar" :
                "ESPACIO Saltar · CLIC Atacar\nVida: regenera tras 2 s sin daño";
        }
        private void HandleHealth(float value, float maximum)
        {
            if (value < lastHealth) hurtUntil = Time.time + 1.5f;
            lastHealth = value;
            SetFill(healthFill, value / maximum);
            healthFill.color = value <= maximum * 0.25f ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.2f, 0.85f, 0.6f);
            healthText.text = $"VIDA  {Mathf.CeilToInt(value)}/{maximum:0}";
        }
        private void HandleStamina(float value, float maximum)
        {
            SetFill(staminaFill, value / maximum);
            staminaText.text = $"ESTAMINA  {Mathf.CeilToInt(value)}/{maximum:0}";
        }
        private static void SetFill(Image image, float fraction)
        {
            Vector2 anchor = image.rectTransform.anchorMax;
            anchor.x = Mathf.Clamp01(fraction);
            image.rectTransform.anchorMax = anchor;
        }
    }
}

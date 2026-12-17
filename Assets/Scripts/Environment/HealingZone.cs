using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    public sealed class HealingZone : MonoBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private Transform player;
        [SerializeField, Min(0f)] private float radius = 6f;
        [SerializeField, Min(0f)] private float healingPerSecond = 18f;
        private void Awake()
        {
            if (vitals != null && player != null) return;
            Debug.LogError("HealingZone: faltan Player o Vitals.", this);
            enabled = false;
        }
        private void Update()
        {
            if ((player.position - transform.position).sqrMagnitude <= radius * radius)
                vitals.Heal(healingPerSecond * Time.deltaTime);
        }
    }
}

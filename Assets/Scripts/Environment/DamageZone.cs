using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    public sealed class DamageZone : MonoBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private CharacterController playerBody;
        [SerializeField] private BoxCollider area;
        [SerializeField, Min(1f)] private float damage = 12f;
        private void Awake()
        {
            if (vitals != null && playerBody != null && area != null && area.isTrigger) return;
            Debug.LogError("DamageZone: asigna Vitals, Player Body y un BoxCollider trigger.", this);
            enabled = false;
        }
        private void Update()
        {
            if (playerBody.enabled && area.bounds.Intersects(playerBody.bounds)) vitals.ApplyDamage(damage);
        }
    }
}

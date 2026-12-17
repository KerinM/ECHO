using Echo.Mission;
using UnityEngine;

namespace Echo.Player
{
    public sealed class SanctuaryArrow : MonoBehaviour
    {
        private Vector3 velocity;private PlayerController player;private PlayerVitals vitals;private PlayerBow bow;private Material material;private LineRenderer line;private float age;
        public void Initialize(Vector3 v,PlayerController p,PlayerVitals h,PlayerBow b,Material m,LineRenderer l){velocity=v;player=p;vitals=h;bow=b;material=m;line=l;}
        private void Update()
        {
            age+=Time.deltaTime;if(age>6){Land(transform.position);return;}
            velocity+=Vector3.down*9.8f*Time.deltaTime;Vector3 delta=velocity*Time.deltaTime;
            if(Physics.SphereCast(transform.position,.045f,delta.normalized,out RaycastHit hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<PlayerController>()==null){var enemy=hit.collider.GetComponentInParent<GuardianEnemy>();if(enemy!=null)enemy.TakeDamage(35);Land(hit.point+Vector3.up*.3f);return;}
            transform.position+=delta;line.SetPosition(0,transform.position);line.SetPosition(1,transform.position-velocity.normalized*.65f);
        }
        private void Land(Vector3 p){AdventurePickup.Spawn(p,AdventurePickup.Kind.Arrows,player,vitals,bow,material,1);Destroy(gameObject);}
    }
}

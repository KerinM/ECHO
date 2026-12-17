using UnityEngine;

namespace Echo.Player
{
    public sealed class AdventurePickup : MonoBehaviour
    {
        public enum Kind { Health, Energy, Arrows }
        public Kind kind;
        public PlayerController player;
        public PlayerVitals vitals;
        public PlayerBow bow;
        public float amount=30;
        private float availableAt;
        private Vector3 origin;
        private void Start(){origin=transform.position;availableAt=Time.time+.8f;}
        private void Update(){transform.position=origin+Vector3.up*Mathf.Sin(Time.time*3)*.12f;transform.Rotate(0,60*Time.deltaTime,0);if(Time.time>=availableAt&&Vector3.Distance(player.transform.position+Vector3.up*.6f,transform.position)<1.4f)TryCollect();}
        public bool TryCollect(){if(player==null||!player.IsControlEnabled)return false;bool used=kind==Kind.Health?vitals.CollectHealth(amount):kind==Kind.Energy?vitals.CollectEnergy(amount):bow.AddArrows(Mathf.RoundToInt(amount));if(used)Destroy(gameObject);return used;}
        public static AdventurePickup Spawn(Vector3 pos,Kind kind,PlayerController player,PlayerVitals vitals,PlayerBow bow,Material material,float amount)
        {
            var go=GameObject.CreatePrimitive(kind==Kind.Arrows?PrimitiveType.Capsule:PrimitiveType.Sphere);go.name="Pickup_"+kind;Object.Destroy(go.GetComponent<Collider>());go.transform.position=pos;go.transform.localScale=kind==Kind.Arrows?new Vector3(.09f,.4f,.09f):Vector3.one*.4f;
            go.GetComponent<Renderer>().sharedMaterial=material;var p=go.AddComponent<AdventurePickup>();p.kind=kind;p.player=player;p.vitals=vitals;p.bow=bow;p.amount=amount;return p;
        }
    }
}

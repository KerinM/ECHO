using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Player
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerMantle : MonoBehaviour
    {
        private PlayerController player;
        private CharacterController body;
        private Coroutine routine;
        private readonly Collider[] clearance=new Collider[32];
        public bool IsMantling=>routine!=null;
        public bool CompletedLastMantle {get;private set;}
        public string LastFailure {get;private set;}
        private void Awake(){player=GetComponent<PlayerController>();body=GetComponent<CharacterController>();}
        private void Update(){if((Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonEast.wasPressedThisFrame))TryMantle();}
        private bool Fail(string why){LastFailure=why;return false;}
        public bool TryMantle()
        {
            if(routine!=null||!player.IsControlEnabled||!body.isGrounded)return Fail("Acércate al borde desde el suelo");
            Vector3 start=transform.position;
            if(!Physics.Raycast(start+Vector3.up*.35f,transform.forward,out RaycastHit wall,1.45f,~0,QueryTriggerInteraction.Ignore)||wall.collider.GetComponentInParent<Echo.Mission.GuardianEnemy>()!=null)return Fail("No hay borde delante");
            Vector3 inward=Vector3.ProjectOnPlane(-wall.normal,Vector3.up).normalized;
            if(inward.sqrMagnitude<.5f)return Fail("Superficie no escalable");
            for(int i=0;i<4;i++){
                Vector3 above=wall.point+inward*(body.radius+.12f+i*.22f);above.y=start.y+1.85f;
                if(!Physics.Raycast(above,Vector3.down,out RaycastHit top,1.7f,~0,QueryTriggerInteraction.Ignore)||top.normal.y<.85f)continue;
                if(top.collider.GetComponentInParent<PlayerController>()!=null)continue;
                Vector3 end=top.point+Vector3.up*(body.skinWidth+.04f);float height=end.y-start.y;
                if(height<.3f||height>1.55f||!HasRoom(end))continue;
                Vector3 raised=new Vector3(start.x,end.y+.12f,start.z);
                if(!HasRoom(raised))continue;
                CompletedLastMantle=false;LastFailure=string.Empty;routine=StartCoroutine(Mantle(start,raised,end));return true;
            }
            return Fail("Borde demasiado alto o sin espacio para subir");
        }
        private bool HasRoom(Vector3 feet)
        {
            Vector3 center=feet+body.center;float half=Mathf.Max(0,body.height*.5f-body.radius);
            int n=Physics.OverlapCapsuleNonAlloc(center+Vector3.up*half,center-Vector3.up*half,body.radius*.95f,clearance,~0,QueryTriggerInteraction.Ignore);
            if(n==clearance.Length)return false;
            for(int i=0;i<n;i++)if(clearance[i]!=body&&!clearance[i].transform.IsChildOf(transform))return false;
            return true;
        }
        private IEnumerator Mantle(Vector3 start,Vector3 raised,Vector3 end)
        {
            player.SetControlEnabled(false);
            float t=0;
            while(t<1){
                t=Mathf.Min(1,t+Time.deltaTime/.7f);Vector3 target;
                if(t<.45f)target=Vector3.Lerp(start,raised,Mathf.SmoothStep(0,1,t/.45f));
                else if(t<.85f)target=Vector3.Lerp(raised,new Vector3(end.x,raised.y,end.z),Mathf.SmoothStep(0,1,(t-.45f)/.4f));
                else target=Vector3.Lerp(new Vector3(end.x,raised.y,end.z),end,(t-.85f)/.15f);
                body.Move(target-transform.position);yield return null;
            }
            CompletedLastMantle=Vector3.Distance(transform.position,end)<.2f;
            if(!CompletedLastMantle)LastFailure="Paso bloqueado durante la subida";
            player.SetControlEnabled(true);routine=null;
        }
        private void OnDisable(){if(routine!=null){StopCoroutine(routine);routine=null;if(player!=null)player.SetControlEnabled(true);}}
    }
}

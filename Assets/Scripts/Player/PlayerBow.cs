using UnityEngine;
using UnityEngine.InputSystem;
using Echo.CameraSystem;

namespace Echo.Player
{
    [RequireComponent(typeof(PlayerController)),DefaultExecutionOrder(20)]
    public sealed class PlayerBow : MonoBehaviour
    {
        [SerializeField] private Material bowMaterial,arrowMaterial;
        [SerializeField] private AudioSource shotAudio;
        [SerializeField] private AudioClip releaseSound;
        public int SoundPlaybackCount {get;private set;}
        public bool HasShotSound=>shotAudio!=null&&releaseSound!=null;
        public int Arrows { get; private set; }=12;
        public bool Equipped { get; private set; }
        public bool IsAiming {get;private set;}
        public float DrawAmount {get;private set;}
        public bool HasAnimatedRelease {get;private set;}
        public Vector3 AimDirection=>view.transform.forward;
        public Vector3 GripPosition=>cameraRig.FirstPerson?view.transform.position+view.transform.forward*.65f+view.transform.right*.16f-view.transform.up*.25f:transform.position+Vector3.up*1.38f+view.transform.forward*.62f-view.transform.right*.2f;
        public Vector3 StringPosition=>GripPosition-AimDirection*(.18f+.35f*DrawAmount);
        public event System.Action Fired;
        private PlayerController player;
        private PlayerVitals vitals;
        private Camera view;
        private ThirdPersonCamera cameraRig;
        private Transform visual;
        private LineRenderer stringLine,nockedArrow;
        private float nextShot,shotAt=float.NegativeInfinity;
        private TMPro.TMP_Text reticle;
        private void Awake(){player=GetComponent<PlayerController>();vitals=GetComponent<PlayerVitals>();view=Camera.main;cameraRig=view.GetComponent<ThirdPersonCamera>();}
        private LineRenderer Line(string name,float width,int count,Material material){var go=new GameObject(name);go.transform.SetParent(visual,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=material;line.widthMultiplier=width;line.positionCount=count;line.numCapVertices=3;return line;}
        private void Start()
        {
            visual=new GameObject("AncestralBow").transform;
            var arc=Line("WoodenLimbs",.04f,25,bowMaterial);
            for(int i=0;i<25;i++){float t=i/24f;arc.SetPosition(i,new Vector3(0,(t-.5f)*1.05f,(Mathf.Sin(t*Mathf.PI)-1)*.18f));}
            stringLine=Line("DrawString",.007f,3,arrowMaterial);
            nockedArrow=Line("NockedArrow",.018f,2,arrowMaterial);
            var canvas=GameObject.Find("NeonHUD");if(canvas!=null){var mark=new GameObject("BowReticle",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI));mark.transform.SetParent(canvas.transform,false);reticle=mark.GetComponent<TMPro.TextMeshProUGUI>();reticle.rectTransform.anchorMin=reticle.rectTransform.anchorMax=new Vector2(.5f,.5f);reticle.rectTransform.anchoredPosition=Vector2.zero;reticle.rectTransform.sizeDelta=new Vector2(48,48);reticle.text="+";reticle.font=TMPro.TMP_Settings.defaultFontAsset;reticle.fontSize=30;reticle.alignment=TMPro.TextAlignmentOptions.Center;reticle.raycastTarget=false;}
            visual.gameObject.SetActive(false);
        }
        private void Update()
        {
            IsAiming=Equipped&&player.IsControlEnabled&&((Mouse.current!=null&&Mouse.current.rightButton.isPressed)||(Gamepad.current!=null&&Gamepad.current.leftTrigger.ReadValue()>.2f));
            if(!player.IsControlEnabled)return;
            if((Keyboard.current!=null&&Keyboard.current.qKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonNorth.wasPressedThisFrame))SetEquipped(!Equipped);
            bool fire=PlayerInputReader.Attack||(Gamepad.current!=null&&Gamepad.current.rightTrigger.wasPressedThisFrame);
            if(Equipped&&fire)TryShoot();
            if(IsAiming){Vector3 direction=Vector3.ProjectOnPlane(AimDirection,Vector3.up);if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-18*Time.deltaTime));}
        }
        private void LateUpdate()
        {
            bool visible=Equipped&&player.IsControlEnabled;
            if(reticle!=null)reticle.enabled=visible;
            if(visual==null)return;visual.gameObject.SetActive(visible);
            float desired=IsAiming?1:0;
            if(Time.time-shotAt<.18f)desired=0;
            DrawAmount=Mathf.MoveTowards(DrawAmount,desired,Time.deltaTime*(desired==0?12:2.5f));
            if(Time.time-shotAt<.3f&&DrawAmount<.8f)HasAnimatedRelease=true;
            if(!visible)return;
            visual.SetPositionAndRotation(GripPosition,Quaternion.LookRotation(AimDirection,Vector3.up));
            stringLine.SetPositions(new[]{new Vector3(0,-.525f,-.18f),new Vector3(0,0,-.18f-.35f*DrawAmount),new Vector3(0,.525f,-.18f)});
            nockedArrow.enabled=Arrows>0&&Time.time-shotAt>.2f;
            nockedArrow.SetPosition(0,new Vector3(0,0,-.18f-.35f*DrawAmount));nockedArrow.SetPosition(1,new Vector3(0,0,.65f-.2f*DrawAmount));
        }
        public void SetEquipped(bool value){Equipped=value;if(!value){DrawAmount=0;IsAiming=false;}}
        public bool AddArrows(int n){if(n<=0||Arrows>=40)return false;Arrows=Mathf.Min(40,Arrows+n);return true;}
        public bool TryShoot()
        {
            if(!Equipped||!player.IsControlEnabled||vitals.IsDead||Arrows<=0||Time.time<nextShot||view==null)return false;
            nextShot=Time.time+.65f;shotAt=Time.time;Arrows--;
            Vector3 target=view.transform.position+AimDirection*80;float closest=80;
            foreach(var hit in Physics.RaycastAll(view.transform.position,AimDirection,80,~0,QueryTriggerInteraction.Ignore))if(hit.collider.GetComponentInParent<PlayerController>()==null&&hit.distance<closest){closest=hit.distance;target=hit.point;}
            Vector3 origin=GripPosition;
            Vector3 direction=(target-origin).normalized;
            var go=new GameObject("ArrowProjectile");go.transform.position=origin;
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=arrowMaterial;line.widthMultiplier=.025f;line.positionCount=2;
            var arrow=go.AddComponent<SanctuaryArrow>();arrow.Initialize(LaunchVelocity(target-origin,32),player,vitals,this,arrowMaterial,line);
            if(HasShotSound){shotAudio.pitch=Random.Range(.96f,1.04f);shotAudio.PlayOneShot(releaseSound,.55f);SoundPlaybackCount++;}
            Fired?.Invoke();return true;
        }
        public static Vector3 LaunchVelocity(Vector3 delta,float speed)
        {
            Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);float range=flat.magnitude,g=9.8f,v2=speed*speed;
            float discriminant=v2*v2-g*(g*range*range+2*delta.y*v2);
            if(range<.1f||discriminant<0)return delta.normalized*speed;
            float angle=Mathf.Atan((v2-Mathf.Sqrt(discriminant))/(g*range));
            return flat.normalized*(Mathf.Cos(angle)*speed)+Vector3.up*(Mathf.Sin(angle)*speed);
        }
        private void OnDestroy(){if(visual!=null)Destroy(visual.gameObject);if(reticle!=null)Destroy(reticle.gameObject);}
    }
}

using Echo.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Mission
{
    [RequireComponent(typeof(GuardianEnemy))]
    public sealed class GuardianRewards : MonoBehaviour
    {
        public Material healthMaterial,energyMaterial,arrowMaterial;
        private GuardianEnemy enemy;private PlayerController player;private PlayerVitals vitals;private PlayerBow bow;private Transform bar;private Image fill;private Camera view;
        private void Awake(){enemy=GetComponent<GuardianEnemy>();player=Object.FindAnyObjectByType<PlayerController>();vitals=player.GetComponent<PlayerVitals>();bow=player.GetComponent<PlayerBow>();view=Camera.main;}
        private void OnEnable(){if(enemy!=null)enemy.Defeated+=Drop;}
        private void OnDisable(){if(enemy!=null)enemy.Defeated-=Drop;}
        private void Start()
        {
            var root=new GameObject("GuardianHealthBar",typeof(RectTransform),typeof(Canvas));bar=root.transform;bar.SetParent(transform,false);bar.localPosition=Vector3.up*2.8f;bar.localScale=Vector3.one*.01f;var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;((RectTransform)bar).sizeDelta=new Vector2(120,12);
            var bg=new GameObject("Track",typeof(RectTransform),typeof(Image));bg.transform.SetParent(bar,false);var rect=bg.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(120,12);bg.GetComponent<Image>().color=new Color(.04f,.03f,.08f,.95f);
            var f=new GameObject("Health",typeof(RectTransform),typeof(Image));f.transform.SetParent(bg.transform,false);fill=f.GetComponent<Image>();fill.color=new Color(1,.4f,.6f);fill.raycastTarget=false;var r=fill.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=new Vector2(2,2);r.offsetMax=new Vector2(-2,-2);
        }
        private void LateUpdate(){if(bar==null)return;bar.rotation=view.transform.rotation;Vector2 a=fill.rectTransform.anchorMax;a.x=enemy.Health/enemy.MaxHealth;fill.rectTransform.anchorMax=a;}
        private void Drop(){Vector3 p=transform.position+Vector3.up*.6f;AdventurePickup.Spawn(p+Vector3.left*.7f,AdventurePickup.Kind.Health,player,vitals,bow,healthMaterial,35);AdventurePickup.Spawn(p+Vector3.right*.7f,AdventurePickup.Kind.Energy,player,vitals,bow,energyMaterial,40);AdventurePickup.Spawn(p+Vector3.forward*.6f,AdventurePickup.Kind.Arrows,player,vitals,bow,arrowMaterial,4);}
    }
}

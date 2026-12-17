using Echo.CameraSystem;
using Echo.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Player
{
    public sealed class AdventureOptions : MonoBehaviour
    {
        public int Difficulty {get;private set;}=1;
        public bool SelectionOpen=>panel!=null&&panel.activeSelf;
        private MissionManager mission;private PlayerController player;private ThirdPersonCamera cameraRig;private GuardianEnemy[] enemies;private GameObject panel;private TMP_Text choice;
        private void Awake(){mission=Object.FindAnyObjectByType<MissionManager>();player=GetComponent<PlayerController>();cameraRig=Camera.main.GetComponent<ThirdPersonCamera>();enemies=Object.FindObjectsByType<GuardianEnemy>();}
        private void Start(){Build();Show(true);}
        public void SelectDifficulty(int level){Difficulty=Mathf.Clamp(level,0,2);foreach(var e in enemies){e.DifficultyDamage=Difficulty==0?.6f:Difficulty==2?1.5f:1;e.DifficultySpeed=Difficulty==0?.8f:Difficulty==2?1.2f:1;e.IncomingDamage=Difficulty==0?1.4f:Difficulty==2?.8f:1;}Show(false);}
        public void Show(bool value){if(panel==null)return;panel.SetActive(value);player.SetControlEnabled(!value);cameraRig.SetInputEnabled(!value);}
        private void Update()
        {
            var k=Keyboard.current;var g=Gamepad.current;
            if((k!=null&&k.f2Key.wasPressedThisFrame)||(g!=null&&g.selectButton.wasPressedThisFrame)){if(!mission.IsCompleted)Show(!SelectionOpen);}
            if(!SelectionOpen)return;
            if(k!=null){if(k.digit1Key.wasPressedThisFrame)SelectDifficulty(0);if(k.digit2Key.wasPressedThisFrame)SelectDifficulty(1);if(k.digit3Key.wasPressedThisFrame)SelectDifficulty(2);}
            if(g!=null){if(g.dpad.left.wasPressedThisFrame)Difficulty=(Difficulty+2)%3;if(g.dpad.right.wasPressedThisFrame)Difficulty=(Difficulty+1)%3;if(g.buttonSouth.wasPressedThisFrame)SelectDifficulty(Difficulty);}
            choice.text="<color=#FF6BA8>"+new[]{"EXPLORADOR","NORMAL","DESAFÍO"}[Difficulty]+"</color>\nMando: cruceta para elegir · A / cruz para confirmar\nTeclado: 1 Explorador · 2 Normal · 3 Desafío";
        }
        private void Build()
        {
            panel=new GameObject("DifficultySelection",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));panel.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;panel.GetComponent<Canvas>().sortingOrder=40;
            var scaler=panel.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            var card=new GameObject("Card",typeof(RectTransform),typeof(Image));card.transform.SetParent(panel.transform,false);var r=card.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(720,400);card.GetComponent<Image>().color=new Color(.025f,.04f,.065f,.98f);
            Label(card.transform,"ELIGE TU EXPERIENCIA",new Vector2(0,130),27);
            choice=Label(card.transform,"",new Vector2(0,40),20);
            for(int i=0;i<3;i++){int level=i;var go=new GameObject("Difficulty_"+i,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(card.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchoredPosition=new Vector2((i-1)*215,-100);rect.sizeDelta=new Vector2(195,54);go.GetComponent<Image>().color=new Color(.13f,.22f,.26f);go.GetComponent<Button>().onClick.AddListener(()=>SelectDifficulty(level));Label(go.transform,new[]{"1  EXPLORADOR","2  NORMAL","3  DESAFÍO"}[i],Vector2.zero,17);}
            Label(card.transform,"F2 / VIEW vuelve a abrir la dificultad",new Vector2(0,-160),14);
        }
        private TMP_Text Label(Transform parent,string value,Vector2 pos,float size){var g=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(parent,false);var t=g.GetComponent<TextMeshProUGUI>();t.rectTransform.sizeDelta=new Vector2(parent.GetComponent<Button>()!=null?190:680,90);t.rectTransform.anchoredPosition=pos;t.text=value;t.fontSize=size;t.font=TMP_Settings.defaultFontAsset;t.color=Color.white;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    }
}

using Echo.Interactions;
using Echo.Mission;
using Echo.Player;
using TMPro;
using UnityEngine;

namespace Echo.UI
{
    public sealed class SanctuaryHud : MonoBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private MissionManager mission;
        [SerializeField] private InteractionController interaction;
        [SerializeField] private SanctuaryHudGraphic map;
        [SerializeField] private TMP_Text objective, counter, region, hint, prompt, numbers, toast;
        [SerializeField] private TMP_Text ammoText;
        public string AmmoDisplay=>ammoText!=null?ammoText.text:string.Empty;
        private PlayerBow bow; private AdventureOptions options; private PlayerController controller;
        private float refreshAt, toastUntil, previousHealth;
        private void Awake()
        {
            if(vitals==null || mission==null || interaction==null || map==null || objective==null || counter==null ||
                region==null || hint==null || prompt==null || numbers==null || toast==null) {
                Debug.LogError("SanctuaryHud: faltan referencias; ejecuta Setup Neon Experience.",this);enabled=false;return;
            }
            bow=interaction.GetComponent<PlayerBow>(); options=interaction.GetComponent<AdventureOptions>();controller=interaction.GetComponent<PlayerController>();
            previousHealth=vitals.Health; map.health=vitals.Health/vitals.MaxHealth;map.stamina=vitals.Stamina/vitals.MaxStamina;
        }
        private void OnEnable(){if(mission!=null)mission.FragmentCollected+=Collected;}
        private void OnDisable(){if(mission!=null)mission.FragmentCollected-=Collected;}
        private void Collected(int n,int total){toast.text=$"FRAGMENTO RECUPERADO  /  {n:00} DE {total:00}";toastUntil=Time.unscaledTime+3;}
        private void Update()
        {
            map.health=Mathf.MoveTowards(map.health,vitals.Health/vitals.MaxHealth,Time.unscaledDeltaTime*1.6f);
            map.stamina=Mathf.MoveTowards(map.stamina,vitals.Stamina/vitals.MaxStamina,Time.unscaledDeltaTime*2);
            if(Time.unscaledTime<refreshAt)return;refreshAt=Time.unscaledTime+.05f;
            map.SetVerticesDirty();
            bool pad=PlayerInputReader.UsingGamepad;
            if(ammoText!=null&&bow!=null){ammoText.text=$"FLECHAS\n<size=32>{bow.Arrows:00}</size> / 40";ammoText.color=bow.Arrows==0?new Color(1,.35f,.45f):new Color(.9f,.97f,.96f);}
            objective.text=mission.StageDescription;
            counter.text=$"FRAGMENTOS   {mission.CollectedCount:00} / {mission.TotalFragments:00}";
            region.text=map.player!=null&&map.player.position.x>100?"RUINAS DEL CREPÚSCULO     /     N ↑":"SANTUARIO DEL AMANECER     /     N ↑";
            hint.text=pad?"[A] SALTAR   [MANTENER LB / L3] ESPRINTAR   [B] SUBIR BORDE   [R3] VISTA\n[Y] ARCO   [LT] APUNTAR   [RT / RB] DISPARAR   [VIEW] DIFICULTAD":"[ESPACIO] SALTAR   [MANTENER SHIFT] ESPRINTAR   [R] TREPAR   [V] VISTA\n[Q] ARCO   [CLIC DER.] APUNTAR   [CLIC IZQ.] ATACAR   [F2] DIFICULTAD";
            if(bow!=null)hint.text+="\n"+(controller.IsRunning?"CORRIENDO  ·  ":"")+(bow.Equipped?$"ARCO · {bow.Arrows} FLECHAS":"CUERPO A CUERPO")+"  /  "+new[]{"EXPLORADOR","NORMAL","DESAFÍO"}[options.Difficulty];            Interactable target=interaction.CurrentTarget;
            prompt.text=target==null?string.Empty:(pad?"[ X / □ ]  ":"[ E ]  ")+target.PromptText.Replace("Pulsa E para ","").Replace("[E]","");
            numbers.text=$"VIDA {Mathf.CeilToInt(vitals.Health):000}     ENERGÍA {Mathf.CeilToInt(vitals.Stamina):000}";
            if(vitals.Health<previousHealth){toast.text="IMPACTO RECIBIDO   /   BUSCA COBERTURA";toastUntil=Time.unscaledTime+1.4f;}
            previousHealth=vitals.Health;
            toast.alpha=Mathf.Clamp01((toastUntil-Time.unscaledTime)*2);
        }
    }
}

using System;
using System.Linq;
using Echo.CameraSystem;
using Echo.Interactions;
using Echo.Mission;
using Echo.Player;
using Echo.Portals;
using Echo.UI;
using Echo.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class SetupNeonExperience
    {
        private const string Action="Neon Experience";
        private static readonly Color Pink=new Color(1,.42f,.66f), Mint=new Color(.3f,.94f,.85f), Ink=new Color(.035f,.045f,.08f,.9f);
        private static T[] All<T>() where T:Component=>Object.FindObjectsByType<T>(FindObjectsInactive.Include).Where(x=>x.gameObject.scene==EditorSceneManager.GetActiveScene()).ToArray();
        [MenuItem("Tools/ECHO/Setup Neon Experience",false,50)]
        public static void Apply()
        {
            if(EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path!="Assets/Scenes/SantuarioPrincipal.unity")throw new InvalidOperationException("Abre SantuarioPrincipal fuera de Play Mode.");
            var player=All<PlayerController>().Single();var mission=All<MissionManager>().Single();var vitals=All<PlayerVitals>().Single();
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName(Action);
            foreach(var old in All<Canvas>().Where(x=>x.name=="NeonHUD"))Undo.DestroyObjectImmediate(old.gameObject);
            foreach(var old in All<SanctuaryLightShafts>())Undo.DestroyObjectImmediate(old.gameObject);
            // Preserve intro, victory and all mission objects; replace only their obsolete HUD graphics.
            foreach(var old in All<PlayerVitalsUI>()){Undo.RecordObject(old,Action);old.enabled=false;var so=new SerializedObject(old);foreach(string f in new[]{"healthFill","staminaFill","healthText","staminaText","statusText"})HideGraphic(so.FindProperty(f).objectReferenceValue as Graphic);Transform panel=old.transform.Find("VitalsPanel");if(panel!=null){Undo.RecordObject(panel.gameObject,Action);panel.gameObject.SetActive(false);}}
            foreach(var old in All<GameUIController>()){Undo.RecordObject(old,Action);old.enabled=false;var so=new SerializedObject(old);foreach(string f in new[]{"counterText","objectiveText","toastText"})HideGraphic(so.FindProperty(f).objectReferenceValue as Graphic);}
            foreach(var old in All<InteractionPromptUI>()){Undo.RecordObject(old,Action);old.enabled=false;var so=new SerializedObject(old);var root=so.FindProperty("promptRoot").objectReferenceValue as GameObject;if(root!=null){Undo.RecordObject(root,Action);root.SetActive(false);}}
            Transform canvas=UI("NeonHUD",null);var c=Undo.AddComponent<Canvas>(canvas.gameObject);c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=16;
            var scale=Undo.AddComponent<CanvasScaler>(canvas.gameObject);scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.5f;
            var hud=Undo.AddComponent<SanctuaryHud>(canvas.gameObject);Set(hud,"vitals",vitals);Set(hud,"mission",mission);Set(hud,"interaction",player.GetComponent<InteractionController>());
            Transform navigation=UI("Navigation",canvas);Rect(navigation,new Vector2(0,0),new Vector2(32,64),new Vector2(300,250),Vector2.zero);
            Transform mapRoot=UI("Map",navigation);Rect(mapRoot,Vector2.zero,Vector2.zero,new Vector2(300,226),Vector2.zero);
            var map=Undo.AddComponent<SanctuaryHudGraphic>(mapRoot.gameObject);map.raycastTarget=false;map.player=player.transform;map.fragments=All<EnergyFragment>().Select(x=>x.transform).ToArray();map.portals=All<PortalController>().Select(x=>x.transform).ToArray();map.core=All<AncestralCore>().Single().transform;Set(hud,"map",map);
            Set(hud,"region",Text(navigation,"Region","SANTUARIO DEL AMANECER",new Vector2(0,229),new Vector2(360,22),12,Mint));
            Set(hud,"numbers",Text(navigation,"Vitals","VIDA 100   ENERGÍA 100",new Vector2(40,46),new Vector2(250,15),10,Color.white));
            Set(hud,"hint",Text(canvas,"Bindings","",new Vector2(32,25),new Vector2(1100,24),13,new Color(.88f,.9f,.94f)));
            Transform card=UI("MissionCard",canvas);Rect(card,Vector2.one,new Vector2(-32,-32),new Vector2(352,132),Vector2.one);var bg=Undo.AddComponent<Image>(card.gameObject);bg.color=Ink;bg.raycastTarget=false;
            Transform line=UI("Accent",card);Rect(line,Vector2.zero,new Vector2(0,0),new Vector2(3,132),Vector2.zero);Undo.AddComponent<Image>(line.gameObject).color=Pink;
            Text(card,"Title","E C H O   /   EL SANTUARIO DEL TIEMPO",new Vector2(18,105),new Vector2(320,16),12,Pink);
            Set(hud,"counter",Text(card,"Counter","",new Vector2(18,76),new Vector2(320,25),22,Color.white));
            Set(hud,"objective",Text(card,"Objective","",new Vector2(18,10),new Vector2(316,62),15,new Color(.8f,.86f,.88f)));
            var prompt=Text(canvas,"Context","",new Vector2(0,74),new Vector2(760,44),21,Mint);Rect(prompt.transform,new Vector2(.5f,0),new Vector2(0,74),new Vector2(760,44),new Vector2(.5f,0));prompt.alignment=TextAlignmentOptions.Center;Set(hud,"prompt",prompt);
            var toast=Text(canvas,"Notification","",new Vector2(0,-175),new Vector2(760,35),19,Pink);Rect(toast.transform,new Vector2(.5f,1),new Vector2(0,-175),new Vector2(760,35),new Vector2(.5f,1));toast.alignment=TextAlignmentOptions.Center;Set(hud,"toast",toast);
            SetFloat(player,"acceleration",14);SetFloat(player,"rotationSmoothTime",.17f);
            foreach(var anim in All<PlayerAnimator>())SetFloat(anim,"speedDampTime",.16f);
            foreach(var camera in All<ThirdPersonCamera>()){SetFloat(camera,"followSmoothTime",.085f);SetFloat(camera,"gamepadLookSpeed",140);}
            foreach(var camera in All<UnityEngine.Camera>()){
                var data=camera.GetComponent<UniversalAdditionalCameraData>();if(data!=null){Undo.RecordObject(data,Action);data.requiresDepthTexture=true;}
            }
            UpdateIntro();BuildShafts();ImproveTextures();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());Undo.CollapseUndoOperations(group);
            Debug.Log("[NEON] HUD, mando, movimiento, haces suaves y detalle de texturas aplicados. Escena SIN guardar.");
        }
        private static void HideGraphic(Graphic g){if(g==null)return;Undo.RecordObject(g,Action);g.enabled=false;}
        private static void UpdateIntro()
        {
            foreach(var intro in All<IntroPanelUI>()){
                var data=new SerializedObject(intro);var panel=data.FindProperty("panel").objectReferenceValue as CanvasGroup;if(panel==null)continue;
                var bg=panel.GetComponent<Image>();if(bg!=null){Undo.RecordObject(bg,Action);bg.color=Ink;}
                foreach(var t in panel.GetComponentsInChildren<TMP_Text>(true)){
                    Undo.RecordObject(t,Action);
                    if(t.name=="Title")t.color=Pink;
                    if(t.name=="Eyebrow"||t.name=="Hint")t.color=Mint;
                    if(t.name=="ControlsLeft")t.text="WASD / STICK IZQ.   Moverse\nSHIFT / LB-L1              Correr\nESPACIO / A-×            Saltar";
                    if(t.name=="ControlsRight")t.text="RATÓN / STICK DER.  Cámara\nCLIC / RB-R1                 Atacar\nE / X-□                          Interactuar";
                    if(t.name=="Hint")t.text="H / MENU  Ayuda       ·       ESC  Liberar cursor";
                }
            }
        }
        private static void BuildShafts()
        {
            Shader shader=Shader.Find("Echo/Soft Light Shafts");if(shader==null)throw new InvalidOperationException("Shader de haces no importado.");
            const string path="Assets/Materials/M_SoftLightShafts.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else{Undo.RecordObject(material,Action);material.shader=shader;}
            material.SetColor("_Tint",new Color(1,.84f,.63f,.1f));EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            GameObject root=new GameObject("SoftSunShafts");Undo.RegisterCreatedObjectUndo(root,Action);Undo.AddComponent<MeshFilter>(root);var renderer=Undo.AddComponent<MeshRenderer>(root);renderer.sharedMaterial=material;
            var shafts=Undo.AddComponent<SanctuaryLightShafts>(root);Set(shafts,"sun",All<Light>().First(x=>x.type==LightType.Directional&&x.name=="Sun"));
            var so=new SerializedObject(shafts);var array=so.FindProperty("origins");Vector3[] anchors={new Vector3(-13,13,-20),new Vector3(-23,13,-6),new Vector3(-10,13,8),new Vector3(13,13,5),new Vector3(24,13,12),new Vector3(2,13,27),new Vector3(179,13,-19),new Vector3(198,13,-8),new Vector3(214,13,1),new Vector3(189,13,20)};
            array.arraySize=anchors.Length;for(int i=0;i<anchors.Length;i++)array.GetArrayElementAtIndex(i).vector3Value=anchors[i];so.ApplyModifiedProperties();
        }
        private static void ImproveTextures()
        {
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Rock012_1K-JPG_NormalGL.jpg");
            var grass=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Grass005_1K-JPG_NormalGL.jpg");
            Texture2D grassDetail=Detail("Grass","Assets/Textures/Grass005_1K-JPG_Color.jpg");
            Texture2D stoneDetail=Detail("Stone","Assets/Textures/Rock012_1K-JPG_Color.jpg");
            foreach(string path in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Materials"}).Select(AssetDatabase.GUIDToAssetPath)){
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);bool ground=m.name.StartsWith("M_GroundComposition");
                bool stone=m.name=="M_AgedSanctuary"||m.name=="M_MossySanctuary"||m.name=="M_WeatheredRock"||m.name.StartsWith("M_Ridge")||m.name.StartsWith("M_Summit");
                if(!ground&&!stone)continue;Undo.RecordObject(m,Action);
                m.SetTexture("_DetailAlbedoMap",ground?grassDetail:stoneDetail);
                m.SetTexture("_DetailNormalMap",ground?grass:normal);m.SetFloat("_DetailNormalMapScale",ground?.65f:.45f);m.SetTextureScale("_DetailAlbedoMap",ground?new Vector2(38,38):new Vector2(3,3));
                m.EnableKeyword("_DETAIL_MULX2");m.SetFloat("_Smoothness",ground?.12f:.22f);m.enableInstancing=true;
                if(ground){m.SetTexture("_BumpMap",grass);m.SetFloat("_BumpScale",.18f);m.EnableKeyword("_NORMALMAP");}
                EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);
            }
            foreach(string path in new[]{"Assets/Textures/Grass005_1K-JPG_Color.jpg","Assets/Textures/Grass005_1K-JPG_NormalGL.jpg","Assets/Textures/Rock012_1K-JPG_NormalGL.jpg"}){
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)continue;
                if(importer.anisoLevel==8&&importer.mipmapEnabled)continue;
                Undo.RecordObject(importer,Action);importer.anisoLevel=8;importer.mipmapEnabled=true;importer.SaveAndReimport();
            }
        }
        private static Texture2D Detail(string name,string sourcePath)
        {
            string path="Assets/VFX/ArtDirection/T_MicroDetail_"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(existing!=null)return existing;
            const int size=512;
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            if(source==null)throw new InvalidOperationException("Falta textura original: "+sourcePath);
            var buffer=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            RenderTexture previous=RenderTexture.active;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="T_MicroDetail_"+name,wrapMode=TextureWrapMode.Repeat,anisoLevel=8};
            try {
                Graphics.Blit(source,buffer);RenderTexture.active=buffer;texture.ReadPixels(new Rect(0,0,size,size),0,0);texture.Apply();
                Color[] pixels=texture.GetPixels();float mean=pixels.Average(c=>c.grayscale);
                for(int i=0;i<pixels.Length;i++){float v=Mathf.Clamp(.5f+(pixels[i].grayscale-mean)*.65f,.3f,.7f);pixels[i]=new Color(v,v,v,1);}
                texture.SetPixels(pixels);texture.Apply(true,true);AssetDatabase.CreateAsset(texture,path);AssetDatabase.SaveAssetIfDirty(texture);return texture;
            } finally {RenderTexture.active=previous;RenderTexture.ReleaseTemporary(buffer);}
        }
        private static Transform UI(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,Action);go.transform.SetParent(parent,false);return go.transform;}
        private static void Rect(Transform t,Vector2 anchor,Vector2 pos,Vector2 size,Vector2 pivot){var r=(RectTransform)t;r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;}
        private static TMP_Text Text(Transform parent,string name,string value,Vector2 pos,Vector2 size,float font,Color color){Transform t=UI(name,parent);Rect(t,Vector2.zero,pos,size,Vector2.zero);var text=Undo.AddComponent<TextMeshProUGUI>(t.gameObject);text.text=value;text.fontSize=font;text.color=color;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;text.font=TMP_Settings.defaultFontAsset;return text;}
        private static void Set(Object target,string field,Object value){var so=new SerializedObject(target);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedProperties();}
        private static void SetFloat(Object target,string field,float value){var so=new SerializedObject(target);so.FindProperty(field).floatValue=value;so.ApplyModifiedProperties();}
    }
}

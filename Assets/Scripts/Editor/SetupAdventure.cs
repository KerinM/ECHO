using System.Linq;
using Echo.Player;
using Echo.Mission;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class SetupAdventure
    {
        [MenuItem("Tools/ECHO/Setup Adventure Expansion",false,52)]
        public static void Apply()
        {
            NeonRequestedExecution.Report("INPUT DEVICES: "+string.Join(", ",UnityEngine.InputSystem.InputSystem.devices.Select(d=>d.layout+" / "+d.displayName)));
            var p=Object.FindAnyObjectByType<PlayerController>();var v=p.GetComponent<PlayerVitals>();
            Float(p,"walkSpeed",4);Float(p,"runSpeed",9.5f);Float(p,"acceleration",28);Float(p,"deceleration",32);Float(p,"rotationSmoothTime",.09f);Float(v,"sprintDrain",9);
            var bow=Ensure<PlayerBow>(p.gameObject);var wood=Mat("M_AncestralBow",new Color(.3f,.13f,.07f));var arrow=Mat("M_ArrowPickup",new Color(1,.82f,.3f));var health=Mat("M_HealthPickup",new Color(1,.18f,.4f));var energy=Mat("M_EnergyPickup",new Color(.15f,1,.7f));Set(bow,"bowMaterial",wood);Set(bow,"arrowMaterial",arrow);
            var sound=p.transform.Find("BowAudio");if(sound==null){var go=new GameObject("BowAudio");Undo.RegisterCreatedObjectUndo(go,"Adventure");go.transform.SetParent(p.transform,false);sound=go.transform;}
            var source=Ensure<AudioSource>(sound.gameObject);Undo.RecordObject(source,"Adventure");source.playOnAwake=false;source.spatialBlend=0;source.volume=.65f;Set(bow,"shotAudio",source);Set(bow,"releaseSound",AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/BowRelease.wav"));
            Ensure<PlayerMantle>(p.gameObject);Ensure<AdventureOptions>(p.gameObject);
            foreach(var enemy in Object.FindObjectsByType<GuardianEnemy>(FindObjectsInactive.Include)){
                var reward=Ensure<GuardianRewards>(enemy.gameObject);Undo.RecordObject(reward,"Adventure");reward.healthMaterial=health;reward.energyMaterial=energy;reward.arrowMaterial=arrow;
                var so=new SerializedObject(enemy);var label=so.FindProperty("healthLabel").objectReferenceValue as TMP_Text;if(label!=null){Undo.RecordObject(label,"Adventure");label.enabled=false;}
            }
            var hud=GameObject.Find("NeonHUD");if(hud!=null){var hint=hud.transform.Find("Bindings").GetComponent<TMP_Text>();Undo.RecordObject(hint,"Adventure");hint.fontSize=18;hint.rectTransform.sizeDelta=new Vector2(1100,74);hint.rectTransform.anchoredPosition=new Vector2(365,24);var nav=hud.transform.Find("Navigation");Undo.RecordObject(nav,"Adventure");nav.localScale=Vector3.one*1.15f;}
            if(hud!=null){var oldPanel=hud.transform.Find("AmmoPanel");if(oldPanel!=null)Undo.DestroyObjectImmediate(oldPanel.gameObject);var panel=new GameObject("AmmoPanel",typeof(RectTransform),typeof(UnityEngine.UI.Image));Undo.RegisterCreatedObjectUndo(panel,"Adventure");panel.transform.SetParent(hud.transform,false);var r=panel.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(1,0);r.anchoredPosition=new Vector2(-32,24);r.sizeDelta=new Vector2(210,94);var image=panel.GetComponent<UnityEngine.UI.Image>();image.color=new Color(.025f,.04f,.065f,.92f);image.raycastTarget=false;
                var label=new GameObject("AmmoCount",typeof(RectTransform),typeof(TextMeshProUGUI));Undo.RegisterCreatedObjectUndo(label,"Adventure");label.transform.SetParent(panel.transform,false);var t=label.GetComponent<TextMeshProUGUI>();t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(18,10);t.rectTransform.offsetMax=new Vector2(-12,-10);t.font=TMP_Settings.defaultFontAsset;t.fontSize=16;t.color=Color.white;t.raycastTarget=false;t.text="FLECHAS\n12 / 40";Set(hud.GetComponent<Echo.UI.SanctuaryHud>(),"ammoText",t);
            }
            foreach(var volume in Object.FindObjectsByType<Volume>())if(volume.isGlobal&&volume.sharedProfile!=null){var profile=volume.sharedProfile;if(profile.TryGet(out ColorAdjustments colors)){Undo.RecordObject(colors,"Adventure");colors.postExposure.Override(.25f);colors.contrast.Override(5);EditorUtility.SetDirty(colors);}if(profile.TryGet(out Vignette vg)){Undo.RecordObject(vg,"Adventure");vg.intensity.Override(.08f);EditorUtility.SetDirty(vg);}EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);}
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());Debug.Log("[ADVENTURE] Carrera, arco, recogidas, dificultad y barras configurados. Escena sin guardar.");
        }
        private static T Ensure<T>(GameObject go)where T:Component{var c=go.GetComponent<T>();return c!=null?c:Undo.AddComponent<T>(go);}
        private static void Float(Object o,string key,float value){var s=new SerializedObject(o);s.FindProperty(key).floatValue=value;s.ApplyModifiedProperties();}
        private static void Set(Object o,string key,Object value){var s=new SerializedObject(o);s.FindProperty(key).objectReferenceValue=value;s.ApplyModifiedProperties();}
        private static Material Mat(string name,Color color){string path="Assets/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}Undo.RecordObject(m,"Adventure");m.SetColor("_BaseColor",color);m.SetColor("_EmissionColor",color*.5f);m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);return m;}
    }
}

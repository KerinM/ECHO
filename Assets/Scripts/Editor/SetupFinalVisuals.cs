using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Echo.EditorTools
{
    public static class SetupFinalVisuals
    {
        private const string UndoName = "Setup Final Visuals";
        private const string ProfilePath = "Assets/VFX/VP_GlobalPolish.asset";

        [MenuItem("Tools/ECHO/Setup Final Visuals", false, 33)]
        public static void Execute()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            {
                Debug.LogError("[ECHO] Setup Final Visuals: abre SantuarioPrincipal en modo edición.");
                return;
            }
            Volume[] globals = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene && item.isGlobal).ToArray();
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene && item.CompareTag("MainCamera")).ToArray();
            Material ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Ground_B.mat");
            Texture2D color = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Rock012_1K-JPG_Color.jpg");
            const string NormalPath = "Assets/Textures/Rock012_1K-JPG_NormalGL.jpg";
            TextureImporter importer = AssetImporter.GetAtPath(NormalPath) as TextureImporter;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (globals.Length > 1 || cameras.Length != 1 || ground == null || color == null || importer == null || shader == null)
            {
                Debug.LogError("[ECHO] Setup Final Visuals: se requiere un único MainCamera, como máximo un Volume global, M_Ground_B y las dos texturas Rock012.");
                return;
            }
            if (!AssetDatabase.IsValidFolder("Assets/VFX")) AssetDatabase.CreateFolder("Assets", "VFX");
            VolumeProfile profile = globals.Length == 1 ? globals[0].sharedProfile : null;
            if (profile == null)
            {
                Object existing = AssetDatabase.LoadMainAssetAtPath(ProfilePath);
                if (existing != null && !(existing is VolumeProfile))
                {
                    Debug.LogError("[ECHO] El destino VP_GlobalPolish existe y no es un VolumeProfile.");
                    return;
                }
                profile = existing as VolumeProfile;
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    AssetDatabase.CreateAsset(profile, ProfilePath);
                    Undo.RegisterCreatedObjectUndo(profile, UndoName);
                }
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            Volume volume;
            if (globals.Length == 1) volume = globals[0];
            else
            {
                GameObject root = new GameObject("Global Volume");
                Undo.RegisterCreatedObjectUndo(root, UndoName);
                volume = Undo.AddComponent<Volume>(root);
            }
            Undo.RecordObject(volume, UndoName);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            volume.enabled = true;
            volume.weight = 1f;
            // El Volume local de B mantiene prioridad sobre el global.
            volume.priority = 0f;
            Tonemapping tonemapping = GetOrAdd<Tonemapping>(profile);
            Undo.RecordObject(tonemapping, UndoName);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);
            Bloom bloom = GetOrAdd<Bloom>(profile);
            Undo.RecordObject(bloom, UndoName);
            bloom.active = true;
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.6f);
            ColorAdjustments adjustments = GetOrAdd<ColorAdjustments>(profile);
            Undo.RecordObject(adjustments, UndoName);
            adjustments.active = true;
            adjustments.contrast.Override(5f);
            adjustments.saturation.Override(3f);
            UniversalAdditionalCameraData cameraData = cameras[0].GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null) cameraData = Undo.AddComponent<UniversalAdditionalCameraData>(cameras[0].gameObject);
            Undo.RecordObject(cameraData, UndoName);
            cameraData.renderPostProcessing = true;

            if (importer.textureType != TextureImporterType.NormalMap)
            {
                Undo.RecordObject(importer, UndoName);
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            Undo.RecordObject(ground, UndoName);
            ground.shader = shader;
            ground.SetTexture("_BaseMap", color);
            ground.SetTexture("_BumpMap", normal);
            ground.SetColor("_BaseColor", new Color(0.64f, 0.52f, 0.78f, 1f));
            ground.SetFloat("_BumpScale", 0.65f);
            ground.SetFloat("_Smoothness", 0.2f);
            ground.SetFloat("_Metallic", 0f);
            ground.SetTextureScale("_BaseMap", new Vector2(20f, 20f));
            ground.SetTextureScale("_BumpMap", new Vector2(20f, 20f));
            ground.EnableKeyword("_NORMALMAP");
            foreach (Object asset in new Object[] { tonemapping, bloom, adjustments, profile, ground })
                EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(profile);
            AssetDatabase.SaveAssetIfDirty(ground);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Debug.Log("[ECHO] Preparados ACES, Bloom 0.6 y suelo B Rock012 violeta. Escena sin guardar. SSAO y mediciones siguen pendientes.");
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing)) return existing;
            Undo.RecordObject(profile, UndoName);
            T component = profile.Add<T>(false);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            Undo.RegisterCreatedObjectUndo(component, UndoName);
            return component;
        }
    }
}

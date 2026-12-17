using System;
using System.IO;
using System.Linq;
using Echo.Mission;
using Echo.Player;
using Echo.Portals;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class SetupAudio
    {
        private const string UndoName = "Setup Audio";
        private static readonly string[] ClipNames =
        {
            "Footstep_01", "Footstep_02", "Fragment", "Portal", "Core", "Victory",
            "Restart", "Music", "Ambience_Day", "Ambience_Night"
        };

        [MenuItem("Tools/ECHO/Setup Audio", false, 32)]
        public static void Execute()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            {
                Debug.LogError("[ECHO] Setup Audio: abre SantuarioPrincipal en modo edición.");
                return;
            }
            PlayerController player = Unique<PlayerController>(scene);
            MissionManager mission = Unique<MissionManager>(scene);
            VictoryController victory = Unique<VictoryController>(scene);
            TimeOfDayController clock = Unique<TimeOfDayController>(scene);
            if (player == null || mission == null || victory == null || clock == null) return;
            CharacterController controller = player.GetComponent<CharacterController>();
            PortalTraveler traveler = player.GetComponent<PortalTraveler>();
            if (controller == null || traveler == null)
            {
                Debug.LogError("[ECHO] Setup Audio: Player requiere CharacterController y PortalTraveler.");
                return;
            }

            string[] paths = AssetDatabase.IsValidFolder("Assets/Audio")
                ? AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" })
                    .Select(AssetDatabase.GUIDToAssetPath).ToArray()
                : Array.Empty<string>();
            AudioClip[] clips = new AudioClip[ClipNames.Length];
            bool valid = true;
            for (int i = 0; i < ClipNames.Length; i++)
            {
                string[] matches = paths.Where(path => string.Equals(Path.GetFileNameWithoutExtension(path),
                    ClipNames[i], StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length == 1) clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(matches[0]);
                if (clips[i] == null)
                {
                    Debug.LogError($"[ECHO] Setup Audio: se necesita un único clip '{ClipNames[i]}' en Assets/Audio. No se modifica la escena.");
                    valid = false;
                }
            }
            if (!valid) return;

            GameObject[] audioRoots = scene.GetRootGameObjects().Where(root => root.name == "ECHO_AmbientAudio").ToArray();
            if (audioRoots.Length > 1 || Object.FindObjectsByType<AmbientAudio>(FindObjectsInactive.Include)
                    .Any(item => item.gameObject.scene == scene &&
                    (item.transform.parent != null || item.gameObject.name != "ECHO_AmbientAudio")))
            {
                Debug.LogError("[ECHO] Setup Audio: hay AmbientAudio fuera del contenedor o contenedores duplicados. Revisa antes de continuar.");
                return;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);

            GameObject root = audioRoots.Length == 1 ? audioRoots[0] : Create("ECHO_AmbientAudio", null);
            AmbientAudio ambience = Ensure<AmbientAudio>(root);
            Set(ambience, "timeOfDay", clock);
            Set(ambience, "music", Source(root.transform, "Music", clips[7], true));
            Set(ambience, "dayAmbience", Source(root.transform, "Day", clips[8], true));
            Set(ambience, "nightAmbience", Source(root.transform, "Night", clips[9], true));
            Set(ambience, "uiSource", Source(root.transform, "UI", null, false));

            PlayerFootsteps footsteps = Ensure<PlayerFootsteps>(player.gameObject);
            Set(footsteps, "controller", controller);
            Set(footsteps, "player", player);
            Set(footsteps, "traveler", traveler);
            Set(footsteps, "source", Source(player.transform, "Audio_Footsteps", null, false));
            SerializedObject stepData = new SerializedObject(footsteps);
            SerializedProperty steps = stepData.FindProperty("clips");
            steps.arraySize = 2;
            steps.GetArrayElementAtIndex(0).objectReferenceValue = clips[0];
            steps.GetArrayElementAtIndex(1).objectReferenceValue = clips[1];
            stepData.FindProperty("volume").floatValue = 0.12f;
            stepData.FindProperty("runningVolume").floatValue = 0.16f;
            stepData.ApplyModifiedProperties();

            SfxOnEvents effects = Ensure<SfxOnEvents>(mission.gameObject);
            Set(effects, "mission", mission);
            Set(effects, "traveler", traveler);
            Set(effects, "victory", victory);
            Set(effects, "source", Source(mission.transform, "Audio_Events", null, false));
            Set(effects, "fragmentClip", clips[2]);
            Set(effects, "portalStartClip", clips[3]);
            Set(effects, "portalEndClip", clips[3]);
            Set(effects, "coreClip", clips[4]);
            Set(effects, "victoryClip", clips[5]);
            Set(effects, "restartClip", clips[6]);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Debug.Log("[ECHO] Audio configurado: 10 clips, pasos, eventos y loops persistentes. Escena sin guardar; requiere prueba auditiva.");
        }

        private static T Unique<T>(Scene scene) where T : Component
        {
            T[] matches = Object.FindObjectsByType<T>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).ToArray();
            if (matches.Length == 1) return matches[0];
            Debug.LogError($"[ECHO] Setup Audio: se esperaba un único {typeof(T).Name}; encontrados {matches.Length}.");
            return null;
        }

        private static GameObject Create(string name, Transform parent)
        {
            GameObject target = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(target, UndoName);
            if (parent != null) Undo.SetTransformParent(target.transform, parent, UndoName);
            target.transform.localPosition = Vector3.zero;
            return target;
        }

        private static T Ensure<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(target);
        }

        private static AudioSource Source(Transform parent, string name, AudioClip clip, bool loop)
        {
            Transform child = parent.Find(name);
            GameObject target = child != null ? child.gameObject : Create(name, parent);
            AudioSource source = Ensure<AudioSource>(target);
            Undo.RecordObject(source, UndoName);
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 1f;
            source.clip = clip;
            EditorUtility.SetDirty(source);
            return source;
        }

        private static void Set(Object target, string field, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null) throw new InvalidOperationException($"Campo serializado inexistente: {target.name}.{field}");
            property.objectReferenceValue = value;
            data.ApplyModifiedProperties();
        }
    }
}

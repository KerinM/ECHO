using System;
using System.IO;
using System.Linq;
using Echo.CameraSystem;
using Echo.Interactions;
using Echo.Mission;
using Echo.Player;
using Echo.UI;
using Echo.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class SetupChallenges
    {
        private const string RootName = "ChallengeExpansion";
        private const string UndoName = "Setup Challenges";
        private static Vector3[] protectedPoints;
        private static Material stone, guardianMaterial, glow, danger;
        private static GameObject rockModel;

        [MenuItem("Tools/ECHO/Setup Challenges", false, 34)]
        public static void Execute()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            {
                Debug.LogError("[ECHO] Setup Challenges: abre SantuarioPrincipal fuera de Play Mode.");
                return;
            }
            PlayerController player = Unique<PlayerController>(scene);
            MissionManager mission = Unique<MissionManager>(scene);
            ThirdPersonCamera camera = Unique<ThirdPersonCamera>(scene);
            AncestralCore core = Unique<AncestralCore>(scene);
            if (player == null || mission == null || camera == null || core == null) return;
            EnergyFragment[] fragments = Object.FindObjectsByType<EnergyFragment>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).OrderBy(item => item.FragmentId).ToArray();
            if (fragments.Length != 3 || fragments.Select(item => item.FragmentId).Distinct().Count() != 3 ||
                !fragments.Select(item => item.FragmentId).SequenceEqual(new[] { "fragment_1", "fragment_2", "fragment_3" }))
            {
                Debug.LogError("[ECHO] Setup Challenges: se requieren exactamente fragment_1, fragment_2 y fragment_3.");
                return;
            }
            CharacterController body = player.GetComponent<CharacterController>();
            PlayerAnimator animator = player.GetComponent<PlayerAnimator>();
            InteractionController interaction = player.GetComponent<InteractionController>();
            Echo.Portals.PortalTraveler traveler = player.GetComponent<Echo.Portals.PortalTraveler>();
            ScreenFader fader = traveler != null
                ? new SerializedObject(traveler).FindProperty("screenFader").objectReferenceValue as ScreenFader
                : null;
            AudioClip swing = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Attack.ogg");
            AudioClip hit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Hit.ogg");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            string modelPath = AssetDatabase.FindAssets("rocks-large t:Model", new[] { "Assets/Models/Kenney_CastleKit" })
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(path => Path.GetFileNameWithoutExtension(path) == "rocks-large");
            rockModel = modelPath != null ? AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) : null;
            if (body == null || animator == null || interaction == null || traveler == null || fader == null || swing == null || hit == null || shader == null || rockModel == null)
            {
                Debug.LogError("[ECHO] Setup Challenges: faltan componentes de Player, Attack/Hit.ogg, URP/Lit o el modelo rocks-large del catálogo.");
                return;
            }
            GameObject[] roots = scene.GetRootGameObjects().Where(item => item.name == RootName).ToArray();
            if (roots.Length > 1)
            {
                Debug.LogError("[ECHO] Hay varios ChallengeExpansion; no se modifica la escena.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            try
            {
                stone = MaterialAsset("M_ChallengeStone", new Color(0.3f, 0.26f, 0.36f), Color.black, shader);
                guardianMaterial = MaterialAsset("M_GuardianStone", new Color(0.2f, 0.15f, 0.27f), new Color(0.3f, 0.08f, 0.6f), shader);
                glow = MaterialAsset("M_ChallengeEnergy", new Color(0.08f, 0.65f, 0.7f), new Color(0.15f, 1.8f, 2f), shader);
                danger = MaterialAsset("M_ChallengeDanger", new Color(0.55f, 0.1f, 0.06f), new Color(1.4f, 0.12f, 0.02f), shader);
                if (roots.Length == 1) Undo.DestroyObjectImmediate(roots[0]);
                Transform root = Create(RootName, null).transform;
                PlayerVitals vitals = Ensure<PlayerVitals>(player.gameObject);
                Set(vitals, "player", player);
                Set(player, "vitals", vitals);
                SetBool(player, "jumpEnabled", true);
                protectedPoints = new[]
                {
                    new Vector3(0f, 0.1f, -25f), new Vector3(30f, 0f, 10f), new Vector3(30f, 0.1f, 4f),
                    new Vector3(170f, 0f, -10f), new Vector3(170f, 0.1f, -16f), core.transform.position,
                    fragments[0].transform.position, fragments[1].transform.position, fragments[2].transform.position
                };
                Transform spawnA = Create("Recovery_A", root).transform;
                spawnA.position = new Vector3(0f, 0.1f, -25f);
                Transform spawnB = Create("Recovery_B", root).transform;
                spawnB.position = new Vector3(170f, 0.1f, -16f);
                PlayerRecovery recovery = Ensure<PlayerRecovery>(player.gameObject);
                Set(recovery, "vitals", vitals);
                Set(recovery, "player", player);
                Set(recovery, "interactions", interaction);
                Set(recovery, "cameraRig", camera);
                Set(recovery, "traveler", traveler);
                Set(recovery, "mission", mission);
                Set(recovery, "fader", fader);
                Set(recovery, "spawnA", spawnA);
                Set(recovery, "spawnB", spawnB);

                // El arco sigue al Player en espacio local sin crear otro personaje.
                Transform attackAnchor = player.transform.Find("ChallengeAttack");
                if (attackAnchor == null) attackAnchor = Create("ChallengeAttack", player.transform).transform;
                Transform previousArc = attackAnchor.Find("AttackArc");
                if (previousArc != null) Undo.DestroyObjectImmediate(previousArc.gameObject);
                LineRenderer arc = Line("AttackArc", attackAnchor, glow, 0.1f, false, 21);
                arc.transform.localPosition = Vector3.zero;
                arc.transform.localRotation = Quaternion.identity;
                arc.enabled = false;
                AudioSource attackSource = Ensure<AudioSource>(attackAnchor.gameObject);
                Undo.RecordObject(attackSource, UndoName);
                attackSource.playOnAwake = false;
                attackSource.spatialBlend = 0f;
                attackSource.loop = false;
                PlayerCombat combat = Ensure<PlayerCombat>(player.gameObject);
                Set(combat, "player", player);
                Set(combat, "vitals", vitals);
                Set(combat, "playerAnimator", animator);
                Set(combat, "attackArc", arc);
                Set(combat, "source", attackSource);
                Set(combat, "swingClip", swing);
                Set(combat, "hitClip", hit);

                Transform arenaA = Create("Trial_A", root).transform;
                BuildArena(arenaA, Flat(fragments[0].transform.position), true, vitals, body);
                Transform arenaB = Create("Trial_B", root).transform;
                BuildArena(arenaB, Flat(fragments[1].transform.position), false, vitals, body);
                Transform approach = Create("StairApproach", root).transform;
                Obstacle(approach, "JumpHurdle", new Vector3(190f, 0.4f, 10f), new Vector3(5f, 0.8f, 0.8f));
                Trap(approach, "StairTrap", new Vector3(190f, 0f, 14f), new Vector3(3f, 0.35f, 2f), vitals, body);
                Guardian(root, "Guardian_Fragment2", Flat(fragments[1].transform.position) + new Vector3(0f, 0.1f, -5f),
                    fragments[1], player, vitals, mission, camera.transform);
                Guardian(root, "Guardian_Fragment3", new Vector3(190f, 0.1f, 18f),
                    fragments[2], player, vitals, mission, camera.transform);
                Set(fragments[0], "collectionLock", null);

                GameObject healingObject = Create("CoreHealingZone", root);
                healingObject.transform.position = core.transform.position;
                HealingZone healing = Undo.AddComponent<HealingZone>(healingObject);
                Set(healing, "vitals", vitals);
                Set(healing, "player", player.transform);
                LineRenderer healingRing = Line("HealingRing", healingObject.transform, glow, 0.07f, true, 64);
                for (int i = 0; i < 64; i++)
                {
                    float angle = i * Mathf.PI * 2f / 64f;
                    healingRing.SetPosition(i, new Vector3(Mathf.Sin(angle) * 6f, 0.07f, Mathf.Cos(angle) * 6f));
                }
                BuildHud(root, vitals);
                Physics.SyncTransforms();
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                Debug.Log("[ECHO] Challenges: salto, vida, estamina, reaparición, 2 guardianes, 3 trampas y rutas creadas. Escena SIN guardar. Revisa colisiones, salto y combate en Play Mode.");
            }
            catch (Exception exception)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("[ECHO] Setup Challenges se revirtió: " + exception);
            }
        }

        private static void BuildArena(Transform parent, Vector3 center, bool maze, PlayerVitals vitals, CharacterController body)
        {
            Obstacle(parent, "West", center + new Vector3(-8.5f, 1.4f, -1f), new Vector3(0.8f, 2.8f, 19f));
            Obstacle(parent, "East", center + new Vector3(8.5f, 1.4f, -1f), new Vector3(0.8f, 2.8f, 19f));
            Obstacle(parent, "North", center + new Vector3(0f, 1.4f, 8f), new Vector3(17f, 2.8f, 0.8f));
            Obstacle(parent, "EntranceLeft", center + new Vector3(-5.5f, 1.4f, -10f), new Vector3(6f, 2.8f, 0.8f));
            Obstacle(parent, "EntranceRight", center + new Vector3(5.5f, 1.4f, -10f), new Vector3(6f, 2.8f, 0.8f));
            Obstacle(parent, "JumpHurdle", center + new Vector3(0f, 0.4f, -10f), new Vector3(5f, 0.8f, 0.8f));
            if (maze)
            {
                Obstacle(parent, "MazeLeft", center + new Vector3(-3.5f, 1.4f, -8f), new Vector3(9f, 2.8f, 0.6f));
                Obstacle(parent, "MazeRight", center + new Vector3(3f, 1.4f, -4f), new Vector3(10f, 2.8f, 0.6f));
            }
            else Obstacle(parent, "ArenaCover", center + new Vector3(-5f, 0.45f, -4f), new Vector3(2f, 0.9f, 2f));
            Trap(parent, "JumpTrap", center + new Vector3(4f, 0f, -7f), new Vector3(2.2f, 0.35f, 1.8f), vitals, body);
        }

        private static void Guardian(Transform root, string name, Vector3 position, EnergyFragment fragment,
            PlayerController player, PlayerVitals vitals, MissionManager mission, Transform camera)
        {
            InteractionLock seal = Ensure<InteractionLock>(fragment.gameObject);
            Set(fragment, "collectionLock", seal);
            GameObject target = Create(name, root);
            target.transform.position = position;
            CharacterController body = Undo.AddComponent<CharacterController>(target);
            body.height = 2.6f;
            body.radius = 0.55f;
            body.center = Vector3.up * 1.3f;
            body.stepOffset = 0.35f;
            body.slopeLimit = 45f;
            Transform visual = Create("StoneGolem", target.transform).transform;
            Renderer torso = Rock(visual, "Torso", new Vector3(0f, 1.1f, 0f), new Vector3(1.35f, 1.25f, 0.95f));
            Rock(visual, "Head", new Vector3(0f, 2f, 0.02f), new Vector3(0.8f, 0.65f, 0.7f));
            Rock(visual, "LeftArm", new Vector3(-0.85f, 1.05f, 0f), new Vector3(0.45f, 0.9f, 0.5f));
            Rock(visual, "RightArm", new Vector3(0.85f, 1.05f, 0f), new Vector3(0.45f, 0.9f, 0.5f));
            Cube("LeftFoot", visual, new Vector3(-0.35f, 0.25f, 0.08f), new Vector3(0.45f, 0.5f, 0.7f), guardianMaterial, false, false);
            Cube("RightFoot", visual, new Vector3(0.35f, 0.25f, 0.08f), new Vector3(0.45f, 0.5f, 0.7f), guardianMaterial, false, false);
            Cube("Eyes", visual, new Vector3(0f, 2.12f, 0.4f), new Vector3(0.53f, 0.12f, 0.06f), glow, false, false);
            TextMeshPro label = Create("GuardianHealth", target.transform).AddComponent<TextMeshPro>();
            label.transform.localPosition = new Vector3(0f, 3f, 0f);
            label.rectTransform.sizeDelta = new Vector2(4f, 0.65f);
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.text = "Guardián 75/75";
            GuardianEnemy enemy = Undo.AddComponent<GuardianEnemy>(target);
            Set(enemy, "player", player);
            Set(enemy, "vitals", vitals);
            Set(enemy, "mission", mission);
            Set(enemy, "seal", seal);
            Set(enemy, "bodyRenderer", torso);
            Set(enemy, "visualRoot", visual);
            Set(enemy, "healthLabel", label);
            Set(enemy, "viewCamera", camera);
        }

        private static Renderer Rock(Transform parent, string name, Vector3 position, Vector3 size)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(rockModel, parent);
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            instance.name = name;
            instance.transform.localPosition = Vector3.zero;
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.sharedMaterial = guardianMaterial;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
            }
            Vector3 localCenter = parent.InverseTransformPoint(bounds.center);
            Vector3 scale = new Vector3(size.x / Mathf.Max(0.01f, bounds.size.x), size.y / Mathf.Max(0.01f, bounds.size.y), size.z / Mathf.Max(0.01f, bounds.size.z));
            instance.transform.localScale = scale;
            instance.transform.localPosition = position - Vector3.Scale(localCenter, scale);
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>()) Undo.DestroyObjectImmediate(collider);
            return renderers[0];
        }

        private static void Trap(Transform parent, string name, Vector3 ground, Vector3 size, PlayerVitals vitals, CharacterController body)
        {
            Vector3 center = ground + Vector3.up * size.y * 0.5f;
            CheckClearance(center, size);
            GameObject target = Cube(name, parent, center, size, danger, true, true);
            BoxCollider area = target.GetComponent<BoxCollider>();
            area.isTrigger = true;
            DamageZone zone = Undo.AddComponent<DamageZone>(target);
            Set(zone, "vitals", vitals);
            Set(zone, "playerBody", body);
            Set(zone, "area", area);
        }

        private static void Obstacle(Transform parent, string name, Vector3 position, Vector3 size)
        {
            CheckClearance(position, size);
            Cube(name, parent, position, size, stone, true, true);
        }

        private static void CheckClearance(Vector3 center, Vector3 size)
        {
            Bounds bounds = new Bounds(center, size);
            foreach (Vector3 point in protectedPoints)
            {
                Vector3 flatPoint = new Vector3(point.x, center.y, point.z);
                if (Vector3.Distance(flatPoint, bounds.ClosestPoint(flatPoint)) < 3f)
                    throw new InvalidOperationException($"Obstáculo cerca de un punto protegido: {center} frente a {point}.");
            }
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider, bool batching)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(target, UndoName);
            target.name = name;
            target.transform.SetParent(parent, false);
            target.transform.localPosition = position;
            target.transform.localScale = size;
            target.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Undo.DestroyObjectImmediate(target.GetComponent<Collider>());
            if (batching) GameObjectUtility.SetStaticEditorFlags(target, StaticEditorFlags.BatchingStatic);
            return target;
        }

        private static void BuildHud(Transform root, PlayerVitals vitals)
        {
            GameObject canvasObject = Create("ChallengeHUD", root, true);
            Canvas canvas = Undo.AddComponent<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            GameObject panel = Create("VitalsPanel", canvasObject.transform, true);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = Vector2.zero;
            panelRect.pivot = Vector2.zero;
            panelRect.anchoredPosition = new Vector2(22f, 22f);
            panelRect.sizeDelta = new Vector2(325f, 145f);
            Image background = Undo.AddComponent<Image>(panel);
            background.color = new Color(0.02f, 0.04f, 0.065f, 0.88f);
            background.raycastTarget = false;
            Image health = Bar(panel.transform, "Health", 104f, new Color(0.2f, 0.85f, 0.6f));
            Image stamina = Bar(panel.transform, "Stamina", 62f, new Color(0.2f, 0.7f, 1f));
            TMP_Text healthText = Label(panel.transform, "HealthLabel", "VIDA 100/100", new Vector2(12f, 122f), new Vector2(295f, 20f), 16f);
            TMP_Text staminaText = Label(panel.transform, "StaminaLabel", "ESTAMINA 100/100", new Vector2(12f, 80f), new Vector2(295f, 20f), 16f);
            TMP_Text status = Label(panel.transform, "Status", "Espacio: saltar · Clic izq.: atacar\nCerca del núcleo recuperas vida", new Vector2(12f, 12f), new Vector2(300f, 40f), 13f);
            PlayerVitalsUI ui = Undo.AddComponent<PlayerVitalsUI>(canvasObject);
            Set(ui, "vitals", vitals);
            Set(ui, "healthFill", health);
            Set(ui, "staminaFill", stamina);
            Set(ui, "healthText", healthText);
            Set(ui, "staminaText", staminaText);
            Set(ui, "statusText", status);
        }

        private static Image Bar(Transform parent, string name, float y, Color color)
        {
            GameObject background = Create(name, parent, true);
            RectTransform rect = (RectTransform)background.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(12f, y);
            rect.sizeDelta = new Vector2(300f, 10f);
            Image backing = Undo.AddComponent<Image>(background);
            backing.color = new Color(0.1f, 0.15f, 0.2f);
            backing.raycastTarget = false;
            GameObject fill = Create("Fill", background.transform, true);
            RectTransform fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            Image image = Undo.AddComponent<Image>(fill);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize)
        {
            GameObject target = Create(name, parent, true);
            TextMeshProUGUI text = Undo.AddComponent<TextMeshProUGUI>(target);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.zero;
            text.rectTransform.pivot = Vector2.zero;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.text = value;
            text.raycastTarget = false;
            text.color = Color.white;
            return text;
        }

        private static LineRenderer Line(string name, Transform parent, Material material, float width, bool loop, int points)
        {
            LineRenderer line = Undo.AddComponent<LineRenderer>(Create(name, parent));
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        private static Material MaterialAsset(string name, Color color, Color emission, Shader shader)
        {
            string path = "Assets/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException(path + " no es un material.");
            material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.18f);
            material.SetColor("_EmissionColor", emission);
            if (emission.maxColorComponent > 0f) material.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(material, path);
            Undo.RegisterCreatedObjectUndo(material, UndoName);
            return material;
        }
        private static Vector3 Flat(Vector3 point) => new Vector3(point.x, 0f, point.z);
        private static T Unique<T>(Scene scene) where T : Component
        {
            T[] matches = Object.FindObjectsByType<T>(FindObjectsInactive.Include).Where(item => item.gameObject.scene == scene).ToArray();
            if (matches.Length == 1) return matches[0];
            Debug.LogError($"[ECHO] Setup Challenges: se esperaba un {typeof(T).Name}, encontrados {matches.Length}.");
            return null;
        }
        private static GameObject Create(string name, Transform parent, bool rect = false)
        {
            GameObject target = rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            Undo.RegisterCreatedObjectUndo(target, UndoName);
            if (parent != null) target.transform.SetParent(parent, false);
            return target;
        }
        private static T Ensure<T>(GameObject target) where T : Component
        {
            T value = target.GetComponent<T>();
            return value != null ? value : Undo.AddComponent<T>(target);
        }
        private static void Set(Object target, string field, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null) throw new InvalidOperationException($"Campo inexistente: {target.name}.{field}");
            property.objectReferenceValue = value;
            data.ApplyModifiedProperties();
        }
        private static void SetBool(Object target, string field, bool value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(field).boolValue = value;
            data.ApplyModifiedProperties();
        }
    }
}

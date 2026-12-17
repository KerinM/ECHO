using System;
using System.IO;
using System.Linq;
using Echo.Mission;
using Echo.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class PolishGameplay
    {
        private const string UndoName = "Polish Gameplay";
        private static Material stone, floor, gold, energy, danger;
        private static GameObject wallModel, pillarModel, groundModel;
        private static Mesh spikeMesh;

        [MenuItem("Tools/ECHO/Audit Model Orientation", false, 38)]
        public static void AuditOrientation()
        {
            foreach (string modelName in new[] { "wall-half-modular", "cliff_block_rock" })
            {
                string[] guids = AssetDatabase.FindAssets(modelName + " t:Model", new[] { "Assets/Models" });
                string path = guids.Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(item => Path.GetFileNameWithoutExtension(item) == modelName);
                GameObject model = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
                if (model != null) Debug.Log($"[ECHO AUDIT] {modelName}: imported rotation {model.transform.localEulerAngles}, scale {model.transform.localScale}");
            }
        }

        [MenuItem("Tools/ECHO/Polish Gameplay", false, 36)]
        public static void Execute()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            {
                Debug.LogError("[ECHO] Polish Gameplay: abre SantuarioPrincipal fuera de Play Mode.");
                return;
            }
            PlayerController[] players = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).ToArray();
            if (players.Length != 1) { Debug.LogError("[ECHO] Polish Gameplay requiere un único Player."); return; }
            PlayerController player = players[0];
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            PlayerVitals vitals = player.GetComponent<PlayerVitals>();
            PlayerFootsteps footsteps = player.GetComponent<PlayerFootsteps>();
            Animator animator = player.GetComponentsInChildren<Animator>(true).FirstOrDefault(item => item.isHuman);
            AnimatorController controller = animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
            GameObject root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "ChallengeExpansion");
            GuardianEnemy[] guardians = Object.FindObjectsByType<GuardianEnemy>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).ToArray();
            wallModel = Model("wall-half-modular"); pillarModel = Model("wall-pillar"); groundModel = Model("ground");
            AudioClip[] steps = Enumerable.Range(1, 3).Select(index =>
                AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/Footstep_0{index}.ogg")).ToArray();
            AudioClip slam = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Hit.ogg");
            if (combat == null || vitals == null || footsteps == null || animator == null || controller == null ||
                controller.layers.Length == 0 || root == null || guardians.Length != 2 || wallModel == null ||
                pillarModel == null || groundModel == null || steps.Any(clip => clip == null) || slam == null)
            {
                Debug.LogError("[ECHO] Polish Gameplay: faltan sistemas de Challenges, rig humanoide, modelos del catálogo o clips de pasos.");
                return;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            try
            {
                stone = MaterialAsset("M_TempleStone", new Color(0.72f, 0.67f, 0.58f), new Color(0.025f, 0.023f, 0.02f), true);
                floor = MaterialAsset("M_TempleFloor", new Color(0.46f, 0.45f, 0.43f), new Color(0.015f, 0.014f, 0.013f), true);
                gold = MaterialAsset("M_TempleBronze", new Color(0.65f, 0.4f, 0.15f), new Color(0.07f, 0.035f, 0.01f), false);
                energy = MaterialAsset("M_CombatTrail", new Color(0.05f, 0.65f, 0.72f), new Color(0.1f, 1.5f, 1.8f), false);
                danger = MaterialAsset("M_HazardRune", new Color(0.65f, 0.16f, 0.045f), new Color(1.6f, 0.25f, 0.04f), false);
                spikeMesh = SpikeAsset();
                Float(vitals, "healthRecoveryDelay", 2f);
                Float(vitals, "healthRecoveryRate", 12f);
                Float(footsteps, "volume", 0.12f);
                Float(footsteps, "runningVolume", 0.16f);
                SerializedObject stepData = new SerializedObject(footsteps);
                SerializedProperty clips = stepData.FindProperty("clips");
                clips.arraySize = steps.Length;
                for (int i = 0; i < steps.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = steps[i];
                AudioSource stepSource = stepData.FindProperty("source").objectReferenceValue as AudioSource;
                stepData.ApplyModifiedProperties();
                if (stepSource == null) throw new InvalidOperationException("PlayerFootsteps no tiene AudioSource.");
                AudioLowPassFilter filter = Ensure<AudioLowPassFilter>(stepSource.gameObject);
                Undo.RecordObject(filter, UndoName);
                filter.cutoffFrequency = 3200f;
                filter.lowpassResonanceQ = 1f;

                Undo.RecordObject(controller, UndoName);
                AnimatorControllerLayer[] layers = controller.layers;
                int ikLayer = layers.Length - 1;
                layers[ikLayer].iKPass = true;
                AvatarMask mask = layers[ikLayer].avatarMask;
                if (mask != null)
                {
                    Undo.RecordObject(mask, UndoName);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);
                    EditorUtility.SetDirty(mask);
                    AssetDatabase.SaveAssetIfDirty(mask);
                }
                controller.layers = layers;
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssetIfDirty(controller);
                Undo.RecordObject(animator, UndoName);
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                PlayerAttackAnimation pose = Ensure<PlayerAttackAnimation>(animator.gameObject);
                Set(pose, "animator", animator); Set(pose, "combat", combat); Set(pose, "player", player);
                Integer(pose, "ikLayer", ikLayer);
                Set(pose, "leftTrail", Trail(animator.GetBoneTransform(HumanBodyBones.LeftHand), "LeftPunchTrail"));
                Set(pose, "rightTrail", Trail(animator.GetBoneTransform(HumanBodyBones.RightHand), "RightPunchTrail"));
                Boolean(combat, "useInteractGesture", false);
                Float(combat, "strikeDelay", 0.19f);
                SerializedObject combatData = new SerializedObject(combat);
                LineRenderer oldArc = combatData.FindProperty("attackArc").objectReferenceValue as LineRenderer;
                if (oldArc != null)
                {
                    Undo.RecordObject(oldArc, UndoName);
                    oldArc.widthMultiplier = 0.035f;
                    oldArc.sharedMaterial = energy;
                }
                foreach (GuardianEnemy guardian in guardians) AnimateGuardian(guardian, slam);

                Transform previous = root.transform.Find("RefinedArt");
                if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
                Transform art = Create("RefinedArt", root.transform);
                foreach (string trial in new[] { "Trial_A", "Trial_B", "StairApproach" })
                {
                    Transform section = root.transform.Find(trial);
                    if (section == null) throw new InvalidOperationException("Falta " + trial);
                    foreach (BoxCollider box in section.GetComponentsInChildren<BoxCollider>(true))
                    {
                        MeshRenderer legacy = box.GetComponent<MeshRenderer>();
                        if (legacy != null) { Undo.RecordObject(legacy, UndoName); legacy.enabled = false; }
                        if (box.isTrigger) DressTrap(art, box);
                        else DressWall(art, box);
                    }
                }
                EnergyFragment[] fragments = Object.FindObjectsByType<EnergyFragment>(FindObjectsInactive.Include)
                    .Where(item => item.gameObject.scene == scene).OrderBy(item => item.FragmentId).ToArray();
                foreach (EnergyFragment fragment in fragments.Take(2)) DressArena(art, fragment.transform.position);
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                Debug.Log("[ECHO] Polish Gameplay: regeneración tras 2 s, puños IK, guardianes articulados, pasos suaves y ruinas modulares aplicados. Colliders y regiones conservados; escena SIN guardar.");
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("[ECHO] Polish Gameplay se revirtió: " + error);
            }
        }

        private static void AnimateGuardian(GuardianEnemy guardian, AudioClip slam)
        {
            Transform visual = guardian.transform.Find("StoneGolem");
            if (visual == null) throw new InvalidOperationException("Falta StoneGolem.");
            Transform torso = Pivot(visual, "TorsoPivot", new Vector3(0f, 1.1f, 0f));
            Parent(Find(visual, "Torso"), torso); Parent(Find(visual, "Head"), torso); Parent(Find(visual, "Eyes"), torso);
            Transform left = Pivot(torso, "LeftShoulderPivot", new Vector3(-0.65f, 0.65f, 0f));
            Transform right = Pivot(torso, "RightShoulderPivot", new Vector3(0.65f, 0.65f, 0f));
            Parent(Find(visual, "LeftArm"), left); Parent(Find(visual, "RightArm"), right);
            Transform leftLeg = Pivot(visual, "LeftLegPivot", new Vector3(-0.35f, 0.55f, 0f));
            Transform rightLeg = Pivot(visual, "RightLegPivot", new Vector3(0.35f, 0.55f, 0f));
            Parent(Find(visual, "LeftFoot"), leftLeg); Parent(Find(visual, "RightFoot"), rightLeg);
            Transform ringTarget = guardian.transform.Find("AttackWarning");
            if (ringTarget == null) ringTarget = Create("AttackWarning", guardian.transform);
            LineRenderer ring = Ensure<LineRenderer>(ringTarget.gameObject);
            Undo.RecordObject(ring, UndoName);
            ring.sharedMaterial = danger; ring.loop = true; ring.useWorldSpace = false; ring.positionCount = 48;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 48; i++)
            {
                float t = i * Mathf.PI * 2f / 48f;
                ring.SetPosition(i, new Vector3(Mathf.Sin(t) * 1.85f, 0.065f, Mathf.Cos(t) * 1.85f));
            }
            ring.enabled = false;
            AudioSource source = Ensure<AudioSource>(ringTarget.gameObject);
            Undo.RecordObject(source, UndoName);
            source.playOnAwake = false; source.spatialBlend = 1f; source.minDistance = 2f; source.maxDistance = 15f;
            GuardianAttackAnimation animation = Ensure<GuardianAttackAnimation>(guardian.gameObject);
            Set(animation, "guardian", guardian); Set(animation, "body", guardian.GetComponent<CharacterController>());
            Set(animation, "torso", torso); Set(animation, "leftShoulder", left); Set(animation, "rightShoulder", right);
            Set(animation, "leftLeg", leftLeg); Set(animation, "rightLeg", rightLeg);
            Set(animation, "warningRing", ring); Set(animation, "source", source); Set(animation, "slamClip", slam);
        }

        private static void DressWall(Transform art, BoxCollider collider)
        {
            Bounds b = collider.bounds;
            bool alongX = b.size.x >= b.size.z;
            float length = alongX ? b.size.x : b.size.z;
            float depth = alongX ? b.size.z : b.size.x;
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 2.7f));
            for (int i = 0; i < count; i++)
            {
                float offset = -length * 0.5f + length * (i + 0.5f) / count;
                Vector3 position = b.center + (alongX ? Vector3.right : Vector3.forward) * offset;
                Fit(wallModel, art, "WallSegment", position, new Vector3(length / count, b.size.y, depth), alongX ? 0f : 90f, stone);
                // Una cornisa fina da lectura al borde de cada obstáculo.
                Block(art, "Coping", position + Vector3.up * (b.size.y * 0.5f - 0.08f),
                    alongX ? new Vector3(length / count, 0.12f, depth + 0.06f) : new Vector3(depth + 0.06f, 0.12f, length / count), gold);
            }
        }

        private static void DressArena(Transform art, Vector3 fragment)
        {
            Vector3 center = new Vector3(fragment.x, 0f, fragment.z);
            Fit(groundModel, art, "SanctuaryPaving", center + new Vector3(0f, 0.012f, -1f), new Vector3(17f, 0.035f, 19f), 0f, floor);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 position = center + new Vector3(side * 3.35f, 2f, -10f);
                Fit(pillarModel, art, "EntrancePillar", position, new Vector3(0.8f, 4f, 0.95f), 0f, stone);
                Block(art, "PillarRune", position + new Vector3(0f, 0.15f, -0.5f), new Vector3(0.13f, 1f, 0.035f), energy);
                Fit(pillarModel, art, "CornerButtress", center + new Vector3(side * 8.45f, 1.6f, 8f), new Vector3(1f, 3.2f, 1f), 0f, stone);
            }
            Block(art, "EntranceLintel", center + new Vector3(0f, 4.15f, -10f), new Vector3(7.5f, 0.3f, 1f), stone);
            Block(art, "LintelInlay", center + new Vector3(0f, 4.15f, -10.515f), new Vector3(5.8f, 0.06f, 0.025f), gold);
            // Juntas de pavimento, sin colliders ni luces adicionales.
            for (int i = -7; i <= 7; i += 2)
                Block(art, "PavingJoint", center + new Vector3(i, 0.032f, -1f), new Vector3(0.025f, 0.008f, 18f), gold);
            for (int i = -9; i <= 7; i += 2)
                Block(art, "PavingJoint", center + new Vector3(0f, 0.032f, i), new Vector3(16f, 0.008f, 0.025f), gold);
        }

        private static void DressTrap(Transform art, BoxCollider box)
        {
            Bounds b = box.bounds;
            Vector3 center = new Vector3(b.center.x, b.min.y + 0.025f, b.center.z);
            Block(art, "HazardSocket", center, new Vector3(b.size.x, 0.04f, b.size.z), floor);
            foreach (float side in new[] { -1f, 1f })
            {
                Block(art, "HazardBorder", center + new Vector3(0f, 0.03f, side * b.extents.z), new Vector3(b.size.x, 0.045f, 0.045f), danger);
                Block(art, "HazardBorder", center + new Vector3(side * b.extents.x, 0.03f, 0f), new Vector3(0.045f, 0.045f, b.size.z), danger);
            }
            for (int x = 0; x < 4; x++) for (int z = 0; z < 2; z++)
            {
                Transform spike = Create("ObsidianSpike", art);
                spike.position = center + new Vector3((x / 3f - 0.5f) * b.size.x * 0.8f, 0.03f, (z - 0.5f) * b.size.z * 0.55f);
                spike.localScale = new Vector3(0.24f, 0.28f, 0.24f);
                Undo.AddComponent<MeshFilter>(spike.gameObject).sharedMesh = spikeMesh;
                Undo.AddComponent<MeshRenderer>(spike.gameObject).sharedMaterial = gold;
                GameObjectUtility.SetStaticEditorFlags(spike.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        private static void Fit(GameObject model, Transform parent, string name, Vector3 position, Vector3 size, float yaw, Material material)
        {
            Transform carrier = Create(name, parent);
            carrier.position = position; carrier.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(model, carrier);
            Undo.RegisterCreatedObjectUndo(item, UndoName);
            item.transform.localPosition = Vector3.zero;
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
            Bounds local = new Bounds(); bool first = true;
            foreach (Renderer renderer in renderers)
            {
                Bounds b = renderer.bounds;
                for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 p = carrier.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z)));
                    if (first) { local = new Bounds(p, Vector3.zero); first = false; } else local.Encapsulate(p);
                }
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
            }
            if (first) throw new InvalidOperationException("Modelo sin renderers: " + model.name);
            Vector3 factor = new Vector3(size.x / Mathf.Max(0.01f, local.size.x), size.y / Mathf.Max(0.01f, local.size.y), size.z / Mathf.Max(0.01f, local.size.z));
            item.transform.localScale = Vector3.Scale(item.transform.localScale, factor);
            item.transform.localPosition = -Vector3.Scale(local.center, factor);
            foreach (Collider collider in item.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(collider);
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(block, UndoName);
            block.name = name; block.transform.SetParent(parent, false); block.transform.position = position; block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            Undo.DestroyObjectImmediate(block.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.BatchingStatic);
        }
        private static Transform Pivot(Transform parent, string name, Vector3 localPosition)
        {
            Transform pivot = parent.Find(name);
            if (pivot != null) return pivot;
            pivot = Create(name, parent); pivot.localPosition = localPosition;
            return pivot;
        }
        private static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Single(item => item.name == name);
        private static void Parent(Transform child, Transform parent) { if (child.parent != parent) Undo.SetTransformParent(child, parent, UndoName); }
        private static TrailRenderer Trail(Transform hand, string name)
        {
            if (hand == null) throw new InvalidOperationException("Falta un hueso de mano.");
            Transform target = hand.Find(name);
            if (target == null) target = Create(name, hand);
            TrailRenderer trail = Ensure<TrailRenderer>(target.gameObject);
            Undo.RecordObject(trail, UndoName);
            trail.sharedMaterial = energy; trail.time = 0.11f; trail.startWidth = 0.075f; trail.endWidth = 0.008f;
            trail.minVertexDistance = 0.025f; trail.emitting = false; trail.shadowCastingMode = ShadowCastingMode.Off;
            return trail;
        }
        private static Material MaterialAsset(string name, Color color, Color emission, bool rock)
        {
            string path = "Assets/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created) material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            else Undo.RecordObject(material, UndoName);
            // Keep newly generated architecture readable in shadow, including unbaked scenes.
            if (rock) emission = color * 0.18f;
            material.SetColor("_BaseColor", color); material.SetColor("_EmissionColor", emission);
            material.SetFloat("_Smoothness", rock ? 0.15f : 0.4f); material.EnableKeyword("_EMISSION");
            if (rock)
            {
                // Kenney uses palette UVs; a dark photographic atlas obscures the silhouettes.
                // Retain stone relief with a flat warm albedo matching the surrounding low-poly art.
                material.SetTexture("_BaseMap", null);
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Rock012_1K-JPG_NormalGL.jpg"));
                material.SetFloat("_BumpScale", 0.4f); material.EnableKeyword("_NORMALMAP");
                material.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
            }
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            MaterialEditor.FixupEmissiveFlag(material);
            material.EnableKeyword("_EMISSION");
            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
                Undo.RegisterCreatedObjectUndo(material, UndoName);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }
        private static Mesh SpikeAsset()
        {
            const string path = "Assets/VFX/TempleSpike.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = new Mesh { name = "TempleSpike" };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f), Vector3.up };
            mesh.triangles = new[] { 0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 4, 0, 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path); Undo.RegisterCreatedObjectUndo(mesh, UndoName);
            return mesh;
        }
        private static GameObject Model(string name)
        {
            string path = AssetDatabase.FindAssets(name + " t:Model", new[] { "Assets/Models/Kenney_CastleKit" })
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(item => Path.GetFileNameWithoutExtension(item) == name);
            return path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        }
        private static Transform Create(string name, Transform parent)
        {
            GameObject target = new GameObject(name); Undo.RegisterCreatedObjectUndo(target, UndoName);
            target.transform.SetParent(parent, false); return target.transform;
        }
        private static T Ensure<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(target);
        }
        private static void Set(Object target, string name, Object value)
        { SerializedObject data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedProperties(); }
        private static void Float(Object target, string name, float value)
        { SerializedObject data = new SerializedObject(target); data.FindProperty(name).floatValue = value; data.ApplyModifiedProperties(); }
        private static void Integer(Object target, string name, int value)
        { SerializedObject data = new SerializedObject(target); data.FindProperty(name).intValue = value; data.ApplyModifiedProperties(); }
        private static void Boolean(Object target, string name, bool value)
        { SerializedObject data = new SerializedObject(target); data.FindProperty(name).boolValue = value; data.ApplyModifiedProperties(); }
    }
}

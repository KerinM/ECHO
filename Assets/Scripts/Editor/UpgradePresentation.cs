using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Mission;
using Echo.Portals;
using Echo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class UpgradePresentation
    {
        private const string ActionName = "Upgrade Presentation";
        private const string Folder = "Assets/VFX/Presentation";
        private static Scene Scene => SceneManager.GetActiveScene();

        [MenuItem("Tools/ECHO/Audit Presentation", false, 40)]
        public static void Audit()
        {
            foreach (PortalController portal in InScene<PortalController>())
                Debug.Log($"[ART AUDIT] Portal {portal.name}: root {portal.transform.position}, scale {portal.transform.lossyScale}, " +
                    string.Join("; ", portal.GetComponentsInChildren<Renderer>(true).Select(r => $"{r.name}: center {r.bounds.center} size {r.bounds.size}")));
            foreach (EnergyFragment fragment in InScene<EnergyFragment>())
                Debug.Log($"[ART AUDIT] {fragment.FragmentId} at {fragment.transform.position}, parent {fragment.transform.parent?.name}");
            var trees = InScene<Transform>().Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) &&
                Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).StartsWith("ENV_Tree_")).ToArray();
            Debug.Log($"[ART AUDIT] Trees {trees.Length}: " + string.Join("; ", trees.Take(5).Select(t => $"{t.name}, parent {t.parent?.name}, scale {t.lossyScale}")));
        }

        [MenuItem("Tools/ECHO/Upgrade Presentation", false, 41)]
        public static void Execute()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            { Debug.LogError("[ART] Abre SantuarioPrincipal fuera de Play Mode."); return; }
            if (InScene<PortalController>().Length != 2 || InScene<IntroPanelUI>().Length != 1)
            { Debug.LogError("[ART] Se necesitan dos portales y un IntroPanelUI."); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/VFX", "Presentation");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName(ActionName);
            Collider[] gameplayColliders = InScene<Collider>();
            try
            {
                Transform art = ReplaceRoot("PresentationArt");
                BuildSkyline(art, Vector3.zero, 13, false);
                BuildSkyline(art, new Vector3(200f, 0f, 0f), 39, true);
                foreach (string name in new[] { "Dressing_A", "Dressing_B" })
                {
                    GameObject legacy = Scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
                    if (legacy == null) continue;
                    foreach (Renderer renderer in legacy.GetComponentsInChildren<Renderer>(true))
                    { Undo.RecordObject(renderer, ActionName); renderer.enabled = false; }
                }
                foreach (PortalController portal in InScene<PortalController>()) BuildPortal(portal);
                BuildIntro(InScene<IntroPanelUI>().Single());
                int trees = UpgradeTrees(art);
                int rocks = UpgradeRocks(art);
                if (InScene<Collider>().Length != gameplayColliders.Length || gameplayColliders.Any(item => item == null))
                    throw new InvalidOperationException("La decoración modificó colliders de juego.");
                EditorSceneManager.MarkSceneDirty(Scene);
                Debug.Log($"[ART] Acantilados continuos, dos portales, panel inicial, {trees} árboles y {rocks} rocas actualizados. Colliders conservados. Escena SIN guardar.");
                Undo.CollapseUndoOperations(group);
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("[ART] Cambios de escena revertidos: " + error);
            }
        }

        private static T[] InScene<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include)
            .Where(item => item.gameObject.scene == Scene).ToArray();

        private static void BuildSkyline(Transform parent, Vector3 center, int seed, bool night)
        {
            Material rock = MaterialAsset(night ? "M_RidgeNight" : "M_RidgeDay",
                night ? new Color(0.24f, 0.23f, 0.32f) : new Color(0.38f, 0.4f, 0.37f), Color.black, true);
            Material summit = MaterialAsset(night ? "M_SummitNight" : "M_SummitDay",
                night ? new Color(0.35f, 0.32f, 0.44f) : new Color(0.53f, 0.55f, 0.5f), Color.black, true);
            Transform region = Create(night ? "Skyline_B" : "Skyline_A", parent);
            region.position = center;
            // Connected heightfield with a buried skirt. Geometry starts beyond existing boundary colliders.
            const int segments = 192, rings = 6;
            var vertices = new List<Vector3>(); var uv = new List<Vector2>();
            var lower = new List<int>(); var upper = new List<int>();
            float[] radii = { 41.9f, 43.4f, 47f, 52f, 61f, 72f };
            float[] heights = { -2f, 5f, 12f, 19f, 13f, -3f };
            for (int ring = 0; ring < rings; ring++) for (int i = 0; i <= segments; i++)
            {
                float a = (i % segments) * Mathf.PI * 2f / segments;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float square = 1f / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                float noise = Mathf.PerlinNoise(seed + dir.x * 2.6f, seed + dir.y * 2.6f);
                float detail = Mathf.PerlinNoise(seed + dir.x * 11f, seed + dir.y * 11f);
                float h = heights[ring] + (ring == 0 || ring == rings - 1 ? 0f : (noise - 0.35f) * 17f + detail * 2.3f);
                float radius = radii[ring] * square + (ring == 0 ? 0f : (detail - 0.5f) * 1.5f);
                Vector3 p = new Vector3(dir.x * radius, h, dir.y * radius);
                vertices.Add(p); uv.Add(new Vector2((i / (float)segments) * 52f, h * 0.15f));
            }
            for (int r = 0; r < rings - 1; r++) for (int i = 0; i < segments; i++)
            {
                int a = r * (segments + 1) + i, b = a + segments + 1;
                List<int> triangles = r >= 2 ? upper : lower;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
            Mesh mesh = new Mesh { name = "ConnectedRidge_" + seed };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.subMeshCount = 2;
            mesh.SetTriangles(lower, 0); mesh.SetTriangles(upper, 1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            MeshObject("MountainRange", region, SaveMesh(mesh.name, mesh), new[] { rock, summit }, true);
        }

        private static void BuildPortal(PortalController portal)
        {
            Transform old = portal.transform.Find("PortalPresentation");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            foreach (Renderer renderer in portal.GetComponentsInChildren<Renderer>(true))
            { Undo.RecordObject(renderer, ActionName); renderer.enabled = false; }
            foreach (ParticleSystem system in portal.GetComponentsInChildren<ParticleSystem>(true))
            {
                Undo.RecordObject(system, ActionName);
                var main = system.main; main.playOnAwake = false;
            }
            Transform root = Create("PortalPresentation", portal.transform);
            // Portal prefab uses a 2.2 m visual center, independent from its interaction trigger.
            root.localPosition = new Vector3(0f, 2.2f, 0f);
            Material stone = MaterialAsset("M_PortalObsidian", new Color(0.13f, 0.18f, 0.19f), new Color(0.018f, 0.025f, 0.027f), true);
            Material bronze = MaterialAsset("M_PortalMetal", new Color(0.55f, 0.39f, 0.2f), new Color(0.025f, 0.018f, 0.008f));
            Material cyan = MaterialAsset("M_PortalRunes", new Color(0.025f, 0.45f, 0.5f), new Color(0.04f, 1.5f, 1.8f));
            Material voidMaterial = MaterialAsset("M_PortalVoid", new Color(0.008f, 0.025f, 0.04f), new Color(0.015f, 0.16f, 0.22f));
            Mesh frame = RingMesh("PortalFrame", 2.05f, 2.48f, 0.48f, 80);
            Mesh metal = RingMesh("PortalMetal", 1.97f, 2.04f, 0.08f, 96);
            MeshObject("CarvedStoneFrame", root, SaveMesh(frame.name, frame), new[] { stone }, false);
            var rim = MeshObject("InnerMetalRim", root, SaveMesh(metal.name, metal), new[] { bronze }, false);
            rim.transform.localPosition = new Vector3(0f, 0f, -0.31f);
            // Dark surface behind the ribbons avoids a giant overexposed particle blob.
            Mesh disk = RingMesh("PortalSurface", 0f, 1.97f, 0.025f, 96);
            Renderer surface = MeshObject("EventHorizon", root, SaveMesh(disk.name, disk), new[] { voidMaterial }, false);
            surface.transform.localPosition = new Vector3(0f, 0f, -0.035f);
            Transform outer = Create("OuterRunes", root), inner = Create("InnerRunes", root);
            outer.localPosition = new Vector3(0f, 0f, -0.29f); inner.localPosition = new Vector3(0f, 0f, -0.1f);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                Transform mark = Box("EngravedRune", outer, new Vector3(Mathf.Cos(angle) * 2.25f, Mathf.Sin(angle) * 2.25f, 0f),
                    new Vector3(0.055f, i % 3 == 0 ? 0.23f : 0.12f, 0.035f), cyan);
                mark.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);
            }
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Transform mark = Box("RingKeystone", root, new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 2.42f,
                    Mathf.Sin(angle * Mathf.Deg2Rad) * 2.42f, -0.28f), new Vector3(0.16f, 0.32f, 0.1f), bronze);
                mark.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            }
            Transform vortex = Create("Vortex", root); vortex.localPosition = new Vector3(0f, 0f, -0.1f);
            for (int i = 0; i < 3; i++)
            {
                LineRenderer line = Line("Spiral", vortex, cyan, 0.018f, 90);
                for (int p = 0; p < 90; p++)
                {
                    float t = p / 89f, angle = i * Mathf.PI * 2f / 3f + t * Mathf.PI * 3f;
                    float radius = 0.1f + t * 1.75f;
                    line.SetPosition(p, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
                }
            }
            LineRenderer innerRing = Line("BrokenOrbit", inner, cyan, 0.025f, 100);
            for (int i = 0; i < 100; i++)
            {
                float angle = i / 99f * Mathf.PI * 1.7f;
                innerRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * 1.82f, Mathf.Sin(angle) * 1.82f, 0f));
            }
            Box("Foundation", root, new Vector3(0f, -2.25f, 0f), new Vector3(5.6f, 0.25f, 1.8f), stone);
            PortalVisualMotion motion = Undo.AddComponent<PortalVisualMotion>(root.gameObject);
            Set(motion, "outerRunes", outer); Set(motion, "innerRunes", inner); Set(motion, "vortex", vortex); Set(motion, "surface", surface);
        }

        private static void BuildIntro(IntroPanelUI intro)
        {
            var serialized = new SerializedObject(intro);
            CanvasGroup panel = serialized.FindProperty("panel").objectReferenceValue as CanvasGroup;
            if (panel == null) throw new InvalidOperationException("Falta CanvasGroup del panel inicial.");
            RectTransform rect = (RectTransform)panel.transform;
            Undo.RecordObject(rect, ActionName);
            rect.localRotation = Quaternion.identity; rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(850f, 530f);
            Image background = panel.GetComponent<Image>();
            if (background != null) { Undo.RecordObject(background, ActionName); background.color = new Color(0.018f, 0.035f, 0.045f, 0.96f); }
            Transform prior = panel.transform.Find("RefinedIntro"); if (prior != null) Undo.DestroyObjectImmediate(prior.gameObject);
            foreach (Graphic graphic in panel.GetComponentsInChildren<Graphic>(true))
                if (graphic.gameObject != panel.gameObject) { Undo.RecordObject(graphic, ActionName); graphic.enabled = false; }
            Transform content = CreateUI("RefinedIntro", panel.transform);
            RectTransform contentRect = (RectTransform)content; contentRect.anchorMin = Vector2.zero; contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
            Color ivory = new Color(0.9f, 0.92f, 0.88f), muted = new Color(0.57f, 0.67f, 0.68f), accent = new Color(0.48f, 0.85f, 0.81f);
            Label(content, "Eyebrow", "UNA AVENTURA ENTRE DOS MUNDOS", 20, accent, 44, -34, 730, 28);
            Label(content, "Title", "E C H O", 74, ivory, 40, -70, 730, 95);
            Label(content, "Subtitle", "EL SANTUARIO DEL TIEMPO", 24, ivory, 45, -169, 730, 35);
            ImageRule(content, "Rule", new Vector2(46, -219), new Vector2(758, 2), new Color(0.5f, 0.41f, 0.24f));
            Label(content, "Objective", "Recupera tres fragmentos. Cruza el umbral.\nDevuelve la luz al santuario.", 25, ivory, 46, -241, 750, 72);
            Label(content, "ControlsLeft", "W A S D    Moverse\nSHIFT        Correr\nESPACIO   Saltar", 20, muted, 46, -337, 350, 90);
            Label(content, "ControlsRight", "RATÓN    Cámara\nCLIC        Atacar\nE              Interactuar", 20, muted, 441, -337, 350, 90);
            Label(content, "Hint", "H  Mostrar / ocultar ayuda      ·      ESC  Liberar cursor", 17, accent, 46, -437, 750, 30);
            TMP_Text credits = Label(content, "Credits", "Kenney · Mixamo · ambientCG | Audio CC0: Kenney, Kilua Boy, TinyWorlds y Ted Kerr", 12, muted, 46, -490, 758, 26);
            serialized.FindProperty("creditsText").objectReferenceValue = credits;
            serialized.FindProperty("visibleSeconds").floatValue = 10f;
            serialized.FindProperty("fadeSeconds").floatValue = 0.45f;
            serialized.ApplyModifiedProperties();
        }

        private static int UpgradeTrees(Transform art)
        {
            // Preserve all old trunks/colliders and positions, replace only visible model instances.
            Mesh[] variants = Enumerable.Range(0, 4).Select(seed => SaveMesh("OrganicTree_" + seed, PresentationTreeMesh.Build(seed))).ToArray();
            Material bark = MaterialAsset("M_OrganicBark", new Color(0.22f, 0.15f, 0.085f), Color.black, true);
            Material foliage = MaterialAsset("M_OrganicLeaves", new Color(0.15f, 0.3f, 0.12f), new Color(0.008f, 0.015f, 0.005f), true);
            Material nightFoliage = MaterialAsset("M_OrganicLeavesNight", new Color(0.12f, 0.21f, 0.24f), new Color(0.007f, 0.012f, 0.016f), true);
            Transform grove = Create("RefinedTrees", art);
            Transform[] original = InScene<Transform>().Where(t => t.gameObject.activeInHierarchy && !t.IsChildOf(art) &&
                PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) &&
                Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).StartsWith("ENV_Tree_")).ToArray();
            int count = 0;
            foreach (Transform source in original)
            {
                Renderer[] renderers = source.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;
                Bounds bounds = renderers[0].bounds; foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                bool night = bounds.center.x > 100f;
                Mesh mesh = variants[count % variants.Length];
                Renderer replacement = MeshObject("OrganicTree", grove, mesh, new[] { bark, night ? nightFoliage : foliage }, true);
                replacement.transform.localScale = Vector3.one * Mathf.Clamp(bounds.size.y / mesh.bounds.size.y, 0.3f, 12f);
                replacement.transform.rotation = Quaternion.Euler(0f, source.eulerAngles.y, 0f);
                replacement.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                foreach (Renderer renderer in renderers) { Undo.RecordObject(renderer, ActionName); renderer.enabled = false; }
                count++;
            }
            return count;
        }

        private static int UpgradeRocks(Transform art)
        {
            Transform group = Create("WeatheredRocks", art);
            Material material = MaterialAsset("M_WeatheredRock", new Color(0.38f, 0.4f, 0.38f), new Color(0.012f, 0.013f, 0.012f), true);
            Mesh[] meshes = new Mesh[4];
            for (int seed = 0; seed < meshes.Length; seed++)
            {
                const int columns = 20, rows = 14;
                var vertices = new List<Vector3>(); var triangles = new List<int>(); var uv = new List<Vector2>();
                for (int row = 0; row <= rows; row++) for (int col = 0; col <= columns; col++)
                {
                    float a = col * Mathf.PI * 2f / columns, b = row * Mathf.PI / rows;
                    Vector3 dir = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                    float noise = Mathf.PerlinNoise(dir.x * 3f + seed * 7f, dir.z * 3f + dir.y * 2f + 12f);
                    vertices.Add(dir * (0.82f + noise * 0.32f)); uv.Add(new Vector2(col / (float)columns * 2f, row / (float)rows * 2f));
                    if (row == rows || col == columns) continue;
                    int p = row * (columns + 1) + col, n = p + columns + 1;
                    triangles.AddRange(new[] { p, p + 1, n, p + 1, n + 1, n });
                }
                Mesh mesh = new Mesh { name = "WeatheredRock_" + seed }; mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes[seed] = SaveMesh(mesh.name, mesh);
            }
            Transform[] originals = InScene<Transform>().Where(t => t.gameObject.activeInHierarchy && !t.IsChildOf(art) && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) &&
                Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).StartsWith("ENV_Rock_")).ToArray();
            int count = 0;
            foreach (Transform source in originals)
            {
                Renderer[] previous = source.GetComponentsInChildren<Renderer>(true); if (previous.Length == 0) continue;
                Bounds bounds = previous[0].bounds; foreach (Renderer renderer in previous) bounds.Encapsulate(renderer.bounds);
                Mesh mesh = meshes[count % meshes.Length]; Renderer replacement = MeshObject("WeatheredRock", group, mesh, new[] { material }, true);
                replacement.transform.localScale = new Vector3(bounds.size.x / mesh.bounds.size.x, bounds.size.y / mesh.bounds.size.y, bounds.size.z / mesh.bounds.size.z);
                replacement.transform.position = bounds.center - Vector3.Scale(mesh.bounds.center, replacement.transform.localScale);
                foreach (Renderer renderer in previous) { Undo.RecordObject(renderer, ActionName); renderer.enabled = false; }
                count++;
            }
            return count;
        }

        private static GameObject Model(string name)
        {
            string path = AssetDatabase.FindAssets(name + " t:Model", new[] { "Assets/Models/Kenney_NatureKit" })
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name);
            return path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        private static Mesh RingMesh(string name, float inner, float outer, float depth, int segments)
        {
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float t = i * Mathf.PI * 2f / segments;
                foreach (Vector2 rz in new[] { new Vector2(inner, -depth / 2), new Vector2(outer, -depth / 2), new Vector2(inner, depth / 2), new Vector2(outer, depth / 2) })
                { vertices.Add(new Vector3(Mathf.Cos(t) * rz.x, Mathf.Sin(t) * rz.x, rz.y)); uv.Add(new Vector2(i / (float)segments * 8f, rz.x)); }
                if (i == segments) continue;
                int a = i * 4;
                triangles.AddRange(new[] { a, a+4, a+1, a+1, a+4, a+5, a+2, a+3, a+6, a+3, a+7, a+6,
                    a+1, a+5, a+3, a+3, a+5, a+7, a, a+2, a+4, a+2, a+6, a+4 });
            }
            Mesh mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = Folder + "/" + name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { Undo.RecordObject(existing, ActionName); EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(existing); }
            else { existing = mesh; AssetDatabase.CreateAsset(existing, path); }
            AssetDatabase.SaveAssetIfDirty(existing); return existing;
        }
        private static Material MaterialAsset(string name, Color color, Color emission, bool stone = false)
        {
            string path = "Assets/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(material, path); }
            else Undo.RecordObject(material, ActionName);
            material.SetColor("_BaseColor", color); material.SetColor("_EmissionColor", emission);
            material.SetFloat("_Smoothness", stone ? 0.2f : 0.55f);
            if (stone)
            {
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Rock012_1K-JPG_NormalGL.jpg"));
                material.SetFloat("_BumpScale", 0.55f); material.EnableKeyword("_NORMALMAP");
            }
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            MaterialEditor.FixupEmissiveFlag(material);
            if (emission.maxColorComponent > 0f) material.EnableKeyword("_EMISSION"); else material.DisableKeyword("_EMISSION");
            material.enableInstancing = true; EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material); return material;
        }
        private static Renderer MeshObject(string name, Transform parent, Mesh mesh, Material[] materials, bool batching)
        {
            Transform target = Create(name, parent); Undo.AddComponent<MeshFilter>(target.gameObject).sharedMesh = mesh;
            MeshRenderer renderer = Undo.AddComponent<MeshRenderer>(target.gameObject); renderer.sharedMaterials = materials;
            if (batching) GameObjectUtility.SetStaticEditorFlags(target.gameObject, StaticEditorFlags.BatchingStatic);
            return renderer;
        }
        private static Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube); Undo.RegisterCreatedObjectUndo(target, ActionName);
            target.name = name; target.transform.SetParent(parent, false); target.transform.localPosition = position; target.transform.localScale = size;
            target.GetComponent<Renderer>().sharedMaterial = material; Undo.DestroyObjectImmediate(target.GetComponent<Collider>()); return target.transform;
        }
        private static LineRenderer Line(string name, Transform parent, Material material, float width, int points)
        {
            Transform target = Create(name, parent); var line = Undo.AddComponent<LineRenderer>(target.gameObject);
            line.sharedMaterial = material; line.useWorldSpace = false; line.widthMultiplier = width; line.positionCount = points;
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; return line;
        }
        private static Transform ReplaceRoot(string name)
        {
            GameObject old = Scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            if (old != null) Undo.DestroyObjectImmediate(old); return Create(name, null);
        }
        private static Transform Create(string name, Transform parent)
        {
            GameObject target = new GameObject(name); Undo.RegisterCreatedObjectUndo(target, ActionName); target.transform.SetParent(parent, false); return target.transform;
        }
        private static Transform CreateUI(string name, Transform parent)
        {
            GameObject target = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(target, ActionName); target.transform.SetParent(parent, false); return target.transform;
        }
        private static TMP_Text Label(Transform parent, string name, string text, float size, Color color, float x, float y, float w, float h)
        {
            Transform target = CreateUI(name, parent); TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(target.gameObject);
            RectTransform rect = label.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h);
            label.text = text; label.fontSize = size; label.color = color; label.alignment = TextAlignmentOptions.TopLeft; label.raycastTarget = false;
            return label;
        }
        private static void ImageRule(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            Transform target = CreateUI(name, parent); var rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size;
            Image image = Undo.AddComponent<Image>(target.gameObject); image.color = color; image.raycastTarget = false;
        }
        private static void Set(Object target, string name, Object value)
        { var data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedProperties(); }
    }
}

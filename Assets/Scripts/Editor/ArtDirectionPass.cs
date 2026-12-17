using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Mission;
using Echo.Player;
using Echo.Portals;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class ArtDirectionPass
    {
        private const string ActionName = "Art Direction Pass";
        private const string Folder = SanctuarySurfaceMaps.Folder;
        private static Scene Scene => SceneManager.GetActiveScene();
        private static Material stone, moss, bronze, leaf, grass, rune;
        private static readonly Vector2[] PathA = { new Vector2(-2,-29), new Vector2(-9,-24), new Vector2(-18,-13), new Vector2(-19,5),
            new Vector2(-12,-1), new Vector2(6,2), new Vector2(21,10), new Vector2(27,18), new Vector2(15,27), new Vector2(0,30) };
        private static readonly Vector2[] PathB = { new Vector2(173,-27), new Vector2(185,-26), new Vector2(205,-15), new Vector2(220,1),
            new Vector2(220,7), new Vector2(207,6), new Vector2(190,8), new Vector2(190,16), new Vector2(190,27) };

        [MenuItem("Tools/ECHO/Preview Art Direction (Play Mode)", false, 45)]
        public static void Preview()
        {
            if(!EditorApplication.isPlaying)return;
            All<PlayerController>().Single().Teleport(new Vector3(-17,0.1f,-5),Quaternion.Euler(0,-8,0));
            var camera=All<Echo.CameraSystem.ThirdPersonCamera>().Single(); camera.SnapTo(-8,12);camera.SetInputEnabled(false);
            All<TimeOfDayController>().Single().SetTimeOfDay(0.38f);
            Debug.Log("[DIRECTION PREVIEW] Entrada del laberinto desde el camino. Partida de prueba; sin guardar cambios.");
        }
        [MenuItem("Tools/ECHO/Audit Art Direction", false, 46)]
        public static void Audit()
        {
            foreach(Renderer r in All<Renderer>().Where(r=>r.bounds.size.x>=79 && r.bounds.size.z>=79))
                Debug.Log($"[DIRECTION AUDIT] {r.name}: min {r.bounds.min}, max {r.bounds.max}, material {r.sharedMaterial?.name}");
            foreach(PortalController p in All<PortalController>())Debug.Log($"[DIRECTION AUDIT] {p.name}: {p.transform.position}");
            foreach(EnergyFragment f in All<EnergyFragment>())Debug.Log($"[DIRECTION AUDIT] {f.FragmentId}: {f.transform.position}");
        }

        [MenuItem("Tools/ECHO/Finalize Surface Detail", false, 47)]
        public static void FinalizeSurfaceDetail()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            int count=0;
            foreach(string guid in AssetDatabase.FindAssets("t:Mesh",new[]{Folder,"Assets/VFX/Presentation"}))
            {
                Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                if(mesh==null || mesh.uv.Length!=mesh.vertexCount)continue;
                Undo.RecordObject(mesh,ActionName);mesh.RecalculateTangents();EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);count++;
            }
            Debug.Log($"[DIRECTION] Tangentes para detalle normal calculadas en {count} mallas. Escena sin guardar automáticamente.");
        }

        [MenuItem("Tools/ECHO/Art Direction Pass", false, 44)]
        public static void Execute()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Scene.path != "Assets/Scenes/SantuarioPrincipal.unity")
            { Debug.LogError("[DIRECTION] Abre SantuarioPrincipal fuera de Play Mode."); return; }
            if (All<PlayerController>().Length != 1 || All<EnergyFragment>().Length != 3 || All<PortalController>().Length != 2)
            { Debug.LogError("[DIRECTION] Se necesita un Player, tres fragmentos y dos portales."); return; }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName(ActionName);
            try
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/VFX", "ArtDirection");
                Transform previous = Root("ArtDirection"); if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
                Relayout();
                ClearRoutes();
                // Rebuild only the generated presentation after moving its gameplay anchors.
                PolishGameplay.Execute();
                UpgradePresentation.Execute();
                Transform art = Create("ArtDirection", null);
                Texture2D limestone = SanctuarySurfaceMaps.Stone();
                stone = Material("M_AgedSanctuary", new Color(0.9f,0.86f,0.75f), limestone, Color.black);
                moss = Material("M_MossySanctuary", new Color(0.46f,0.55f,0.3f), limestone, Color.black);
                bronze = Material("M_AgedBronze", new Color(0.38f,0.25f,0.1f), null, new Color(0.015f,0.01f,0.003f));
                leaf = Material("M_Undergrowth", new Color(0.11f,0.23f,0.075f), null, Color.black);
                grass = Material("M_DryGrasses", new Color(0.28f,0.32f,0.13f), null, Color.black);
                rune = Material("M_SanctuaryInlay", new Color(0.1f,0.5f,0.5f), null, new Color(0.03f,0.8f,0.8f));
                Ground(art, Vector2.zero, PathA, false);
                Ground(art, new Vector2(200,0), PathB, true);
                DressTrials(art);
                Approach(art, new Vector3(-19,0,5), false);
                Approach(art, new Vector3(220,0,7), true);
                Undergrowth(art, PathA, Vector2.zero, 312);
                Undergrowth(art, PathB, new Vector2(200,0), 613);
                PortalGardens(art);
                ConfigureLighting(art);
                EditorSceneManager.MarkSceneDirty(Scene); Undo.CollapseUndoOperations(group);
                Debug.Log("[DIRECTION] Distribución misteriosa A/B, senderos, mampostería, entradas, vegetación e iluminación aplicados. Un Player y dos portales conservados. Escena SIN guardar.");
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("[DIRECTION] Escena revertida: " + error);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include).Where(t => t.gameObject.scene == Scene).ToArray();
        private static Transform Root(string name) => Scene.GetRootGameObjects().FirstOrDefault(g => g.name == name)?.transform;
        private static void Relayout()
        {
            Transform challenges = Root("ChallengeExpansion"); if (challenges == null) throw new InvalidOperationException("Falta ChallengeExpansion.");
            EnergyFragment[] fragments = All<EnergyFragment>().OrderBy(f => f.FragmentId).ToArray();
            MoveTrial(fragments[0], challenges.Find("Trial_A"), new Vector3(-19, fragments[0].transform.position.y, 15), null);
            GuardianEnemy guard = All<GuardianEnemy>().Single(g => g.name == "Guardian_Fragment2");
            MoveTrial(fragments[1], challenges.Find("Trial_B"), new Vector3(220,fragments[1].transform.position.y,17), guard.transform);
            PortalController a = All<PortalController>().Single(p => p.transform.position.x < 100);
            PortalController b = All<PortalController>().Single(p => p.transform.position.x > 100);
            Move(a.transform, new Vector3(27,0,24)); Move(b.transform,new Vector3(173,0,-21));
            Move((Transform)new SerializedObject(a).FindProperty("destination").objectReferenceValue, new Vector3(173,0.1f,-27));
            Move((Transform)new SerializedObject(b).FindProperty("destination").objectReferenceValue, new Vector3(27,0.1f,18));
            PlayerController player = All<PlayerController>().Single(); Move(player.transform,new Vector3(-2,0.1f,-29));
            Undo.RecordObject(player.transform,ActionName); player.transform.rotation = Quaternion.Euler(0,-24,0);
            foreach (Transform t in All<Transform>())
            {
                if (t.name == "PlayerSpawn" || t.name == "Recovery_A") Move(t,new Vector3(-2,0.1f,-29));
                if (t.name == "Recovery_B") Move(t,new Vector3(173,0.1f,-27));
                if (t.name == "Marker_Fragment1") Move(t,fragments[0].transform.position);
                if (t.name == "Marker_Fragment2") Move(t,fragments[1].transform.position);
                if (t.name == "Path_A" || t.name == "Path_B") { Undo.RecordObject(t.gameObject,ActionName); t.gameObject.SetActive(false); }
            }
            Physics.SyncTransforms();
        }
        private static void MoveTrial(EnergyFragment fragment, Transform trial, Vector3 target, Transform guardian)
        {
            if (trial == null) throw new InvalidOperationException("Falta recorrido " + fragment.FragmentId);
            Vector3 offset = target - fragment.transform.position; offset.y = 0f;
            Move(trial,trial.position + offset); Move(fragment.transform, target);
            if (guardian != null) Move(guardian,guardian.position + offset);
        }
        private static void Move(Transform target, Vector3 position)
        { if (target == null) throw new InvalidOperationException("Falta un ancla de distribución."); Undo.RecordObject(target,ActionName); target.position = position; }
        private static void ClearRoutes()
        {
            Vector3[] points = All<EnergyFragment>().Select(f=>f.transform.position).Concat(All<PortalController>().Select(p=>p.transform.position))
                .Concat(new[] {new Vector3(-2,0,-29),new Vector3(173,0,-27),new Vector3(27,0,18),new Vector3(0,0,30)}).ToArray();
            foreach (Transform t in All<Transform>().Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToArray())
            {
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                if (!System.IO.Path.GetFileNameWithoutExtension(path).StartsWith("ENV_")) continue;
                Vector2 p = new Vector2(t.position.x,t.position.z);
                bool blocked = points.Any(point=> Vector2.Distance(p,new Vector2(point.x,point.z)) < 3f) ||
                    SanctuarySurfaceMaps.PathDistance(p,t.position.x < 100 ? PathA : PathB) < 2f;
                if (blocked) { Undo.RecordObject(t.gameObject,ActionName); t.gameObject.SetActive(false); }
            }
        }

        private static void Ground(Transform parent, Vector2 center, Vector2[] path, bool night)
        {
            EditorUtility.DisplayProgressBar(ActionName,"Componiendo suelo y senderos " + (night?"B":"A"),night?0.55f:0.2f);
            Texture2D texture = SanctuarySurfaceMaps.Ground(night?"T_GroundComposition_B":"T_GroundComposition_A",path,center,night);
            Material material = Material(night?"M_GroundComposition_B":"M_GroundComposition_A",Color.white,texture,Color.black);
            material.SetTextureScale("_BaseMap",Vector2.one); material.SetTextureScale("_BumpMap",new Vector2(32,32));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Grass005_1K-JPG_NormalGL.jpg"));
            material.SetFloat("_BumpScale",0.35f); EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            material.SetTexture("_DetailNormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Grass005_1K-JPG_NormalGL.jpg"));
            material.SetTexture("_DetailAlbedoMap",Texture2D.grayTexture);material.SetTextureScale("_DetailAlbedoMap",new Vector2(32,32));
            material.SetFloat("_DetailNormalMapScale",0.45f);material.EnableKeyword("_DETAIL_MULX2");EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            Mesh mesh = new Mesh {name = night?"GroundSurface_B":"GroundSurface_A"};
            mesh.vertices = new[] {new Vector3(center.x-40,0.012f,center.y-40),new Vector3(center.x-40,0.012f,center.y+40),new Vector3(center.x+40,0.012f,center.y+40),new Vector3(center.x+40,0.012f,center.y-40)};
            mesh.uv = new[] {Vector2.zero,Vector2.up,Vector2.one,Vector2.right}; mesh.triangles = new[] {0,1,2,0,2,3}; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Render(mesh.name,parent,SaveMesh(mesh),new[]{material});
        }
        private static void DressTrials(Transform parent)
        {
            Transform challenges = Root("ChallengeExpansion");
            Transform refined = challenges.Find("RefinedArt");
            foreach (Transform t in refined.GetComponentsInChildren<Transform>(true))
            {
                if (!(t.name == "WallSegment" || t.name == "Coping" || t.name == "EntrancePillar" || t.name == "PillarRune" || t.name == "EntranceLintel" || t.name == "LintelInlay" || t.name == "CornerButtress" || t.name == "SanctuaryPaving" || t.name == "PavingJoint")) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) {Undo.RecordObject(r,ActionName); r.enabled=false;}
            }
            var random = new System.Random(731); var masonry = new SanctuaryMasonry();
            foreach (string name in new[] {"Trial_A","Trial_B","StairApproach"})
            foreach (BoxCollider box in challenges.Find(name).GetComponentsInChildren<BoxCollider>(true).Where(c=>!c.isTrigger))
            {
                Bounds b = box.bounds; bool horizontal = b.size.x >= b.size.z;
                float length = horizontal?b.size.x:b.size.z, depth=horizontal?b.size.z:b.size.x;
                int rows = Mathf.Max(1,Mathf.RoundToInt(b.size.y/0.46f));
                for(int row=0;row<rows;row++)
                {
                    int columns = Mathf.Max(1,Mathf.CeilToInt(length/1.55f));
                    float unit = length/columns;
                    for(int col=0;col<columns;col++)
                    {
                        float offset = -length/2f + (col+0.5f)*unit;
                        Vector3 position=b.center + (horizontal?Vector3.right:Vector3.forward)*offset;
                        position.y=b.min.y+(row+0.5f)*b.size.y/rows;
                        Vector3 size = new Vector3(unit-0.035f,b.size.y/rows-0.025f,depth);
                        position.y += (float)random.NextDouble()*0.025f;
                        masonry.Block(position,size,Quaternion.Euler(0,horizontal?0:90,0),row<2 && random.NextDouble()<0.45?1:0);
                    }
                }
            }
            Render("WeatheredTrialWalls",parent,SaveMesh(masonry.Mesh("WeatheredTrialWalls")),new[]{stone,moss,bronze});
        }
        private static void Approach(Transform parent,Vector3 entrance,bool night)
        {
            var masonry=new SanctuaryMasonry();
            foreach(float side in new[]{-1f,1f})
            {
                for(int level=0;level<8;level++)
                    masonry.Block(entrance+new Vector3(side*3.45f,0.32f+level*0.55f,0),new Vector3(level%3==0?1.3f:1.05f,0.52f,1.25f),Quaternion.identity,level<2?1:0);
                masonry.Block(entrance+new Vector3(side*3.45f,4.65f,0),new Vector3(1.45f,0.38f,1.5f),Quaternion.identity,0);
                // Broken columns frame the approach from outside the playable doorway.
                for(int i=0;i<3;i++) masonry.Block(entrance+new Vector3(side*5.6f,0.3f+i*0.55f,-7f),new Vector3(1.1f,0.5f,1.1f),Quaternion.Euler(0,i*4,0),i==0?1:0);
                Transform solid=Create("EntranceColumnCollider",parent); solid.position=entrance+new Vector3(side*3.45f,2.15f,0);
                var box=Undo.AddComponent<BoxCollider>(solid.gameObject); box.size=new Vector3(1.05f,4.3f,1.25f);
            }
            masonry.Arch(entrance+Vector3.up*4.7f,2.9f,3.65f,1.05f,15);
            // Three narrow crest stones read as an ancient crest, not a floating rectangular lintel.
            for(int i=-1;i<=1;i++) masonry.Block(entrance+new Vector3(i*0.33f,8.1f+ (i==0?0.3f:0),0),new Vector3(0.25f,0.8f,0.7f),Quaternion.identity,2);
            Render(night?"CrescentGate_B":"DawnGate_A",parent,SaveMesh(masonry.Mesh(night?"CrescentGate_B":"DawnGate_A")),new[]{stone,moss,bronze});
            var inlay=new SanctuaryMasonry();
            foreach(float side in new[]{-1f,1f}) for(int i=0;i<4;i++)
                inlay.Block(entrance+new Vector3(side*3.45f,1.25f+i*0.58f,-0.64f),new Vector3(0.06f,0.19f,0.025f),Quaternion.identity,0);
            Render(night?"GateInlay_B":"GateInlay_A",parent,SaveMesh(inlay.Mesh(night?"GateInlay_B":"GateInlay_A")),new[]{rune,rune,rune});
            var paving=new SanctuaryMasonry(); var random=new System.Random(night?95:53);
            for(int z=-8;z<=-1;z++) for(int x=-1;x<=1;x++)
            {
                if(random.NextDouble()<0.15)continue;
                paving.Block(entrance+new Vector3(x*1.05f+(float)random.NextDouble()*0.15f,0.018f,z*1.05f),new Vector3(0.95f,0.05f,0.87f),Quaternion.Euler(0,(float)random.NextDouble()*8f,0),random.NextDouble()<0.3?1:0);
            }
            Render(night?"Paving_B":"Paving_A",parent,SaveMesh(paving.Mesh(night?"Paving_B":"Paving_A")),new[]{stone,moss,bronze});
        }
        private static void Undergrowth(Transform parent,Vector2[] path,Vector2 center,int seed)
        {
            var random=new System.Random(seed); var foliage=new SanctuaryMasonry();
            Vector2[] protectedPoints = All<EnergyFragment>().Select(f=>new Vector2(f.transform.position.x,f.transform.position.z)).ToArray();
            for(int i=0;i<850;i++)
            {
                Vector2 point=center+new Vector2((float)random.NextDouble()*70f-35f,(float)random.NextDouble()*70f-35f);
                float distance=SanctuarySurfaceMaps.PathDistance(point,path);
                if(distance<2.5f || distance>8f)continue;
                if(protectedPoints.Any(p=>Vector2.Distance(point,p)<3f))continue;
                Vector3 position=new Vector3(point.x,0.025f,point.y);
                for(int blade=0;blade<9;blade++)
                    foliage.Leaf(position,blade*2.4f+(float)random.NextDouble(),0.28f+(float)random.NextDouble()*0.48f,0.045f+(float)random.NextDouble()*0.045f,blade%3==0?1:0);
            }
            Render("PathsideFoliage_"+seed,parent,SaveMesh(foliage.Mesh("PathsideFoliage_"+seed)),new[]{leaf,grass,leaf});
        }
        private static void PortalGardens(Transform parent)
        {
            foreach(PortalController portal in All<PortalController>())
            {
                bool night=portal.transform.position.x>100; Vector3 center=portal.transform.position;
                var stones=new SanctuaryMasonry();
                for(int i=0;i<11;i++)
                {
                    float angle=(i*25f+30f)*Mathf.Deg2Rad;
                    Vector3 p=center+new Vector3(Mathf.Cos(angle)*4.8f,0.2f,Mathf.Sin(angle)*4.8f);
                    stones.Block(p,new Vector3(1.15f,0.4f,1.05f),Quaternion.Euler(0,i*25f,0),i%3==0?1:0);
                    if(i%3==0)for(int level=1;level<4;level++)stones.Block(p+Vector3.up*level*0.5f,new Vector3(0.65f,0.46f,0.65f),Quaternion.Euler(0,i*25f,0),0);
                }
                Render(night?"PortalCourtyard_B":"PortalCourtyard_A",parent,SaveMesh(stones.Mesh(night?"PortalCourtyard_B":"PortalCourtyard_A")),new[]{stone,moss,bronze});
            }
        }
        private static void ConfigureLighting(Transform art)
        {
            SanctuaryAmbientFill ambient=Undo.AddComponent<SanctuaryAmbientFill>(art.gameObject);
            Transform fillRoot=Create("DiffuseSkyFill",art);
            Light fill=Undo.AddComponent<Light>(fillRoot.gameObject);fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            fill.intensity=0.4f;fill.color=new Color(0.55f,0.64f,0.78f);
            var ambientData=new SerializedObject(ambient);ambientData.FindProperty("fillLight").objectReferenceValue=fill;ambientData.ApplyModifiedProperties();
            TimeOfDayController time=All<TimeOfDayController>().Single(); var data=new SerializedObject(time);
            data.FindProperty("timeOfDay").floatValue=0.34f; data.FindProperty("sunAzimuth").floatValue=125f; data.ApplyModifiedProperties();
            Light sun=RenderSettings.sun;
            if(sun!=null){Undo.RecordObject(sun,ActionName); sun.shadows=LightShadows.Soft;}
            Volume global=All<Volume>().FirstOrDefault(v=>v.isGlobal);
            if(global!=null && global.sharedProfile!=null)
            {
                VolumeProfile profile=global.sharedProfile;
                if(profile.TryGet(out Bloom bloom)){Undo.RecordObject(bloom,ActionName);bloom.intensity.Override(0.28f);bloom.threshold.Override(1.2f);EditorUtility.SetDirty(bloom);}
                if(profile.TryGet(out ColorAdjustments colors)){Undo.RecordObject(colors,ActionName);colors.contrast.Override(9);colors.saturation.Override(-7);EditorUtility.SetDirty(colors);}
                Vignette vignette;
                if(!profile.TryGet(out vignette)){vignette=profile.Add<Vignette>();AssetDatabase.AddObjectToAsset(vignette,profile);}
                Undo.RecordObject(vignette,ActionName);vignette.intensity.Override(0.16f);vignette.smoothness.Override(0.55f);EditorUtility.SetDirty(vignette);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);
            }
            foreach(UniversalAdditionalCameraData camera in All<UniversalAdditionalCameraData>())
            {Undo.RecordObject(camera,ActionName);camera.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;camera.antialiasingQuality=AntialiasingQuality.High;}
        }
        private static Material Material(string name,Color color,Texture2D texture,Color emission)
        {
            string path="Assets/Materials/"+name+".mat";Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}else Undo.RecordObject(material,ActionName);
            material.SetColor("_BaseColor",color);material.SetTexture("_BaseMap",texture);material.SetFloat("_Smoothness",0.18f);
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Rock012_1K-JPG_NormalGL.jpg"));material.SetFloat("_BumpScale",0.4f);material.EnableKeyword("_NORMALMAP");
            material.SetColor("_EmissionColor",emission);material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;MaterialEditor.FixupEmissiveFlag(material);
            if(emission.maxColorComponent>0)material.EnableKeyword("_EMISSION");else material.DisableKeyword("_EMISSION");
            material.enableInstancing=true;EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);return material;
        }
        private static Transform Create(string name,Transform parent)
        {GameObject go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,ActionName);go.transform.SetParent(parent,false);return go.transform;}
        private static Mesh SaveMesh(Mesh mesh)
        {
            mesh.RecalculateTangents();
            string path=Folder+"/"+mesh.name+".asset";Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old==null){AssetDatabase.CreateAsset(mesh,path);old=mesh;}else{Undo.RecordObject(old,ActionName);EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);}
            AssetDatabase.SaveAssetIfDirty(old);return old;
        }
        private static void Render(string name,Transform parent,Mesh mesh,Material[] materials)
        {
            Transform t=Create(name,parent);Undo.AddComponent<MeshFilter>(t.gameObject).sharedMesh=mesh;
            MeshRenderer renderer=Undo.AddComponent<MeshRenderer>(t.gameObject);renderer.sharedMaterials=materials;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
        }
    }
}

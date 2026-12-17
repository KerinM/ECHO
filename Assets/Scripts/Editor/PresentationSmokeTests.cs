using System;
using System.Linq;
using Echo.Interactions;
using Echo.Mission;
using Echo.Player;
using Echo.Portals;
using Echo.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class PresentationSmokeTests
    {
        private static bool running;
        private static int phase, checks, starts, completions;
        private static double due;
        private static InteractionController interaction;
        private static EnergyFragment fragment;
        private static PortalController portalA, portalB;
        private static PlayerController player;
        private static Vector3 destination;
        private static void Started(Interactable target) { if (target == fragment) starts++; }
        private static void Completed(Interactable target) { if (target == fragment) completions++; }

        [MenuItem("Tools/ECHO/Test Presentation (Play Mode)", false, 42)]
        public static void Run()
        {
            if (!EditorApplication.isPlaying || running) { Debug.LogError("[ART TEST] Inicia una partida nueva en Play Mode."); return; }
            try
            {
                player = Object.FindAnyObjectByType<PlayerController>();
                interaction = player.GetComponent<InteractionController>();
                fragment = Object.FindObjectsByType<EnergyFragment>(FindObjectsInactive.Include).Single(f => f.FragmentId == "fragment_1");
                portalA = Object.FindObjectsByType<PortalController>().Single(p => p.transform.position.x < 100f);
                portalB = Object.FindObjectsByType<PortalController>().Single(p => p.transform.position.x > 100f);
                checks = starts = completions = phase = 0;
                Check(!fragment.IsCollected, "Partida nueva");
                if (GameObject.Find("ArtDirection") != null)
                {
                    Check(Vector3.Distance(fragment.transform.position,new Vector3(-19,0,15)) < 0.1f,"Laberinto trasladado al noroeste");
                    Check(Vector3.Distance(portalA.transform.position,new Vector3(27,0,24)) < 0.1f,"Portal A en nuevo patio noreste");
                    Check(Vector3.Distance(portalB.transform.position,new Vector3(173,0,-21)) < 0.1f,"Portal B en acceso sur");
                    Check(!Physics.CheckCapsule(new Vector3(173,0.5f,-27),new Vector3(173,1.5f,-27),0.35f,~0,QueryTriggerInteraction.Ignore),"Llegada B libre de sólidos a altura del personaje");
                    Texture2D map=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VFX/ArtDirection/T_GroundComposition_A.asset");
                    Color pathColor=map.GetPixelBilinear(38f/80f,11f/80f);
                    Check(map.width==2048 && pathColor.r>pathColor.g,"Mapa de suelo con tierra cálida en la aparición");
                    Light fill=GameObject.Find("ArtDirection/DiffuseSkyFill")?.GetComponent<Light>();
                    Check(fill!=null && fill.shadows==LightShadows.None,"Relleno de luz sin sombras adicionales");
                }
                Check(Object.FindObjectsByType<PortalVisualMotion>().Length == 2, "Dos portales animados");
                Check(GameObject.Find("PresentationArt/Skyline_A/MountainRange") != null && GameObject.Find("PresentationArt/Skyline_B/MountainRange") != null, "Acantilados continuos en ambas regiones");
                var panel = new SerializedObject(Object.FindAnyObjectByType<IntroPanelUI>()).FindProperty("panel").objectReferenceValue as CanvasGroup;
                Check(panel != null && Quaternion.Angle(panel.transform.rotation, panel.transform.parent.rotation) < 0.1f, "Panel sin rotación invertida");
                interaction.InteractionStarted += Started; interaction.Interacted += Completed;
                player.Teleport(fragment.transform.position + Vector3.back * 1.2f, Quaternion.identity);
                Check(interaction.TryInteract(fragment), "Recogida acepta pulsación");
                Check(starts == 1 && completions == 0 && !fragment.IsCollected, "Gesto empieza antes de desaparecer el fragmento");
                Check(!interaction.TryInteract(fragment), "No se encolan recogidas repetidas");
                interaction.SetInteractionEnabled(false);
                running = true; due = EditorApplication.timeSinceStartup + 0.3;
                EditorApplication.update += Tick;
            }
            catch (Exception error) { Stop(); Debug.LogError("[ART TEST] FAIL: " + error); }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop(); return; }
            if (EditorApplication.isPaused || EditorApplication.timeSinceStartup < due) return;
            try
            {
                switch (phase++)
                {
                    case 0:
                        Check(!fragment.IsCollected && completions == 0, "Bloquear control cancela recogida pendiente");
                        interaction.SetInteractionEnabled(true);
                        Check(interaction.TryInteract(fragment), "Puede reintentar tras cancelar");
                        due = EditorApplication.timeSinceStartup + 0.35;
                        break;
                    case 1:
                        Check(fragment.IsCollected && completions == 1 && starts == 2, "Una sola recogida al terminar preparación");
                        Check(player.GetComponentInChildren<PlayerAttackAnimation>().HasAnimatedPickup, "Pose de recogida evaluada por Animator IK");
                        Check(!interaction.TryInteract(fragment), "Fragmento desactivado no vuelve a recogerse");
                        BeginTravel(portalA); due = EditorApplication.timeSinceStartup + 4;
                        break;
                    case 2:
                        Check(Vector3.Distance(player.transform.position, destination) < 1f && player.IsControlEnabled, "Portal A llega a B y devuelve control");
                        BeginTravel(portalB); due = EditorApplication.timeSinceStartup + 4;
                        break;
                    case 3:
                        Check(Vector3.Distance(player.transform.position, destination) < 1f && player.IsControlEnabled, "Portal B regresa a A y devuelve control");
                        Debug.Log($"[ART TEST] PASS: {checks} comprobaciones. No guarda escena. No sustituye valoración visual, escucha ni rendimiento.");
                        Stop(); break;
                }
            }
            catch (Exception error) { Stop(); Debug.LogError("[ART TEST] FAIL: " + error); }
        }
        private static void BeginTravel(PortalController portal)
        {
            destination = ((Transform)new SerializedObject(portal).FindProperty("destination").objectReferenceValue).position;
            player.Teleport(portal.transform.position + Vector3.back * 2f, Quaternion.identity);
            portal.Interact(player.gameObject);
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); checks++; }
        private static void Stop()
        {
            EditorApplication.update -= Tick; running = false;
            if (interaction != null) { interaction.InteractionStarted -= Started; interaction.Interacted -= Completed; }
        }
    }
}

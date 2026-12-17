using System;
using System.Linq;
using Echo.Mission;
using Echo.Player;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.EditorTools
{
    // Integración en una partida desechable de Play Mode. No guarda escena ni assets.
    // Usa las APIs del juego; NO sustituye una prueba manual de teclado, ratón o escucha.
    public static class ChallengeSmokeTests
    {
        [MenuItem("Tools/ECHO/Preview Refined Arena (Play Mode)", false, 37)]
        public static void PreviewArena()
        {
            if (!EditorApplication.isPlaying || running) return;
            PlayerController target = One<PlayerController>();
            Vector3 fragment = UnityEngine.Object.FindObjectsByType<EnergyFragment>(FindObjectsInactive.Include)
                .OrderBy(item => item.FragmentId).First().transform.position;
            target.Teleport(new Vector3(fragment.x, 0.1f, fragment.z - 15f), Quaternion.identity);
            Echo.CameraSystem.ThirdPersonCamera camera = One<Echo.CameraSystem.ThirdPersonCamera>();
            camera.SnapTo(0f);
            camera.SetInputEnabled(false);
            Debug.Log($"[ECHO PREVIEW] Entrada A, fragmento en {fragment}, jugador en {target.transform.position}; no se modifica la escena guardada.");
        }
        private static PlayerController player;
        private static PlayerVitals vitals;
        private static PlayerCombat combat;
        private static MissionManager mission;
        private static EnergyFragment[] fragments;
        private static GuardianEnemy[] guardians;
        private static AncestralCore core;
        private static VictoryController victory;
        private static AmbientAudio ambience;
        private static AudioSource music;
        private static int phase;
        private static int checks;
        private static int oldSamples;
        private static float groundY;
        private static double due;
        private static bool running;
        private static GuardianEnemy pendingTarget;
        private static float pendingHealth;
        private static bool thirdStrikePending;

        [MenuItem("Tools/ECHO/Run Challenge Smoke Tests (Play Mode)", false, 35)]
        public static void Run()
        {
            if (!EditorApplication.isPlaying || running)
            {
                Debug.LogError("[ECHO TEST] Inicia una partida nueva en Play Mode antes de ejecutar las pruebas.");
                return;
            }
            try
            {
                checks = 0;
                pendingTarget = null;
                thirdStrikePending = false;
                player = One<PlayerController>();
                vitals = One<PlayerVitals>();
                combat = One<PlayerCombat>();
                mission = One<MissionManager>();
                core = One<AncestralCore>();
                victory = One<VictoryController>();
                ambience = One<AmbientAudio>();
                music = ambience.GetComponentsInChildren<AudioSource>().Single(item => item.name == "Music");
                fragments = UnityEngine.Object.FindObjectsByType<EnergyFragment>(FindObjectsInactive.Include)
                    .OrderBy(item => item.FragmentId).ToArray();
                guardians = UnityEngine.Object.FindObjectsByType<GuardianEnemy>(FindObjectsInactive.Include)
                    .OrderBy(item => item.name).ToArray();
                Check(mission.CollectedCount == 0 && fragments.Length == 3 && guardians.Length == 2,
                    "Partida nueva con 3 fragmentos y 2 guardianes");
                phase = -4;
                due = EditorApplication.timeSinceStartup + 0.2;
                running = true;
                EditorApplication.update += Tick;
                Debug.Log("[ECHO TEST] Inicio: salto físico, recursos, combate, sellos, derrota A/B, curación, misión y reinicio. La partida se modificará y reiniciará.");
            }
            catch (Exception error) { Fail(error); }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                Stop();
                Debug.LogWarning("[ECHO TEST] Cancelado al salir de Play Mode.");
                return;
            }
            if (EditorApplication.isPaused || EditorApplication.timeSinceStartup < due) return;
            try
            {
                if (pendingTarget != null)
                {
                    Check(Mathf.Approximately(pendingTarget.Health, pendingHealth), "Impacto animado causa exactamente 25 de daño");
                    pendingTarget = null;
                }
                switch (phase)
                {
                    case -4:
                        Check(vitals.ApplyDamage(40f) && Mathf.Approximately(vitals.Health, 60f), "Daño fuera del núcleo para probar regeneración");
                        Next(1.8);
                        break;
                    case -3:
                        Check(Mathf.Approximately(vitals.Health, 60f) && vitals.HealthRecoveryRemaining > 0f, "No regenera antes de 2 segundos");
                        Check(vitals.ApplyDamage(5f), "Un segundo impacto reinicia la espera");
                        Next(1.8);
                        break;
                    case -2:
                        Check(Mathf.Approximately(vitals.Health, 55f), "El nuevo impacto retrasa la regeneración");
                        Next(0.6);
                        break;
                    case -1:
                        Check(vitals.Health > 55f && vitals.Health <= 100f, "Regeneración automática fuera del núcleo después de 2 segundos");
                        vitals.RestoreAll();
                        Next(0.2);
                        break;
                    case 0:
                        Check(vitals.Health == 100f && vitals.Stamina == 100f, "Recursos iniciales 100/100");
                        Check(!vitals.TrySpendStamina(101f) && vitals.Stamina == 100f, "Sin gasto parcial al faltar estamina");
                        Check(vitals.TrySpendStamina(100f) && !vitals.CanSprint && !player.TryJump(), "Agotamiento bloquea carrera y salto");
                        vitals.RestoreAll();
                        Next(0.2);
                        break;
                    case 1:
                        groundY = player.transform.position.y;
                        Check(player.TryJump(), "Salto aceptado desde el suelo");
                        Check(!player.TryJump(), "Sin segundo salto en el mismo impulso");
                        Next(0.2);
                        break;
                    case 2:
                        Check(player.transform.position.y > groundY + 0.25f && vitals.Stamina < 100f, "Ascenso físico y gasto de estamina");
                        Next(1.1);
                        break;
                    case 3:
                        Check(player.IsGrounded && Mathf.Abs(player.transform.position.y - groundY) < 0.3f, "Aterrizaje tras salto");
                        fragments[0].Interact(player.gameObject);
                        Check(mission.CollectedCount == 1 && !fragments[0].gameObject.activeSelf, "Primer fragmento recogido una vez");
                        fragments[1].Interact(player.gameObject);
                        Check(mission.CollectedCount == 1 && fragments[1].IsGuarded, "Fragmento protegido rechaza recogida");
                        vitals.RestoreAll();
                        Approach(guardians[0]);
                        Next(0.2);
                        break;
                    case 4: Strike(guardians[0], 50f); Next(0.65); break;
                    case 5: Strike(guardians[0], 25f); Next(0.65); break;
                    case 6:
                        if (!thirdStrikePending)
                        {
                            Strike(guardians[0], 0f); thirdStrikePending = true;
                            due = EditorApplication.timeSinceStartup + 0.35; return;
                        }
                        thirdStrikePending = false;
                        PlayerAttackAnimation attackPose = One<PlayerAttackAnimation>();
                        Check(attackPose.HasAnimatedAttack && attackPose.MaxHandDisplacement > 0.12f, "El puño se desplaza realmente mediante IK");
                        Check(guardians[0].GetComponent<GuardianAttackAnimation>().HasAnimatedAttack, "El guardián preparó un ataque articulado");
                        Check(!fragments[1].IsGuarded && !guardians[0].gameObject.activeSelf, "Derrota libera el segundo fragmento");
                        fragments[1].Interact(player.gameObject);
                        Check(mission.CollectedCount == 2 && fragments[2].IsGuarded, "Cada guardián solo libera su fragmento");
                        player.Teleport(new Vector3(173f, 0.1f, -27f), Quaternion.identity);
                        vitals.RestoreAll();
                        Next(1.7);
                        break;
                    case 7:
                        Check(vitals.ApplyDamage(1000f) && vitals.IsDead && !player.IsControlEnabled, "Derrota bloquea el control");
                        Next(3.0);
                        break;
                    case 8:
                        Check(!vitals.IsDead && vitals.Health == 100f && player.IsControlEnabled &&
                            Vector3.Distance(player.transform.position, new Vector3(173f, 0.1f, -27f)) < 0.5f,
                            "Reaparición en región B con vida restaurada");
                        Check(mission.CollectedCount == 2 && fragments[1].IsCollected && guardians[0].IsDefeated,
                            "Derrota conserva fragmentos y guardián vencido");
                        player.Teleport(new Vector3(-2f, 0.1f, -29f), Quaternion.identity);
                        Next(0.2);
                        break;
                    case 9:
                        Check(vitals.ApplyDamage(1000f), "Daño letal en región A");
                        Next(3.0);
                        break;
                    case 10:
                        Check(!vitals.IsDead && player.IsControlEnabled &&
                            Vector3.Distance(player.transform.position, new Vector3(-2f, 0.1f, -29f)) < 0.5f && mission.CollectedCount == 2,
                            "Reaparición A conserva misión");
                        player.Teleport(new Vector3(0f, 0.1f, 26f), Quaternion.identity);
                        Check(vitals.ApplyDamage(40f), "Herida para probar curación del núcleo");
                        Next(3.0);
                        break;
                    case 11:
                        Check(vitals.Health >= 72f && vitals.Health <= 100f, "Curación gradual tras el retraso de 2 segundos");
                        vitals.RestoreAll();
                        Approach(guardians[1]);
                        Next(0.2);
                        break;
                    case 12: Strike(guardians[1], 50f); Next(0.65); break;
                    case 13: Strike(guardians[1], 25f); Next(0.65); break;
                    case 14:
                        if (!thirdStrikePending)
                        {
                            Strike(guardians[1], 0f); thirdStrikePending = true;
                            due = EditorApplication.timeSinceStartup + 0.35; return;
                        }
                        thirdStrikePending = false;
                        fragments[2].Interact(player.gameObject);
                        Check(mission.CollectedCount == 3 && !fragments[2].IsGuarded, "Tres fragmentos tras derrotar a ambos guardianes");
                        player.Teleport(new Vector3(0f, 0.1f, 26f), Quaternion.identity);
                        core.Interact(player.gameObject);
                        Check(mission.IsCompleted && !player.IsControlEnabled, "Núcleo completa misión y bloquea combate/movimiento");
                        Check(!combat.TryAttack() && !player.TryJump(), "Sin ataques ni salto tras victoria");
                        Next(3.0);
                        break;
                    case 15:
                        Check(music.isPlaying, "Fuente musical activa antes del reinicio");
                        oldSamples = music.timeSamples;
                        victory.RestartLevel();
                        Next(1.0);
                        break;
                    case 16:
                        MissionManager fresh = One<MissionManager>();
                        Check(!ReferenceEquals(fresh, mission) && fresh.CollectedCount == 0 && !fresh.IsCompleted,
                            "Reinicio real de la misma escena y misión a cero");
                        Check(One<PlayerVitals>().Health == 100f &&
                            UnityEngine.Object.FindObjectsByType<GuardianEnemy>(FindObjectsInactive.Include).Count(item => !item.IsDefeated) == 2,
                            "Reinicio restaura vida y guardianes");
                        Check(One<AmbientAudio>() == ambience &&
                            ReferenceEquals(ambience.GetComponentsInChildren<AudioSource>().Single(item => item.name == "Music"), music) && music.isPlaying,
                            "Misma instancia musical persistente, sin duplicados");
                        int advance = (music.timeSamples - oldSamples + music.clip.samples) % music.clip.samples;
                        Check(advance > 0 && advance < music.clip.frequency * 10, "Cabezal musical continúa tras recargar");
                        Stop();
                        Debug.Log($"[ECHO TEST] PASS: {checks} comprobaciones de integración. Faltan teclado/ratón, navegación de obstáculos, escucha, rendimiento y build Windows.");
                        break;
                }
            }
            catch (Exception error) { Fail(error); }
        }
        private static void Approach(GuardianEnemy enemy)
        {
            player.Teleport(enemy.transform.position - Vector3.forward * 2.2f, Quaternion.identity);
        }
        private static void Strike(GuardianEnemy enemy, float expected)
        {
            Check(combat.TryAttack(), "Ataque aceptado con estamina y cooldown");
            pendingTarget = enemy;
            pendingHealth = expected;
        }
        private static T One<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).Single();
        }
        private static void Check(bool passed, string name)
        {
            if (!passed) throw new InvalidOperationException(name);
            checks++;
        }
        private static void Next(double delay) { phase++; due = EditorApplication.timeSinceStartup + delay; }
        private static void Stop() { EditorApplication.update -= Tick; running = false; }
        private static void Fail(Exception error)
        {
            Stop();
            Debug.LogError($"[ECHO TEST] FAIL en fase {phase}: {error.Message}. La escena no se ha guardado durante la prueba.");
        }
    }
}

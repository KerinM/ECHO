using System;
using Echo.Player;
using Echo.Mission;
using Echo.CameraSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class AdventureSmokeTests
    {
        private static Gamepad pad;private static PlayerController player;private static PlayerVitals vitals;private static PlayerBow bow;private static ThirdPersonCamera cameraRig;private static Vector3 start;private static Quaternion facing;private static double due;private static int phase,checks;
        public static void Begin()
        {
            checks=phase=0;player=Object.FindAnyObjectByType<PlayerController>();vitals=player.GetComponent<PlayerVitals>();bow=player.GetComponent<PlayerBow>();cameraRig=Camera.main.GetComponent<ThirdPersonCamera>();
            start=player.transform.position;facing=player.transform.rotation;player.GetComponent<AdventureOptions>().SelectDifficulty(1);
            Check(bow!=null&&player.GetComponent<PlayerMantle>()!=null,"Arco y trepar montados");
            pad=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up}.WithButton(GamepadButton.LeftShoulder));
            due=EditorApplication.timeSinceStartup+1.2;EditorApplication.update+=Tick;
        }
        private static void Tick()
        {
            if(EditorApplication.timeSinceStartup<due)return;
            try {
                if(phase==0){
                    Check(player.IsRunning,"Carrera activa con LB");
                    Check(Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up).magnitude>7,"Desplazamiento real de carrera mayor a 7 m en 1.2 s");
                    InputSystem.RemoveDevice(pad);pad=null;player.Teleport(start,facing);
                    Check(vitals.ApplyDamage(25),"Daño para verificar recogida");Check(vitals.CollectHealth(15)&&vitals.Health==90,"Recogida cura durante la espera de regeneración");
                    vitals.RestoreAll();Check(vitals.TrySpendStamina(60)&&vitals.CollectEnergy(20)&&vitals.Stamina==60,"Recogida de energía");
                    bow.SetEquipped(true);int arrows=bow.Arrows;Check(bow.TryShoot()&&bow.Arrows==arrows-1,"Disparo consume flecha");
                    var pickup=AdventurePickup.Spawn(start+Vector3.up*.6f,AdventurePickup.Kind.Arrows,player,vitals,bow,null,1);Check(pickup.TryCollect()&&bow.Arrows==arrows,"Flecha recuperable");
                    foreach(var projectile in Object.FindObjectsByType<SanctuaryArrow>())Object.Destroy(projectile.gameObject);bow.SetEquipped(false);
                    var options=player.GetComponent<AdventureOptions>();options.SelectDifficulty(0);var enemy=Object.FindAnyObjectByType<GuardianEnemy>();Check(enemy.DifficultyDamage<1,"Explorador reduce daño");options.SelectDifficulty(2);Check(enemy.DifficultyDamage>1,"Desafío aumenta daño");options.SelectDifficulty(1);
                    int before=Object.FindObjectsByType<AdventurePickup>().Length;enemy.TakeDamage(1000);Check(Object.FindObjectsByType<AdventurePickup>().Length>=before+3,"Enemigo deja vida, energía y flechas");
                    Check(!player.GetComponent<PlayerMantle>().TryMantle(),"No trepa al vacío");
                    vitals.RestoreAll();cameraRig.SetFirstPerson(true);phase=1;due=EditorApplication.timeSinceStartup+.3;
                } else {
                    Check(cameraRig.FirstPerson&&Vector3.Distance(Camera.main.transform.position,player.transform.position+Vector3.up*1.65f)<.2f,"Cámara de primera persona a altura de ojos");cameraRig.SetFirstPerson(false);Check(!cameraRig.FirstPerson,"Regreso a tercera persona");
                    EditorApplication.update-=Tick;Debug.Log($"[ADVENTURE TEST] PASS: {checks} comprobaciones. Sprint medido con mando virtual; sin recorrido manual.");
                }
            } catch(Exception e){EditorApplication.update-=Tick;if(pad!=null)InputSystem.RemoveDevice(pad);cameraRig.SetFirstPerson(false);Debug.LogException(e);}
        }
        private static void Check(bool v,string label){if(!v)throw new InvalidOperationException(label);checks++;}
    }
}

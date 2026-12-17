using System;
using System.IO;
using Echo.Player;
using Echo.CameraSystem;
using Echo.Mission;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace Echo.EditorTools
{
    public static class RefinementSmokeTests
    {
        private static PlayerController player;private static PlayerMantle mantle;private static PlayerBow bow;private static ThirdPersonCamera rig;private static Gamepad pad;
        private static Vector3 start,handStart;private static Quaternion facing;private static GameObject ledge,ceiling;private static double due;private static int phase,checks;
        private static GuardianEnemy targetEnemy;
        private static float targetHealth;
        private static InputTestScope inputScope;
        private static int audioBefore,ammoAfterShot;
        public static void Begin(){checks=phase=0;player=Object.FindAnyObjectByType<PlayerController>();player.GetComponent<AdventureOptions>().SelectDifficulty(1);mantle=player.GetComponent<PlayerMantle>();bow=player.GetComponent<PlayerBow>();rig=Camera.main.GetComponent<ThirdPersonCamera>();start=player.transform.position;facing=player.transform.rotation;inputScope=new InputTestScope();pad=InputSystem.AddDevice<Gamepad>();InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up});due=EditorApplication.timeSinceStartup+.8;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(!EditorApplication.isPlaying){Cleanup();EditorApplication.update-=Tick;return;}
            if(EditorApplication.timeSinceStartup<due)return;
            try{
                switch(phase){
                    case 0:
                        Check(!player.IsRunning,"Stick a fondo sin botón no esprinta");Check(Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up).magnitude<3.8f,"Velocidad de marcha sin botón de sprint");
                        player.Teleport(start,facing);InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up}.WithButton(GamepadButton.LeftShoulder));phase=101;due=EditorApplication.timeSinceStartup+.8;break;
                    case 101:
                        Check(player.IsRunning,"LB activa sprint");Check(Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up).magnitude>4.3f,"Sprint produce desplazamiento real mayor que caminar");
                        InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up});phase=102;due=EditorApplication.timeSinceStartup+.25;break;
                    case 102:
                        Check(!player.IsRunning,"Soltar LB vuelve a caminar");InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up}.WithButton(GamepadButton.LeftStick));phase=103;due=EditorApplication.timeSinceStartup+.4;break;
                    case 103:
                        Check(player.IsRunning,"L3 también permite esprintar al mantenerlo");
                        InputSystem.QueueStateEvent(pad,new GamepadState());player.Teleport(start,Quaternion.identity);rig.SnapTo(0);
                        ledge=GameObject.CreatePrimitive(PrimitiveType.Cube);ledge.name="Runtime_Mantle_Test";ledge.transform.position=new Vector3(start.x,.5f,start.z+1.15f);ledge.transform.localScale=new Vector3(2,1,1);Physics.SyncTransforms();phase=1;due=EditorApplication.timeSinceStartup+.2;break;
                    case 1:
                        Check(mantle.TryMantle(),"Acepta borde de 1 m: "+mantle.LastFailure);Next(1);break;
                    case 2:
                        Check(mantle.CompletedLastMantle&&player.transform.position.y>.95f,"Subida termina encima del borde, no contra la pared");Check(player.IsControlEnabled,"Devuelve control después de subir");
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),"docs/MantleProof.png"));
                        phase=21;due=EditorApplication.timeSinceStartup+.15;break;
                    case 21:
                        player.Teleport(start,Quaternion.identity);ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);ceiling.transform.position=new Vector3(start.x,2.5f,start.z+1.15f);ceiling.transform.localScale=new Vector3(2,.25f,1);Physics.SyncTransforms();phase=3;due=EditorApplication.timeSinceStartup+.2;break;
                    case 3:
                        Check(!mantle.TryMantle(),"Rechaza borde con techo sin altura libre");Object.Destroy(ledge);Object.Destroy(ceiling);ledge=ceiling=null;
                        bow.SetEquipped(true);InputSystem.QueueStateEvent(pad,new GamepadState{leftTrigger=1});pad.MakeCurrent();handStart=player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand).position;Next(1.2);break;
                    case 4:
                        var pose=player.GetComponentInChildren<PlayerAttackAnimation>();Check(bow.IsAiming&&bow.DrawAmount>.9f,$"LT tensa la cuerda: aim={bow.IsAiming} draw={bow.DrawAmount} trigger={pad.leftTrigger.ReadValue()} current={Gamepad.current?.name} control={player.IsControlEnabled}");Check(pose.HasAnimatedBow&&pose.BowPoseWeight>.8f,"Animator evalúa pose humanoide del arco");Check(Vector3.Distance(handStart,player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand).position)>.08f,"La mano se mueve físicamente al agarre del arco");
                        Check(rig.ShoulderAimActive&&Camera.main.fieldOfView<55,"Tercera persona acerca la cámara al apuntar");
                        Check(Vector3.Dot(Camera.main.transform.position-player.transform.position,Camera.main.transform.right)>.3f,"Encuadre de hombro despeja la mira");
                        Check(bow.HasShotSound,"Clip y AudioSource de arco asignados");
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),"docs/BowPoseProof.png"));
                        phase=41;due=EditorApplication.timeSinceStartup+.15;break;
                    case 41:
                        int ammo=bow.Arrows;audioBefore=bow.SoundPlaybackCount;Check(bow.TryShoot()&&bow.Arrows==ammo-1,"Arco dispara y descuenta una sola flecha");ammoAfterShot=bow.Arrows;Check(bow.SoundPlaybackCount==audioBefore+1,"Disparo reproduce sonido una vez");Check(!bow.TryShoot()&&bow.SoundPlaybackCount==audioBefore+1,"Cooldown no duplica flechas ni sonido");phase=5;due=EditorApplication.timeSinceStartup+.13;break;
                    case 5:
                        Check(bow.HasAnimatedRelease&&bow.DrawAmount<.4f,"Cuerda y mano vuelven al soltar la flecha");InputSystem.QueueStateEvent(pad,new GamepadState());Next(.7);break;
                    case 6:
                        Check(UnityEngine.Object.FindAnyObjectByType<Echo.UI.SanctuaryHud>().AmmoDisplay.Contains(ammoAfterShot.ToString("00")),"Contador visible actualiza munición tras disparar");
                        Vector3 launch=PlayerBow.LaunchVelocity(new Vector3(0,0,20),32);float flight=20/launch.z;Check(Mathf.Abs(launch.y*flight-4.9f*flight*flight)<.02f,"Trayectoria compensa la caída hacia la mira a 20 m");
                        Check(bow.TryShoot(),"Se puede disparar de nuevo después del cooldown");bow.SetEquipped(false);Next(.2);break;
                    case 7:
                        Check(player.GetComponentInChildren<PlayerAttackAnimation>().BowPoseWeight==0,"Desequipar devuelve la locomoción normal");
                        foreach(var enemy in Object.FindObjectsByType<GuardianEnemy>())if(enemy.transform.position.x>210)targetEnemy=enemy;
                        Check(targetEnemy!=null,"Guardián disponible para prueba de proyectil");player.Teleport(targetEnemy.transform.position-Vector3.forward*6,Quaternion.identity);rig.SnapTo(0,0);bow.SetEquipped(true);Next(.7);break;
                    case 8:
                        targetHealth=targetEnemy.Health;Check(bow.TryShoot(),"Disparo físico hacia guardián");Next(.5);break;
                    case 9:
                        Check(targetEnemy.Health<targetHealth,"La flecha física impacta y daña al guardián");
                        ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);ceiling.name="Runtime_Arrow_Wall";ceiling.transform.position=player.transform.position+Vector3.forward*1.2f+Vector3.up*1.4f;ceiling.transform.localScale=new Vector3(4,3,.3f);Physics.SyncTransforms();Next(.4);break;
                    case 10:
                        targetHealth=targetEnemy.Health;Check(bow.TryShoot(),"Disparo frente a muro");Next(.4);break;
                    case 11:
                        Check(targetEnemy.Health==targetHealth,"El muro bloquea la flecha y protege al guardián");Check(Object.FindObjectsByType<AdventurePickup>().Length>0,"Flecha impactada queda recogible");
                        Cleanup();player.Teleport(start,facing);rig.SnapTo(facing.eulerAngles.y);EditorApplication.update-=Tick;Debug.Log($"[REFINEMENT TEST] PASS: {checks} comprobaciones. Stick sin botones, trepa positiva/techo y animación de arco comprobados.");break;
                }
            }catch(Exception e){Cleanup();EditorApplication.update-=Tick;Debug.LogException(e);}
        }
        private static void Next(double seconds){phase++;due=EditorApplication.timeSinceStartup+seconds;}
        private static void Cleanup(){inputScope?.Dispose();inputScope=null;if(pad!=null){InputSystem.RemoveDevice(pad);pad=null;}if(ledge!=null)Object.Destroy(ledge);if(ceiling!=null)Object.Destroy(ceiling);foreach(var a in Object.FindObjectsByType<SanctuaryArrow>())Object.Destroy(a.gameObject);foreach(var a in Object.FindObjectsByType<AdventurePickup>())Object.Destroy(a.gameObject);if(bow!=null){bow.SetEquipped(false);bow.AddArrows(12-bow.Arrows);}}
        private static void Check(bool pass,string message){if(!pass)throw new InvalidOperationException(message);checks++;}
    }
}

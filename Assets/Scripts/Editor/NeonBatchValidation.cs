using System;
using System.Linq;
using Echo.Player;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echo.EditorTools
{
    /// <summary>Explicit unattended apply/save, play-mode regression and Windows build entry point.</summary>
    public static class NeonBatchValidation
    {
        private const string Key="Echo.NeonBatch.Stage";
        private static double due;
        private static double deadline;
        private static int checks;
        [MenuItem("Tools/ECHO/Test Neon Controls (Play Mode)",false,51)]
        public static void RunControlTests()
        {
            if(!EditorApplication.isPlaying){Debug.LogError("[NEON TEST] Inicia Play Mode primero.");return;}
            try{TestBindings();}catch(Exception e){Debug.LogException(e);}
        }
        public static void PrepareAndValidate()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SantuarioPrincipal.unity");
            SetupNeonExperience.Apply();
            // Separate explicit save operation for the authorized batch workflow. Menu Apply never saves.
            if(!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()))throw new InvalidOperationException("No se pudo guardar la escena preparada.");
            ValidatePreparedScene();
        }
        public static void ValidatePreparedScene()
        {
            SessionState.SetInt(Key,1);Resume();EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if(SessionState.GetInt(Key,0)==0)return;
            due=EditorApplication.timeSinceStartup+(SessionState.GetInt(Key,0)==1?13:2);deadline=EditorApplication.timeSinceStartup+150;
            Application.logMessageReceived-=Log;EditorApplication.update-=Tick;
            Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
        }
        private static void Log(string message,string stack,LogType type)
        {
            if(message.StartsWith("[REFINEMENT") || message.StartsWith("[ADVENTURE") || message.StartsWith("[NEON") || message.StartsWith("[ART TEST]") || message.StartsWith("[ECHO TEST]") || message.StartsWith("[ECHO] Build")) NeonRequestedExecution.Report(message);
            if(type==LogType.Error || type==LogType.Exception){StopWithError(message);return;}
            int stage=SessionState.GetInt(Key,0);
            if(stage==9 && message.StartsWith("[REFINEMENT TEST] PASS")){SessionState.SetInt(Key,8);AdventureSmokeTests.Begin();}
            if(stage==8 && message.StartsWith("[ADVENTURE TEST] PASS")){SessionState.SetInt(Key,2);PresentationSmokeTests.Run();}
            if(stage==2 && message.StartsWith("[ART TEST] PASS")){SessionState.SetInt(Key,3);due=EditorApplication.timeSinceStartup+1;EditorApplication.ExitPlaymode();}
            if(stage==5 && message.StartsWith("[ECHO TEST] PASS")){SessionState.SetInt(Key,6);due=EditorApplication.timeSinceStartup+1;EditorApplication.ExitPlaymode();}
        }
        private static void Tick()
        {
            try {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Tiempo agotado en validación Neon.");
                if(EditorApplication.timeSinceStartup<due)return;
                int stage=SessionState.GetInt(Key,0);
                if(stage==1 && EditorApplication.isPlaying){UnityEngine.Object.FindAnyObjectByType<AdventureOptions>()?.SelectDifficulty(1);ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"docs/NeonPreview.png"));SessionState.SetInt(Key,7);due=EditorApplication.timeSinceStartup+1;}
                else if(stage==7 && EditorApplication.isPlaying){TestBindings();SessionState.SetInt(Key,9);RefinementSmokeTests.Begin();}
                else if(stage==3 && !EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetInt(Key,4);EditorApplication.EnterPlaymode();}
                else if(stage==4 && EditorApplication.isPlaying){UnityEngine.Object.FindAnyObjectByType<AdventureOptions>()?.SelectDifficulty(1);SessionState.SetInt(Key,5);ChallengeSmokeTests.Run();}
                else if(stage==6 && !EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetInt(Key,0);EditorApplication.update-=Tick;BuildWindows.Build();Application.logMessageReceived-=Log;}
            } catch(Exception e){StopWithError(e.ToString());}
        }
        private static void StopWithError(string message)
        {
            SessionState.SetInt(Key,0);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            NeonRequestedExecution.Report("FAILED: "+message);
            if(Application.isBatchMode)EditorApplication.Exit(1);
            else {if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();Debug.LogError("[NEON] Se detuvo la validación: "+message);}
        }
        private static void TestBindings()
        {
            checks=0;
            Check(UnityEngine.Object.FindObjectsByType<SanctuaryHud>().Length==1,"Un HUD nuevo");
            Check(UnityEngine.Object.FindObjectsByType<PlayerVitalsUI>().All(x=>!x.enabled),"HUD anterior desactivado");
            Check(UnityEngine.Object.FindObjectsByType<GameUIController>().All(x=>!x.enabled),"Sin textos duplicados");
            var map=UnityEngine.Object.FindAnyObjectByType<SanctuaryHudGraphic>();
            Check(map!=null&&map.fragments.Length==3&&map.portals.Length==2&&map.player!=null,"Mapa enlazado");
            Check(map.GetComponent<CanvasRenderer>()!=null,"Mapa y barras tienen CanvasRenderer");
            Check(UnityEngine.Object.FindAnyObjectByType<SanctuaryLightShafts>()!=null,"Haces presentes");
            using var isolatedInput=new InputTestScope();
            var pad=InputSystem.AddDevice<Gamepad>();
            try {
                State(pad,new GamepadState{leftStick=new Vector2(.35f,0)});float slow=PlayerInputReader.Move.magnitude;
                Check(slow>0&&slow<.5f,$"Stick conserva marcha lenta (move={slow}, stick={pad.leftStick.ReadValue()}, current={Gamepad.current?.name}, enabled={pad.enabled})");
                State(pad,new GamepadState{leftStick=Vector2.right});Check(PlayerInputReader.Move.x>.95f,"Stick completo");
                State(pad,new GamepadState{leftStick=new Vector2(.03f,.03f)});Check(PlayerInputReader.Move.magnitude<.01f,"Zona muerta evita deriva");
                State(pad,new GamepadState().WithButton(GamepadButton.South));Check(PlayerInputReader.Jump,"Salto A/cross");
                State(pad,new GamepadState().WithButton(GamepadButton.West));Check(PlayerInputReader.Interact,"Interacción X/square");
                State(pad,new GamepadState().WithButton(GamepadButton.RightShoulder));Check(PlayerInputReader.Attack,"Ataque RB/R1");
                State(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));Check(PlayerInputReader.Sprint,"Correr LB/L1");
                State(pad,new GamepadState().WithButton(GamepadButton.Start));Check(PlayerInputReader.Help,"Ayuda Menu");
            }finally{InputSystem.RemoveDevice(pad);}
            Check(Gamepad.current==null || Gamepad.current!=pad,"Desconexión segura");
            Debug.Log($"[NEON TEST] PASS: {checks} comprobaciones. Mando virtual; no prueba hardware físico, FPS ni valoración visual.");
        }
        private static void State(Gamepad pad,GamepadState state){InputSystem.QueueStateEvent(pad,state);InputSystem.Update();pad.MakeCurrent();}
        private static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks++;}
    }
}

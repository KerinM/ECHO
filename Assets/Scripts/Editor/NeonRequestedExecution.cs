using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.EditorTools
{
    /// <summary>Consumes only an explicit one-shot project request, never applies on ordinary reloads.</summary>
    public static class NeonRequestedExecution
    {
        private static string Root=>Path.GetDirectoryName(Application.dataPath);
        private static string Request=>Path.Combine(Root,"docs/NeonApply.request");
        private static double nextRequestCheck;
        private static double importReadyAt;
        [InitializeOnLoadMethod]
        private static void CheckRequest(){EditorApplication.delayCall+=QueueIfRequested;EditorApplication.update+=WatchRequest;}
        private static void WatchRequest(){if(EditorApplication.timeSinceStartup<nextRequestCheck)return;nextRequestCheck=EditorApplication.timeSinceStartup+2;QueueIfRequested();}
        private static void QueueIfRequested()
        {
            if(Application.isBatchMode || !File.Exists(Request) || File.ReadAllText(Request).Trim()!="PENDING_NEON_20261130")return;
            EditorApplication.update-=ApplyRequest;EditorApplication.update+=ApplyRequest;
        }
        private static void ApplyRequest()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            if(EditorApplication.isPlayingOrWillChangePlaymode){if(EditorApplication.isPlaying)EditorApplication.ExitPlaymode();return;}
            // A request outside Assets can arrive before Unity imports modified scripts.
            // Force the refresh while the request is still pending, so it cannot test stale code.
            if(!SessionState.GetBool("Echo.RequestRefreshed",false)){
                SessionState.SetBool("Echo.RequestRefreshed",true);importReadyAt=EditorApplication.timeSinceStartup+2;
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);return;
            }
            if(EditorApplication.timeSinceStartup<importReadyAt)return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            EditorApplication.update-=ApplyRequest;
            if(!File.Exists(Request) || File.ReadAllText(Request).Trim()!="PENDING_NEON_20261130")return;
            File.WriteAllText(Request,"RUNNING_NEON_20261130");
            SessionState.SetBool("Echo.RequestRefreshed",false);
            try {
                var scene=EditorSceneManager.GetActiveScene();
                if(scene.path!="Assets/Scenes/SantuarioPrincipal.unity") {
                    for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++) {
                        var open=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                        if(open.isDirty)throw new InvalidOperationException("Otra escena tiene cambios sin guardar: "+open.name+". Se conserva abierta.");
                    }
                    Report("Abriendo SantuarioPrincipal; las escenas anteriores no tienen cambios pendientes.");
                    scene=EditorSceneManager.OpenScene("Assets/Scenes/SantuarioPrincipal.unity");
                }
                if(scene.isDirty && !EditorSceneManager.SaveScene(scene))throw new IOException("No se pudieron preservar los cambios previos.");
                SetupNeonExperience.Apply(); SetupAdventure.Apply();
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("No se pudo guardar el montaje.");
                File.WriteAllText(Request,"APPLIED_NEON_20261130");
                Report("APPLIED: escena montada y guardada mediante Unity. Iniciando pruebas y build.");
                NeonBatchValidation.ValidatePreparedScene();
            }catch(Exception e){File.WriteAllText(Request,"FAILED_NEON_20261130");Report("FAILED: "+e);Debug.LogException(e);}
        }
        public static void Report(string message)
        {
            File.AppendAllText(Path.Combine(Root,"docs/NeonExecution.log"),DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
        }
    }
}

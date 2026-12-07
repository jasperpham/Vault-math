using System;
using System.IO;
using System.Linq;
using Oculus.Interaction.Locomotion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MathVault
{
    [InitializeOnLoad]
    internal static class MovementVerificationBuild
    {
        const string ScenePath = "Assets/MathVault/Math Vault.unity";
        const string Output = @"C:\Users\thanh\Documents\Codex\2026-11-29\referenced-chatgpt-conversation-this-is-an\outputs\Math Vault - Movement Test\Vault math.exe";
        const string Result = @"C:\Users\thanh\Documents\Codex\2026-11-29\referenced-chatgpt-conversation-this-is-an\work\movement-build-result.txt";

        static MovementVerificationBuild() => EditorApplication.update += Run;

        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer ||
                SceneManager.GetActiveScene().path != ScenePath ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                return;
            EditorApplication.update -= Run;
            if (SessionState.GetBool("MathVaultMovementVerificationDec07",false)) return;
            SessionState.SetBool("MathVaultMovementVerificationDec07",true);
            try
            {
                var rig = UnityEngine.Object.FindFirstObjectByType<VaultXR>();
                if (!rig) throw new Exception("Math Vault movement component was not found.");
                var mover = rig.GetComponentsInChildren<FirstPersonLocomotor>(true).Single();
                if (new SerializedObject(mover).FindProperty("_playerOrigin").objectReferenceValue != rig.transform)
                    throw new Exception("The Meta mover does not target the same rig.");
                if (!rig.GetComponent<UnityEngine.CharacterController>())
                    throw new Exception("Math Vault player collider was not found.");

                File.WriteAllText(Result,"Confirmed both movement systems target the same camera rig. Building Windows player.");
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = Output,
                    target = BuildTarget.StandaloneWindows64
                });
                File.WriteAllText(Result,$"{report.summary.result} | {report.summary.totalErrors} errors | {report.summary.totalWarnings} warnings | {report.summary.outputPath}");
            }
            catch (Exception error)
            {
                File.WriteAllText(Result,error.ToString());
                Debug.LogException(error);
            }
        }
    }
}


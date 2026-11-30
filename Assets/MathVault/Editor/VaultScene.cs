using UnityEditor;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MathVault
{
    internal static class VaultScene
    {
        internal const string ScenePath = "Assets/MathVault/Math Vault.unity";

        [MenuItem("Math Vault/Create or open game scene")]
        static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
            else Create();
        }

        [MenuItem("Math Vault/Bind selected Meta Camera Rig")]
        static void BindRig()
        {
            var game = Object.FindFirstObjectByType<VaultGame>();
            GameObject rig = Selection.activeGameObject;
            Camera camera = rig ? rig.GetComponentInChildren<Camera>() : null;
            Transform space = rig ? rig.transform.Find("TrackingSpace") : null;
            if (!game || !rig || !camera || !space)
            {
                EditorUtility.DisplayDialog("Math Vault",
                    "Open the Math Vault scene and select the Camera Rig Building Block root.", "OK");
                return;
            }

            Undo.RecordObjects(new Object[] { game, rig.transform }, "Bind Math Vault VR rig");
            rig.transform.SetPositionAndRotation(new Vector3(0,0,-1.02f),Quaternion.identity);
            game.trackingOrigin = rig.transform;
            game.trackingSpace = space;
            game.playerCamera = camera;
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            Selection.activeGameObject = game.gameObject;
        }

        public static void Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Math Vault").AddComponent<VaultGame>();
            game.BuildRoom();
            VaultMeshLayout.Compact(game);
            SaveGeometry(game.gameObject);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f,.47f,.49f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }
        internal static void SaveGeometry(GameObject root)
        {
            const string path = "Assets/MathVault/Vault Geometry.asset";
            var assets = new HashSet<Object>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                foreach (var material in renderer.sharedMaterials)
                    if (material && !AssetDatabase.Contains(material)) assets.Add(material);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh && !AssetDatabase.Contains(filter.sharedMesh))
                    assets.Add(filter.sharedMesh);
            if (!AssetDatabase.LoadMainAssetAtPath(path))
                AssetDatabase.CreateAsset(new Mesh { name = "Vault geometry and materials" }, path);
            foreach (Object asset in assets)
                AssetDatabase.AddObjectToAsset(asset,path);
            AssetDatabase.ImportAsset(path);
        }
    }
}



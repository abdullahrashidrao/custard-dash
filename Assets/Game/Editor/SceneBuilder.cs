using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WobbleRun.EditorTools
{
    /// <summary>Makes the game scene, the Tuning asset and the player settings. Menu: Custard Dash > Build Scene.</summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";
        const string TuningPath = "Assets/Game/Tuning.asset";
        const string MaterialPath = "Assets/Game/Unlit.mat";

        [MenuItem("Custard Dash/Build Scene")]
        public static string Build()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<Tuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<Tuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader) { name = "Unlit" };
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = tuning.cameraSize;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.486f, 0.812f, 0.796f);

            var root = new GameObject("Game");
            var gr = root.AddComponent<GameRoot>();
            gr.tuning = tuning;
            gr.unlit = mat;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "Custard Dash";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
            return "built " + ScenePath;
        }
    }
}

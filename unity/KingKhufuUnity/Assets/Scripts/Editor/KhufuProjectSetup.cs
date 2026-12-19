using System.IO;
using KingKhufu.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace KingKhufu.EditorTools
{
    public static class KhufuProjectSetup
    {
        [MenuItem("King Khufu/إنشاء مشهد Bootstrap والإعدادات")]
        public static void CreateBootstrapSceneAndSettings()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Settings");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("KingKhufuBootstrap");
            bootstrap.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Bootstrap.unity");

            UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/KhufuURP.asset");
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create();
                urp.renderScale = 0.92f;
                urp.shadowDistance = 110f;
                urp.msaaSampleCount = 2;
                AssetDatabase.CreateAsset(urp, "Assets/Settings/KhufuURP.asset");
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            PlayerSettings.companyName = "King Khufu";
            PlayerSettings.productName = "مغامرة الملك خوفو";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Bootstrap.unity", true) };
            AssetDatabase.SaveAssets();
            Debug.Log("King Khufu Bootstrap scene, URP asset and build settings are ready.");
        }

        [MenuItem("King Khufu/فتح مشهد Bootstrap")]
        public static void OpenBootstrapScene()
        {
            if (!File.Exists("Assets/Scenes/Bootstrap.unity")) CreateBootstrapSceneAndSettings();
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
        }
    }
}

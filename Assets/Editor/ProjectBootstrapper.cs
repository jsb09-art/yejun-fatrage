using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YJ.EditorTools
{
    /// <summary>
    /// 유효한 시작 씬을 Unity 자체 직렬화로 생성하고, 런타임에 코드로 쓰는 셰이더를
    /// 항상 포함 목록에 넣어 스탠드얼론 스트리핑을 방지한다.
    /// 게임 로직은 Bootstrap(RuntimeInitializeOnLoadMethod)이 런타임에 전부 생성한다.
    /// </summary>
    public static class ProjectBootstrapper
    {
        const string ScenePath = "Assets/Scenes/Game.unity";

        static readonly string[] RuntimeShaders =
        {
            "Standard", "Unlit/Color", "Sprites/Default",
            "Legacy Shaders/Particles/Additive", "Hidden/YJBloom"
        };

        [MenuItem("예준/시작 씬 생성 및 빌드세팅 등록")]
        public static void Build()
        {
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EnsureAlwaysIncludedShaders();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[YJ] 시작 씬 생성 완료: " + ScenePath);
        }

        public static void EnsureAlwaysIncludedShaders()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            foreach (var name in RuntimeShaders)
            {
                var sh = Shader.Find(name);
                if (sh == null) { Debug.LogWarning("[YJ] 셰이더 못 찾음: " + name); continue; }
                bool present = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { present = true; break; }
                if (!present)
                {
                    arr.arraySize++;
                    arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                }
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[YJ] 항상 포함 셰이더 등록 완료");
        }

        public static void BuildPlayer()
        {
            Build();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/YejunFatRage.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[YJ] BuildPlayer 결과: " + report.summary.result +
                      " / 크기 " + report.summary.totalSize + " bytes / 에러 " + report.summary.totalErrors);
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        // GitHub Pages용 WebGL 빌드 (docs 폴더)
        public static void BuildWebGL()
        {
            Build();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;      // Pages에서 서버 헤더 없이도 동작
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.runInBackground = true;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "docs",     // GitHub Pages 소스 폴더
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[YJ] WebGL 결과: " + report.summary.result +
                      " / 크기 " + report.summary.totalSize + " bytes / 에러 " + report.summary.totalErrors);
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}

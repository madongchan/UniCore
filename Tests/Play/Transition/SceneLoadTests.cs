#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UniCore.Transition
{
    // 진짜 씬을 불러 봅니다. 시험 동안만 빈 씬을 만들어 빌드 목록에 넣습니다.
    public class SceneLoadTests : IPrebuildSetup, IPostBuildCleanup
    {
        private const string SceneName = "UniCoreTransitionTarget";
        private const string ScenePath = "Assets/" + SceneName + ".unity";

        public void Setup()
        {
            File.WriteAllText(ScenePath, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            AssetDatabase.ImportAsset(ScenePath);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }

        public void Cleanup()
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath).ToArray();
            AssetDatabase.DeleteAsset(ScenePath);
        }

        [UnityTest]
        public IEnumerator TryLoadAsync_LoadsAndSurvives()
        {
            var transition = new GameObject("Transition").AddComponent<ScreenTransition>();
            Object.DontDestroyOnLoad(transition.gameObject);
            Awaitable<bool>.Awaiter load = transition.TryLoadAsync(SceneName, 0f).GetAwaiter();
            for (int frame = 0; frame < 600 && !load.IsCompleted; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(load.IsCompleted && load.GetResult());
            Assert.AreEqual(SceneName, SceneManager.GetActiveScene().name);
            Object.Destroy(transition.gameObject);
        }
    }
}
#endif

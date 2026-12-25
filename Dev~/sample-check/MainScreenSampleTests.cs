using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCore.Save;
using UniCore.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Samples~의 샘플이 컴파일되고 눌리는 대로 도는지 봅니다. 오류 로그가 하나라도 나면 실패합니다.</summary>
public sealed class MainScreenSampleTests
{
    private const string ScenePath = "Assets/Samples/MainScreen/MainScreen.unity";

    private static int _emptyScenes;

    private static string SavePath => Path.Combine(Application.persistentDataPath, "unicore-sample.sav");

    [UnitySetUp]
    public IEnumerator Open()
    {
        DeleteSave();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        yield return Unload();
        DeleteSave();
    }

    [UnityTest]
    public IEnumerator PlayGiftShopAndReset()
    {
        Assert.AreEqual("하트 5/5", Text("Hearts"));
        Assert.IsTrue(Find("Dot").activeInHierarchy);

        Submit("Play");
        yield return null;
        StringAssert.StartsWith("하트 4/5", Text("Hearts"));
        Assert.AreNotEqual("코인 0", Text("Coins"));

        Click("Gift");
        yield return null;
        Assert.IsFalse(Find("Dot").activeInHierarchy);
        StringAssert.StartsWith("선물 0:", Find("Gift").GetComponentInChildren<Text>().text);

        var stack = Object.FindAnyObjectByType<PopupStack>();
        Click("OpenShop");
        yield return null;
        Assert.AreEqual(1, stack.Count);
        Assert.AreSame(Find("BuyCarrot"), EventSystem.current.currentSelectedGameObject);
        // 게임패드가 팝업 뒤로 넘어가도 돌아옵니다.
        EventSystem.current.SetSelectedGameObject(Find("Play"));
        yield return null;
        Assert.AreSame(Find("BuyCarrot"), EventSystem.current.currentSelectedGameObject);

        Submit("BuyCarrot");
        yield return null;
        StringAssert.StartsWith("당근을", Text("Question"));
        Submit("Yes");
        yield return Until(() => stack.Count == 1);
        StringAssert.StartsWith("가진 당근 1개", Text("Owned"));

        Assert.IsTrue(stack.HandleBack());
        yield return Until(() => stack.Count == 0);
        // 지우기는 묻고 나서 합니다.
        string coins = Text("Coins");
        Click("Reset");
        yield return null;
        Assert.AreEqual(1, stack.Count);
        Assert.AreSame(Find("No"), EventSystem.current.currentSelectedGameObject);
        Submit("No");
        yield return Until(() => stack.Count == 0);
        Assert.AreEqual(coins, Text("Coins"));

        yield return new WaitForSecondsRealtime(0.4f);
        Click("Reset");
        yield return null;
        Submit("Yes");
        yield return Until(() => Text("Coins") == "코인 0");
    }

    [UnityTest]
    public IEnumerator BackFromBackground_GivesOfflineCoinsOnce()
    {
        GameObject game = Find("Game");
        game.SendMessage("OnApplicationPause", true);
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.AreEqual("코인 0", Text("Coins"));

        game.SendMessage("OnApplicationPause", false);
        Assert.AreEqual("코인 1", Text("Coins"));
        game.SendMessage("OnApplicationPause", false);
        Assert.AreEqual("코인 1", Text("Coins"));
    }

    [UnityTest]
    public IEnumerator NewerSave_ResetThenPlay_IsSaved()
    {
        yield return Unload();
        DeleteSave();
        var newer = SaveStores.Create<NewerData>("unicore-sample.sav", options =>
        {
            options.Version = 2;
            options.Migrations = new Dictionary<int, System.Func<string, string>> { { 1, text => text } };
        });
        newer.Load();
        newer.MarkDirty();
        newer.Flush();
        // 읽기만 하는 저장은 SaveRunner가 한 번 알립니다.
        LogAssert.Expect(LogType.Exception, new Regex("더 새 버전"));
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;

        Click("Reset");
        yield return null;
        Submit("Yes");
        var stack = Object.FindAnyObjectByType<PopupStack>();
        yield return Until(() => stack.Count == 0);
        yield return new WaitForSecondsRealtime(1.5f);
        Submit("Play");
        yield return null;
        string coins = Text("Coins");
        yield return Unload();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.AreEqual(coins, Text("Coins"));
        Assert.AreNotEqual("코인 0", coins);
    }

    [System.Serializable]
    private class NewerData
    {
        public int anything;
    }

    [UnityTest]
    public IEnumerator SavedGame_ComesBack()
    {
        Submit("Play");
        yield return null;
        string coins = Text("Coins");

        // 씬이 없어질 때 SaveRunner가 씁니다.
        yield return Unload();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.AreEqual(coins, Text("Coins"));
    }

    private static IEnumerator Unload()
    {
        Scene sample = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.CreateScene($"empty-{++_emptyScenes}"));
        yield return SceneManager.UnloadSceneAsync(sample);
    }

    private static IEnumerator Until(System.Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "시간 안에 끝나지 않음");
            yield return null;
        }
    }

    private static void Submit(string name) =>
        ExecuteEvents.Execute(Find(name), new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);

    private static void Click(string name) =>
        ExecuteEvents.Execute(Find(name), new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);

    private static string Text(string name) => Find(name).GetComponent<Text>().text;

    private static GameObject Find(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == name)
                {
                    return item.gameObject;
                }
            }
        }

        Assert.Fail($"'{name}' 없음");
        return null;
    }

    private static void DeleteSave()
    {
        foreach (string suffix in new[] { "", ".bak", ".tmp", ".old" })
        {
            File.Delete(SavePath + suffix);
        }
    }
}

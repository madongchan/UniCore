using System.Collections;
using System.IO;
using NUnit.Framework;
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
        Assert.IsFalse(Find("Play").GetComponent<PressButton>().IsInteractable());

        Submit("BuyCarrot");
        yield return null;
        StringAssert.StartsWith("당근을", Text("Question"));
        Assert.IsFalse(Find("BuyCarrot").GetComponent<PressButton>().IsInteractable());
        Submit("Yes");
        yield return Until(() => stack.Count == 1);
        StringAssert.StartsWith("가진 당근 1개", Text("Owned"));

        Assert.IsTrue(stack.HandleBack());
        yield return Until(() => stack.Count == 0);
        Assert.IsTrue(Find("Play").GetComponent<PressButton>().IsInteractable());

        Click("Reset");
        yield return Until(() => Text("Coins") == "코인 0");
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

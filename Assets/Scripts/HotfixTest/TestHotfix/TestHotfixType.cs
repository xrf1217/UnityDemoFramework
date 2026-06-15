using UnityEngine;


public class TestHotfixType
{
    public void Test()
    {
        Debug.Log("这是一个HybirdCLR的Type是否有效的脚步");
        Debug.Log("让我们来看看他能不能热更,这是热更的代码");
        GameObject gameObject = new GameObject("Test");
        gameObject.AddComponent<TestHotfix>();

    }
}
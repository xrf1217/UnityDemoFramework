using System.Collections.Generic;
using UnityEngine;

public class RedPointNode
{
    public string nodeName; // 结点名称
    public int pointNum;    // 红点数量
    public RedPointNode parent = null;  // 父节点
    public RedPointSystem.OnPointNumChange numChangeFunc;   // 发生变化的回调函数
    
    // 子节点
    public Dictionary<string, RedPointNode> dicChilds = new Dictionary<string, RedPointNode>();

    /// <summary>
    /// 设置当前结点的红点数量
    /// </summary>
    /// <param name="rpNum">红点数量</param>
    public void SetRedPointNum(int rpNum)
    {
        // 红点数量只能设置叶节点
        if (dicChilds.Count > 0)
        {
            Debug.LogError($"Only can set Leaf Node!");
            return;
        }

        pointNum = rpNum;

        NotifyPointNumChange();
        if (parent != null)
        {
            parent.ChangePredPointNum();
        }
    }

    /// <summary>
    /// 计算当前红点数量
    /// </summary>
    public void ChangePredPointNum()
    {
        int num = 0;
        foreach (var node in dicChilds.Values)
        {
            num += node.pointNum;
        }

        // 红点有变化
        if (num != pointNum)
        {
            pointNum = num;
            NotifyPointNumChange();
        }

        // 递归上报红点变化
        if (parent != null)
        {
            parent.ChangePredPointNum();
        }
    }

    /// <summary>
    /// 通知红点数量变化
    /// </summary>
    public void NotifyPointNumChange()
    {
        numChangeFunc?.Invoke(this);
    }
}
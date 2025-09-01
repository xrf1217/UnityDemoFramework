using System.Collections.Generic;
using UnityEngine;

public class RedPointSystem
{
    private static RedPointSystem _inst;

    public static RedPointSystem Inst
    {
        get
        {
            if (_inst == null)
            {
                _inst = new RedPointSystem();
            }

            return _inst;
        }
    }

    private RedPointSystem()
    {
    }

    public delegate void OnPointNumChange(RedPointNode node); // 红点变化通知

    private RedPointNode mRootNode; // 红点树Root节点

    private static List<string> lstRedPointTreeList = new List<string>() // 初始化红点树
    {
        RedPointConst.main,
        RedPointConst.mail,
        RedPointConst.mailSystem,
        RedPointConst.mailTeam,
        RedPointConst.mailAlliance,

        RedPointConst.task,
        RedPointConst.alliance,
    };

    /// <summary>
    /// 初始化红点树（结构层）
    /// </summary>
    public void InitRedPointTreeNode()
    {
        mRootNode = new RedPointNode();
        mRootNode.nodeName = RedPointConst.main;

        // 构建红点树
        foreach (var s in lstRedPointTreeList)
        {
            var node = mRootNode;
            // 把string切割成数组
            var treeNodeAy = s.Split('.');

            if (treeNodeAy[0] != mRootNode.nodeName)
            {
                Debug.LogError($"RedPointTree Root Node Error: {treeNodeAy[0]}");
                continue;
            }

            if (treeNodeAy.Length > 1)
            {
                for (int i = 1; i < treeNodeAy.Length; i++)
                {
                    var childsDic = node.dicChilds;
                    if (!childsDic.ContainsKey(treeNodeAy[i]))
                    {
                        childsDic.Add(treeNodeAy[i], new RedPointNode());
                        childsDic[treeNodeAy[i]].nodeName = treeNodeAy[i];
                        childsDic[treeNodeAy[i]].parent = node;
                    }

                    node = childsDic[treeNodeAy[i]];
                }
            }
        }
    }

    /// <summary>
    /// 为树绑定事件回调
    /// </summary>
    /// <param name="strNode"></param>
    /// <param name="callBack"></param>
    public void SetRedPointNodeCallBack(string strNode, RedPointSystem.OnPointNumChange callBack)
    {
        // 最后一个节点才是真正需要绑定回调的节点
        GetLastNode(strNode).numChangeFunc = callBack;
    }

    /// <summary>
    /// 设置节点的红点数量（驱动层）
    /// </summary>
    /// <param name="strNode"></param>
    /// <param name="rpNum"></param>
    public void SetInvoke(string strNode, int rpNum)
    {
        // 设置结点的红点数量
        GetLastNode(strNode).SetRedPointNum(rpNum);
    }

    /// <summary>
    /// 返回最后一个节点
    /// </summary>
    RedPointNode GetLastNode(string strNode)
    {
        var nodeList = strNode.Split('.');
        if (nodeList.Length == 1 && nodeList[0] != RedPointConst.main)
        {
            Debug.LogError($"Does Not Contains Child Node: {nodeList[0]}");
            return null;
        }

        var node = mRootNode;
        for (int i = 1; i < nodeList.Length; i++)
        {
            if (!node.dicChilds.ContainsKey(nodeList[i]))
            {
                Debug.LogError($"Does Not Contains Child Node: {nodeList[0]}");
                return null;
            }

            node = node.dicChilds[nodeList[i]];

            // 最后一个节点
            if (i == nodeList.Length - 1)
            {
                return node;
            }
        }

        return null;
    }
}
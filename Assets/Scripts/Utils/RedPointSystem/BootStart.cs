using UnityEngine;
using UnityEngine.UI;

public class BootStart : MonoBehaviour
{
    public Button btnAddSystemRP;
    public Button btnAddTeamRP;
    public Button btnSystem;
    public Button btnTeam;
    
    public Image imgMail;
    public Image imgMailSystem;
    public Image imgMailTeam;
    
    public Text txtMail;
    public Text txtMailSystem;
    public Text txtMailTeam;

    private int _systemRPNum;
    private int _teamRPNum;
    
    void Start()
    {
        // 构建红点树
        RedPointSystem.Inst.InitRedPointTreeNode();
        
        // 设置红点节点的处理函数
        RedPointSystem.Inst.SetRedPointNodeCallBack(RedPointConst.mail, MailCallBack);
        RedPointSystem.Inst.SetRedPointNodeCallBack(RedPointConst.mailSystem, MailSystemCallBack);
        RedPointSystem.Inst.SetRedPointNodeCallBack(RedPointConst.mailTeam, MailTeamCallBack);
        
        // 初始时不显示红点
        imgMail.gameObject.SetActive(false);
        imgMailSystem.gameObject.SetActive(false);
        imgMailTeam.gameObject.SetActive(false);
        
        // 按钮点击增加红点数量
        _systemRPNum = 0;
        _teamRPNum = 0;
        btnAddSystemRP.onClick.AddListener(() =>
        {
            RedPointSystem.Inst.SetInvoke(RedPointConst.mailSystem, ++_systemRPNum);
        });
        
        btnAddTeamRP.onClick.AddListener(() =>
        {
            RedPointSystem.Inst.SetInvoke(RedPointConst.mailTeam, ++_teamRPNum);
        });
        
        // 打开邮件清除红点
        btnSystem.onClick.AddListener(() =>
        {
            RedPointSystem.Inst.SetInvoke(RedPointConst.mailSystem, 0);
            _systemRPNum = 0;
        });
        
        btnTeam.onClick.AddListener(() =>
        {
            RedPointSystem.Inst.SetInvoke(RedPointConst.mailTeam, 0);
            _teamRPNum = 0;
        });
    }

    void MailCallBack(RedPointNode node)
    {
        txtMail.text = node.pointNum.ToString();
        imgMail.gameObject.SetActive(node.pointNum > 0);
        Debug.Log($"{node.nodeName} rp num changed! nums = {node.pointNum}");
    }

    void MailSystemCallBack(RedPointNode node)
    {
        txtMailSystem.text = node.pointNum.ToString();
        imgMailSystem.gameObject.SetActive(node.pointNum > 0);
        Debug.Log($"{node.nodeName} rp num changed! nums = {node.pointNum}");
    }

    void MailTeamCallBack(RedPointNode node)
    {
        txtMailTeam.text = node.pointNum.ToString();
        imgMailTeam.gameObject.SetActive(node.pointNum > 0);
        Debug.Log($"{node.nodeName} rp num changed! nums = {node.pointNum}");
    }
}
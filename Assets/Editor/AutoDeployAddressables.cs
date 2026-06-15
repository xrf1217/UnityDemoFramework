using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using System.IO;
using UnityEditor.AddressableAssets.Build;

public class AutoDeployAddressables
{
    // 在 Unity 顶部菜单栏添加一个按钮
    [MenuItem("Tools/🚀 一键打包并部署 Addressables (CI-CD)")]
    public static void BuildAndDeploy()
    {
        Debug.Log("<color=cyan>开始自动构建 Addressables...</color>");

        // 1. 获取 Addressables 全局设置
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("找不到 Addressables Settings！");
            return;
        }

        // 2. 触发底层的 Addressables 默认打包逻辑
        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        
        if (!string.IsNullOrEmpty(result.Error))
        {
            Debug.LogError($"打包失败: {result.Error}");
            return;
        }

        Debug.Log("<color=green>Addressables 构建成功！开始执行自动分发...</color>");

        // 3. 定义源路径 (Addressables 默认输出目录)
        // StandaloneWindows64 是 PC 平台，如果是安卓请换成 Android
        string platform = EditorUserBuildSettings.activeBuildTarget.ToString(); 
        string sourceDir = Path.Combine(Application.dataPath, $"../ServerData/{platform}");

        // 4. 定义目标路径 (你的 Python 本地服务器目录)
        // 假设 LocalCDN 文件夹建在和 Assets 同级的项目根目录下
        string targetDir = Path.Combine(Application.dataPath, $"../LocalCDN/Resources/{platform}");

        // 5. 执行目录拷贝
        CopyDirectory(sourceDir, targetDir);

        Debug.Log($"<color=yellow>自动部署完成！文件已分发至本地 CDN: {targetDir}</color>");
    }

    // 辅助函数：深度拷贝文件夹
    private static void CopyDirectory(string sourceDir, string destDir)
    {
        if (!Directory.Exists(sourceDir))
        {
            Directory.CreateDirectory(sourceDir);
        }

        // 如果目标目录不存在，自动创建
        if (!Directory.Exists(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        // 拷贝所有文件
        string[] files = Directory.GetFiles(sourceDir);
        foreach (string file in files)
        {
            string fileName = Path.GetFileName(file);
            string destFile = Path.Combine(destDir, fileName);
            File.Copy(file, destFile, true); // true 表示覆盖同名文件
        }

        // 递归拷贝子文件夹（如果有）
        string[] folders = Directory.GetDirectories(sourceDir);
        foreach (string folder in folders)
        {
            string folderName = Path.GetFileName(folder);
            string destFolder = Path.Combine(destDir, folderName);
            CopyDirectory(folder, destFolder);
        }
    }
}
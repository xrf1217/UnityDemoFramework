using UnityEngine;
using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Unity 实时性能监控工具（FPS + GC 触发 + 内存占用）
/// 
/// 功能：
/// - 实时显示 FPS（颜色分级：绿≥50、黄≥30、红<30）
/// - 检测 GC 触发次数与间隔时间（控制台输出）
/// - 显示当前托管内存占用（MB）
/// - 内存超阈值时高亮警告
/// - 支持增量 GC 状态显示
/// - 编辑器快捷键 F9 切换显示
/// 
/// 使用方式：
/// 1. 将脚本放入 Editor 文件夹（可选，仅为菜单功能）
/// 2. 运行游戏后自动创建单例 GameObject
/// 3. 按 F9 切换面板显示
/// 
/// 作者：
/// </summary>
public class GCMonitorPlus : MonoBehaviour
{
    // ========== 单例实现 ==========
    private static GCMonitorPlus instance;
    public static GCMonitorPlus Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("[GCMonitorPlus]");
                instance = go.AddComponent<GCMonitorPlus>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    // ========== 配置参数 ==========
    [Header("显示控制")]
    public bool showOnScreen = true;                    // 是否在屏幕上显示面板

    [Header("内存警告")]
    public float memoryWarningThreshold = 800f;         // 内存警告阈值（MB）

    // ========== FPS 计算 ==========
    private float deltaTime;                            // 平滑后的 deltaTime
    private float fps;                                  // 当前 FPS
    private float fpsUpdateInterval = 0.5f;             // FPS 更新频率
    private float fpsTimer;                             // FPS 计时器

    // ========== GC & 内存监控 ==========
    private int lastGCCount;                            // 上一次 GC 次数
    private float lastGCTime;                           // 上一次 GC 时间点（秒）
    private Stopwatch stopwatch = new Stopwatch();      // 高精度计时器
    private long lastMemory;                            // 上一次内存值
    private float nextUpdateTime;                       // 下次 GC 检查时间
    private float updateInterval = 0.5f;                // GC 检查间隔

    // ========== 初始化 ==========
    private void Awake()
    {
        // 确保单例唯一性
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        // 初始化计时与状态
        stopwatch.Start();
        lastMemory = GC.GetTotalMemory(false);
        lastGCCount = GC.CollectionCount(0);
    }

    // ========== 帧更新 ==========
    private void Update()
    {
        // --- FPS 平滑计算 ---
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;  // 指数平滑
        fpsTimer += Time.unscaledDeltaTime;

        if (fpsTimer >= fpsUpdateInterval)
        {
            fps = 1.0f / deltaTime;
            fpsTimer = 0f;
        }

        // --- GC 检测（每 updateInterval 秒检查一次）---
        if (Time.time >= nextUpdateTime)
        {
            nextUpdateTime = Time.time + updateInterval;

            long currentMemory = GC.GetTotalMemory(false);
            int currentGCCount = GC.CollectionCount(0);

            // 检测到新的 GC 发生
            if (currentGCCount > lastGCCount)
            {
                float currentTime = stopwatch.ElapsedMilliseconds / 1000f;
                float gcInterval = currentTime - lastGCTime;

                Debug.Log($"<color=orange>[GCMonitor]</color> GC触发 | " +
                          $"间隔: <b>{gcInterval:F2}</b>s | " +
                          $"总GC次数: <b>{currentGCCount}</b>");

                lastGCTime = currentTime;
                lastGCCount = currentGCCount;
            }

            lastMemory = currentMemory;
        }
    }

    // ========== 编辑器菜单：F9 切换显示 ==========
#if UNITY_EDITOR
    [MenuItem("Tools/Performance/Toggle GC Monitor (F9) _F9")]
    private static void ToggleGCMonitor()
    {
        Instance.showOnScreen = !Instance.showOnScreen;

        if (Instance.showOnScreen)
            Debug.Log("<color=green>[GCMonitorPlus] 显示监控面板</color>");
        else
            Debug.Log("<color=gray>[GCMonitorPlus] 隐藏监控面板</color>");
    }
#endif

    // ========== GUI 绘制 ==========
    private void OnGUI()
    {
        if (!showOnScreen) return;

        float memoryMB = GC.GetTotalMemory(false) / (1024f * 1024f);
        int gcCount = GC.CollectionCount(0);
        bool overMemory = memoryMB > memoryWarningThreshold;

        // GUI 样式
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            richText = true,
            fontSize = 24,
            alignment = TextAnchor.MiddleLeft
        };

        // 绘制面板（右上角）
        GUILayout.BeginArea(new Rect(Screen.width - 520, 10, 500, 260), GUI.skin.box);

        GUILayout.Label($"<b><color=#00FFFF>GCMonitor+</color></b>", labelStyle);
        GUILayout.Space(5);

        // FPS 显示（颜色分级）
        string fpsColor = fps >= 50 ? "#00FF00" : fps >= 30 ? "#FFFF00" : "#FF0000";
        GUILayout.Label($"FPS: <color={fpsColor}>{fps:F1}</color>", labelStyle);

        // GC 次数
        GUILayout.Label($"GC次数: <color=orange>{gcCount}</color>", labelStyle);

        // 内存占用
        string memColor = overMemory ? "#FF4040" : "#FFFFFF";
        GUILayout.Label($"内存占用: <color={memColor}>{memoryMB:F1} MB</color>", labelStyle);

        // 增量 GC 状态
        string incGCStatus = UnityEngine.Scripting.GarbageCollector.isIncremental
            ? "<color=#00FF00>开启</color>"
            : "<color=#FF0000>关闭</color>";
        GUILayout.Label($"增量GC: {incGCStatus}", labelStyle);

        // 内存警告
        if (overMemory)
        {
            GUILayout.Label("<b><color=#FF4040>内存超出阈值!</color></b>", labelStyle);
        }

        GUILayout.EndArea();
    }
}
using UnityEngine;

/// <summary>
/// 音素级口型同步驱动器
/// 整合OVRLipSync实现15种音素的精确口型同步
/// 自动配置角色模型的口型Blendshape映射
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class LipSyncDriver : MonoBehaviour
{
    [Header("--- 角色模型 ---")]
    [Tooltip("角色的SkinnedMeshRenderer（头部模型）")]
    public SkinnedMeshRenderer headMesh;

    [Header("--- 口型Blendshape映射 ---")]
    [Tooltip("15种音素对应的Blendshape索引，-1表示不映射")]
    public VisemeBlendShapeMapping visemeMapping = new VisemeBlendShapeMapping();

    [Header("--- 高级设置 ---")]
    [Range(1, 100)]
    [Tooltip("平滑度: 1=响应最快, 100=最平滑")]
    public int smoothing = 70;

    [Tooltip("是否在播放音频时自动启用口型同步")]
    public bool autoEnableOnPlay = true;

    // 内部组件引用
    private OVRLipSyncContext lipSyncContext;
    private OVRLipSyncContextMorphTarget morphTarget;
    private AudioSource audioSource;
    private bool wasPlaying = false;

    // 15种音素的标准名称（用于参考）
    public static readonly string[] VisemeNames = new string[]
    {
        "sil", "PP", "FF", "TH", "DD", "kk", "CH",
        "SS", "nn", "RR", "aa", "E", "ih", "oh", "ou"
    };

    [System.Serializable]
    public class VisemeBlendShapeMapping
    {
        public int sil = -1;  // 静音
        public int PP = -1;   // p, b, m
        public int FF = -1;   // f, v
        public int TH = -1;   // th
        public int DD = -1;   // t, d, n
        public int kk = -1;   // k, g
        public int CH = -1;   // tS, dZ, S
        public int SS = -1;   // s, z
        public int nn = -1;   // n (鼻音)
        public int RR = -1;   // r
        public int aa = -1;   // A
        public int E = -1;    // e, E
        public int ih = -1;   // i, I
        public int oh = -1;   // o, O
        public int ou = -1;   // u, U

        /// <summary>
        /// 获取指定音素的Blendshape索引数组
        /// </summary>
        public int[] ToArray()
        {
            return new int[] { sil, PP, FF, TH, DD, kk, CH, SS, nn, RR, aa, E, ih, oh, ou };
        }
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        // 如果headMesh已设置，立即初始化；否则等待外部设置后调用Reinitialize
        if (headMesh != null)
        {
            SetupLipSyncComponents();
        }
        else
        {
            Debug.Log("[LipSyncDriver] headMesh未设置，等待外部配置...");
        }
    }

    /// <summary>
    /// 重新初始化（用于外部设置headMesh后调用）
    /// </summary>
    public void Reinitialize()
    {
        if (headMesh == null)
        {
            Debug.LogError("[LipSyncDriver] Reinitialize失败: headMesh仍为null");
            return;
        }

        audioSource = GetComponent<AudioSource>();
        SetupLipSyncComponents();
        Debug.Log("[LipSyncDriver] 重新初始化完成");
    }

    void Update()
    {
        // 检测音频播放状态变化
        if (autoEnableOnPlay)
        {
            bool isPlaying = audioSource.isPlaying;
            if (isPlaying != wasPlaying)
            {
                EnableLipSync(isPlaying);
                wasPlaying = isPlaying;
            }
        }
    }

    /// <summary>
    /// 设置OVRLipSync组件
    /// </summary>
    private void SetupLipSyncComponents()
    {
        // 获取或添加OVRLipSyncContext
        lipSyncContext = GetComponent<OVRLipSyncContext>();
        if (lipSyncContext == null)
        {
            lipSyncContext = gameObject.AddComponent<OVRLipSyncContext>();
            Debug.Log("[LipSyncDriver] 自动添加了OVRLipSyncContext组件");
        }

        // 获取或添加OVRLipSyncContextMorphTarget
        morphTarget = GetComponent<OVRLipSyncContextMorphTarget>();
        if (morphTarget == null)
        {
            morphTarget = gameObject.AddComponent<OVRLipSyncContextMorphTarget>();
            Debug.Log("[LipSyncDriver] 自动添加了OVRLipSyncContextMorphTarget组件");
        }

        // 配置组件
        ConfigureComponents();
    }

    /// <summary>
    /// 配置OVRLipSync组件参数
    /// </summary>
    private void ConfigureComponents()
    {
        if (morphTarget != null)
        {
            morphTarget.skinnedMeshRenderer = headMesh;
            morphTarget.visemeToBlendTargets = visemeMapping.ToArray();
            morphTarget.smoothAmount = smoothing;
            morphTarget.enableVisemeTestKeys = false; // 禁用测试按键
        }

        if (lipSyncContext != null)
        {
            lipSyncContext.skipAudioSource = false;
            lipSyncContext.gain = 1.0f;
        }
    }

    /// <summary>
    /// 启用/禁用口型同步
    /// </summary>
    public void EnableLipSync(bool enable)
    {
        if (lipSyncContext != null)
        {
            lipSyncContext.enabled = enable;
        }
        if (morphTarget != null)
        {
            morphTarget.enabled = enable;
        }
    }

    /// <summary>
    /// 自动检测并设置常见的口型Blendshape索引
    /// 基于常见的日系模型命名规范
    /// </summary>
    public void AutoDetectVisemeIndices()
    {
        if (headMesh == null)
        {
            Debug.LogError("[LipSyncDriver] 错误: headMesh未设置，无法自动检测");
            return;
        }

        Mesh mesh = headMesh.sharedMesh;
        int blendShapeCount = mesh.blendShapeCount;

        Debug.Log($"[LipSyncDriver] 开始自动检测口型Blendshape，共{blendShapeCount}个Blendshape...");

        // 常见的口型命名模式
        for (int i = 0; i < blendShapeCount; i++)
        {
            string name = mesh.GetBlendShapeName(i).ToLower();

            // A/啊/あ -> aa
            if (name.Contains("a") && !name.Contains("angry") && !name.Contains("happy"))
                if (visemeMapping.aa < 0) { visemeMapping.aa = i; Debug.Log($"  检测到 'aa' 在索引 {i}: {name}"); }

            // I/伊/い -> ih
            if (name.Contains("i") || name.Contains("い") || name.Contains("イ"))
                if (visemeMapping.ih < 0) { visemeMapping.ih = i; Debug.Log($"  检测到 'ih' 在索引 {i}: {name}"); }

            // U/乌/う -> ou
            if (name.Contains("u") || name.Contains("う") || name.Contains("ウ"))
                if (visemeMapping.ou < 0) { visemeMapping.ou = i; Debug.Log($"  检测到 'ou' 在索引 {i}: {name}"); }

            // E/诶/え -> E
            if (name.Contains("e") && !name.Contains("eye") && !name.Contains("eyebrow"))
                if (visemeMapping.E < 0) { visemeMapping.E = i; Debug.Log($"  检测到 'E' 在索引 {i}: {name}"); }

            // O/哦/お -> oh
            if (name.Contains("o") && !name.Contains("eye") && !name.Contains("brow"))
                if (visemeMapping.oh < 0) { visemeMapping.oh = i; Debug.Log($"  检测到 'oh' 在索引 {i}: {name}"); }

            // 闭嘴/静音 -> sil
            if (name.Contains("sil") || name.Contains("close") || name.Contains("閉"))
                if (visemeMapping.sil < 0) { visemeMapping.sil = i; Debug.Log($"  检测到 'sil' 在索引 {i}: {name}"); }
        }

        // 应用配置
        ConfigureComponents();

        Debug.Log("[LipSyncDriver] 自动检测完成，请在Inspector中检查并调整映射");
    }

    /// <summary>
    /// 快速配置标准日系模型（あいうえお在54-58索引）
    /// </summary>
    [ContextMenu("快速配置 - 标准日系模型")]
    public void QuickSetupJapaneseModel()
    {
        // 根据用户模型的实际索引设置
        visemeMapping.aa = 54;   // あ
        visemeMapping.ih = 55;   // い
        visemeMapping.ou = 56;   // う
        visemeMapping.E = 57;    // え
        visemeMapping.oh = 58;   // お

        ConfigureComponents();

        Debug.Log("[LipSyncDriver] 已快速配置日系模型口型映射：");
        Debug.Log($"  あ(aa)={visemeMapping.aa}, い(ih)={visemeMapping.ih}, う(ou)={visemeMapping.ou}");
        Debug.Log($"  え(E)={visemeMapping.E}, お(oh)={visemeMapping.oh}");
    }

    /// <summary>
    /// 更精确的自动检测（针对纯日文命名）
    /// </summary>
    [ContextMenu("自动检测 - 日文精确匹配")]
    public void AutoDetectJapaneseExact()
    {
        if (headMesh == null)
        {
            Debug.LogError("[LipSyncDriver] 错误: headMesh未设置");
            return;
        }

        Mesh mesh = headMesh.sharedMesh;
        int blendShapeCount = mesh.blendShapeCount;

        Debug.Log($"[LipSyncDriver] 开始精确日文检测，共{blendShapeCount}个Blendshape...");

        // 优先精确匹配あいうえお
        for (int i = 0; i < blendShapeCount; i++)
        {
            string name = mesh.GetBlendShapeName(i);

            // 完全匹配或包含あいうえお
            if (name == "あ" || name.Contains("あ"))
            {
                visemeMapping.aa = i;
                Debug.Log($"  ✓ あ (aa) 在索引 {i}");
            }
            else if (name == "い" || name.Contains("い"))
            {
                visemeMapping.ih = i;
                Debug.Log($"  ✓ い (ih) 在索引 {i}");
            }
            else if (name == "う" || name.Contains("う"))
            {
                visemeMapping.ou = i;
                Debug.Log($"  ✓ う (ou) 在索引 {i}");
            }
            else if (name == "え" || name.Contains("え"))
            {
                visemeMapping.E = i;
                Debug.Log($"  ✓ え (E) 在索引 {i}");
            }
            else if (name == "お" || name.Contains("お"))
            {
                visemeMapping.oh = i;
                Debug.Log($"  ✓ お (oh) 在索引 {i}");
            }
        }

        ConfigureComponents();
        Debug.Log("[LipSyncDriver] 日文精确检测完成");
    }

    /// <summary>
    /// 手动设置某个音素的Blendshape索引
    /// </summary>
    public void SetVisemeIndex(string visemeName, int index)
    {
        switch (visemeName.ToLower())
        {
            case "sil": visemeMapping.sil = index; break;
            case "pp": visemeMapping.PP = index; break;
            case "ff": visemeMapping.FF = index; break;
            case "th": visemeMapping.TH = index; break;
            case "dd": visemeMapping.DD = index; break;
            case "kk": visemeMapping.kk = index; break;
            case "ch": visemeMapping.CH = index; break;
            case "ss": visemeMapping.SS = index; break;
            case "nn": visemeMapping.nn = index; break;
            case "rr": visemeMapping.RR = index; break;
            case "aa": visemeMapping.aa = index; break;
            case "e": visemeMapping.E = index; break;
            case "ih": visemeMapping.ih = index; break;
            case "oh": visemeMapping.oh = index; break;
            case "ou": visemeMapping.ou = index; break;
            default:
                Debug.LogWarning($"[LipSyncDriver] 未知音素名称: {visemeName}");
                return;
        }
        ConfigureComponents();
    }

    #region 测试模式

    private int testVisemeIndex = -1;
    private float testWeight = 0f;

    /// <summary>
    /// 测试特定口型（用于调试）
    /// </summary>
    /// <param name="visemeIndex">0-14 对应 15种音素</param>
    /// <param name="weight">0-100 权重</param>
    [ContextMenu("测试口型 - Aa (啊)")]
    public void TestVisemeAa() { TestViseme(10, 100); }

    [ContextMenu("测试口型 - Ih (一)")]
    public void TestVisemeIh() { TestViseme(12, 100); }

    [ContextMenu("测试口型 - Oh (哦)")]
    public void TestVisemeOh() { TestViseme(13, 100); }

    [ContextMenu("测试口型 - 关闭")]
    public void TestVisemeOff() { TestViseme(-1, 0); }

    public void TestViseme(int visemeIndex, float weight)
    {
        testVisemeIndex = visemeIndex;
        testWeight = weight;
        Debug.Log($"[LipSyncDriver] 测试模式: Viseme {visemeIndex}, Weight {weight}");
    }

    void LateUpdate()
    {
        // 测试模式：强制设置Blendshape
        if (testVisemeIndex >= 0 && headMesh != null)
        {
            int[] targets = visemeMapping.ToArray();
            if (testVisemeIndex < targets.Length && targets[testVisemeIndex] >= 0)
            {
                headMesh.SetBlendShapeWeight(targets[testVisemeIndex], testWeight);
            }
        }
    }

    #endregion

    void OnValidate()
    {
        // 在Inspector中修改时自动更新配置
        if (Application.isPlaying && morphTarget != null)
        {
            ConfigureComponents();
        }
    }
}

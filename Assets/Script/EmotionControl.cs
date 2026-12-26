using UnityEngine;
using AIAvatar.Core; // 引入Persona命名空间

/// <summary>
/// 情绪控制器 - 管理角色表情Blendshape
/// 基于PAD连续情绪模型（Pleasure-Arousal-Dominance）
/// 支持从AIPersona配置加载索引
///
/// 理论基础:
/// - Russell's Circumplex Model of Affect (1980)
///   愉悦度(pleasure)和唤醒度(arousal)构成环状情绪空间
///   参考: Russell, J.A. (1980). A circumplex model of affect.
///         Journal of Personality and Social Psychology, 39(6), 1161-1178.
///
/// - PAD Emotional State Model (Mehrabian, 1996)
///   增加支配度(dominance)维度，形成三维情绪空间
///   参考: Mehrabian, A. (1996). Pleasure-arousal-dominance:
///         A general framework for describing and measuring individual differences in temperament.
///         Current Psychology, 14(4), 261-292.
/// </summary>
public class EmotionControl : MonoBehaviour
{
    // === 连续情绪系统 (PAD模型) ===
    [Header("--- 连续情绪系统 (PAD模型) ---")]
    [Tooltip("启用连续情绪混合（否则使用离散情绪）")]
    public bool useContinuousEmotion = true;

    [Tooltip("当前情绪状态（运行时显示）")]
    public EmotionState currentEmotionState = EmotionState.Neutral;

    [Tooltip("目标情绪状态（内部使用）")]
    private EmotionState targetEmotionState = EmotionState.Neutral;

    // === Blendshape情绪映射配置 ===
    [Header("--- Blendshape情绪映射 (PAD权重) ---")]
    [Tooltip("每个Blendshape如何响应PAD值")]
    public EmotionBlendshapeMapping[] blendshapeMappings;

    // === 向后兼容：离散情绪索引 ===
    [Header("--- 离散情绪索引 (传统模式) ---")]
    public int smileBlendShapeIndex = 29; // 对应 happy
    public int sadBlendShapeIndex = 13;   // 对应 sad
    public int angryBlendShapeIndex = 6;  // 对应 angry
    [Tooltip("惊讶表情的Blendshape索引，请在Inspector中设置")]
    public int surpriseBlendShapeIndex = -1;   // 对应 surprise (-1表示未配置)

    // === 状态控制 ===
    [Header("--- 状态控制 (只读) ---")]
    public string currentEmotion = "neutral";

    // === 平滑过渡 ===
    [Header("--- 平滑设置 ---")]
    public float transitionSpeed = 10.0f;

    [HideInInspector] public SkinnedMeshRenderer headMesh;

    // 目标权重变量（离散模式）
    private float targetSmileWeight = 0.0f;
    private float targetSadWeight = 0.0f;
    private float targetAngryWeight = 0.0f;
    private float targetSurpriseWeight = 0.0f;

    void Start()
    {
        headMesh = GetComponent<SkinnedMeshRenderer>();
        if (headMesh == null)
        {
            Debug.LogError("[EmotionControl] 错误: 找不到 SkinnedMeshRenderer! 请检查是否挂载在正确的物体上");
            return;
        }

        // 初始化情绪状态为neutral（避免运行时表情异常）
        currentEmotionState = EmotionState.Neutral;
        targetEmotionState = EmotionState.Neutral;

        // 重置所有Blendshape到0
        if (headMesh.sharedMesh != null)
        {
            for (int i = 0; i < headMesh.sharedMesh.blendShapeCount; i++)
            {
                headMesh.SetBlendShapeWeight(i, 0);
            }
        }

        // 如果没有配置连续情绪映射，尝试自动配置
        if (useContinuousEmotion && (blendshapeMappings == null || blendshapeMappings.Length == 0))
        {
            Debug.Log("[EmotionControl] 尝试自动配置Blendshape映射...");
            AutoConfigureMappings();

            // 如果自动配置后仍然没有映射，禁用连续情绪模式
            if (blendshapeMappings == null || blendshapeMappings.Length == 0)
            {
                Debug.LogWarning("[EmotionControl] 自动配置失败，未检测到匹配的Blendshape。自动禁用连续情绪模式，使用传统离散模式。");
                useContinuousEmotion = false;
            }
            else
            {
                Debug.Log($"[EmotionControl] 自动配置成功，检测到{blendshapeMappings.Length}个Blendshape映射");
            }
        }
        else if (useContinuousEmotion && blendshapeMappings != null)
        {
            Debug.Log($"[EmotionControl] 使用已配置的Blendshape映射: {blendshapeMappings.Length}个");
        }

        // P0-BUG修复: 检查surprise索引是否已配置
        if (surpriseBlendShapeIndex < 0)
        {
            Debug.LogWarning("[EmotionControl] 警告: surpriseBlendShapeIndex 未设置! 请在Inspector中填入惊讶表情的Blendshape索引，或禁用surprise情绪");
        }

        // 检查Blendshape索引是否超出范围
        int blendShapeCount = headMesh.sharedMesh.blendShapeCount;
        ValidateBlendShapeIndex("smile", smileBlendShapeIndex, blendShapeCount);
        ValidateBlendShapeIndex("sad", sadBlendShapeIndex, blendShapeCount);
        ValidateBlendShapeIndex("angry", angryBlendShapeIndex, blendShapeCount);
        if (surpriseBlendShapeIndex >= 0)
            ValidateBlendShapeIndex("surprise", surpriseBlendShapeIndex, blendShapeCount);
    }

    // 辅助方法: 验证Blendshape索引有效性
    private void ValidateBlendShapeIndex(string emotionName, int index, int maxCount)
    {
        if (index < 0 || index >= maxCount)
        {
            Debug.LogError($"[EmotionControl] 错误: {emotionName}的Blendshape索引({index})超出范围(0-{maxCount-1})!");
        }
    }

    #region 连续情绪系统 (PAD模型)

    /// <summary>
    /// 设置连续情绪状态（PAD模型）
    /// 这是新的主要接口，支持0-1之间的任意强度
    /// </summary>
    /// <param name="state">PAD情感状态</param>
    public void SetEmotionState(EmotionState state)
    {
        targetEmotionState = state;
        currentEmotion = state.GetDominantLabel();
        currentEmotionState = state;

        Debug.Log($"[EmotionControl] 设置情绪: {state}");
    }

    /// <summary>
    /// 快捷方法：从离散情绪标签设置（自动转换为PAD值）
    /// 兼容旧系统，但使用连续情绪实现
    /// </summary>
    public void SetEmotionState(string emotionName)
    {
        EmotionState state = EmotionState.FromDiscrete(emotionName);
        SetEmotionState(state);
    }

    /// <summary>
    /// 设置情绪的强度（在基础情绪上调节）
    /// </summary>
    /// <param name="emotionName">基础情绪</param>
    /// <param name="intensity">强度 0-1</param>
    public void SetEmotionIntensity(string emotionName, float intensity)
    {
        EmotionState baseState = EmotionState.FromDiscrete(emotionName);
        EmotionState scaledState = baseState * Mathf.Clamp01(intensity);
        SetEmotionState(scaledState);
    }

    /// <summary>
    /// 混合两种情绪（如"有点开心又有点惊讶"）
    /// </summary>
    /// <param name="emotionA">第一种情绪</param>
    /// <param name="emotionB">第二种情绪</param>
    /// <param name="blend">混合比例 0=全是A, 1=全是B</param>
    public void SetBlendedEmotion(string emotionA, string emotionB, float blend)
    {
        EmotionState stateA = EmotionState.FromDiscrete(emotionA);
        EmotionState stateB = EmotionState.FromDiscrete(emotionB);

        EmotionState blended = stateA.LerpTowards(stateB, Mathf.Clamp01(blend));
        SetEmotionState(blended);
    }

    /// <summary>
    /// 自动配置日系模型的Blendshape映射
    /// 基于Russell's Circumplex Model的典型配置
    /// </summary>
    [ContextMenu("自动配置 - 日系模型PAD映射")]
    public void AutoConfigureMappings()
    {
        // 尝试获取headMesh（编辑器模式下可能没有）
        SkinnedMeshRenderer mesh = headMesh;
        if (mesh == null)
        {
            mesh = GetComponent<SkinnedMeshRenderer>();
        }
        if (mesh == null)
        {
            mesh = GetComponentInChildren<SkinnedMeshRenderer>();
        }

        if (mesh == null)
        {
            Debug.LogError("[EmotionControl] 无法自动配置: 找不到SkinnedMeshRenderer! 请将此脚本挂载在带有面部模型的GameObject上。");
            return;
        }

        headMesh = mesh;

        int blendShapeCount = mesh.sharedMesh.blendShapeCount;
        var mappings = new System.Collections.Generic.List<EmotionBlendshapeMapping>();

        // 检测并配置常见的日系模型Blendshape
        for (int i = 0; i < blendShapeCount; i++)
        {
            string name = mesh.sharedMesh.GetBlendShapeName(i).ToLower();
            var mapping = CreateMappingForBlendshape(name, i);
            if (mapping != null)
            {
                mappings.Add(mapping);
                Debug.Log($"[EmotionControl] 自动映射: {name} -> P={mapping.pleasureWeight:F1}, A={mapping.arousalWeight:F1}");
            }
        }

        blendshapeMappings = mappings.ToArray();
        Debug.Log($"[EmotionControl] 自动配置了{blendshapeMappings.Length}个Blendshape的PAD映射");

#if UNITY_EDITOR
        // 标记对象为已修改，确保配置被保存
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(gameObject);
            Debug.Log("[EmotionControl] 配置已保存，请保存场景（Ctrl+S）");
        }
#endif
    }

    /// <summary>
    /// 根据Blendshape名称创建PAD映射
    /// 基于Russell's Circumplex Model的典型情绪位置
    /// </summary>
    private EmotionBlendshapeMapping CreateMappingForBlendshape(string name, int index)
    {
        var mapping = new EmotionBlendshapeMapping
        {
            blendshapeName = name,
            blendshapeIndex = index,
            maxWeight = 100f
        };

        // 开心的表情（笑い、微笑等）
        if (name.Contains("笑") || name.Contains("happy") || name.Contains("smile") || name.Contains("にこ"))
        {
            mapping.emotionType = BlendshapeEmotionType.Happy;
            mapping.pleasureWeight = 1.0f;
            mapping.arousalWeight = 0.3f; // 开心默认中等唤醒
            return mapping;
        }

        // 悲伤的表情（垂れ目、悲しみ等）
        if (name.Contains("垂") || name.Contains("sad") || name.Contains("cry") || name.Contains("悲") || name.Contains("泣"))
        {
            mapping.emotionType = BlendshapeEmotionType.Sad;
            mapping.pleasureWeight = -1.0f;
            mapping.arousalWeight = -0.4f; // 悲伤通常低唤醒
            return mapping;
        }

        // 生气的表情（じと目、怒り等）
        if (name.Contains("じと") || name.Contains("angry") || name.Contains("mad") || name.Contains("怒") || name.Contains("厳"))
        {
            mapping.emotionType = BlendshapeEmotionType.Angry;
            mapping.pleasureWeight = -0.8f;
            mapping.arousalWeight = 0.7f; // 生气高唤醒
            mapping.dominanceWeight = 0.5f;
            return mapping;
        }

        // 惊讶的表情
        if (name.Contains("びっくり") || name.Contains("surprise") || name.Contains("惊"))
        {
            mapping.emotionType = BlendshapeEmotionType.Surprise;
            mapping.pleasureWeight = 0.2f;
            mapping.arousalWeight = 1.0f; // 惊讶极高唤醒
            return mapping;
        }

        // 眉毛动作
        if (name.Contains("眉") || name.Contains("eyebrow") || name.Contains("brow"))
        {
            mapping.emotionType = BlendshapeEmotionType.Eyebrow;
            // 眉毛通常配合其他情绪，这里设置默认值
            mapping.pleasureWeight = 0.3f;
            return mapping;
        }

        // 没有找到匹配的映射
        return null;
    }

    /// <summary>
    /// 更新连续情绪系统的Blendshape权重
    /// </summary>
    private void UpdateContinuousEmotion()
    {
        // 平滑插值当前情绪状态
        currentEmotionState = currentEmotionState.LerpTowards(targetEmotionState, Time.deltaTime * transitionSpeed);

        // 如果没有配置映射，重置所有Blendshape到0（避免异常表情）
        if (blendshapeMappings == null || blendshapeMappings.Length == 0)
        {
            // 可选：自动检测并配置
            if (headMesh != null && headMesh.sharedMesh != null)
            {
                // 重置所有Blendshape到0
                for (int i = 0; i < headMesh.sharedMesh.blendShapeCount; i++)
                {
                    headMesh.SetBlendShapeWeight(i, 0);
                }
            }
            return;
        }

        // 计算每个Blendshape的权重
        foreach (var mapping in blendshapeMappings)
        {
            if (mapping.blendshapeIndex < 0) continue;

            float targetWeight = mapping.CalculateWeight(currentEmotionState);
            float currentWeight = headMesh.GetBlendShapeWeight(mapping.blendshapeIndex);
            float newWeight = Mathf.Lerp(currentWeight, targetWeight, Time.deltaTime * transitionSpeed);

            headMesh.SetBlendShapeWeight(mapping.blendshapeIndex, newWeight);
        }
    }

    #endregion

    /// <summary>
    /// 从AIPersona加载情绪配置（新架构支持）
    /// </summary>
    /// <param name="persona">人设配置</param>
    public void LoadFromPersona(AIPersona persona)
    {
        if (persona == null || persona.emotionConfigurations == null)
        {
            Debug.LogWarning("[EmotionControl] 无法从Persona加载配置：配置为空");
            return;
        }

        foreach (var emotion in persona.emotionConfigurations)
        {
            if (emotion.blendshapeIndex < 0) continue;

            switch (emotion.emotionName.ToLower())
            {
                case "happy":
                    smileBlendShapeIndex = emotion.blendshapeIndex;
                    Debug.Log($"[EmotionControl] 从Persona加载: happy -> {emotion.blendshapeIndex} ({emotion.blendshapeName})");
                    break;
                case "sad":
                    sadBlendShapeIndex = emotion.blendshapeIndex;
                    Debug.Log($"[EmotionControl] 从Persona加载: sad -> {emotion.blendshapeIndex} ({emotion.blendshapeName})");
                    break;
                case "angry":
                    angryBlendShapeIndex = emotion.blendshapeIndex;
                    Debug.Log($"[EmotionControl] 从Persona加载: angry -> {emotion.blendshapeIndex} ({emotion.blendshapeName})");
                    break;
                case "surprise":
                    surpriseBlendShapeIndex = emotion.blendshapeIndex;
                    Debug.Log($"[EmotionControl] 从Persona加载: surprise -> {emotion.blendshapeIndex} ({emotion.blendshapeName})");
                    break;
            }
        }
    }
    
    // 设置情绪的入口函数 (ProjectOrchestrator / AIConversationAvatar 会调用这里)
    // 兼容旧系统，根据useContinuousEmotion自动选择实现方式
    public void SetEmotion(string emotionName)
    {
        // 如果使用连续情绪系统，转换为PAD值
        if (useContinuousEmotion)
        {
            SetEmotionState(emotionName);
            return;
        }

        // 否则使用传统的离散模式
        // 1. 清理字符串 (防错处理)
        if (string.IsNullOrEmpty(emotionName)) emotionName = "neutral";
        currentEmotion = emotionName.ToLower().Trim().Replace(".", "");

        // 2. 先把所有目标权重重置为 0 (默认回归中立)
        targetSmileWeight = 0.0f;
        targetSadWeight = 0.0f;
        targetAngryWeight = 0.0f;
        targetSurpriseWeight = 0.0f;

        // 3. 根据情绪，只激活对应的表情
        switch (currentEmotion)
        {
            case "happy":
                targetSmileWeight = 100.0f;
                break;
            case "sad":
                targetSadWeight = 100.0f;
                break;
            case "angry":
                targetAngryWeight = 100.0f;
                break;
            case "surprise":
                targetSurpriseWeight = 100.0f;
                break;
            case "neutral":
            default:
                // 全部保持为 0，即恢复默认脸
                break;
        }
    }

    // Update 每一帧都会被调用
    void Update()
    {
        if (headMesh == null) return;

        if (useContinuousEmotion)
        {
            // 使用连续情绪系统 (PAD模型)
            UpdateContinuousEmotion();
        }
        else
        {
            // 使用传统离散模式
            // 每一帧都进行平滑插值
            UpdateExpression(smileBlendShapeIndex, targetSmileWeight);
            UpdateExpression(sadBlendShapeIndex, targetSadWeight);
            UpdateExpression(angryBlendShapeIndex, targetAngryWeight);

            // P0-BUG修复: 只在surprise索引有效时更新
            if (surpriseBlendShapeIndex >= 0)
            {
                UpdateExpression(surpriseBlendShapeIndex, targetSurpriseWeight);
            }
        }
    }

    // 辅助函数：处理单个表情的平滑过渡
    private void UpdateExpression(int index, float targetWeight)
    {
        // 获取当前权重
        float currentWeight = headMesh.GetBlendShapeWeight(index);
        // 计算下一帧的权重 (Mathf.Lerp 实现从当前值到目标值的平滑过渡)
        float nextWeight = Mathf.Lerp(currentWeight, targetWeight, Time.deltaTime * transitionSpeed);
        // 应用权重
        headMesh.SetBlendShapeWeight(index, nextWeight);
    }

    #region 运行时测试 (Context Menu)

    [ContextMenu("测试 - 开心 (Happy)")]
    void TestHappy()
    {
        if (useContinuousEmotion)
            SetEmotionState(new EmotionState(0.8f, 0.6f, 0.3f));
        else
            SetEmotion("happy");
    }

    [ContextMenu("测试 - 难过 (Sad)")]
    void TestSad()
    {
        if (useContinuousEmotion)
            SetEmotionState(new EmotionState(-0.7f, -0.4f, -0.3f));
        else
            SetEmotion("sad");
    }

    [ContextMenu("测试 - 生气 (Angry)")]
    void TestAngry()
    {
        if (useContinuousEmotion)
            SetEmotionState(new EmotionState(-0.6f, 0.7f, 0.4f));
        else
            SetEmotion("angry");
    }

    [ContextMenu("测试 - 惊讶 (Surprise)")]
    void TestSurprise()
    {
        if (useContinuousEmotion)
            SetEmotionState(new EmotionState(0.2f, 0.9f, 0f));
        else
            SetEmotion("surprise");
    }

    [ContextMenu("测试 - 重置 (Neutral)")]
    void TestNeutral()
    {
        if (useContinuousEmotion)
            SetEmotionState(EmotionState.Neutral);
        else
            SetEmotion("neutral");
    }

    [ContextMenu("测试 - 50%强度开心")]
    void TestHalfHappy()
    {
        SetEmotionIntensity("happy", 0.5f);
    }

    [ContextMenu("测试 - 混合情绪 (70%开心+30%惊讶)")]
    void TestBlended()
    {
        SetBlendedEmotion("happy", "surprise", 0.3f);
    }

    #endregion
}
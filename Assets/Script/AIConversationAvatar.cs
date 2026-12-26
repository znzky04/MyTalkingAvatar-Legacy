using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using AIAvatar.Core;
using AIAvatar.Services;
using AIAvatar.Experiment;

namespace AIAvatar
{
    /// <summary>
    /// AI对话虚拟人统一入口组件
    /// 一键配置：挂载此组件并指定Persona和人脸模型即可
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [AddComponentMenu("AI Avatar/AI Conversation Avatar")]
    public class AIConversationAvatar : MonoBehaviour
    {
        [Header("--- 核心配置 ---")]
        [Tooltip("角色人设配置（可拖拽.asset文件）")]
        public AIPersona persona;

        [Tooltip("角色面部模型（SkinnedMeshRenderer）")]
        public SkinnedMeshRenderer faceMesh;

        [Header("--- 服务配置（可选，不填则使用默认）---")]
        [Tooltip("LLM服务提供者（不填则自动创建DeepSeek）")]
        public ScriptableObject llmProvider;

        [Tooltip("TTS服务提供者（不填则自动创建ElevenLabs）")]
        public ScriptableObject ttsProvider;

        [Header("--- 功能开关 ---")]
        [Tooltip("启用口型同步")]
        public bool enableLipSync = true;

        [Tooltip("启用眨眼")]
        public bool enableBlink = true;

        [Tooltip("启用头部Idle动画")]
        public bool enableHeadIdle = true;

        [Header("--- 实验模式（消融研究用）---")]
        [Tooltip("实验模式配置（用于论文对比实验）")]
        public ExperimentManager experimentManager = new ExperimentManager();

        [Header("--- 运行时状态（只读）---")]
        [SerializeField] private bool isProcessing = false;
        [SerializeField] private string currentLanguage = "English";

        // 内部组件引用
        private AudioSource audioSource;
        private EmotionControl emotionControl;
        private LipSyncDriver lipSyncDriver;
        private AutoBlink autoBlink;
        private HeadIdle headIdle;

        // 服务实例
        private ILLMProvider llmService;
        private ITTSProvider ttsService;
        private ISTTProvider sttService;

        // 对话历史
        private List<LLMMessage> chatHistory = new List<LLMMessage>();

        void Start()
        {
            InitializeComponents();
            InitializeServices();
        }

        /// <summary>
        /// 初始化所有子组件
        /// </summary>
        private void InitializeComponents()
        {
            // 获取或查找AudioSource
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            // 自动查找FaceMesh（如果未指定）
            if (faceMesh == null)
            {
                faceMesh = GetComponentInChildren<SkinnedMeshRenderer>();
                if (faceMesh != null)
                {
                    Debug.Log($"[AIConversationAvatar] 自动找到FaceMesh: {faceMesh.name}");
                }
            }

            // 初始化或获取EmotionControl
            emotionControl = GetComponent<EmotionControl>();
            if (emotionControl == null && faceMesh != null)
            {
                emotionControl = gameObject.AddComponent<EmotionControl>();
                emotionControl.headMesh = faceMesh;
                Debug.Log("[AIConversationAvatar] 自动添加EmotionControl");
            }

            // 初始化口型同步
            if (enableLipSync)
            {
                InitializeLipSync();
            }

            // 初始化眨眼
            if (enableBlink)
            {
                autoBlink = GetComponent<AutoBlink>();
                if (autoBlink == null)
                {
                    autoBlink = gameObject.AddComponent<AutoBlink>();
                    Debug.Log("[AIConversationAvatar] 自动添加AutoBlink");
                }
            }

            // 初始化头部Idle
            if (enableHeadIdle)
            {
                headIdle = GetComponent<HeadIdle>();
                if (headIdle == null)
                {
                    headIdle = gameObject.AddComponent<HeadIdle>();
                    Debug.Log("[AIConversationAvatar] 自动添加HeadIdle");
                }
            }

            // 如果配置了Persona，应用Persona设置
            if (persona != null)
            {
                ApplyPersonaConfig();
            }
        }

        /// <summary>
        /// 初始化口型同步系统
        /// </summary>
        private void InitializeLipSync()
        {
            // 优先使用Viseme模式（如果有OVRLipSync）
            lipSyncDriver = GetComponent<LipSyncDriver>();
            if (lipSyncDriver == null)
            {
                lipSyncDriver = gameObject.AddComponent<LipSyncDriver>();
            }

            lipSyncDriver.headMesh = faceMesh;
            lipSyncDriver.autoEnableOnPlay = true;

            // 如果有Persona配置，应用其口型映射
            if (persona != null && persona.visemeMapping.HasValidVowelMapping())
            {
                ConvertVisemeMapping(persona.visemeMapping, lipSyncDriver.visemeMapping);
                Debug.Log("[AIConversationAvatar] 已应用Persona的口型映射");
            }
        }

        /// <summary>
        /// 初始化AI服务（LLM/TTS）
        /// </summary>
        private void InitializeServices()
        {
            // 初始化LLM服务
            if (llmProvider is ILLMProvider)
            {
                llmService = llmProvider as ILLMProvider;
            }
            else
            {
                // 创建默认DeepSeek服务（需要配置API Key）
                var deepSeekProvider = ScriptableObject.CreateInstance<DeepSeekLLMProvider>();
                string apiKey = ApiKeyConfig.GetDeepSeekApiKey();
                deepSeekProvider.Initialize(apiKey);
                llmService = deepSeekProvider;
            }

            // 初始化TTS服务
            if (ttsProvider is ITTSProvider)
            {
                ttsService = ttsProvider as ITTSProvider;
            }
            else
            {
                // 创建默认ElevenLabs服务
                var elevenLabsProvider = ScriptableObject.CreateInstance<ElevenLabsTTSProvider>();
                string apiKey = ApiKeyConfig.GetElevenLabsApiKey();
                elevenLabsProvider.Initialize(apiKey);
                ttsService = elevenLabsProvider;
            }

            // 设置系统提示词
            if (persona != null && llmService != null)
            {
                string systemPrompt = BuildSystemPrompt();
                llmService.SetSystemPrompt(systemPrompt);
            }

            Debug.Log($"[AIConversationAvatar] 服务初始化完成: LLM={llmService?.ServiceName}, TTS={ttsService?.ServiceName}");
        }

        /// <summary>
        /// 构建系统提示词（基于Persona和语言）
        /// 支持连续情绪（PAD模型）或离散情绪标签
        /// </summary>
        private string BuildSystemPrompt()
        {
            if (persona == null) return "";

            // 根据Persona配置获取对应的提示词
            string prompt = persona.GetSystemPrompt();

            // 替换变量
            prompt = prompt.Replace("{language}", currentLanguage);
            prompt = prompt.Replace("{characterName}", persona.characterName);

            return prompt;
        }

        /// <summary>
        /// 应用Persona配置到各子系统
        /// </summary>
        private void ApplyPersonaConfig()
        {
            // 同步连续情绪设置
            if (emotionControl != null)
            {
                emotionControl.useContinuousEmotion = persona.useContinuousEmotion;
                Debug.Log($"[AIConversationAvatar] 情绪系统模式: {(persona.useContinuousEmotion ? "连续情绪(PAD)" : "离散情绪")}");

                // 如果启用连续情绪，尝试自动配置Blendshape映射
                if (persona.useContinuousEmotion && (emotionControl.blendshapeMappings == null || emotionControl.blendshapeMappings.Length == 0))
                {
                    emotionControl.AutoConfigureMappings();
                }
            }

            // 更新口型映射
            if (lipSyncDriver != null && persona.visemeMapping.HasValidVowelMapping())
            {
                ConvertVisemeMapping(persona.visemeMapping, lipSyncDriver.visemeMapping);
            }

            Debug.Log($"[AIConversationAvatar] 已应用Persona: {persona.characterName}");
        }

        /// <summary>
        /// 自动检测并配置所有Blendshape映射
        /// </summary>
        [ContextMenu("自动检测Blendshape映射")]
        public void AutoDetectBlendshapes()
        {
            if (faceMesh == null)
            {
                Debug.LogError("[AIConversationAvatar] 未设置faceMesh，无法自动检测");
                return;
            }

            // 如果Persona已配置，使用其检测方法
            if (persona != null)
            {
                persona.AutoDetectBlendshapeIndices(faceMesh);
                ApplyPersonaConfig();
            }
            else
            {
                // 直接检测口型
                if (lipSyncDriver != null)
                {
                    lipSyncDriver.AutoDetectVisemeIndices();
                }
            }

            Debug.Log("[AIConversationAvatar] Blendshape自动检测完成");
        }

        /// <summary>
        /// 触发一段对话（核心API）
        /// </summary>
        /// <param name="userInput">用户输入文本</param>
        public void TriggerDialogue(string userInput)
        {
            if (isProcessing)
            {
                Debug.LogWarning("[AIConversationAvatar] 正在处理中，请等待...");
                return;
            }

            StartCoroutine(RunAIPipeline(userInput));
        }

        /// <summary>
        /// 打断当前对话
        /// </summary>
        public void Interrupt()
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            // 重置表情到neutral
            emotionControl?.SetEmotion("neutral");

            isProcessing = false;
            Debug.Log("[AIConversationAvatar] 已打断当前对话");
        }

        /// <summary>
        /// 切换语言
        /// </summary>
        public void SetLanguage(string language)
        {
            currentLanguage = language;

            // 更新LLM的系统提示词
            if (llmService != null)
            {
                string systemPrompt = BuildSystemPrompt();
                llmService.SetSystemPrompt(systemPrompt);
            }

            Debug.Log($"[AIConversationAvatar] 语言切换为: {language}");
        }

        /// <summary>
        /// 切换Persona（运行时动态切换角色）
        /// </summary>
        public void SetPersona(AIPersona newPersona)
        {
            persona = newPersona;
            ApplyPersonaConfig();

            // 重置对话历史
            llmService?.ResetChatHistory();

            // 更新系统提示词
            if (llmService != null)
            {
                string systemPrompt = BuildSystemPrompt();
                llmService.SetSystemPrompt(systemPrompt);
            }

            Debug.Log($"[AIConversationAvatar] 已切换Persona: {newPersona.characterName}");
        }

        /// <summary>
        /// AI对话流程核心协程
        /// </summary>
        private IEnumerator RunAIPipeline(string userInput)
        {
            isProcessing = true;
            float t0 = Time.realtimeSinceStartup;

            // 1. 调用LLM获取回复
            string aiResponseText = "Error.";
            EmotionState aiEmotion = EmotionState.Neutral;  // 使用连续情绪状态

            bool llmComplete = false;
            string llmError = null;

            llmService.SendChatRequest(
                new List<LLMMessage> { new LLMMessage("user", userInput) },
                (response) =>
                {
                    // 解析响应（JSON格式）
                    ParseAIResponse(response, out aiResponseText, out aiEmotion);
                    llmComplete = true;
                },
                (error) =>
                {
                    llmError = error;
                    llmComplete = true;
                }
            );

            // 等待LLM响应
            while (!llmComplete)
            {
                yield return null;
            }

            if (llmError != null)
            {
                Debug.LogError($"[AIConversationAvatar] LLM错误: {llmError}");
                isProcessing = false;
                yield break;
            }

            // 2. 应用实验模式覆盖（消融研究用）
            // 注意：实验模式目前仍使用离散情绪标签，需要转换
            string emotionLabel = aiEmotion.GetDominantLabel();
            string voiceEmotion = emotionLabel;
            string faceEmotionLabel = emotionLabel;
            experimentManager.ApplyEmotionOverride(emotionLabel, out voiceEmotion, out faceEmotionLabel);

            // 将实验模式覆盖后的标签转换回PAD值
            EmotionState faceEmotion = EmotionState.FromDiscrete(faceEmotionLabel);

            // 3. 【AECE异步抢跑】如果不是传统同步模式，先触发表情
            float t_emo = 0;
            if (experimentManager.IsAsyncMode)
            {
                // 使用连续情绪设置
                emotionControl?.SetEmotionState(faceEmotion);
                t_emo = Time.realtimeSinceStartup;

                // 触发事件
                OnEmotionTriggered?.Invoke(faceEmotionLabel);
            }

            // 4. 调用TTS合成语音
            bool ttsComplete = false;
            AudioClip audioClip = null;
            string ttsError = null;

            string voiceId = persona?.GetVoiceId(currentLanguage);
            ttsService.SynthesizeSpeech(
                aiResponseText,
                voiceId,
                voiceEmotion,
                (clip) =>
                {
                    audioClip = clip;
                    ttsComplete = true;
                },
                (error) =>
                {
                    ttsError = error;
                    ttsComplete = true;
                }
            );

            // 等待TTS响应
            while (!ttsComplete)
            {
                yield return null;
            }

            if (ttsError != null)
            {
                Debug.LogError($"[AIConversationAvatar] TTS错误: {ttsError}");
                isProcessing = false;
                yield break;
            }

            // 5. 【传统同步模式】如果是同步模式，在这里触发表情
            if (!experimentManager.IsAsyncMode)
            {
                // 使用连续情绪设置
                emotionControl?.SetEmotionState(faceEmotion);
                t_emo = Time.realtimeSinceStartup;

                OnEmotionTriggered?.Invoke(faceEmotionLabel);
            }

            // 6. 播放音频
            if (audioClip != null)
            {
                audioSource.clip = audioClip;
                audioSource.Play();

                float t_audio = Time.realtimeSinceStartup;

                // 计算延迟指标
                float latencyEmo = (t_emo - t0) * 1000;
                float latencyAudio = (t_audio - t0) * 1000;
                float deltaT = latencyAudio - latencyEmo;

                Debug.Log($"[AIConversationAvatar] Delta T: {deltaT:F0}ms (表情延迟: {latencyEmo:F0}ms, 音频延迟: {latencyAudio:F0}ms)");

                // 触发事件
                OnAudioStarted?.Invoke(deltaT);

                // 等待音频播放完成
                yield return new WaitForSeconds(audioClip.length);
            }

            // 7. 重置表情
            emotionControl?.SetEmotionState(EmotionState.Neutral);

            isProcessing = false;
            OnDialogueComplete?.Invoke();
        }

        /// <summary>
        /// 解析AI响应（提取JSON中的文本和情绪）
        /// 支持连续情绪值（PAD模型）或离散情绪标签
        /// </summary>
        private void ParseAIResponse(string rawResponse, out string text, out EmotionState emotionState)
        {
            text = rawResponse;
            emotionState = EmotionState.Neutral;
            string emotionLabel = "neutral";

            try
            {
                // 提取JSON部分
                int jsonStart = rawResponse.IndexOf('{');
                int jsonEnd = rawResponse.LastIndexOf('}');

                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    string jsonString = rawResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
                    AIResponse aiResp = JsonUtility.FromJson<AIResponse>(jsonString);

                    if (!string.IsNullOrEmpty(aiResp.responseText))
                    {
                        text = aiResp.responseText;
                    }

                    // 优先尝试解析连续情绪值（PAD）
                    if (aiResp.pleasure != 0 || aiResp.arousal != 0)
                    {
                        // 使用连续情绪值
                        emotionState = new EmotionState(aiResp.pleasure, aiResp.arousal, aiResp.dominance);
                        Debug.Log($"[AIConversationAvatar] 解析到连续情绪: {emotionState}");
                    }
                    else if (!string.IsNullOrEmpty(aiResp.emotion))
                    {
                        // 回退到离散情绪标签
                        emotionLabel = aiResp.emotion.ToLower();
                        emotionState = EmotionState.FromDiscrete(emotionLabel);
                        Debug.Log($"[AIConversationAvatar] 解析到离散情绪: {emotionLabel} -> {emotionState}");
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[AIConversationAvatar] 解析AI响应失败: {e.Message}");
            }

            // 清理文本（移除Markdown等TTS不友好的格式）
            text = CleanTextForTTS(text);
        }

        /// <summary>
        /// 清理文本（移除括号内容、Markdown、格式前缀等）
        /// </summary>
        private string CleanTextForTTS(string rawText)
        {
            if (string.IsNullOrEmpty(rawText))
                return rawText;

            string cleaned = rawText;

            // 移除markdown代码块
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"```[\s\S]*?```", "");
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"`([^`]*)`", "$1");

            // 移除各种格式前缀（不区分大小写）
            string[] prefixesToRemove = new string[]
            {
                "respond text:",
                "response text:",
                "responseText:",
                "text:",
                "answer:",
                "reply:",
                "output:",
                "json:",
                "content:"
            };

            foreach (var prefix in prefixesToRemove)
            {
                if (cleaned.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    cleaned = cleaned.Substring(prefix.Length).Trim();
                }
            }

            // 移除各种括号内容
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\[.*?\]|\(.*?\)|\（.*?\）|\*.*?\*", "");

            // 移除markdown标题标记
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"^#+\s*", "");

            // 移除多余空白
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s+", " ");

            return cleaned.Trim();
        }

        #region 事件

        /// <summary>
        /// 当表情被触发时（用于UI反馈等）
        /// </summary>
        public System.Action<string> OnEmotionTriggered;

        /// <summary>
        /// 当音频开始播放时（参数为Delta T延迟）
        /// </summary>
        public System.Action<float> OnAudioStarted;

        /// <summary>
        /// 当对话完成时
        /// </summary>
        public System.Action OnDialogueComplete;

        #endregion

        #region 辅助方法

        /// <summary>
        /// 将AIPersona的VisemeMapping转换为LipSyncDriver的VisemeBlendShapeMapping
        /// </summary>
        private void ConvertVisemeMapping(AIAvatar.Core.VisemeMapping source, LipSyncDriver.VisemeBlendShapeMapping target)
        {
            target.aa = source.aa;
            target.ih = source.ih;
            target.ou = source.ou;
            target.E = source.E;
            target.oh = source.oh;
            target.PP = source.PP;
            target.FF = source.FF;
            target.TH = source.TH;
            target.DD = source.DD;
            target.kk = source.kk;
            target.CH = source.CH;
            target.SS = source.SS;
            target.nn = source.nn;
            target.RR = source.RR;
            target.sil = source.sil;
        }

        #endregion
    }
}

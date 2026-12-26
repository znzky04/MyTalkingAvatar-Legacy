using System;
using System.Collections.Generic;
using UnityEngine;
using AIAvatar.Services;

namespace AIAvatar.Core
{
    /// <summary>
    /// AI人设配置资产 - 存储角色的Prompt、声音、情绪映射等
    /// 支持多角色切换和社区分享
    /// </summary>
    [CreateAssetMenu(fileName = "New Persona", menuName = "AI Avatar/Persona Configuration")]
    public class AIPersona : ScriptableObject
    {
        [Header("基础信息")]
        [Tooltip("角色名称")]
        public string characterName = "AI Assistant";

        [Tooltip("角色描述（用于UI显示）")]
        [TextArea(2, 4)]
        public string description = "A helpful AI assistant";

        [Header("对话配置")]
        [Tooltip("使用连续情绪输出（PAD模型），否则使用离散情绪标签")]
        public bool useContinuousEmotion = true;

        [Tooltip("系统提示词（定义角色性格和行为）")]
        [TextArea(10, 25)]
        public string systemPrompt;

        [Tooltip("离散情绪系统提示词（向后兼容）")]
        [TextArea(5, 10)]
        public string discreteEmotionPrompt =
            "You are a vivid AI Virtual Human. Respond in natural, emotional way.\n" +
            "LANGUAGE: You must respond ONLY in {language}.\n" +
            "Choose emotion from: [happy, sad, angry, surprise, neutral].\n" +
            "Format: JSON with fields: responseText, emotion\n" +
            "CRITICAL: Return ONLY the JSON object, no other text, no markdown, no 'respond text:' prefix.\n" +
            "Example: {\"responseText\": \"Hello!\", \"emotion\": \"happy\"}";

        [Tooltip("连续情绪系统提示词（基于PAD模型）")]
        [TextArea(10, 20)]
        public string continuousEmotionPrompt =
            "You are a vivid AI Virtual Human with continuous emotional expression capabilities.\n\n" +
            "LANGUAGE INSTRUCTION (CRITICAL): You MUST respond ONLY in {language}. All text including responseText must be in {language}.\n\n" +
            "EMOTION THEORY (Russell's Circumplex Model + PAD Model):\n" +
            "- Pleasure (愉悦度): -1.0 (unpleasant) to +1.0 (pleasant)\n" +
            "  * Positive: happy, joyful, content, excited\n" +
            "  * Negative: sad, angry, afraid, disgusted\n" +
            "- Arousal (唤醒度): -1.0 (calm/sleepy) to +1.0 (excited/alert)\n" +
            "  * High: excited, surprised, angry, afraid\n" +
            "  * Low: relaxed, sad, bored, depressed\n" +
            "- Dominance (支配度): -1.0 (submissive) to +1.0 (dominant)\n" +
            "  * High: angry, confident, in control\n" +
            "  * Low: afraid, helpless, anxious\n\n" +
            "EXAMPLES:\n" +
            "- Happy and excited: {\"responseText\": \"Wow, that's amazing!\", \"pleasure\": 0.8, \"arousal\": 0.7, \"dominance\": 0.3}\n" +
            "- Slightly sad: {\"responseText\": \"Oh, I see...\", \"pleasure\": -0.5, \"arousal\": -0.3, \"dominance\": -0.2}\n" +
            "- Angry: {\"responseText\": \"That's unacceptable!\", \"pleasure\": -0.7, \"arousal\": 0.8, \"dominance\": 0.6}\n\n" +
            "OUTPUT FORMAT (STRICT):\n" +
            "Return ONLY a valid JSON object with these exact fields: responseText, pleasure, arousal, dominance\n" +
            "Rules:\n" +
            "1. NO markdown formatting (no ```json blocks)\n" +
            "2. NO explanatory text before or after the JSON\n" +
            "3. NO 'respond text:' or similar prefixes\n" +
            "4. ONLY the raw JSON object\n" +
            "5. responseText must contain ONLY the spoken dialogue in {language}";

        /// <summary>
        /// 获取当前应使用的系统提示词
        /// </summary>
        public string GetSystemPrompt()
        {
            return useContinuousEmotion ? continuousEmotionPrompt : discreteEmotionPrompt;
        }

        [Tooltip("支持的语言")]
        public List<string> supportedLanguages = new List<string> { "English", "Japanese", "Chinese" };

        [Header("语音配置")]
        [Tooltip("默认语言")]
        public string defaultLanguage = "English";

        [Tooltip("声音ID映射（语言 -> Voice ID）")]
        public List<VoiceMapping> voiceMappings = new List<VoiceMapping>
        {
            new VoiceMapping { language = "English", voiceId = "jGf6Nvwr7qkFPrcLThmD", description = "Bella (English)" },
            new VoiceMapping { language = "Japanese", voiceId = "lhTvHflPVOqgSWyuWQry", description = "Japanese Female" },
            new VoiceMapping { language = "Chinese", voiceId = "lhTvHflPVOqgSWyuWQry", description = "Chinese Female" }
        };

        [Header("情绪配置")]
        [Tooltip("情绪映射（情绪名称 -> Blendshape索引 + 语音参数）")]
        public List<EmotionConfiguration> emotionConfigurations = new List<EmotionConfiguration>
        {
            new EmotionConfiguration
            {
                emotionName = "happy",
                displayName = "开心",
                blendshapeIndex = -1, // 运行时自动检测
                blendshapeName = "笑い目",
                voiceStability = 0.3f,
                voiceStyle = 0.6f
            },
            new EmotionConfiguration
            {
                emotionName = "sad",
                displayName = "悲伤",
                blendshapeIndex = -1,
                blendshapeName = "垂れ目",
                voiceStability = 0.35f,
                voiceStyle = 0.3f
            },
            new EmotionConfiguration
            {
                emotionName = "angry",
                displayName = "生气",
                blendshapeIndex = -1,
                blendshapeName = "じと目",
                voiceStability = 0.3f,
                voiceStyle = 0.7f
            },
            new EmotionConfiguration
            {
                emotionName = "surprise",
                displayName = "惊讶",
                blendshapeIndex = -1,
                blendshapeName = "びっくり",
                voiceStability = 0.25f,
                voiceStyle = 0.8f
            },
            new EmotionConfiguration
            {
                emotionName = "neutral",
                displayName = "平静",
                blendshapeIndex = -1,
                blendshapeName = "",
                voiceStability = 0.7f,
                voiceStyle = 0.0f
            }
        };

        [Header("口型同步配置")]
        [Tooltip("音素Blendshape映射（针对日系模型优化）")]
        public VisemeMapping visemeMapping = new VisemeMapping();

        /// <summary>
        /// 获取指定语言的声音ID
        /// </summary>
        public string GetVoiceId(string language)
        {
            var mapping = voiceMappings.Find(v => v.language.Equals(language, StringComparison.OrdinalIgnoreCase));
            return mapping?.voiceId ?? voiceMappings[0].voiceId;
        }

        /// <summary>
        /// 获取情绪配置
        /// </summary>
        public EmotionConfiguration GetEmotionConfig(string emotionName)
        {
            var config = emotionConfigurations.Find(e => e.emotionName.Equals(emotionName, StringComparison.OrdinalIgnoreCase));
            return config ?? emotionConfigurations.Find(e => e.emotionName == "neutral");
        }

        /// <summary>
        /// 自动检测并更新Blendshape索引（基于当前模型的Blendshape名称）
        /// </summary>
        public void AutoDetectBlendshapeIndices(SkinnedMeshRenderer meshRenderer)
        {
            if (meshRenderer == null) return;

            // 检测情绪Blendshape
            foreach (var emotion in emotionConfigurations)
            {
                if (string.IsNullOrEmpty(emotion.blendshapeName)) continue;

                int index = FindBlendshapeIndex(meshRenderer, emotion.blendshapeName);
                if (index >= 0)
                {
                    emotion.blendshapeIndex = index;
                    Debug.Log($"[AIPersona] 检测到 '{emotion.emotionName}' 在索引 {index} ({emotion.blendshapeName})");
                }
            }

            // 检测口型Blendshape
            visemeMapping.AutoDetectFromMesh(meshRenderer);
        }

        private int FindBlendshapeIndex(SkinnedMeshRenderer meshRenderer, string name)
        {
            for (int i = 0; i < meshRenderer.sharedMesh.blendShapeCount; i++)
            {
                string blendshapeName = meshRenderer.sharedMesh.GetBlendShapeName(i);
                if (blendshapeName.Contains(name))
                {
                    return i;
                }
            }
            return -1;
        }
    }

    /// <summary>
    /// 声音映射（语言 -> Voice ID）
    /// </summary>
    [Serializable]
    public class VoiceMapping
    {
        public string language;
        public string voiceId;
        public string description;
    }

    /// <summary>
    /// 情绪配置（包含Blendshape索引和语音参数）
    /// </summary>
    [Serializable]
    public class EmotionConfiguration
    {
        public string emotionName;
        public string displayName;
        public int blendshapeIndex;
        public string blendshapeName;
        [Range(0f, 1f)] public float voiceStability;
        [Range(0f, 1f)] public float voiceStyle;
    }

    /// <summary>
    /// 音素映射（Viseme -> Blendshape索引）
    /// </summary>
    [Serializable]
    public class VisemeMapping
    {
        // 元音（针对日语模型：あいうえお）
        public int aa = -1;  // あ
        public int ih = -1;  // い
        public int ou = -1;  // う
        public int E = -1;   // え
        public int oh = -1;  // お

        // 辅音/其他
        public int PP = -1;  // 双唇音（ぺろっ、にやり等）
        public int FF = -1;  // 唇齿音
        public int TH = -1;  // 齿间音
        public int DD = -1;  // 舌尖音
        public int kk = -1;  // 舌根音
        public int CH = -1;  // 硬腭音
        public int SS = -1;  // 齿龈音
        public int nn = -1;  // 鼻音
        public int RR = -1;  // 卷舌音
        public int sil = -1; // 静音

        /// <summary>
        /// 从模型自动检测音素映射（日系模型专用）
        /// </summary>
        public void AutoDetectFromMesh(SkinnedMeshRenderer meshRenderer)
        {
            if (meshRenderer == null || meshRenderer.sharedMesh == null) return;

            for (int i = 0; i < meshRenderer.sharedMesh.blendShapeCount; i++)
            {
                string name = meshRenderer.sharedMesh.GetBlendShapeName(i);

                // 日语元音检测
                if (name.Contains("あ")) aa = i;
                else if (name.Contains("い")) ih = i;
                else if (name.Contains("う")) ou = i;
                else if (name.Contains("え")) E = i;
                else if (name.Contains("お")) oh = i;

                // 其他口型检测
                else if (name.Contains("にやり") || name.Contains("ぺろっ")) PP = i;
                // 注：name.Contains("口") 检测口型基础形状，当前版本暂不处理
            }

            Debug.Log($"[VisemeMapping] 自动检测完成：あ={aa}, い={ih}, う={ou}, え={E}, お={oh}");
        }

        /// <summary>
        /// 检查是否配置了基本的元音映射
        /// </summary>
        public bool HasValidVowelMapping()
        {
            return aa >= 0 && ih >= 0 && ou >= 0 && E >= 0 && oh >= 0;
        }
    }
}

using UnityEngine;

namespace AIAvatar.Core
{
    /// <summary>
    /// PAD情感状态模型
    /// 基于Mehrabian (1996)的Pleasure-Arousal-Dominance理论
    /// 提供连续的情绪空间表示，替代离散的情绪标签
    /// </summary>
    [System.Serializable]
    public struct EmotionState
    {
        [Range(-1f, 1f)]
        [Tooltip("愉悦度: -1=极不愉快, +1=极愉快")]
        public float pleasure;

        [Range(-1f, 1f)]
        [Tooltip("唤醒度: -1=平静/休眠, +1=极度兴奋")]
        public float arousal;

        [Range(-1f, 1f)]
        [Tooltip("支配度: -1=被支配/无助, +1=支配/掌控")]
        public float dominance;

        /// <summary>
        /// 构造一个情感状态
        /// </summary>
        public EmotionState(float pleasure, float arousal, float dominance = 0f)
        {
            this.pleasure = Mathf.Clamp(pleasure, -1f, 1f);
            this.arousal = Mathf.Clamp(arousal, -1f, 1f);
            this.dominance = Mathf.Clamp(dominance, -1f, 1f);
        }

        /// <summary>
        /// 从Russell's Circumplex Model角度构造（愉悦度+唤醒度）
        /// 参考: Russell, J.A. (1980). A circumplex model of affect
        /// </summary>
        public static EmotionState FromCircumplex(float pleasure, float arousal)
        {
            // 在环状模型中，dominance通常由pleasure和arousal推导
            // 高唤醒+高愉悦 = 高支配感（兴奋、开心）
            // 高唤醒+低愉悦 = 低支配感（焦虑、紧张）
            float dominance = pleasure * arousal;
            return new EmotionState(pleasure, arousal, dominance);
        }

        /// <summary>
        /// 从中性状态（原点）
        /// </summary>
        public static EmotionState Neutral => new EmotionState(0f, 0f, 0f);

        /// <summary>
        /// 预定义的离散情绪到PAD值的映射
        /// 用于向后兼容和快速设置
        /// </summary>
        public static EmotionState FromDiscrete(string emotionName)
        {
            switch (emotionName.ToLower())
            {
                // 基于Russell's Circumplex Model的经典位置
                case "happy":
                case "joy":
                    return new EmotionState(0.8f, 0.6f, 0.4f);    // 高愉悦，中等唤醒

                case "excited":
                case "excitement":
                    return new EmotionState(0.6f, 0.9f, 0.5f);    // 高愉悦，高唤醒

                case "content":
                case "relaxed":
                    return new EmotionState(0.6f, -0.4f, 0.2f);   // 高愉悦，低唤醒

                case "sad":
                case "sadness":
                    return new EmotionState(-0.7f, -0.4f, -0.3f); // 低愉悦，低唤醒

                case "depressed":
                    return new EmotionState(-0.8f, -0.6f, -0.5f); // 低愉悦，极低唤醒

                case "angry":
                case "anger":
                    return new EmotionState(-0.6f, 0.7f, 0.4f);   // 低愉悦，高唤醒，高支配

                case "afraid":
                case "fear":
                    return new EmotionState(-0.7f, 0.7f, -0.6f);  // 低愉悦，高唤醒，低支配

                case "surprise":
                case "surprised":
                    return new EmotionState(0.2f, 0.9f, 0f);      // 中等愉悦，极高唤醒

                case "disgust":
                    return new EmotionState(-0.6f, 0.3f, -0.2f);  // 低愉悦，中等唤醒

                case "neutral":
                default:
                    return Neutral;
            }
        }

        /// <summary>
        /// 在当前状态和另一个状态之间进行线性插值
        /// </summary>
        public EmotionState LerpTowards(EmotionState target, float t)
        {
            return new EmotionState(
                Mathf.Lerp(pleasure, target.pleasure, t),
                Mathf.Lerp(arousal, target.arousal, t),
                Mathf.Lerp(dominance, target.dominance, t)
            );
        }

        /// <summary>
        /// 计算与另一个情绪状态的距离（欧几里得距离）
        /// </summary>
        public float DistanceTo(EmotionState other)
        {
            float dp = pleasure - other.pleasure;
            float da = arousal - other.arousal;
            float dd = dominance - other.dominance;
            return Mathf.Sqrt(dp * dp + da * da + dd * dd);
        }

        /// <summary>
        /// 情绪强度（距离中性点的距离）
        /// </summary>
        public float Intensity => Mathf.Sqrt(pleasure * pleasure + arousal * arousal + dominance * dominance);

        /// <summary>
        /// 获取主导情绪标签（用于调试显示）
        /// </summary>
        public string GetDominantLabel()
        {
            if (Intensity < 0.2f) return "neutral";

            // 基于Russell's Circumplex Model的象限判断
            if (pleasure > 0)
            {
                if (arousal > 0.3f) return "excited/happy";
                if (arousal < -0.3f) return "content/relaxed";
                return "happy";
            }
            else
            {
                if (arousal > 0.3f) return arousal > dominance ? "angry" : "afraid";
                if (arousal < -0.3f) return "sad/depressed";
                return "unhappy";
            }
        }

        public override string ToString()
        {
            return $"[P={pleasure:F2}, A={arousal:F2}, D={dominance:F2}] {GetDominantLabel()}";
        }

        #region 运算符重载

        public static EmotionState operator +(EmotionState a, EmotionState b)
        {
            return new EmotionState(
                Mathf.Clamp(a.pleasure + b.pleasure, -1f, 1f),
                Mathf.Clamp(a.arousal + b.arousal, -1f, 1f),
                Mathf.Clamp(a.dominance + b.dominance, -1f, 1f)
            );
        }

        public static EmotionState operator *(EmotionState e, float scale)
        {
            return new EmotionState(
                e.pleasure * scale,
                e.arousal * scale,
                e.dominance * scale
            );
        }

        #endregion
    }

    /// <summary>
    /// 情绪配置映射 - 用于定义Blendshape如何响应PAD值
    /// </summary>
    [System.Serializable]
    public class EmotionBlendshapeMapping
    {
        [Tooltip("Blendshape名称（用于调试）")]
        public string blendshapeName;

        [Tooltip("Blendshape索引")]
        public int blendshapeIndex = -1;

        [Tooltip("此Blendshape主要表达的情绪类型")]
        public BlendshapeEmotionType emotionType;

        [Tooltip("愉悦度影响系数: 正值=开心时激活, 负值=不开心时激活")]
        [Range(-1f, 1f)]
        public float pleasureWeight = 0f;

        [Tooltip("唤醒度影响系数: 正值=兴奋时激活, 负值=平静时激活")]
        [Range(-1f, 1f)]
        public float arousalWeight = 0f;

        [Tooltip("支配度影响系数")]
        [Range(-1f, 1f)]
        public float dominanceWeight = 0f;

        [Tooltip("基础权重偏移")]
        [Range(-100f, 100f)]
        public float baseOffset = 0f;

        [Tooltip("最大激活权重")]
        [Range(0f, 100f)]
        public float maxWeight = 100f;

        /// <summary>
        /// 根据情感状态计算此Blendshape的目标权重
        /// </summary>
        public float CalculateWeight(EmotionState state)
        {
            float weightedSum =
                state.pleasure * pleasureWeight +
                state.arousal * arousalWeight +
                state.dominance * dominanceWeight;

            // 情绪强度阈值：当情绪接近neutral时，不激活Blendshape
            // 避免neutral状态下所有Blendshape都被设置为50%
            float emotionIntensity = state.Intensity;
            if (emotionIntensity < 0.15f)
            {
                return 0f; // 接近neutral时，权重为0
            }

            // 根据情绪强度缩放权重
            // 情绪越强，Blendshape激活程度越高
            float activationFactor = Mathf.Clamp01((emotionIntensity - 0.15f) / 0.85f);

            // 映射到0-100范围，考虑方向性
            // weightedSum范围是-1到1，映射到0-maxWeight
            float directionalWeight = (weightedSum + 1f) * 0.5f * maxWeight;

            // 最终权重 = 方向性权重 * 激活强度因子 + 基础偏移
            float finalWeight = directionalWeight * activationFactor + baseOffset;

            return Mathf.Clamp(finalWeight, 0f, 100f);
        }
    }

    /// <summary>
    /// Blendshape情绪类型
    /// </summary>
    public enum BlendshapeEmotionType
    {
        [Tooltip("开心/微笑")]
        Happy,

        [Tooltip("难过/悲伤")]
        Sad,

        [Tooltip("生气/愤怒")]
        Angry,

        [Tooltip("惊讶")]
        Surprise,

        [Tooltip("厌恶")]
        Disgust,

        [Tooltip("害怕")]
        Fear,

        [Tooltip("眉毛动作")]
        Eyebrow,

        [Tooltip("眼部动作")]
        Eye,

        [Tooltip("嘴巴动作")]
        Mouth,

        [Tooltip("其他")]
        Other
    }
}

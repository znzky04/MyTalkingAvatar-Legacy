using UnityEngine;

namespace AIAvatar.Experiment
{
    /// <summary>
    /// 实验模式类型（用于消融研究）
    /// </summary>
    public enum ExperimentMode
    {
        Normal_FullCongruence,   // 正常模式 (AECE - Ours): 异步抢跑
        Traditional_Synchronous, // 传统同步模式: 等音频下载完才一起触发
        No_Emotion_Flat,         // 无情感
        Mismatch_VoiceOnly,      // 仅声音有感情
        Mismatch_FaceOnly,       // 仅脸有表情
        Force_Conflict           // 冲突模式
    }

    /// <summary>
    /// 实验模式管理器 - 负责处理实验模式下的变量覆盖逻辑
    /// 将实验逻辑从核心流程中分离，便于产品化时移除
    /// </summary>
    [System.Serializable]
    public class ExperimentManager
    {
        [Tooltip("当前实验模式")]
        public ExperimentMode currentMode = ExperimentMode.Normal_FullCongruence;

        [Tooltip("冲突模式：强制声音情绪")]
        public string forceVoiceEmotion = "happy";

        [Tooltip("冲突模式：强制面部表情情绪")]
        public string forceFaceEmotion = "angry";

        /// <summary>
        /// 应用实验模式覆盖，返回处理后的情绪参数
        /// </summary>
        /// <param name="originalEmotion">原始情绪（来自LLM）</param>
        /// <param name="voiceEmotion">输出：用于TTS的声音情绪</param>
        /// <param name="faceEmotion">输出：用于Blendshape的面部表情情绪</param>
        public void ApplyEmotionOverride(string originalEmotion, out string voiceEmotion, out string faceEmotion)
        {
            voiceEmotion = originalEmotion;
            faceEmotion = originalEmotion;

            switch (currentMode)
            {
                case ExperimentMode.No_Emotion_Flat:
                    voiceEmotion = "neutral";
                    faceEmotion = "neutral";
                    break;

                case ExperimentMode.Mismatch_VoiceOnly:
                    // 声音有情感，脸部无表情
                    faceEmotion = "neutral";
                    break;

                case ExperimentMode.Mismatch_FaceOnly:
                    // 脸部有表情，声音无情感
                    voiceEmotion = "neutral";
                    break;

                case ExperimentMode.Force_Conflict:
                    // 强制冲突：声音和脸部情绪不同
                    voiceEmotion = forceVoiceEmotion;
                    faceEmotion = forceFaceEmotion;
                    break;
            }
        }

        /// <summary>
        /// 判断当前是否为异步模式（AECE机制）
        /// 异步模式下表情会在TTS下载完成前触发（抢跑）
        /// </summary>
        public bool IsAsyncMode
        {
            get { return currentMode != ExperimentMode.Traditional_Synchronous; }
        }

        /// <summary>
        /// 获取当前模式的中文描述（用于UI显示）
        /// </summary>
        public string GetModeDescription()
        {
            switch (currentMode)
            {
                case ExperimentMode.Normal_FullCongruence:
                    return "AECE异步模式";
                case ExperimentMode.Traditional_Synchronous:
                    return "传统同步模式";
                case ExperimentMode.No_Emotion_Flat:
                    return "无情感模式";
                case ExperimentMode.Mismatch_VoiceOnly:
                    return "仅声音有情感";
                case ExperimentMode.Mismatch_FaceOnly:
                    return "仅脸部有表情";
                case ExperimentMode.Force_Conflict:
                    return "强制冲突模式";
                default:
                    return currentMode.ToString();
            }
        }
    }
}

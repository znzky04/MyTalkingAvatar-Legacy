using System;
using System.Collections;
using UnityEngine;

namespace AIAvatar.Services
{
    /// <summary>
    /// TTS服务提供者接口
    /// 支持ElevenLabs、Azure等多种语音合成服务
    /// </summary>
    public interface ITTSProvider
    {
        /// <summary>
        /// 服务名称
        /// </summary>
        string ServiceName { get; }

        /// <summary>
        /// 初始化服务
        /// </summary>
        void Initialize(string apiKey);

        /// <summary>
        /// 合成语音
        /// </summary>
        /// <param name="text">要合成的文本</param>
        /// <param name="voiceId">声音ID</param>
        /// <param name="emotion">情绪（用于调整语音参数）</param>
        /// <param name="onComplete">回调：接收AudioClip</param>
        /// <param name="onError">回调：错误信息</param>
        IEnumerator SynthesizeSpeech(string text, string voiceId, string emotion, Action<AudioClip> onComplete, Action<string> onError);

        /// <summary>
        /// 设置默认声音ID
        /// </summary>
        void SetDefaultVoiceId(string voiceId);

        /// <summary>
        /// 获取语音参数（用于实验数据记录）
        /// </summary>
        VoiceParameters GetVoiceParameters(string emotion);
    }

    /// <summary>
    /// 语音参数结构
    /// </summary>
    [Serializable]
    public class VoiceParameters
    {
        public float stability = 0.7f;
        public float similarityBoost = 0.75f;
        public float style = 0.0f;

        /// <summary>
        /// 根据情绪获取ElevenLabs参数（基于Russell's Circumplex Model）
        /// 高愉悦度 → 低stability（更活泼）
        /// 高唤醒度 → 高style（更富有表现力）
        /// </summary>
        public static VoiceParameters FromEmotion(string emotion)
        {
            VoiceParameters vp = new VoiceParameters();

            switch (emotion.ToLower())
            {
                case "happy":
                    // 愉悦度高，唤醒度高
                    vp.stability = 0.3f;    // 低稳定性 = 更活泼
                    vp.style = 0.6f;        // 中上表现力
                    break;

                case "sad":
                    // 愉悦度低，唤醒度低
                    vp.stability = 0.35f;   // 低稳定性 = 更柔和
                    vp.style = 0.3f;        // 低表现力
                    break;

                case "angry":
                    // 愉悦度低，唤醒度高
                    vp.stability = 0.3f;    // 低稳定性 = 更激烈
                    vp.style = 0.7f;        // 高表现力
                    break;

                case "surprise":
                    // 中性愉悦度，高唤醒度
                    vp.stability = 0.25f;   // 最低稳定性 = 最不稳定
                    vp.style = 0.8f;        // 最高表现力
                    break;

                default: // neutral
                    // 中性
                    vp.stability = 0.7f;
                    vp.style = 0.0f;
                    break;
            }

            return vp;
        }
    }
}

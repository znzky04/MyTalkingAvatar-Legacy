using System;
using System.Collections;
using UnityEngine;

namespace AIAvatar.Services
{
    /// <summary>
    /// STT语音识别服务接口
    /// 支持ElevenLabs、Azure、OpenAI Whisper等
    /// </summary>
    public interface ISTTProvider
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
        /// 识别音频
        /// </summary>
        /// <param name="audioData">WAV格式的音频数据</param>
        /// <param name="onComplete">回调：识别文本</param>
        /// <param name="onError">回调：错误信息</param>
        IEnumerator RecognizeSpeech(byte[] audioData, Action<string> onComplete, Action<string> onError);

        /// <summary>
        /// 是否支持流式识别（未来扩展）
        /// </summary>
        bool SupportsStreaming { get; }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AIAvatar.Services
{
    /// <summary>
    /// LLM服务提供者接口
    /// 支持DeepSeek、OpenAI等多种大模型服务
    /// </summary>
    public interface ILLMProvider
    {
        /// <summary>
        /// 服务名称
        /// </summary>
        string ServiceName { get; }

        /// <summary>
        /// 初始化服务（设置API密钥等）
        /// </summary>
        void Initialize(string apiKey);

        /// <summary>
        /// 发送对话请求
        /// </summary>
        /// <param name="messages">对话历史</param>
        /// <param name="onComplete">回调：接收AI回复文本</param>
        /// <param name="onError">回调：错误信息</param>
        IEnumerator SendChatRequest(List<LLMMessage> messages, Action<string> onComplete, Action<string> onError);

        /// <summary>
        /// 重置对话历史
        /// </summary>
        void ResetChatHistory();

        /// <summary>
        /// 添加系统提示词
        /// </summary>
        void SetSystemPrompt(string prompt);
    }

    /// <summary>
    /// LLM消息结构
    /// </summary>
    [Serializable]
    public class LLMMessage
    {
        public string role;    // "system", "user", "assistant"
        public string content;

        public LLMMessage(string role, string content)
        {
            this.role = role;
            this.content = content;
        }
    }

    /// <summary>
    /// AI回复数据结构（包含文本和情绪）
    /// 支持离散情绪标签或连续PAD情绪值
    /// </summary>
    [Serializable]
    public class AIResponse
    {
        public string responseText;

        // 离散情绪标签（向后兼容）
        public string emotion;

        // 连续情绪值（PAD模型）
        // 参考: Russell's Circumplex Model + Mehrabian's PAD model
        [Range(-1f, 1f)]
        public float pleasure;   // 愉悦度: -1=极不愉快, +1=极愉快

        [Range(-1f, 1f)]
        public float arousal;    // 唤醒度: -1=平静, +1=兴奋

        [Range(-1f, 1f)]
        public float dominance;  // 支配度: -1=被支配, +1=支配
    }
}

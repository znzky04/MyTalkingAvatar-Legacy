using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace AIAvatar.Services
{
    /// <summary>
    /// DeepSeek LLM服务实现
    /// </summary>    [CreateAssetMenu(fileName = "DeepSeekProvider", menuName = "AI Avatar/Providers/DeepSeek")]
    public class DeepSeekLLMProvider : ScriptableObject, ILLMProvider
    {
        [SerializeField] private string apiKey;
        [SerializeField] private string modelName = "deepseek-chat";
        [SerializeField] private string apiUrl = "https://api.deepseek.com/chat/completions";

        private List<LLMMessage> chatHistory = new List<LLMMessage>();

        public string ServiceName => "DeepSeek";

        public void Initialize(string apiKey)
        {
            this.apiKey = apiKey;
        }

        public void SetSystemPrompt(string prompt)
        {
            chatHistory.Clear();
            chatHistory.Add(new LLMMessage("system", prompt));
        }

        public void ResetChatHistory()
        {
            // 保留system prompt，清除对话历史
            if (chatHistory.Count > 0 && chatHistory[0].role == "system")
            {
                string systemPrompt = chatHistory[0].content;
                chatHistory.Clear();
                chatHistory.Add(new LLMMessage("system", systemPrompt));
            }
            else
            {
                chatHistory.Clear();
            }
        }

        public IEnumerator SendChatRequest(List<LLMMessage> messages, Action<string> onComplete, Action<string> onError)
        {
            // 构建请求体
            DeepSeekRequest requestBody = new DeepSeekRequest
            {
                model = modelName,
                messages = messages
            };

            string jsonBody = JsonUtility.ToJson(requestBody);

            using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + apiKey);

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string jsonResponse = request.downloadHandler.text;
                    DeepSeekResponse response = JsonUtility.FromJson<DeepSeekResponse>(jsonResponse);

                    if (response.choices != null && response.choices.Count > 0)
                    {
                        string content = response.choices[0].message.content;
                        onComplete?.Invoke(content);
                    }
                    else
                    {
                        onError?.Invoke("Empty response from DeepSeek");
                    }
                }
                else
                {
                    onError?.Invoke($"DeepSeek API Error: {request.error}");
                }
            }
        }

        // 请求/响应数据结构
        [Serializable]
        private class DeepSeekRequest
        {
            public string model;
            public List<LLMMessage> messages;
        }

        [Serializable]
        private class DeepSeekResponse
        {
            public List<DeepSeekChoice> choices;
        }

        [Serializable]
        private class DeepSeekChoice
        {
            public DeepSeekMessage message;
        }

        [Serializable]
        private class DeepSeekMessage
        {
            public string role;
            public string content;
        }
    }
}

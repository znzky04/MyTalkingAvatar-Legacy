using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace AIAvatar.Services
{
    /// <summary>
    /// ElevenLabs TTS服务实现
    /// </summary>    [CreateAssetMenu(fileName = "ElevenLabsProvider", menuName = "AI Avatar/Providers/ElevenLabs")]
    public class ElevenLabsTTSProvider : ScriptableObject, ITTSProvider
    {
        [SerializeField] private string apiKey;
        [SerializeField] private string defaultVoiceId = "jGf6Nvwr7qkFPrcLThmD";
        [SerializeField] private string modelId = "eleven_multilingual_v2";

        private string apiUrlTemplate = "https://api.elevenlabs.io/v1/text-to-speech/{0}?output_format=mp3_44100_64";

        public string ServiceName => "ElevenLabs";

        public void Initialize(string apiKey)
        {
            this.apiKey = apiKey;
        }

        public void SetDefaultVoiceId(string voiceId)
        {
            this.defaultVoiceId = voiceId;
        }

        public VoiceParameters GetVoiceParameters(string emotion)
        {
            return VoiceParameters.FromEmotion(emotion);
        }

        public IEnumerator SynthesizeSpeech(string text, string voiceId, string emotion, Action<AudioClip> onComplete, Action<string> onError)
        {
            // 使用默认voiceId如果未指定
            if (string.IsNullOrEmpty(voiceId))
            {
                voiceId = defaultVoiceId;
            }

            // 构建API URL
            string apiUrl = string.Format(apiUrlTemplate, voiceId);

            // 获取语音参数
            VoiceParameters vp = VoiceParameters.FromEmotion(emotion);

            // 构建请求体
            ElevenLabsRequest requestBody = new ElevenLabsRequest
            {
                text = text,
                model_id = modelId,
                voice_settings = new VoiceSettings
                {
                    stability = vp.stability,
                    similarity_boost = vp.similarityBoost,
                    style = vp.style
                }
            };

            string jsonBody = JsonUtility.ToJson(requestBody);

            using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerAudioClip(request.uri, AudioType.MPEG);
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("xi-api-key", apiKey);

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    AudioClip clip = ((DownloadHandlerAudioClip)request.downloadHandler).audioClip;
                    onComplete?.Invoke(clip);
                }
                else
                {
                    onError?.Invoke($"ElevenLabs TTS Error: {request.error}");
                }
            }
        }

        // 请求数据结构
        [Serializable]
        private class ElevenLabsRequest
        {
            public string text;
            public string model_id;
            public VoiceSettings voice_settings;
        }

        [Serializable]
        private class VoiceSettings
        {
            public float stability;
            public float similarity_boost;
            public float style;
        }
    }
}

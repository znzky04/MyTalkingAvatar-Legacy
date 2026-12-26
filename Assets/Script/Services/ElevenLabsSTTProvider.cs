using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace AIAvatar.Services
{
    /// <summary>
    /// ElevenLabs STT服务实现（Scribe模型）
    /// </summary>    [CreateAssetMenu(fileName = "ElevenLabsSTTProvider", menuName = "AI Avatar/Providers/ElevenLabs STT")]
    public class ElevenLabsSTTProvider : ScriptableObject, ISTTProvider
    {
        [SerializeField] private string apiKey;
        [SerializeField] private string modelId = "scribe_v2";

        private string apiUrl = "https://api.elevenlabs.io/v1/speech-to-text";

        public string ServiceName => "ElevenLabs Scribe";
        public bool SupportsStreaming => false;

        public void Initialize(string apiKey)
        {
            this.apiKey = apiKey;
        }

        public IEnumerator RecognizeSpeech(byte[] audioData, Action<string> onComplete, Action<string> onError)
        {
            using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
            {
                WWWForm form = new WWWForm();
                form.AddBinaryData("file", audioData, "recording.wav", "audio/wav");
                form.AddField("model_id", modelId);

                request.uploadHandler = new UploadHandlerRaw(form.data);
                request.uploadHandler.contentType = form.headers["Content-Type"];
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("xi-api-key", apiKey);

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string jsonResponse = request.downloadHandler.text;
                    ElevenLabsSTTResponse response = JsonUtility.FromJson<ElevenLabsSTTResponse>(jsonResponse);
                    onComplete?.Invoke(response.text);
                }
                else
                {
                    onError?.Invoke($"ElevenLabs STT Error: {request.error}");
                }
            }
        }

        [Serializable]
        private class ElevenLabsSTTResponse
        {
            public string text;
        }
    }
}

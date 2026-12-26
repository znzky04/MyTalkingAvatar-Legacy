using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.Networking;
using System.IO;
using TMPro;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AIAvatar.Experiment; // 引入新的实验模块命名空间

// 实验模式枚举已移至 ExperimentManager.cs (AIAvatar.Experiment命名空间)
// 保留别名以保持兼容性
using ExperimentMode = AIAvatar.Experiment.ExperimentMode;

// --- 辅助类定义 ---
[System.Serializable] public class DeepSeekRequest { public string model = "deepseek-chat"; public List<DeepSeekMessage> messages = new List<DeepSeekMessage>(); }
[System.Serializable] public class DeepSeekResponse { public List<DeepSeekChoice> choices; }
[System.Serializable] public class DeepSeekChoice { public DeepSeekMessage message; }
[System.Serializable] public class DeepSeekMessage { public string role; public string content; }
[System.Serializable] public class ElevenLabsSTTResponse { public string text; }
[System.Serializable] public class AiResponse { public string responseText; public string emotion; }

[System.Serializable]
public class ElevenLabsTTSRequest
{
    public string text;
    public string model_id;
    public VoiceSettings voice_settings;
}
[System.Serializable]
public class VoiceSettings
{
    public float stability;
    public float similarity_boost;
    public float style;
}

public enum LipSyncMode
{
    None,           // 无口型同步
    VolumeBased,    // 基于音量（简单）
    VisemeBased     // 基于音素（精准，使用OVRLipSync）
}

[RequireComponent(typeof(AudioSource))]
public class ProjectOrchestrator : MonoBehaviour
{
    [Header("--- API 密钥 ---")]
    [Tooltip("密钥来源: Inspector(场景内) 或 ConfigFile(配置文件)")]
    public bool useConfigFileForKeys = true; // true = 从配置文件读取，false = 使用下方字段
    [Tooltip("ElevenLabs API密钥 - 仅在useConfigFileForKeys=false时使用")]
    public string elevenLabsApiKey;
    [Tooltip("DeepSeek API密钥 - 仅在useConfigFileForKeys=false时使用")]
    public string deepSeekApiKey; 

    [Header("--- 场景组件 ---")]
    public AudioSource audioSource;
    public EmotionControl emotionControlScript;
    public UIOverlayManager uiOverlay; // <--- 新增：UI 监视器引用

    [Header("模式 A: 文本输入")]
    public TMP_InputField textInputField; 
    public Button textSpeakButton;    
    [Header("模式 B: 语音输入")]
    public Button voiceRecordButton;  
    public TextMeshProUGUI voiceRecordButtonText; 
    [Header("--- 功能开关 ---")]
    public Toggle modeToggle; 
    public TMP_Dropdown languageDropdown; 

    [Header("--- 实验控制 (Ablation Study) ---")]
    [Tooltip("实验模式管理器 - 用于消融研究的各种对比模式")]
    public ExperimentManager experimentManager = new ExperimentManager();

    // 兼容性属性：保持旧代码可以访问 currentMode
    public ExperimentMode currentMode
    {
        get { return experimentManager.currentMode; }
        set { experimentManager.currentMode = value; }
    }

    // 兼容性属性：Force emotions
    public string forceVoiceEmotion
    {
        get { return experimentManager.forceVoiceEmotion; }
        set { experimentManager.forceVoiceEmotion = value; }
    }

    public string forceFaceEmotion
    {
        get { return experimentManager.forceFaceEmotion; }
        set { experimentManager.forceFaceEmotion = value; }
    }

    [Header("--- 口型同步配置 ---")]
    [Tooltip("口型同步模式: None=无, VolumeBased=音量驱动(简单), VisemeBased=音素驱动(精准/需配置)")]
    public LipSyncMode lipSyncMode = LipSyncMode.VisemeBased;
    [Tooltip("角色的SkinnedMeshRenderer（用于口型同步），如为空将自动查找")]
    public SkinnedMeshRenderer characterHeadMesh;
    [Tooltip("仅在VisemeBased模式下使用: 角色的LipSyncDriver组件")]
    public LipSyncDriver lipSyncDriver;

    [Header("--- 声线配置 ---")]
    [Tooltip("英语声线ID - 默认: Bella (jGf6Nvwr7qkFPrcLThmD)")]
    public string englishVoiceId = "jGf6Nvwr7qkFPrcLThmD";
    [Tooltip("日语声线ID - 默认: 日语女声 (lhTvHflPVOqgSWyuWQry)")]
    public string japaneseVoiceId = "lhTvHflPVOqgSWyuWQry";
    [Tooltip("中文声线ID - 默认与日语相同 (lhTvHflPVOqgSWyuWQry)，如需更换可在Inspector修改")]
    public string chineseVoiceId = "lhTvHflPVOqgSWyuWQry"; // 默认与日语共用同一声线 

    private string elevenLabsTTSApiUrl = "https://api.elevenlabs.io/v1/text-to-speech/{0}?output_format=mp3_44100_64";
    private string elevenLabsSTTApiUrl = "https://api.elevenlabs.io/v1/speech-to-text"; 
    private string deepSeekApiUrl = "https://api.deepseek.com/chat/completions";
    
    private string currentVoiceId; 
    private string currentLanguage = "English"; 
    private bool isChatbotMode = true; 
    private AudioClip recording;
    private bool isRecording = false;
    private string logFilePath; // 日志路径

    private List<DeepSeekMessage> chatHistory = new List<DeepSeekMessage>();

    void Start()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (emotionControlScript == null) emotionControlScript = GetComponent<EmotionControl>();
        if (voiceRecordButtonText == null && voiceRecordButton != null)
            voiceRecordButtonText = voiceRecordButton.GetComponentInChildren<TextMeshProUGUI>();

        // P0-BUG修复: 初始化API密钥
        InitializeApiKeys();

        logFilePath = Path.Combine(Application.dataPath, "../Experiment_Latency_Log.csv");
        if (!File.Exists(logFilePath))
        {
            File.WriteAllText(logFilePath, "Time,Mode,Input,Emotion,Latency_Emo(ms),Latency_Audio(ms),Delta_T(ms)\n");
        }

        if (modeToggle != null) { isChatbotMode = modeToggle.isOn; modeToggle.onValueChanged.AddListener(OnModeToggleChanged); }
        if (languageDropdown != null) {
            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(new List<string> { "英语 (English)", "日语 (日本語)", "中文 (Chinese)" }); 
            languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            OnLanguageChanged(0); 
        }
        if (textSpeakButton != null) textSpeakButton.onClick.AddListener(OnTextSpeakClicked);

        // 初始化口型同步系统
        InitializeLipSync();
    }

    /// <summary>
    /// 初始化口型同步系统
    /// </summary>
    private void InitializeLipSync()
    {
        if (lipSyncMode == LipSyncMode.None) return;

        // 如果未指定角色头部模型，尝试自动查找
        if (characterHeadMesh == null && emotionControlScript != null)
        {
            characterHeadMesh = emotionControlScript.GetComponent<SkinnedMeshRenderer>();
        }

        if (lipSyncMode == LipSyncMode.VisemeBased)
        {
            // 获取或添加LipSyncDriver
            lipSyncDriver = GetComponent<LipSyncDriver>();
            if (lipSyncDriver == null)
            {
                lipSyncDriver = gameObject.AddComponent<LipSyncDriver>();
                Debug.Log("[ProjectOrchestrator] 自动添加了LipSyncDriver组件");
            }

            // 配置LipSyncDriver
            lipSyncDriver.headMesh = characterHeadMesh;
            lipSyncDriver.autoEnableOnPlay = true;

            // 重新初始化LipSyncDriver（确保OVRLipSync组件正确配置）
            lipSyncDriver.Reinitialize();

            // 如果Blendshape映射未配置，提示用户
            if (lipSyncDriver.visemeMapping.aa < 0 && lipSyncDriver.visemeMapping.ih < 0)
            {
                Debug.Log("[ProjectOrchestrator] 口型Blendshape映射未配置，请在Inspector中设置或使用AutoDetect功能");
            }
            else
            {
                Debug.Log("[ProjectOrchestrator] VisemeBased口型同步已配置，映射状态：aa=" + lipSyncDriver.visemeMapping.aa + ", ih=" + lipSyncDriver.visemeMapping.ih);
            }
        }
        else if (lipSyncMode == LipSyncMode.VolumeBased)
        {
            // 简单的音量驱动口型同步
            LipSyncSimple volumeLipSync = GetComponent<LipSyncSimple>();
            if (volumeLipSync == null)
            {
                volumeLipSync = gameObject.AddComponent<LipSyncSimple>();
            }
            volumeLipSync.headMesh = characterHeadMesh;
            Debug.Log("[ProjectOrchestrator] 使用音量驱动口型同步");
        }
    }

    /// <summary>
    /// 自动检测并配置口型Blendshape映射
    /// </summary>
    public void AutoDetectLipSyncMapping()
    {
        if (lipSyncDriver != null)
        {
            lipSyncDriver.AutoDetectVisemeIndices();
        }
        else
        {
            Debug.LogWarning("[ProjectOrchestrator] 请先设置口型同步模式为VisemeBased");
        }
    }

    /// <summary>
    /// P0-BUG修复: 初始化API密钥，支持配置文件和Inspector两种方式
    /// </summary>
    private void InitializeApiKeys()
    {
        if (useConfigFileForKeys)
        {
            // 尝试从配置文件读取
            string configElevenLabs = ApiKeyConfig.GetElevenLabsApiKey();
            string configDeepSeek = ApiKeyConfig.GetDeepSeekApiKey();

            if (!string.IsNullOrEmpty(configElevenLabs) && !configElevenLabs.Contains("YOUR_"))
            {
                elevenLabsApiKey = configElevenLabs;
                Debug.Log("[ProjectOrchestrator] 已从配置文件加载ElevenLabs API密钥");
            }
            else
            {
                Debug.LogWarning("[ProjectOrchestrator] 配置文件中的ElevenLabs密钥无效，请在Inspector中配置或创建配置文件\n" +
                    "配置文件路径: " + ApiKeyConfig.GetConfigPath());
            }

            if (!string.IsNullOrEmpty(configDeepSeek) && !configDeepSeek.Contains("YOUR_"))
            {
                deepSeekApiKey = configDeepSeek;
                Debug.Log("[ProjectOrchestrator] 已从配置文件加载DeepSeek API密钥");
            }
            else
            {
                Debug.LogWarning("[ProjectOrchestrator] 配置文件中的DeepSeek密钥无效，请在Inspector中配置或创建配置文件");
            }

            // 如果配置文件不存在，创建模板
            if (!ApiKeyConfig.ConfigExists())
            {
                ApiKeyConfig.CreateConfigTemplate();
            }
        }
        else
        {
            // 使用Inspector中设置的密钥
            if (string.IsNullOrEmpty(elevenLabsApiKey))
            {
                Debug.LogError("[ProjectOrchestrator] ElevenLabs API密钥未设置! 请在Inspector中配置或启用useConfigFileForKeys");
            }
            if (string.IsNullOrEmpty(deepSeekApiKey))
            {
                Debug.LogError("[ProjectOrchestrator] DeepSeek API密钥未设置! 请在Inspector中配置或启用useConfigFileForKeys");
            }
        }

    }

    public void OnModeToggleChanged(bool newMode) { isChatbotMode = newMode; }

    public void OnLanguageChanged(int index)
    {
        if (index == 0) { currentVoiceId = englishVoiceId; currentLanguage = "English"; }
        else if (index == 1) { currentVoiceId = japaneseVoiceId; currentLanguage = "Japanese"; }
        else if (index == 2) {
            currentVoiceId = chineseVoiceId;
            currentLanguage = "Chinese";
        }

        elevenLabsTTSApiUrl = $"https://api.elevenlabs.io/v1/text-to-speech/{currentVoiceId}?output_format=mp3_44100_64";
        ResetChatHistory();
    }

    private void ResetChatHistory()
    {
        chatHistory.Clear();
        string systemPrompt = 
            $"You are a vivid AI Virtual Human. Respond in **{currentLanguage}**." +
            $"Choose emotion from: [happy, sad, angry, surprise, neutral]." +
            $"Format: JSON {{\"responseText\": \"...\", \"emotion\": \"...\"}}." +
            $"Constraint: 'responseText' must be CLEAN spoken words only.";
        chatHistory.Add(new DeepSeekMessage { role = "system", content = systemPrompt });
    }

    public void OnTextSpeakClicked()
    {
        if (string.IsNullOrEmpty(textInputField.text)) return;
        SetUIInteractable(false, "Thinking...");
        StartCoroutine(RunFullAIPipeline(textInputField.text));
    }

    public void OnPointerDown()
    {
        if (isRecording) return; isRecording = true;
        recording = Microphone.Start(null, false, 10, 44100);
        SetUIInteractable(false, "Listening..."); 
    }

    public void OnPointerUp()
    {
        if (!isRecording) return; isRecording = false; Microphone.End(null);
        if (voiceRecordButtonText != null) voiceRecordButtonText.text = "Transcribing...";
        StartCoroutine(RunSTTThenPipeline(recording));
    }

    private IEnumerator RunSTTThenPipeline(AudioClip userAudioClip)
    {
        byte[] userAudioWav = WavSaver.Save(userAudioClip);
        using (UnityWebRequest request = new UnityWebRequest(elevenLabsSTTApiUrl, "POST"))
        {
            WWWForm form = new WWWForm();
            form.AddBinaryData("file", userAudioWav, "user_recording.wav", "audio/wav");
            form.AddField("model_id", "scribe_v2"); 
            request.uploadHandler = new UploadHandlerRaw(form.data);
            request.uploadHandler.contentType = form.headers["Content-Type"];
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("xi-api-key", elevenLabsApiKey);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) {
                ElevenLabsSTTResponse response = JsonUtility.FromJson<ElevenLabsSTTResponse>(request.downloadHandler.text);
                Debug.Log("--- [STT] result: " + response.text);
                StartCoroutine(RunFullAIPipeline(response.text));
            } else {
                Debug.LogError("--- [STT] failed: " + request.error);
                SetUIInteractable(true, "Hold to Speak"); 
            }
        }
    }

    private IEnumerator RunFullAIPipeline(string userInputText)
    {
        // <--- 新增 UI 监视器初始化逻辑 --->
        if (uiOverlay != null) 
        {
            uiOverlay.ResetUI(); 
            uiOverlay.SetModeDisplay(experimentManager.GetModeDescription());
        }

        float t0 = Time.realtimeSinceStartup;
        string aiResponseText = "Error.";
        string aiEmotion = "neutral";

        if (isChatbotMode)
        {
            chatHistory.Add(new DeepSeekMessage { role = "user", content = userInputText });
            DeepSeekRequest deepSeekRequest = new DeepSeekRequest();
            deepSeekRequest.messages = chatHistory;
            string deepSeekJson = JsonUtility.ToJson(deepSeekRequest);

            using (UnityWebRequest request = new UnityWebRequest(deepSeekApiUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(deepSeekJson);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + deepSeekApiKey);

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string jsonResponse = request.downloadHandler.text;
                    DeepSeekResponse response = JsonUtility.FromJson<DeepSeekResponse>(jsonResponse);
                    string rawAiResponse = response.choices[0].message.content;
                    
                    Debug.Log("--- [LLM] 原始返回: " + rawAiResponse);
                    chatHistory.Add(new DeepSeekMessage { role = "assistant", content = rawAiResponse });

                    try {
                        int jsonStart = rawAiResponse.IndexOf('{');
                        int jsonEnd = rawAiResponse.LastIndexOf('}');
                        if (jsonStart >= 0 && jsonEnd > jsonStart) {
                            string jsonString = rawAiResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
                            AiResponse aiResp = JsonUtility.FromJson<AiResponse>(jsonString);
                            aiResponseText = aiResp.responseText; 
                            aiEmotion = aiResp.emotion; 
                        } else { aiResponseText = rawAiResponse; }
                    } catch { aiResponseText = rawAiResponse; }
                } else {
                    Debug.LogError("--- [LLM] failed: " + request.error);
                    chatHistory.RemoveAt(chatHistory.Count - 1);
                }
            }
            aiResponseText = CleanTextForTTS(aiResponseText);
        }
        else 
        {
            aiResponseText = userInputText;
            aiEmotion = "neutral";
        }

        // --- 实验模式过滤逻辑 ---
        // 使用新的 ExperimentManager 处理实验模式覆盖
        string finalVoiceEmotion, finalFaceEmotion;
        experimentManager.ApplyEmotionOverride(aiEmotion, out finalVoiceEmotion, out finalFaceEmotion);

        // --- 核心变量：表情计时点 ---
        float t_emo = 0;
        float latencyEmoMs = 0;

        // 【异步触发分支】如果是正常模式（AECE），现在就触发表情（抢跑）
        if (experimentManager.IsAsyncMode)
        {
            emotionControlScript.SetEmotion(finalFaceEmotion);
            t_emo = Time.realtimeSinceStartup;
            latencyEmoMs = (t_emo - t0) * 1000;

            // <--- 新增 UI 监视器表情触发提示 --->
            if (uiOverlay != null) uiOverlay.TriggerEmotionVisual(finalFaceEmotion);
        }

        // --- TTS 合成过程 (ElevenLabs) ---
        float stability = 0.7f; float style = 0.0f;
        switch (finalVoiceEmotion.ToLower()) {
            case "happy":    stability = 0.3f; style = 0.6f; break;
            case "sad":      stability = 0.35f; style = 0.3f; break;
            case "angry":    stability = 0.3f; style = 0.7f; break;
            case "surprise": stability = 0.25f; style = 0.8f; break;
        }

        ElevenLabsTTSRequest ttsRequest = new ElevenLabsTTSRequest();
        ttsRequest.text = aiResponseText;
        ttsRequest.model_id = "eleven_multilingual_v2";
        ttsRequest.voice_settings = new VoiceSettings { stability = stability, similarity_boost = 0.75f, style = style };
        string elevenLabsJson = JsonUtility.ToJson(ttsRequest);

        using (UnityWebRequest request = new UnityWebRequest(elevenLabsTTSApiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(elevenLabsJson);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerAudioClip(request.uri, AudioType.MPEG);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("xi-api-key", elevenLabsApiKey);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) {
                AudioClip clip = ((DownloadHandlerAudioClip)request.downloadHandler).audioClip;
                
                // 【同步触发分支】如果是传统模式，直到这里音频下载完了才触发表情
                if (!experimentManager.IsAsyncMode)
                {
                    emotionControlScript.SetEmotion(finalFaceEmotion);
                    t_emo = Time.realtimeSinceStartup;
                    latencyEmoMs = (t_emo - t0) * 1000;

                    // <--- 新增 UI 监视器表情触发提示 (同步分支) --->
                    if (uiOverlay != null) uiOverlay.TriggerEmotionVisual(finalFaceEmotion);
                }

                if (clip != null) {
                    audioSource.clip = clip;
                    audioSource.Play();

                    // <--- 新增 UI 监视器音频播放提示 --->
                    if (uiOverlay != null) uiOverlay.TriggerAudioVisual();
                    
                    float t_audio = Time.realtimeSinceStartup;
                    float latencyAudioMs = (t_audio - t0) * 1000;
                    float deltaT = latencyAudioMs - latencyEmoMs;

                    // <--- 新增 UI 监视器延迟数据更新 --->
                    if (uiOverlay != null) uiOverlay.UpdateDeltaT(deltaT);

                    string logEntry = $"{System.DateTime.Now:HH:mm:ss},{experimentManager.currentMode},\"{userInputText}\",{finalFaceEmotion},{latencyEmoMs:F2},{latencyAudioMs:F2},{deltaT:F2}\n";
                    File.AppendAllText(logFilePath, logEntry);
                    Debug.Log($"--- [Data Logged] Mode: {currentMode}, Delta T: {deltaT:F0}ms ---");
                }
            } else {
                Debug.LogError("--- [TTS] failed: " + request.error);
            }
        }
        SetUIInteractable(true, "Hold to Speak");
    }

    private string CleanTextForTTS(string rawText)
    {
        string cleaned = Regex.Replace(rawText, @"\[.*?\]|\(.*?\)|\（.*?\）|\*.*?\*", "");
        return cleaned.Trim();
    }

    private void SetUIInteractable(bool interactable, string voiceButtonText)
    {
        if (textSpeakButton != null) textSpeakButton.interactable = interactable;
        if (voiceRecordButton != null) voiceRecordButton.interactable = interactable;
        if (textInputField != null) textInputField.interactable = interactable;
        if (languageDropdown != null) languageDropdown.interactable = interactable;
        if (modeToggle != null) modeToggle.interactable = interactable;
        if (voiceRecordButtonText != null) voiceRecordButtonText.text = voiceButtonText;
    }

    #region 便捷配置方法（新架构）

    /// <summary>
    /// 一键自动配置整个系统（用于快速初始化）
    /// </summary>
    [ContextMenu("一键自动配置")]
    public void AutoConfigure()
    {
        Debug.Log("[ProjectOrchestrator] 开始自动配置...");

        // 1. 查找必要组件
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (emotionControlScript == null)
        {
            emotionControlScript = GetComponent<EmotionControl>();
            if (emotionControlScript == null)
            {
                emotionControlScript = gameObject.AddComponent<EmotionControl>();
                Debug.Log("[AutoConfig] 自动添加 EmotionControl");
            }
        }

        // 2. 自动查找FaceMesh
        if (characterHeadMesh == null)
        {
            characterHeadMesh = GetComponentInChildren<SkinnedMeshRenderer>();
            if (characterHeadMesh != null)
            {
                Debug.Log($"[AutoConfig] 自动找到 FaceMesh: {characterHeadMesh.name}");
                emotionControlScript.headMesh = characterHeadMesh;
            }
        }

        // 3. 自动检测情绪Blendshape索引（日系模型）
        AutoDetectEmotionBlendshapes();

        // 4. 自动配置口型同步
        InitializeLipSync();
        if (lipSyncMode == LipSyncMode.VisemeBased && lipSyncDriver != null)
        {
            // 确保FaceMesh已传递给LipSyncDriver
            lipSyncDriver.headMesh = characterHeadMesh;
            // 重新初始化以配置OVRLipSync组件
            lipSyncDriver.Reinitialize();
            // 使用快速配置（标准日系模型 あいうえお = 54-58）
            lipSyncDriver.QuickSetupJapaneseModel();
            Debug.Log("[AutoConfig] VisemeBased口型同步配置完成（标准日系模型）");
        }
        else if (lipSyncMode == LipSyncMode.VolumeBased)
        {
            Debug.Log("[AutoConfig] VolumeBased口型同步配置完成");
        }

        // 5. 初始化API密钥
        InitializeApiKeys();

        Debug.Log("[ProjectOrchestrator] 自动配置完成！");
    }

    /// <summary>
    /// 自动检测情绪Blendshape索引（针对日系模型）
    /// </summary>
    [ContextMenu("自动检测情绪Blendshape")]
    public void AutoDetectEmotionBlendshapes()
    {
        if (emotionControlScript == null || emotionControlScript.headMesh == null)
        {
            Debug.LogError("[AutoDetect] 未找到EmotionControl或HeadMesh");
            return;
        }

        SkinnedMeshRenderer mesh = emotionControlScript.headMesh;
        int blendShapeCount = mesh.sharedMesh.blendShapeCount;

        Debug.Log($"[AutoDetect] 开始检测，共 {blendShapeCount} 个Blendshape");

        for (int i = 0; i < blendShapeCount; i++)
        {
            string name = mesh.sharedMesh.GetBlendShapeName(i);

            // 检测开心
            if (name.Contains("笑い目") && emotionControlScript.smileBlendShapeIndex != i)
            {
                emotionControlScript.smileBlendShapeIndex = i;
                Debug.Log($"[AutoDetect] ✓ 开心(笑い目): 索引 {i}");
            }
            // 检测悲伤
            else if (name.Contains("垂れ目") && emotionControlScript.sadBlendShapeIndex != i)
            {
                emotionControlScript.sadBlendShapeIndex = i;
                Debug.Log($"[AutoDetect] ✓ 悲伤(垂れ目): 索引 {i}");
            }
            // 检测生气
            else if (name.Contains("じと目") && emotionControlScript.angryBlendShapeIndex != i)
            {
                emotionControlScript.angryBlendShapeIndex = i;
                Debug.Log($"[AutoDetect] ✓ 生气(じと目): 索引 {i}");
            }
            // 检测惊讶
            else if (name.Contains("びっくり") && emotionControlScript.surpriseBlendShapeIndex != i)
            {
                emotionControlScript.surpriseBlendShapeIndex = i;
                Debug.Log($"[AutoDetect] ✓ 惊讶(びっくり): 索引 {i}");
            }
        }

        Debug.Log("[AutoDetect] 情绪Blendshape检测完成");
    }

    /// <summary>
    /// 快速切换到AECE模式（论文主实验）
    /// </summary>
    [ContextMenu("切换到AECE模式")]
    public void SetAECEMode()
    {
        experimentManager.currentMode = ExperimentMode.Normal_FullCongruence;
        Debug.Log("[ProjectOrchestrator] 已切换到AECE异步模式（论文主实验）");
    }

    /// <summary>
    /// 快速切换到传统同步模式（对比实验）
    /// </summary>
    [ContextMenu("切换到传统同步模式")]
    public void SetTraditionalMode()
    {
        experimentManager.currentMode = ExperimentMode.Traditional_Synchronous;
        Debug.Log("[ProjectOrchestrator] 已切换到传统同步模式（对比实验）");
    }

    #endregion
}
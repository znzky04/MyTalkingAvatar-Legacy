using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIOverlayManager : MonoBehaviour
{
    [Header("--- UI 文本组件 ---")]
    public TextMeshProUGUI modeText;         // 显示当前实验模式
    public TextMeshProUGUI emotionStatusText;  // 显示表情触发状态
    public TextMeshProUGUI audioStatusText;    // 显示音频触发状态
    public TextMeshProUGUI deltaTText;         // 显示实时 Delta T 数值

    [Header("--- 颜色设置 ---")]
    public Color activeColor = Color.red;      // 表情触发时的颜色
    public Color audioColor = Color.cyan;      // 音频播放时的颜色
    public Color idleColor = Color.gray;       // 空闲状态的颜色

    void Start()
    {
        ResetUI();
    }

    // 每次新对话开始前，重置 UI 状态
    public void ResetUI()
    {
        if(emotionStatusText) { 
            emotionStatusText.text = "Visual: IDLE"; 
            emotionStatusText.color = idleColor; 
        }
        if(audioStatusText) { 
            audioStatusText.text = "Audio: WAITING"; 
            audioStatusText.color = idleColor; 
        }
        if(deltaTText) deltaTText.text = "Delta T: -- ms";
    }

    // 显示当前正在测试的模式 (Condition A/B/C/D)
    public void SetModeDisplay(string modeName)
    {
        if(modeText) modeText.text = "Test Mode: " + modeName;
    }

    // 当表情分支被触发时调用
    public void TriggerEmotionVisual(string emotion)
    {
        if(emotionStatusText)
        {
            emotionStatusText.text = "Visual: [" + emotion.ToUpper() + "] TRIGGERED";
            emotionStatusText.color = activeColor;
        }
    }

    // 当音频正式开始播放时调用
    public void TriggerAudioVisual()
    {
        if(audioStatusText)
        {
            audioStatusText.text = "Audio: PLAYING";
            audioStatusText.color = audioColor;
        }
    }

    // 显示本轮交互计算出的 Lead Time (Delta T)
    public void UpdateDeltaT(float ms)
    {
        if(deltaTText) deltaTText.text = "Delta T: " + ms.ToString("F0") + " ms";
    }
}
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LipSyncSimple : MonoBehaviour
{
    // === 核心变量 ===
    public SkinnedMeshRenderer headMesh;
    public int blendShapeIndex = 55; // 我们依然使用您确认的 55

    [Range(0, 10000)]
    public float volumeMultiplier = 1800.0f; 
    
    // === 新增：音频文件栏位 ===
    [Header("--- 音频设置 ---")]
    [Tooltip("请从 Project 窗口拖拽一个 .mp3 或 .wav 文件到这里")]
    public AudioClip myAudioClip;

    // === 诊断变量 (只读) ===
    [Header("--- 诊断信息 (只读) ---")]
    public float rawRMSVolume = 0.0f;

    private AudioSource audioSource;
    private float[] samples = new float[128];

    void Start()
    {
        // 1. 获取组件
        headMesh = GetComponent<SkinnedMeshRenderer>();
        audioSource = GetComponent<AudioSource>();

        // 2. 检查音频文件是否已拖入
        if (myAudioClip == null)
        {
            Debug.LogError("--- 错误: 您忘记拖拽一个音频文件到 'My Audio Clip' 栏位! ---");
            return;
        }

        // 3. 将 AudioSource 的剪辑设置为我们的文件
        audioSource.clip = myAudioClip;
        audioSource.loop = true; // 让它循环播放，方便测试
        audioSource.mute = false; // 我们这次想听到声音！
        
        // 4. 播放！
        audioSource.Play();
        
        Debug.Log("--- 成功开始播放音频: " + myAudioClip.name + " ---");
    }

    void Update()
    {
        if (headMesh == null || audioSource.isPlaying == false) return;

        // === 这部分代码和之前【完全一样】 ===

        // 1. 获取音频数据
        audioSource.GetOutputData(samples, 0);

        // 2. 计算 RMS
        float sum = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            sum += samples[i] * samples[i];
        }
        rawRMSVolume = Mathf.Sqrt(sum / samples.Length); // 更新诊断变量

        // 3. 放大和限制
        float finalWeight = rawRMSVolume * volumeMultiplier;
        finalWeight = Mathf.Clamp(finalWeight, 0f, 100f);

        // 4. 设置形态键
        headMesh.SetBlendShapeWeight(blendShapeIndex, finalWeight);

        // 打印音量
        if (Time.frameCount % 100 == 0)
        {
            Debug.Log("当前原始音量 (rmsValue): " + rawRMSVolume);
        }
    }
}
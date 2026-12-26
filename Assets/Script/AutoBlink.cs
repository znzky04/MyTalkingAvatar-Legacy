using UnityEngine;
using System.Collections; // 这一行必须有，用于启动协程

public class AutoBlink : MonoBehaviour
{
    [Header("--- 眨眼设置 ---")]
    [Tooltip("请填入 '眨眼' (まばたき) 形态键的索引号")]
    public int blinkBlendShapeIndex; // ！！请在这里填入您找到的“眨眼”索引！！

    [Tooltip("两次眨眼之间的最短时间（秒）")]
    public float minBlinkInterval = 3.0f; // 至少 3 秒眨一次

    [Tooltip("两次眨眼之间的最长时间（秒）")]
    public float maxBlinkInterval = 7.0f; // 最多 7 秒眨一次

    [Tooltip("眨眼动作的速度（秒）")]
    public float blinkSpeed = 0.1f; // 眨眼动作本身需要 0.1 秒

    private SkinnedMeshRenderer headMesh;

    void Start()
    {
        headMesh = GetComponent<SkinnedMeshRenderer>();
        if (headMesh == null)
        {
            Debug.LogError("--- 错误: AutoBlink 找不到 SkinnedMeshRenderer! ---");
            return;
        }

        // 启动我们的“眨眼循环”协程
        StartCoroutine(BlinkLoop());
    }

    private IEnumerator BlinkLoop()
    {
        // 这是一个无限循环，让角色永远保持自动眨眼
        while (true)
        {
            // 1. 首先，等待一段随机的时间（在 3 到 7 秒之间）
            float waitTime = Random.Range(minBlinkInterval, maxBlinkInterval);
            yield return new WaitForSeconds(waitTime);

            // 2. 时间到了，执行一次眨眼动画
            yield return StartCoroutine(DoBlink());
        }
    }

    // 真正执行“闭眼 -> 睁眼”的协程
    private IEnumerator DoBlink()
    {
        float timer = 0f;

        // --- 闭眼阶段 ---
        // 在 blinkSpeed 这么长的时间内，把形态键从 0 变到 100
        while (timer < blinkSpeed)
        {
            timer += Time.deltaTime;
            float percent = timer / blinkSpeed;
            // Mathf.Lerp 是一个平滑过渡函数
            headMesh.SetBlendShapeWeight(blinkBlendShapeIndex, Mathf.Lerp(0, 100, percent));
            yield return null; // 等待下一帧
        }
        
        // 确保眼睛完全闭合
        headMesh.SetBlendShapeWeight(blinkBlendShapeIndex, 100);

        timer = 0f;
        
        // --- 睁眼阶段 ---
        // 在 blinkSpeed 这么长的时间内，把形态键从 100 变回 0
        while (timer < blinkSpeed)
        {
            timer += Time.deltaTime;
            float percent = timer / blinkSpeed;
            headMesh.SetBlendShapeWeight(blinkBlendShapeIndex, Mathf.Lerp(100, 0, percent));
            yield return null; // 等待下一帧
        }
        
        // 确保眼睛完全睁开
        headMesh.SetBlendShapeWeight(blinkBlendShapeIndex, 0);
    }
}
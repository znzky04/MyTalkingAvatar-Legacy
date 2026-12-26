using UnityEngine;

public class HeadIdle : MonoBehaviour
{
    [Header("--- 呼吸/浮动设置 ---")]
    public float floatSpeed = 1.5f;  // 呼吸速度
    public float floatAmount = 0.005f; // 上下浮动的距离 (别太大！)

    [Header("--- 细微晃动设置 ---")]
    public float swaySpeed = 1.0f;   // 左右晃动速度
    public float swayAmount = 1.0f;  // 左右晃动角度 (度)

    private Vector3 startPos;
    private Quaternion startRot;

    void Start()
    {
        // 记录初始位置和旋转，作为“原点”
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void Update()
    {
        // 1. 上下浮动 (模拟呼吸)
        // 使用 Sin 函数创造平滑的波浪运动
        float newY = startPos.y + Mathf.Sin(Time.time * floatSpeed) * floatAmount;
        transform.position = new Vector3(startPos.x, newY, startPos.z);

        // 2. 细微旋转 (模拟自然的头部摆动)
        // 在 X轴 (点头) 和 Y轴 (摇头) 和 Z轴 (歪头) 上都加一点点随机的正弦波
        float swayX = Mathf.Sin(Time.time * swaySpeed * 0.7f) * swayAmount * 0.5f; // 轻微点头
        float swayY = Mathf.Sin(Time.time * swaySpeed * 0.5f) * swayAmount;        // 轻微摇头
        float swayZ = Mathf.Sin(Time.time * swaySpeed * 1.2f) * swayAmount * 0.3f; // 轻微歪头

        // 将晃动叠加到初始旋转上
        transform.rotation = startRot * Quaternion.Euler(swayX, swayY, swayZ);
    }
}
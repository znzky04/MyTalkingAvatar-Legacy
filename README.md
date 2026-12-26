# MyTalkingAvatar · 毕设原版源码

**Unity virtual human · original undergraduate research prototype**

这是 MyTalkingAvatar 的历史版本，保留了第一次实现的语音交互、情绪映射和两种表情调度。原型想回答一个问题。虚拟人已经知道该露出什么表情，为什么还要等语音合成完才动？

**想直接看到效果，请打开 [新版 MyTalkingAvatar-AECE](https://github.com/znzky04/MyTalkingAvatar-AECE)**，或下载[离线演示](https://github.com/znzky04/MyTalkingAvatar-AECE/releases/download/v2.0.0/AECE-4.1-Offline.zip)。新版能在同一条声音下切换传统同步、AECE 1.0 和渐进回应，并提供[数据与复算方法](https://github.com/znzky04/MyTalkingAvatar-AECE/tree/main/Research)。

## 版本关系

这份快照从 2026 年 6 月 30 日保存的原项目提交 `ab620f6` 导出。原有 20 个 C# 文件及 25 个 Unity 元数据文件按字节保留。该日期晚于论文检查稿，无法保证每个参数都与当时的实验场景一致。公开快照拥有独立提交历史。

| 关注点 | 这里保留的原版 | 后续 AECE 版 |
|---|---|---|
| 表情何时触发 | 传统同步和提前触发，另含消融条件 | 增加渐进回应，冻结每轮设置，等待期间回落 |
| 输入与语音 | 文字或录音，在线服务 | 增加本机推理、预热、重听和中断恢复 |
| 计时 | 表情指令和播放调用 | 分离决定、就绪、表情、播放，再检查渲染画面 |
| 查看效果 | 需要 Unity 与配套资源 | 可单独运行离线网页和研究报告 |

## 从一次交互读代码

1. 从 [ProjectOrchestrator.cs](Assets/Script/ProjectOrchestrator.cs) 的 `OnTextSpeakClicked` 或 `OnPointerUp` 开始。语音路径先转写，随后进入 `RunFullAIPipeline`。
2. [ExperimentManager.cs](Assets/Script/Experiment/ExperimentManager.cs) 的 `ApplyEmotionOverride` 分开控制声音与脸部情绪。`IsAsyncMode` 决定在请求语音前还是拿到音频后调用 `SetEmotion`。
3. [EmotionState.cs](Assets/Script/Core/EmotionState.cs) 把离散情绪映射到愉悦、唤醒、支配三个维度。[EmotionControl.cs](Assets/Script/EmotionControl.cs) 负责插值及形态键控制。[LipSyncDriver.cs](Assets/Script/LipSyncDriver.cs) 负责语音口型。
4. 回到控制器，比较 `latencyEmoMs`、`latencyAudioMs` 和两者之差。它们记录的是软件调用时刻。角色在屏幕上变得可见、观众感受到回应，都需要额外证据。

[AIConversationAvatar.cs](Assets/Script/AIConversationAvatar.cs) 与 [Services](Assets/Script/Services) 是另一条可替换服务的实现。原主流程仍直接管理部分请求。不要将两条路径的功能合并描述。

## 复用边界

此仓库面向源码阅读和版本对照。它没有可直接进入 Play Mode 的完整场景。若要自行集成，需要 Unity 2022.3、uGUI、TextMesh Pro、兼容的 OVRLipSync 及有权使用的角色。先在自己的工程中准备音频源、表情和口型对应关系，再给控制器绑定输入框、按钮、下拉框、面部网格与音频组件。

**请勿直接用私人对话测试原版。** 旧版调试和实验日志可能写出原文，在线请求也可能产生费用。不要在场景字段或仓库中保存凭据。仅需核对论文统计时，使用新版研究包，无需 API。

## 来源与权利

作者为 znzky04。原工程 README 声明自有代码采用 MIT 许可。此快照没有附带角色、贴图、字体、SDK、语音、实验输入、配置文件或旧 Git 对象。第三方材料各自适用原有条款。

This is a source-only snapshot. For an offline 3D comparison and a reproducible analysis of trigger and render timing, see [MyTalkingAvatar-AECE](https://github.com/znzky04/MyTalkingAvatar-AECE).

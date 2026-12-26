#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace AIAvatar.EditorTools
{
    /// <summary>
    /// 情绪状态调试窗口
    /// 用于实时测试PAD连续情绪值
    ///
    /// 使用方式:
    /// 1. 菜单栏: Tools > AI Avatar > Emotion State Debugger
    /// 2. 选择场景中的角色
    /// 3. 拖动滑块实时观察表情变化
    /// </summary>
    public class EmotionStateDebugger : EditorWindow
    {
        private EmotionControl targetEmotionControl;
        private Vector2 scrollPosition;

        // PAD值
        private float pleasure = 0f;
        private float arousal = 0f;
        private float dominance = 0f;

        // 预设情绪按钮
        private string[] presetEmotions = new string[]
        {
            "neutral", "happy", "sad", "angry", "surprise",
            "excited", "content", "afraid", "depressed"
        };

        [MenuItem("Tools/AI Avatar/Emotion State Debugger")]
        public static void ShowWindow()
        {
            GetWindow<EmotionStateDebugger>("情绪调试");
        }

        void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("情绪状态调试器 (PAD模型)", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // 选择目标
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("目标角色:", GUILayout.Width(70));
            targetEmotionControl = EditorGUILayout.ObjectField(
                targetEmotionControl, typeof(EmotionControl), true) as EmotionControl;
            EditorGUILayout.EndHorizontal();

            if (targetEmotionControl == null)
            {
                EditorGUILayout.HelpBox(
                    "请在场景中选择带有EmotionControl组件的角色",
                    MessageType.Info);
                return;
            }

            EditorGUILayout.Space(10);

            // 检查是否启用了连续情绪
            if (!targetEmotionControl.useContinuousEmotion)
            {
                EditorGUILayout.HelpBox(
                    "目标未启用连续情绪模式。请在EmotionControl组件中勾选'Use Continuous Emotion'",
                    MessageType.Warning);

                if (GUILayout.Button("自动启用连续情绪模式"))
                {
                    targetEmotionControl.useContinuousEmotion = true;
                    targetEmotionControl.AutoConfigureMappings();
                }
                return;
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // 理论基础说明
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("理论基础:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Russell's Circumplex Model (1980)", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("PAD Emotional State Model (Mehrabian, 1996)", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);

            // PAD滑块
            EditorGUILayout.LabelField("调节情绪值 (-1.0 到 +1.0):", EditorStyles.boldLabel);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Pleasure
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("愉悦度 (P)", GUILayout.Width(80));
            pleasure = EditorGUILayout.Slider(pleasure, -1f, 1f);
            EditorGUILayout.LabelField(pleasure.ToString("F2"), GUILayout.Width(40));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(GetPleasureDescription(pleasure), EditorStyles.miniLabel);

            EditorGUILayout.Space(5);

            // Arousal
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("唤醒度 (A)", GUILayout.Width(80));
            arousal = EditorGUILayout.Slider(arousal, -1f, 1f);
            EditorGUILayout.LabelField(arousal.ToString("F2"), GUILayout.Width(40));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(GetArousalDescription(arousal), EditorStyles.miniLabel);

            EditorGUILayout.Space(5);

            // Dominance
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("支配度 (D)", GUILayout.Width(80));
            dominance = EditorGUILayout.Slider(dominance, -1f, 1f);
            EditorGUILayout.LabelField(dominance.ToString("F2"), GUILayout.Width(40));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(GetDominanceDescription(dominance), EditorStyles.miniLabel);

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);

            // 应用按钮
            if (GUILayout.Button("应用情绪状态", GUILayout.Height(30)))
            {
                ApplyEmotionState();
            }

            // 实时更新选项
            EditorGUILayout.BeginHorizontal();
            bool autoApply = EditorGUILayout.ToggleLeft("实时更新 (拖动时自动应用)", false);
            EditorGUILayout.EndHorizontal();

            if (autoApply)
            {
                ApplyEmotionState();
            }

            EditorGUILayout.Space(15);

            // 预设情绪按钮
            EditorGUILayout.LabelField("快速预设:", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            int cols = 3;
            for (int i = 0; i < presetEmotions.Length; i++)
            {
                if (i > 0 && i % cols == 0)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }
                if (GUILayout.Button(presetEmotions[i]))
                {
                    ApplyPresetEmotion(presetEmotions[i]);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(15);

            // 当前状态显示
            EditorGUILayout.LabelField("当前情绪状态:", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            var currentState = targetEmotionControl.currentEmotionState;
            EditorGUILayout.LabelField($"Pleasure: {currentState.pleasure:F2}");
            EditorGUILayout.LabelField($"Arousal: {currentState.arousal:F2}");
            EditorGUILayout.LabelField($"Dominance: {currentState.dominance:F2}");
            EditorGUILayout.LabelField($"主导情绪: {currentState.GetDominantLabel()}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"情绪强度: {currentState.Intensity:F2}");

            EditorGUILayout.EndVertical();

            // 象限分析
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("象限分析 (Russell's Circumplex):", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(GetCircumplexQuadrant(pleasure, arousal), EditorStyles.wordWrappedLabel);

            EditorGUILayout.EndScrollView();
        }

        private void ApplyEmotionState()
        {
            if (targetEmotionControl == null) return;

            var state = new Core.EmotionState(pleasure, arousal, dominance);
            targetEmotionControl.SetEmotionState(state);

            Debug.Log($"[EmotionDebugger] 应用情绪: {state}");
        }

        private void ApplyPresetEmotion(string emotionName)
        {
            var state = Core.EmotionState.FromDiscrete(emotionName);
            pleasure = state.pleasure;
            arousal = state.arousal;
            dominance = state.dominance;

            ApplyEmotionState();
        }

        private string GetPleasureDescription(float p)
        {
            if (p > 0.5f) return "→ 很开心、愉悦、满足";
            if (p > 0) return "→ 有点开心、积极";
            if (p > -0.5f) return "→ 有点不开心、消极";
            return "→ 很难过、痛苦、厌恶";
        }

        private string GetArousalDescription(float a)
        {
            if (a > 0.5f) return "→ 很兴奋、激动、警觉";
            if (a > 0) return "→ 有点兴奋、活跃";
            if (a > -0.5f) return "→ 有点平静、放松";
            return "→ 很平静、困倦、无聊";
        }

        private string GetDominanceDescription(float d)
        {
            if (d > 0.5f) return "→ 支配、自信、掌控感";
            if (d > 0) return "→ 有点支配感";
            if (d > -0.5f) return "→ 有点被支配感";
            return "→ 被支配、无助、焦虑";
        }

        private string GetCircumplexQuadrant(float p, float a)
        {
            if (p >= 0 && a >= 0)
                return "第一象限: 高愉悦 + 高唤醒 = 兴奋(Excited)、开心(Happy)、惊喜(Delight)";
            if (p < 0 && a >= 0)
                return "第二象限: 低愉悦 + 高唤醒 = 紧张(Stressed)、焦虑(Anxious)、生气(Angry)、害怕(Afraid)";
            if (p < 0 && a < 0)
                return "第三象限: 低愉悦 + 低唤醒 = 沮丧(Depressed)、悲伤(Sad)、无聊(Bored)、疲惫(Tired)";
            return "第四象限: 高愉悦 + 低唤醒 = 平静(Calm)、满足(Content)、放松(Relaxed)、安宁(Serene)";
        }
    }
}
#endif

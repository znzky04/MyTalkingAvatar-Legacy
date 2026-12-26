using System;
using System.IO;
using UnityEngine;

/// <summary>
/// API密钥配置管理器
/// 支持从配置文件读取密钥，避免硬编码在场景或脚本中
/// </summary>
public static class ApiKeyConfig
{
    private const string CONFIG_FILE_NAME = "api_config.json";
    private static ApiConfigData _cachedConfig;
    private static bool _isLoaded = false;

    [Serializable]
    private class ApiConfigData
    {
        public string elevenLabsApiKey = "";
        public string deepSeekApiKey = "";
    }

    /// <summary>
    /// 获取ElevenLabs API密钥
    /// </summary>
    public static string GetElevenLabsApiKey()
    {
        LoadConfig();
        return _cachedConfig?.elevenLabsApiKey ?? "";
    }

    /// <summary>
    /// 获取DeepSeek API密钥
    /// </summary>
    public static string GetDeepSeekApiKey()
    {
        LoadConfig();
        return _cachedConfig?.deepSeekApiKey ?? "";
    }

    /// <summary>
    /// 检查配置文件是否存在
    /// </summary>
    public static bool ConfigExists()
    {
        return File.Exists(GetConfigPath());
    }

    /// <summary>
    /// 创建配置文件模板
    /// </summary>
    public static void CreateConfigTemplate()
    {
        string configPath = GetConfigPath();

        if (File.Exists(configPath))
        {
            Debug.Log("[ApiKeyConfig] 配置文件已存在: " + configPath);
            return;
        }

        var template = new ApiConfigData
        {
            elevenLabsApiKey = "YOUR_ELEVENLABS_API_KEY_HERE",
            deepSeekApiKey = "YOUR_DEEPSEEK_API_KEY_HERE"
        };

        string json = JsonUtility.ToJson(template, true);
        File.WriteAllText(configPath, json);

        Debug.Log($"[ApiKeyConfig] 已创建配置文件模板: {configPath}\n请打开文件并填入你的API密钥");
    }

    /// <summary>
    /// 获取配置文件路径（项目根目录，不会被Git跟踪）
    /// </summary>
    public static string GetConfigPath()
    {
        // 配置文件放在Assets同级目录，已被.gitignore排除
        return Path.Combine(Application.dataPath, "..", CONFIG_FILE_NAME);
    }

    private static void LoadConfig()
    {
        if (_isLoaded) return;

        string configPath = GetConfigPath();

        if (!File.Exists(configPath))
        {
            Debug.LogWarning($"[ApiKeyConfig] 配置文件不存在: {configPath}\n请在Inspector中配置密钥或创建配置文件");
            _cachedConfig = new ApiConfigData();
            _isLoaded = true;
            return;
        }

        try
        {
            string json = File.ReadAllText(configPath);
            _cachedConfig = JsonUtility.FromJson<ApiConfigData>(json);
            _isLoaded = true;

            // 安全检查：警告用户如果使用占位符
            if (_cachedConfig.elevenLabsApiKey.Contains("YOUR_") ||
                _cachedConfig.deepSeekApiKey.Contains("YOUR_"))
            {
                Debug.LogWarning("[ApiKeyConfig] 配置文件中的API密钥仍是占位符，请填入真实密钥");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[ApiKeyConfig] 读取配置文件失败: {e.Message}");
            _cachedConfig = new ApiConfigData();
            _isLoaded = true;
        }
    }

    /// <summary>
    /// 清空缓存（用于重新加载）
    /// </summary>
    public static void ClearCache()
    {
        _isLoaded = false;
        _cachedConfig = null;
    }
}

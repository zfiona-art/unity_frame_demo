using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using FrameWork.Message;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class LocalizationMgr : Singleton<LocalizationMgr>
{
    private string lan;
    public LanguagePathConfig Config;

    /// <summary>
    /// 原文 → key 的映射（用于自动翻译）
    /// 对应 Cocos: languageTextKeyMap
    /// </summary>
    private Dictionary<string, string> languageTextKeyMap = new();


    // 初始化多语言 - 通过 YooAsset 异步加载（必须在 GameRes 包初始化之后调用）
    public async UniTask Init(string systemLan, LanguagePathConfig configItem)
    {
        Config = configItem;
        string normalizedLan = NormalizeLanguageCode(systemLan);
        lan = configItem.Supports.Contains(normalizedLan) ? normalizedLan : configItem.Default;
        await Localization.Init(lan, configItem);

        // 构建原文反查映射
        InitTextKeyMap();

        // Loading 等界面可能在语言表加载前已经创建，需要补做一次本地化。
        foreach (var text in Object.FindObjectsOfType<Text>(true)) ApplyTextLocalization(text);
        foreach (var text in Object.FindObjectsOfType<TMPro.TMP_Text>(true)) ApplyTextLocalization(text);
    }

    // 补充多语言 - 通过 YooAsset 异步加载
    public async UniTask Supplement()
    {
        await Localization.Supplement(Config);
        // 补充后重建映射
        InitTextKeyMap();
        UpdateSceneRenderers();
    }

    /// <summary>
    /// 切换当前语言并刷新所有 UI
    /// 对应 Cocos: changeCurrentLanguage
    /// </summary>
    public void ChangeLan(string lang)
    {
        lang = NormalizeLanguageCode(lang);
        if (Config == null || !Config.Supports.Contains(lang)) return;

        this.lan = lang;
        Localization.Language = lang;
        // UILocalize 已通过语言事件刷新；补做未绑定文本的扫描。
        foreach (var text in Object.FindObjectsOfType<Text>(true))
            if (!text.GetComponent<UILocalize>()) ApplyTextLocalization(text);
        foreach (var text in Object.FindObjectsOfType<TMPro.TMP_Text>(true))
            if (!text.GetComponent<UILocalize>()) ApplyTextLocalization(text);

        MessageManager.Instance.SendMessage("MessageName.LanguageChange");
    }

    public string Lan
    {
        get { return lan; }
    }

    // ============= Cocos 多语言界面逻辑迁移 =============

    /// <summary>
    /// 构建原文 → key 的映射
    /// 对应 Cocos: initLanguage 中的 registerSourceText
    /// </summary>
    private void InitTextKeyMap()
    {
        languageTextKeyMap.Clear();
        foreach (var kvp in Localization.LanguageDic)
        {
            var item = kvp.Value;
            RegisterSourceText(item.SourceText, kvp.Key);
            RegisterSourceText(item.English, kvp.Key);
            if (item.SourceAliases != null)
            {
                for (int i = 0; i < item.SourceAliases.Count; i++)
                    RegisterSourceText(item.SourceAliases[i], kvp.Key);
            }
        }
    }

    /// <summary>
    /// 注册原文到 key 的映射
    /// </summary>
    private void RegisterSourceText(string text, string key)
    {
        if (string.IsNullOrEmpty(text)) return;
        string normalized = NormalizeText(text);
        if (string.IsNullOrEmpty(normalized)) return;
        if (!languageTextKeyMap.ContainsKey(normalized))
        {
            languageTextKeyMap[normalized] = key;
        }
    }

    /// <summary>
    /// 根据原文反查 key
    /// </summary>
    public string FindKeyByText(string text)
    {
        string normalized = NormalizeText(text);
        if (string.IsNullOrEmpty(normalized)) return "";
        return languageTextKeyMap.TryGetValue(normalized, out string key) ? key : "";
    }

    /// <summary>
    /// 标准化文本（用于匹配）
    /// </summary>
    private string NormalizeText(string text)
    {
        if (text == null) return "";
        return text.Replace("\r\n", "\n").Trim();
    }

    /// <summary>
    /// 根据 key 获取翻译，支持参数替换
    /// 对应 Cocos: LocalizationMgr.ins.t(key, ...params)
    /// </summary>
    public string t(string key, params object[] parameters)
    {
        return Localization.t(key, parameters);
    }

    /// <summary>
    /// 根据原文自动翻译
    /// 对应 Cocos: localizeText
    /// </summary>
    public string FindKeyBySource(string text)
    {
        string key = FindKeyByText(text);
        return string.IsNullOrEmpty(key) ? text : key;
    }

    public string LocalizeText(string text)
    {
        string key = FindKeyByText(text);
        return string.IsNullOrEmpty(key) ? text : t(key);
    }

    /// <summary>
    /// 遍历节点下所有 Text/TextMeshProUGUI，自动翻译
    /// 对应 Cocos: localizeNode
    /// </summary>
    public void LocalizeNode(GameObject root)
    {
        if (root == null) return;

        // 翻译所有 Text
        Text[] texts = root.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            ApplyTextLocalization(texts[i]);
        }

        // 翻译所有 TextMeshProUGUI
        TMPro.TMP_Text[] tmps = root.GetComponentsInChildren<TMPro.TMP_Text>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            ApplyTextLocalization(tmps[i]);
        }
    }

    /// <summary>
    /// 对单个 Text 组件应用自动翻译
    /// 对应 Cocos: applyTextLocalization
    /// </summary>
    private void ApplyTextLocalization(Text text)
    {
        if (text == null) return;
        if (text.TryGetComponent(out UILocalize existingLocalize))
        {
            existingLocalize.OnLocalize();
            return;
        }

        string currentText = text.text;
        if (string.IsNullOrEmpty(currentText)) return;

        string key = FindKeyByText(currentText);
        if (!string.IsNullOrEmpty(key))
        {
            var uiLocalize = text.gameObject.AddComponent<UILocalize>();
            uiLocalize.SetKey(key);
        }

        if (!string.IsNullOrEmpty(key))
        {
            string localizedText = t(key);
            if (!string.IsNullOrEmpty(localizedText))
            {
                text.text = localizedText;
            }
        }
    }

    /// <summary>
    /// 对单个 TextMeshProUGUI 组件应用自动翻译
    /// </summary>
    private void ApplyTextLocalization(TMPro.TMP_Text text)
    {
        if (text == null) return;
        if (text.TryGetComponent(out UILocalize existingLocalize))
        {
            existingLocalize.OnLocalize();
            return;
        }

        string currentText = text.text;
        if (string.IsNullOrEmpty(currentText)) return;

        string key = FindKeyByText(currentText);
        if (!string.IsNullOrEmpty(key))
        {
            var uiLocalize = text.gameObject.AddComponent<UILocalize>();
            uiLocalize.SetKey(key);
            string localizedText = t(key);
            if (!string.IsNullOrEmpty(localizedText))
            {
                text.text = localizedText;
            }
        }
    }

    /// <summary>
    /// 切换语言后全场景刷新所有 UILocalize 和 LocalizedSprite
    /// 对应 Cocos: updateSceneRenderers
    /// </summary>
    public void UpdateSceneRenderers()
    {
        // 刷新所有 UILocalize
        UILocalize[] allLocalizes = Object.FindObjectsOfType<UILocalize>(true);
        for (int i = 0; i < allLocalizes.Length; i++)
        {
            var localize = allLocalizes[i];

            localize.OnLocalize();
        }


    }

    // ============= SDK 语言映射与初始化 =============

    /// <summary>
    /// SDK 语言代码映射表
    /// 对应 Cocos: sdkLanMap
    /// </summary>
    private static readonly Dictionary<string, string> SdkLanMap = new()
    {
        { "hi", "hi" },
        { "in", "id" },
        { "id", "id" },
        { "en", "en" },
        { "zh", "en" },
        { "pt", "pt" },
        { "th", "th" },
        { "vi", "vi" },
        { "es", "es" },
        { "ms", "ms" },
        { "ko", "ko" },
        { "ja", "ja" },
        { "fr", "fr" },
        { "de", "de" }
    };

    /// <summary>
    /// 语言名称映射（用于内部字段名选择）
    /// 对应 Cocos: keyMap
    /// </summary>
    private static readonly Dictionary<string, string> KeyMap = new()
    {
        { "pt", "Portuguese" },
        { "hi", "Hindi" },
        { "id", "Indonesian" },
        { "en", "English" },
        { "zh", "English" },
        { "th", "Thai" },
        { "vi", "Vietnamese" },
        { "es", "Spanish" },
        { "ms", "Malay" },
        { "ko", "Korean" },
        { "ja", "Japanese" },
        { "fr", "French" },
        { "de", "German" }
    };

    /// <summary>
    /// 根据 SDK 返回的语言代码初始化语言
    /// 对应 Cocos: initSdkLang
    /// </summary>
    public void InitSdkLang(string defaultLan, string sdkLan)
    {
        string sdkLanNew = NormalizeLanguageCode(sdkLan);
        if (SdkLanMap.TryGetValue(sdkLanNew, out string mappedLang))
        {
            ChangeLan(mappedLang);
        }
        else
        {
            ChangeLan(defaultLan);
        }
    }

    private static string NormalizeLanguageCode(string language)
    {
        return Localization.NormalizeLanguageCode(language);
    }

    /// <summary>
    /// 获取当前语言的内部字段名
    /// 对应 Cocos: getLocalizedValue 中的 keyMap 查找
    /// </summary>
    public string GetLanguageFieldName()
    {
        return KeyMap.TryGetValue(lan, out string fieldName) ? fieldName : "English";
    }
}

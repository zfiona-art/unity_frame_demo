using UnityEngine;
using System.Collections.Generic;
using LitJson;
using Cysharp.Threading.Tasks;
using YooAsset;

static public class Localization
{
	public delegate void OnLocalizeNotification();
	static public OnLocalizeNotification onLocalize;
	static public bool localizationHasBeenSet = false;
	static List<string> mLanguages = new List<string>() { "en", "hi", "id", "pt" };
	static Dictionary<string, LanguageConfigItem> languageDic = new();
	static string mLanguage;
	static string defaultLanguage = "en";
	public static Dictionary<string, LanguageConfigItem> LanguageDic
	{
		get
		{
			return languageDic;
		}
	}

	public static List<string> KnownLanguages
	{
		get
		{
			return mLanguages;
		}
	}

	public static string Language
	{
		get
		{
			return mLanguage;
		}
		set
		{
			if (mLanguage != value)
			{
				LoadAndSelect(NormalizeLanguageCode(value));
			}
		}
	}

	/// <summary>
	/// 从 YooAsset 异步加载语言配置
	/// </summary>
	public static async UniTask Init(string lan, LanguagePathConfig conf)
	{
		languageDic.Clear();
		mLanguages = new List<string>(conf.Supports);
		defaultLanguage = conf.Default;
		string json = await LoadTextAsync(conf.Package, conf.PackagePath);
		if (!string.IsNullOrEmpty(json))
		{
			var list = JsonMapper.ToObject<List<LanguageConfigItem>>(json);
			foreach (var item in list)
			{
				if (!languageDic.ContainsKey(item.LanguageKey)) languageDic.Add(item.LanguageKey, item);
			}
		}
		mLanguage = mLanguages.Contains(NormalizeLanguageCode(lan)) ? NormalizeLanguageCode(lan) : defaultLanguage;
		localizationHasBeenSet = true;
		onLocalize?.Invoke();
	}

	/// <summary>
	/// 增补多语言（通过 YooAsset 异步加载）
	/// </summary>
	public static async UniTask Supplement(LanguagePathConfig conf)
	{
		string json = await LoadTextAsync(conf.Package, conf.PackagePath);
		if (!string.IsNullOrEmpty(json))
		{
			var list = JsonMapper.ToObject<List<LanguageConfigItem>>(json);
			foreach (var item in list)
			{
				languageDic[item.LanguageKey] = item;
			}
		}
	}

	/// <summary>
	/// 内部辅助：从 YooAsset 异步加载 TextAsset
	/// </summary>
	private static async UniTask<string> LoadTextAsync(string package, string packagePath)
	{
		if (string.IsNullOrEmpty(package) || package == "Resources")
		{
			// 不使用 Resources，统一走 YooAsset
			package = "GameRes";
		}

		AssetHandle handle = YooAssets.GetPackage(package).LoadAssetAsync<TextAsset>(packagePath);
		try
		{
			await handle.ToUniTask();
			if (handle.Status != EOperationStatus.Succeed)
                throw new System.InvalidOperationException("Language table load failed: " + handle.LastError);
            return (handle.AssetObject as TextAsset)?.text;
		}
		finally
		{
			handle.Release();
		}
	}


    public static string NormalizeLanguageCode(string language)
    {
        if (string.IsNullOrWhiteSpace(language)) return "en";
        string code = language.Trim().Replace('_', '-').ToLowerInvariant().Split('-')[0];
        return code switch { "zh" => "en", "in" => "id", _ => code };
    }


	static bool LoadAndSelect(string language)
	{
		if (!string.IsNullOrEmpty(language))
		{

			if (SelectLanguage(language)) return true;
		}
		return false;
	}


	static bool HasLanguage(string languageName)
	{
		return mLanguages.Contains(languageName);
	}

	static bool SelectLanguage(string language)
	{
		if (mLanguages.Count == 0) return false;
		if (HasLanguage(language))
		{
			mLanguage = language;
			onLocalize?.Invoke();
			return true;
		}
		return false;
	}

	static public string Get(string key)
	{
		if (string.IsNullOrEmpty(key)) return "";
		if (!languageDic.ContainsKey(key)) return key;

		var item = languageDic[key];
        string v = mLanguage switch
        {
            "hi" => item.Hindi,
            "id" => item.Indonesian,
            "pt" => item.Portuguese,
            "th" => item.Thai,
            "vi" => item.Vietnamese,
            "es" => item.Spanish,
            "ms" => item.Malay,
            "ko" => item.Korean,
            "ja" => item.Japanese,
            "fr" => item.French,
            "de" => item.German,
            _ => item.English,
        };
	        return string.IsNullOrEmpty(v) ? (string.IsNullOrEmpty(item.English) ? key : item.English) : v;
	}

	static public string Format(string key, params object[] parameters) { return t(key, parameters); }

	static public string Localize(string key) { return Get(key); }

	static public bool Exists(string key)
	{
		return languageDic.ContainsKey(key);
	}

	// ============= 兼容 Cocos 风格别名 =============
	static public string t(string key, params object[] parameters)
	{
		string value = Get(key);
		if (string.IsNullOrEmpty(value)) return "";
		if (parameters != null && parameters.Length > 0)
		{
			try
			{
				return string.Format(value, parameters);
			}
			catch (System.FormatException)
			{
				return value;
			}
		}
		return value;
	}
}

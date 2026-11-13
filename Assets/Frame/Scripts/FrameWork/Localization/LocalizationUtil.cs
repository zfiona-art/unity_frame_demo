using System;
using UnityEngine;
using UnityEngine.UI;

public class LocalizationUtil
{
    ///<summary>
    ///将label本地化
    ///</summary>
    public static void SetLocalize(Text _text, string key)
    {
        SetLabel(key, _text, System.Array.Empty<object>());
    }

    ///<summary>
    ///localize本地化
    ///</summary>
    public static void SetLocalize(UILocalize localize, string key)
    {
        Text uILabel = localize.GetComponent<Text>();
        if (uILabel != null)
        {
            SetLocalize(uILabel, key);
        }
    }

    /// <summary>
    /// 为label 赋值
    /// </summary>
    /// <param name="label"></param>
    /// <param name="value"></param>
    public static void SetLabelValue(Text label, string value)
    {
        label.text = value;
    }

    ///<summary>
    ///传入 key,获得本地化值, 给 label赋值
    ///</summary>
    public static void SetLabel(string key, Text uILabel, string value1, string value2 = null, string value3 = null)
    {
        SetLabel(key, uILabel, new object[] { value1, value2, value3 });
    }

    ///<summary>
    ///获得label的 key,获得本地化数据，赋值
    ///</summary>
    public static void SetLabel(Text uILabel, string value1, string value2 = null, string value3 = null, string value4 = null)
    {
        string localValue = GetValue(uILabel.gameObject);
        if (!string.IsNullOrEmpty(localValue) && localValue.Contains("{"))
        {
            uILabel.text = string.Format(localValue, value1, value2, value3, value4);
        }
        else
        {
            uILabel.text = localValue;
        }
    }

    public static string GetLocalValue(Text uILabel, string value1)
    {
        string localValue = GetValue(uILabel.gameObject);
        if (!string.IsNullOrEmpty(localValue) && localValue.Contains("{"))
        {
            return string.Format(localValue, value1);
        }
        return localValue;
    }

    /// <summary>
    /// 获取本地化数据
    /// </summary>
    /// <param name="key"> local key</param>
    /// <param name="value1">传入值，用作拼接字符串</param>
    public static string GetLocalValue(string key, string value1)
    {
        string localValue = GetLocalValue(key);
        if (!string.IsNullOrEmpty(localValue) && localValue.Contains("{"))
        {
            return string.Format(localValue, value1);
        }
        return localValue;
    }

    public static string GetLocalValue(string key, string value1, string value2)
    {
        string localValue = GetLocalValue(key);
        if (!string.IsNullOrEmpty(localValue) && localValue.Contains("{"))
        {
            return string.Format(localValue, value1, value2);
        }
        return localValue;
    }

    ///<summary>
    ///获取本地化数据
    ///</summary>
    public static string GetLocalValue(string key)
    {
        return Localization.Get(key);
    }

    public static string GetFillValue(string key)
    {
        string v = Localization.Get(key);
        if (!String.IsNullOrEmpty(v))
            return v;
        return key;
    }

    private static string GetValue(GameObject objt)
    {
        UILocalize uILocalize = objt.GetComponent<UILocalize>();
        if (uILocalize != null) return Localization.Get(uILocalize.key);
        return null;
    }

    // ============= 新增方法：支持参数替换 =============

    /// <summary>
    /// 传入 key, 获得本地化值并支持参数替换（最多10个参数）
    /// </summary>
    public static string GetLocalValue(string key, params object[] parameters)
    {
        return LocalizationMgr.Instance.t(key, parameters);
    }

    /// <summary>
    /// 传入 key 和参数列表，格式化后返回
    /// </summary>
    public static string Format(string key, params object[] parameters)
    {
        return GetLocalValue(key, parameters);
    }

    /// <summary>
    /// 获取本地化值并直接赋值给 Text 组件（支持参数替换）
    /// </summary>
    public static void SetLabel(string key, Text uiLabel, params object[] parameters)
    {
        if (uiLabel == null) return;
        uiLabel.gameObject.GetOrAddComponent<UILocalize>().SetFormat(key, parameters);
    }

    /// <summary>设置 TMP 标签并保存参数，以便切换语言时重新格式化。</summary>
    public static void SetLabel(string key, TMPro.TMP_Text tmpLabel, params object[] parameters)
    {
        if (tmpLabel == null) return;
        tmpLabel.gameObject.GetOrAddComponent<UILocalize>().SetFormat(key, parameters);
    }
}

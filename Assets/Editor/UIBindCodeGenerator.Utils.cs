using FrameWork.UI;
using UnityEditor;
using UnityEngine;

/// <summary>
/// UI绑定代码生成器 - 通用工具方法
/// </summary>
public static partial class UIBindCodeGenerator
{
    // ───────────────────────────────────────────────
    //  Transform 查找
    // ───────────────────────────────────────────────

    /// <summary>
    /// 在预制体子节点中按名称查找 Transform
    /// </summary>
    private static Transform FindChildByFieldName(Transform root, string fieldName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == fieldName)
                return child;
        }
        return null;
    }

    /// <summary>
    /// 缓存prefab的路径
    /// </summary>
    private static void SetEditorPrefs(string key, GameObject prefab)
    {
        var path = AssetDatabase.GetAssetPath(prefab);
        if(string.IsNullOrEmpty(path))
            path = $"Assets/GameRes/Prefabs/UI/{prefab.name}.prefab";
        Debug.Log("缓存prefab路径:" + path);
        EditorPrefs.SetString(key, path);
    }

    /// <summary>
    /// 通过反射类型查找对应的 MonoScript 文件路径
    /// </summary>
    private static string GetScriptPath(System.Type type)
    {
        string[] guids = AssetDatabase.FindAssets($"{type.Name} t:MonoScript");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);

            if (script != null && script.GetClass() == type)
                return path;
        }

        return null;
    }
}

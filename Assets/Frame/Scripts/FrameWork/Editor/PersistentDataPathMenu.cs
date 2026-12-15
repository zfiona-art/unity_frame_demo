using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class PersistentDataPathMenu
{
    [MenuItem("Tools/打开持久路径")]
    private static void OpenPersistentDataPath()
    {
        string path = Application.persistentDataPath;
        Directory.CreateDirectory(path);
        Application.OpenURL(new Uri(path).AbsoluteUri);
    }
}

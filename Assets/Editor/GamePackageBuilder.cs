using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using YooAsset;
using YooAsset.Editor;

[InitializeOnLoad]
public static class GamePackageBuilder
{
    static GamePackageBuilder()
    {
        BuildPlayerWindow.RegisterBuildPlayerHandler(options =>
        {
            Build(options.target, (options.options & BuildOptions.Development) != 0);
            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        });
    }

    [MenuItem("Frame/Build GameRes")]
    public static void BuildActive() => Build(EditorUserBuildSettings.activeBuildTarget);

    public static void Build(BuildTarget target) => Build(target, EditorUserBuildSettings.development);

    private static void ValidateAssets()
    {
        const string root = "Assets/GameRes";
        var loadingPath = "Assets/Resources/" + ViewPath.viewPathDic[ViewId.Loading].Path + ".prefab";
        var loading = AssetDatabase.LoadAssetAtPath<GameObject>(loadingPath);
        if (!loading || !loading.GetComponent<LoadingView>())
            throw new BuildFailedException("Invalid startup view " + loadingPath);
        foreach (var dependency in AssetDatabase.GetDependencies(loadingPath))
            if (dependency.StartsWith(root + "/"))
                throw new BuildFailedException("Startup depends on GameRes: " + dependency);

        var addresses = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var guid in AssetDatabase.FindAssets("", new[] { root }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path) || !Path.HasExtension(path)) continue;
            var address = Path.GetFileName(Path.GetDirectoryName(path)) + "_" + Path.GetFileNameWithoutExtension(path);
            if (addresses.TryGetValue(address, out var existing))
                throw new BuildFailedException($"Duplicate address {address}: {existing}, {path}");
            addresses.Add(address, path);
        }
        foreach (var conf in ViewPath.viewPathDic.Values)
        {
            if (conf.Package == "Resources") continue;
            if (!addresses.TryGetValue(conf.Path, out var path) || !AssetDatabase.LoadAssetAtPath<GameObject>(path))
                throw new BuildFailedException("Invalid UI address: " + conf.Path);
        }
    }

    private static void Build(BuildTarget target, bool development)
    {
        ValidateAssets();
        var parameters = new BuiltinBuildParameters
        {
            BuildOutputRoot = AssetBundleBuilderHelper.GetDefaultBuildOutputRoot(),
            BuildinFileRoot = AssetBundleBuilderHelper.GetStreamingAssetsRoot(),
            BuildPipeline = EBuildPipeline.BuiltinBuildPipeline.ToString(),
            BuildBundleType = (int)EBuildBundleType.AssetBundle,
            BuildTarget = target,
            PackageName = GameAssets.PackageName,
            PackageVersion = PlayerSettings.bundleVersion + "-" + System.DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),
            EnableSharePackRule = true,
            EncryptionServices = new FileOffsetEncryption(),
            VerifyBuildingResult = true,
            BuildinFileCopyOption = EBuildinFileCopyOption.ClearAndCopyAll,
            CompressOption = development ? ECompressOption.Uncompressed : ECompressOption.LZ4
        };
        var result = new BuiltinBuildPipeline().Run(parameters, true);
        if (!result.Success)
            throw new BuildFailedException($"{result.FailedTask}: {result.ErrorInfo}");
        long bytes = new DirectoryInfo(result.OutputPackageDirectory).EnumerateFiles("*", SearchOption.AllDirectories)
            .Sum(file => file.Length);
        Debug.Log($"Built {parameters.PackageName} {parameters.PackageVersion} for {target}, {bytes} bytes");
        AssetDatabase.Refresh();
    }
}

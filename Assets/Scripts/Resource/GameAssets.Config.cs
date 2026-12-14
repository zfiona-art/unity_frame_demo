using System;
using Cysharp.Threading.Tasks;
using YooAsset;
using UnityEngine;

public static partial class GameAssets
{
    public const string MinerConfig = "Config_MinerConfig";
    public const string TaskConfig = "Config_TaskConfig";
    public const string PoolConfig = "Config_PoolConfig";

    public static async UniTask<string> ReadConfigAsync(string address)
    {
        var handle = YooAssets.GetPackage(PackageName).LoadAssetAsync<TextAsset>(address);
        try
        {
            await handle.ToUniTask();
            if (handle.AssetObject is TextAsset text) return text.text;
            throw new InvalidOperationException($"Cannot load {address}: {handle.LastError}");
        }
        finally
        {
            if (handle.IsValid) handle.Release();
        }
    }
}

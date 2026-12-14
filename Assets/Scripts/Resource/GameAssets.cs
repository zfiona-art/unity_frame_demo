using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;
using Object = UnityEngine.Object;

public static partial class GameAssets
{
    public const string PackageName = "GameRes";
    public static string RoleSpine(int id) => $"Spine_role{id}";

    // Replacing a slot invalidates the previous request, even across a pool round trip.
    public static async UniTask<T> LoadFor<T>(GameObject owner, string slot, string address) where T : Object
    {
        var handles = YooAssetHandleOwner.GetOrAdd(owner);
        var handle = YooAssets.GetPackage(PackageName).LoadAssetAsync<T>(address);
        handles.SetHandle(slot, handle);
        while (handle.IsValid && !handle.IsDone) await UniTask.Yield();
        if (!handles || !handles.IsCurrent(slot, handle) || !handle.IsValid) return null;
        if (handle.AssetObject is T asset) return asset;
        string reason = handle.LastError;
        handles.ReleaseHandle(slot);
        throw new InvalidOperationException($"Cannot load {address}: {reason}");
    }

    public static void ReleaseFor(GameObject owner, string slot)
    {
        if (owner && owner.TryGetComponent<YooAssetHandleOwner>(out var handles))
            handles.ReleaseHandle(slot);
    }
}

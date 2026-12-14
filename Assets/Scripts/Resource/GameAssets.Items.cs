using Manager;
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

public static partial class GameAssets
{
    internal static UniTask PrewarmItems(ObjectPoolMgr pool) => pool.Warm<MineDigrItem>();

    // The template collector uses AddressByFolderAndFileName.
    internal static string ItemPath<T>() where T : Component => "Item_" + typeof(T).Name;

    internal static Vector2 ItemSize<T>() where T : Component =>
        LoadItemPrefab<T>(PackageName, ItemPath<T>()).sizeDelta;

    public static T CreateItem<T>(Transform parent) where T : Component =>
        ObjectPoolMgr.Instance.Get<T>(PackageName, ItemPath<T>(), parent);

    public static void ReleaseItem(Component item) =>
        ObjectPoolMgr.Instance?.Release(item);

    public static void ReleaseItems(Transform parent) =>
        ObjectPoolMgr.Instance?.ReleaseChildren(parent);

    // A pool owns instances. GameAssets holds one template handle per package and path.
    private static readonly Dictionary<(string package, string path), AssetHandle> ItemPrefabs = new();

    internal static async UniTask<RectTransform> PreloadItemPrefab<T>() where T : Component
    {
        var key = (PackageName, ItemPath<T>());
        var handle = AcquireItemPrefab(key, true);
        while (handle.IsValid && !handle.IsDone)
            await UniTask.Yield();
        // Releasing during startup invalidates this request, even if a new pool has started.
        if (!handle.IsValid) return null;
        return ValidateItemPrefab<T>(key, handle);
    }

    internal static RectTransform LoadItemPrefab<T>(string package, string path) where T : Component
    {
        var key = (package, path);
        var handle = AcquireItemPrefab(key, false);
        if (!handle.IsDone) handle.WaitForAsyncComplete();
        return ValidateItemPrefab<T>(key, handle);
    }

    private static AssetHandle AcquireItemPrefab((string package, string path) key, bool preload)
    {
        if (ItemPrefabs.TryGetValue(key, out var handle) && handle.IsValid) return handle;
        var package = YooAssets.GetPackage(key.package);
        handle = preload ? package.LoadAssetAsync<GameObject>(key.path) : package.LoadAssetSync<GameObject>(key.path);
        ItemPrefabs[key] = handle;
        return handle;
    }

    private static RectTransform ValidateItemPrefab<T>((string package, string path) key, AssetHandle handle)
        where T : Component
    {
        if (handle.Status == EOperationStatus.Succeed && handle.AssetObject is GameObject prefab &&
            prefab.TryGetComponent<T>(out _) && prefab.TryGetComponent<RectTransform>(out var rect))
            return rect;

        string error = handle.LastError;
        ItemPrefabs.Remove(key);
        if (handle.IsValid) handle.Release();
        throw new InvalidOperationException($"Invalid item {key.package}/{key.path} for {typeof(T).Name}: {error}");
    }

    internal static void ReleaseTemplate((string package, string path) key)
    {
        if (ItemPrefabs.Remove(key, out var handle) && handle.IsValid)
            handle.Release();
    }

    internal static void ReleaseItemPrefabs()
    {
        foreach (var handle in ItemPrefabs.Values)
            if (handle.IsValid) handle.Release();
        ItemPrefabs.Clear();
    }
}

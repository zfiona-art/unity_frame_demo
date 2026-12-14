using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;
using DG.Tweening;
using FrameWork.Sound;
using UnityEngine.UI;

namespace FrameWork.UI
{
    public class UIManager : Singleton<UIManager>
    {
        private Dictionary<ViewType, Transform> viewParentDic = new();
        private Dictionary<string, ViewConf> viewPathDic = new();
        private readonly Dictionary<string, ViewBase> hiddenLayers = new();
        private List<ViewInfo> showingList = new();

        private GameObject activeTip;
        private int tipVersion;

        public void Init(Dictionary<string, ViewConf> dic)
        {
            CloseAll();
            viewParentDic.Clear();
            viewPathDic = dic;
        }

        public void AddViewConf(string viewId, ViewConf conf)
        {
            if (viewPathDic.ContainsKey(viewId))
                viewPathDic[viewId] = conf;
            else
                viewPathDic.Add(viewId, conf);
        }

        public UniTask LoadLayer(string viewId, ViewContextData contextData = null) =>
            OpenUI(viewId, ViewType.Layer, contextData);

        public async UniTask LoadPanel(string viewId, ViewContextData contextData = null)
        {
            await OpenUI(viewId, ViewType.Panel, contextData);
        }

        public async UniTask LoadPopUp(string viewId, ViewContextData contextData = null)
        {
            await OpenUI(viewId, ViewType.PopUp, contextData);
        }

        public void CloseView(string viewId)
        {
            ViewInfo info = GetViewInfo(viewId);
            if (info == null) return;

            showingList.Remove(info);
            info.isClose = true;
            if (!info.ViewBase)
            {
                return;
            }

            // Scene-owned layers retain their handles while hidden. Pending loads never enter this cache.
            if (info.ViewType == ViewType.Layer && viewPathDic[viewId].CacheLayer)
            {
                hiddenLayers[viewId] = info.ViewBase;
                info.ViewBase.gameObject.SetActive(false);
                if (viewPathDic[viewId].ExclusivePriority > 0) RefreshLayerVisibility();
                return;
            }

            void Release()
            {
                info.ViewBase.gameObject.SetActive(false);
                ReleaseChildren?.Invoke(info.ViewBase.transform);
                GameObject.Destroy(info.ViewBase.gameObject);
            }

            if (info.ViewType == ViewType.Layer)
            {
                Release();
                RefreshLayerVisibility();
            }
            else if (info.Suspended) Release();
            else info.ViewBase.CloseAnim(Release);
        }

        // Hide covered views without replaying their ShowView lifecycle on return.
        private void RefreshLayerVisibility()
        {
            ViewInfo exclusive = null;
            int priority = 0;
            foreach (var candidate in showingList)
            {
                if (!candidate.ViewBase || candidate.ViewType != ViewType.Layer)
                    continue;
                int value = viewPathDic[candidate.ViewId].ExclusivePriority;
                if (value > 0 && value >= priority)
                {
                    exclusive = candidate;
                    priority = value;
                }
            }
            foreach (var info in showingList)
            {
                if (!info.ViewBase) continue;
                bool suspend = exclusive != null && info != exclusive;
                if (info.Suspended == suspend) continue;
                info.Suspended = suspend;
                info.ViewBase.gameObject.SetActive(!suspend);
            }
        }

        public void ClearCachedLayers()
        {
            foreach (var layer in hiddenLayers.Values)
            {
                if (!layer)
                    continue;
                ReleaseChildren?.Invoke(layer.transform);
                Object.Destroy(layer.gameObject);
            }
            hiddenLayers.Clear();
        }

        public void CloseAll()
        {
            ClearTip();
            while (showingList.Count > 0)
                CloseView(showingList[showingList.Count - 1].ViewId);
            ClearCachedLayers();
        }

        public void CloseAllExceptLoading()
        {
            for (int i = showingList.Count - 1; i >= 0; --i)
                if (showingList[i].ViewId != ViewId.Loading)
                    CloseView(showingList[i].ViewId);
        }

        public async UniTask OpenUI(string viewId, ViewType viewType, ViewContextData contextData)
        {
            if (!viewPathDic.TryGetValue(viewId, out var conf))
                throw new System.ArgumentException("Unknown view: " + viewId);
            var current = GetViewInfo(viewId);
            if (current != null)
            {
                if (current.ViewType == viewType)
                {
                    if (viewType == ViewType.Layer)
                    {
                        current.ContextData = contextData;
                        if (current.ViewBase)
                        {
                            current.ViewBase.transform.SetAsLastSibling();
                            current.ViewBase.ShowView(viewId, contextData);
                        }
                    }
                    if (!current.ViewBase)
                        await UniTask.WaitUntil(() => current.isClose || current.ViewBase);
                    if (current.isClose) throw new System.OperationCanceledException();
                    return;
                }
                CloseView(viewId);
            }

            var info = new ViewInfo { ViewId = viewId, ContextData = contextData, ViewType = viewType };
            showingList.Add(info);
            AssetHandle handle = null;
            try
            {
                if (viewType == ViewType.Layer && hiddenLayers.Remove(viewId, out var cached) && cached)
                {
                    info.ViewBase = cached;
                    cached.transform.SetAsLastSibling();
                    cached.gameObject.SetActive(true);
                    cached.ShowView(viewId, contextData);
                    RefreshLayerVisibility();
                    return;
                }

                GameObject prefab;
                if (conf.Package == "Resources")
                {
                    var request = Resources.LoadAsync<GameObject>(conf.Path);
                    await request.ToUniTask();
                    prefab = request.asset as GameObject;
                }
                else
                {
                    handle = string.IsNullOrEmpty(conf.Package)
                        ? YooAssets.LoadAssetAsync<GameObject>(conf.Path)
                        : YooAssets.GetPackage(conf.Package).LoadAssetAsync<GameObject>(conf.Path);
                    await handle.ToUniTask();
                    prefab = handle.AssetObject as GameObject;
                }
                // The same id may already have a new request after a close and reopen.
                if (info.isClose) throw new System.OperationCanceledException();
                if (!prefab || !prefab.GetComponent<ViewBase>())
                    throw new System.InvalidOperationException($"Invalid UI prefab: {viewId} ({conf.Package}/{conf.Path})");
                var window = Object.Instantiate(prefab, GetViewParent(viewType));
                info.ViewBase = window.GetComponent<ViewBase>();
                if (handle != null)
                {
                    YooAssetHandleOwner.GetOrAdd(window).SetHandle("prefab", handle);
                    handle = null;
                }
                SetLayerRecursively(window, LayerMask.NameToLayer("UI"));
                if (Localization.localizationHasBeenSet)
                    LocalizationMgr.Instance.LocalizeNode(window);
                window.SetActive(true);
                info.ViewBase.ShowView(viewId, info.ContextData);
                if (GlobalButtonSounds) addGlobalButtonClick(window);

                RefreshLayerVisibility();
            }
            catch
            {
                info.isClose = true;
                showingList.Remove(info);
                if (info.ViewBase)
                {
                    ReleaseChildren?.Invoke(info.ViewBase.transform);
                    Object.Destroy(info.ViewBase.gameObject);
                }
                RefreshLayerVisibility();
                throw;
            }
            finally
            {
                if (handle is { IsValid: true }) handle.Release();
            }
        }

        public System.Action<Transform> ReleaseChildren { get; set; }

        public bool GlobalButtonSounds { get; set; } = true;

        public void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        public bool IsShowing(string viewId)
        {
            return GetViewInfo(viewId) is { Suspended: false };
        }

        public bool HasOpenPanelOrPopup()
        {
            foreach (var info in showingList)
            {
                // Include pending loads so background hints stop as soon as a panel opens.
                if (!info.isClose && !info.Suspended && (info.ViewType == ViewType.Panel || info.ViewType == ViewType.PopUp))
                    return true;
            }
            return false;
        }

        public ViewBase GetViewComp(string viewId)
        {
            var info = GetViewInfo(viewId);
            return info?.ViewBase;
        }

        public ViewInfo GetViewInfo(string viewId)
        {
            for (var i = 0; i < showingList.Count; i++)
            {
                var info = showingList[i];
                if (info.ViewId == viewId) return info;
            }

            return null;
        }


        private Transform GetViewParent(ViewType viewType)
        {
            if (viewParentDic.TryGetValue(viewType, out var existing) && existing)
            {
                return viewParentDic[viewType];
            }

            viewParentDic.Remove(viewType);
            switch (viewType)
            {
                case ViewType.Panel:
                    var panel = GameObject.Find("UI/Panel").transform;
                    viewParentDic.Add(viewType, panel);
                    return panel;

                case ViewType.PopUp:
                    var popUp = GameObject.Find("UI/PopUp").transform;
                    viewParentDic.Add(viewType, popUp);
                    return popUp;

                default:
                    var layer = GameObject.Find("UI/Layer").transform;
                    viewParentDic.Add(viewType, layer);
                    return layer;
            }
        }

        private void addGlobalButtonClick(GameObject obj)
        {
            // 为所有按钮添加全局点击事件
            Button[] allButtons = obj.transform.GetComponentsInChildren<Button>(true);
            foreach (Button btn in allButtons)
            {
                btn.onClick.AddListener(() => OnGlobalButtonClick(btn.gameObject));
            }
        }

        private void OnGlobalButtonClick(GameObject button)
        {
            SoundManager.Instance.PlaySound("Sounds_click").Forget();
            SoundManager.Instance.Vibrate(20, 50);
        }

        /// <summary>key 必须是 LanguageConfig 中的 LanguageKey；args 仅用于占位符替换。</summary>
        public void Tip(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key) || !Localization.Exists(key))
            {
                Debug.LogError($"Tip LanguageKey is not configured: {key}");
                return;
            }
            string localized = LocalizationUtil.GetLocalValue(key, args);
            if (string.IsNullOrEmpty(localized))
            {
                localized = key;
            }
            ShowTip(localized).Forget();
        }

        private void ClearTip()
        {
            tipVersion++;
            if (!activeTip)
                return;

            Object.Destroy(activeTip);
            activeTip = null;
        }

        private async UniTask ShowTip(string msg)
        {
            if (!viewPathDic.TryGetValue(ViewId.MsgTip, out ViewConf conf)) return;
            ClearTip();
            int version = tipVersion;
            var prefabHandle = string.IsNullOrEmpty(conf.Package)
                ? YooAssets.LoadAssetAsync<GameObject>(conf.Path)
                : YooAssets.GetPackage(conf.Package).LoadAssetAsync<GameObject>(conf.Path);
            GameObject g;
            try
            {
                await prefabHandle.ToUniTask();
                if (version != tipVersion)
                    return;
                var prefab = prefabHandle.AssetObject as GameObject;
                if (prefab == null)
                {
                    Debug.LogError($"Failed to load MsgTip '{conf.Path}': {prefabHandle.LastError}");
                    return;
                }

                g = Object.Instantiate(prefab, GetViewParent(ViewType.PopUp));
                activeTip = g;
                YooAssetHandleOwner.GetOrAdd(g).SetHandle("prefab", prefabHandle);
                prefabHandle = null;
            }
            finally
            {
                if (prefabHandle is { IsValid: true })
                    prefabHandle.Release();
            }
            g.GetComponent<MsgTip>().Play(msg).OnComplete(() =>
            {
                if (activeTip == g)
                    activeTip = null;
                Object.Destroy(g);
            });
        }
    }
}

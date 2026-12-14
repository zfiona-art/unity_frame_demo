using System;
using System.Collections.Generic;
using LitJson;
using Cysharp.Threading.Tasks;
using FrameWork.Sound;
using FrameWork.UI;
using Manager;
using UnityEngine;
using YooAsset;

public class AppEntrance : MonoBehaviour
{
    public EPlayMode PlayMode = EPlayMode.EditorSimulateMode;
    private static AppEntrance _ins;
    public static AppEntrance Instance => _ins;

    private bool inited;
    private ViewRouter router;

    /// <summary>First-login award: 150 SAT (0.00000150 BTC), stored in 10^-17 BTC units.</summary>
    public const long FirstLoginBtcAward = 150_000_000_000L;

    void Awake()
    {
        Application.targetFrameRate = 60;
        Application.lowMemory += OnLowMemory;
        _ins = this;

        PlatformHelper.Init(EntranceParam.packageName);
        Init().Forget(err =>
        {
            Debug.LogWarning("InitErr: " + err.Message);
            Debug.LogException(err);
        });
    }

    private async UniTask Init()
    {
#if UNITY_EDITOR
        PlayMode = EPlayMode.EditorSimulateMode;
#else
        PlayMode = EPlayMode.OfflinePlayMode;
#endif
        DataHander.Instance.LoginCount += 1;
        ModelMgr.Instance.Init();


        YooAssets.Initialize();
        SoundManager.Instance.Init();
        UIManager.Instance.Init(ViewPath.viewPathDic);
        UIManager.Instance.ReleaseChildren = GameAssets.ReleaseItems;
        router = gameObject.AddComponent<ViewRouter>();

        await LoadingStart();
        _lastIncomeMill = TimeUtil.GetCurrentUTCMilliSeconds();
        inited = true;
        SoundManager.Instance.PlayMusic("Sounds_bgm").Forget();
        GameEvent.Send(GameEvent.LoadProgress, 1f);
        await router.ShowMain();
    }

    private async UniTask LoadingStart()
    {
        await router.ShowLoading();
        string packageName = GameAssets.PackageName;
        var package = YooAssets.TryGetPackage(packageName) ?? YooAssets.CreatePackage(packageName);
        YooAssets.SetDefaultPackage(package);
        switch (PlayMode)
        {
            case EPlayMode.EditorSimulateMode:
                await InitEditorPackage(package);
                break;
            default:
                await InitOfflinePackage(package);
                break;
        }

        GameEvent.Send(GameEvent.LoadProgress, .35f);
        var config = new LanguagePathConfig { Package = packageName };
        await LocalizationMgr.Instance.Init(PlatformHelper.Platform.DeviceInfo().lan, config);
        await ConfigManager.Instance.Init();
        GameEvent.Send(GameEvent.LoadProgress, .7f);
        await ObjectPoolMgr.Instance.Init();
        GameEvent.Send(GameEvent.LoadProgress, .9f);
        ModelMgr.Instance.Game.CheckOffline();
        ModelMgr.Instance.Task.Init();
        Debug.Log("当前语言和国家: " + PlatformHelper.Platform.DeviceInfo().lan + "," + PlatformHelper.Platform.DeviceInfo().cou);
        await Login();
    }

    private async UniTask InitEditorPackage(ResourcePackage package)
    {
        var buildResult = EditorSimulateModeHelper.SimulateBuild(GameAssets.PackageName);
        var packageRoot = buildResult.PackageRootDirectory;
        var editorFileSystemParams = FileSystemParameters.CreateDefaultEditorFileSystemParameters(packageRoot);
        var initParameters = new EditorSimulateModeParameters();
        initParameters.EditorFileSystemParameters = editorFileSystemParams;
        var initOperation = package.InitializeAsync(initParameters);
        await initOperation.ToUniTask();
        if (initOperation.Status == EOperationStatus.Succeed)
            Debug.Log("资源包初始化成功！");
        else
            throw new InvalidOperationException(initOperation.Error);

        var op = package.RequestPackageVersionAsync();
        await op;
        if (op.Status != EOperationStatus.Succeed) throw new InvalidOperationException(op.Error);
        var manifest = package.UpdatePackageManifestAsync(op.PackageVersion);
        await manifest;
        if (manifest.Status != EOperationStatus.Succeed) throw new InvalidOperationException(manifest.Error);
    }

    private async UniTask InitOfflinePackage(ResourcePackage package)
    {
        var buildinFileSystemParams =
            FileSystemParameters.CreateDefaultBuildinFileSystemParameters(new FileOffsetDecryption());
        var initParameters = new OfflinePlayModeParameters();
        initParameters.BuildinFileSystemParameters = buildinFileSystemParams;
        var initOperation = package.InitializeAsync(initParameters);
        await initOperation.ToUniTask();

        if (initOperation.Status == EOperationStatus.Succeed)
            Debug.Log("资源包初始化成功！");
        else
            throw new InvalidOperationException(initOperation.Error);

        var op = package.RequestPackageVersionAsync();
        await op;
        if (op.Status != EOperationStatus.Succeed) throw new InvalidOperationException(op.Error);
        var manifest = package.UpdatePackageManifestAsync(op.PackageVersion);
        await manifest;
        if (manifest.Status != EOperationStatus.Succeed) throw new InvalidOperationException(manifest.Error);
    }

    private async UniTask Login()
    {
        while (true)
        {
            var success = await RequestLoginAsync();
            if (success)
            {
                break;
            }
            await WaitForLoginRetryAsync();
        }
    }

    private UniTask<bool> RequestLoginAsync()
    {
        var tcs = new UniTaskCompletionSource<bool>();
        NetClient.RequestLogin((NetLoginInfo info) =>
        {
            try
            {
                Debug.Log("net info: " + JsonMapper.ToJson(info?.dic));
                MiscConfig configs = null;
                if (info?.dic != null && info.dic.TryGetValue("MiscConfig", out var configValue) && configValue != null)
                {
                    configs = JsonMapper.ToObject<MiscConfig>(configValue.ToString());
                    ModelMgr.Instance.Common.SetMiscConfig(configs);
                }

                tcs.TrySetResult(true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Invalid login configuration: {e.Message}");
                tcs.TrySetResult(false);
            }
        }, () =>
        {
            Debug.LogWarning("NetEnterInfo request failed");
            tcs.TrySetResult(false);
        });
        return tcs.Task;
    }

    private async UniTask WaitForLoginRetryAsync()
    {
        var tcs = new UniTaskCompletionSource();
        Action retryAction = () => tcs.TrySetResult();
        GameEvent.Send(GameEvent.NetworkFailed, new LoginRetryRequest(retryAction));
        await tcs.Task;
    }


    private long _lastIncomeMill;
    private bool _paused;

    void Update()
    {
        if (!inited || _paused) return;
        var now = TimeUtil.GetCurrentUTCMilliSeconds();
        if (now < _lastIncomeMill) _lastIncomeMill = now;
        if (now - _lastIncomeMill < 1000) return;
        SettleIncome(now);
    }

    void OnApplicationPause(bool pause)
    {
        if (_paused == pause) return;
        _paused = pause;
        if (pause)
        {
            if (!inited) return;
            SettleIncome(TimeUtil.GetCurrentUTCMilliSeconds());
            if (ModelMgr.Instance.Game != null)
            {
                ModelMgr.Instance.Game.OnOffline();
            }
            CustomPrefesUtil.ForceSave();
        }
        else
        {
            if (!inited) return;
            if (ModelMgr.Instance.Game != null)
            {
                ModelMgr.Instance.Game.CheckOffline();
                _lastIncomeMill = TimeUtil.GetCurrentUTCMilliSeconds();
            }
        }
    }

    public void SettlePendingIncome()
    {
        if (inited && !_paused) SettleIncome(TimeUtil.GetCurrentUTCMilliSeconds());
    }

    private void SettleIncome(long now)
    {
        ModelMgr.Instance.Game.SettleOnlineCash(_lastIncomeMill, now);
        _lastIncomeMill = now;
    }

    void OnDestroy()
    {
        Application.lowMemory -= OnLowMemory;
        UIManager.Instance.CloseAll();
        UIManager.Instance.ReleaseChildren = null;
        _ins = null;
        if (inited && !_paused) SettleIncome(TimeUtil.GetCurrentUTCMilliSeconds());
        if (inited && !_paused) ModelMgr.Instance.Game.OnOffline();
        CustomPrefesUtil.ForceSave();
    }

    private void OnLowMemory()
    {
        SoundManager.Instance.ReleaseAudioCaches();
        SoundManager.Instance.StopAllLoopSounds();
        UIManager.Instance.ClearCachedLayers();
        if (ObjectPoolMgr.Instance) ObjectPoolMgr.Instance.ClearIdle();
        Resources.UnloadUnusedAssets();
    }
}

public class EntranceParam
{
    public const string packageName = "com.bitcoin.idleminer";
}

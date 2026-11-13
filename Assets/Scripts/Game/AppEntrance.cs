using System;
using System.Collections.Generic;
using LitJson;
using Cysharp.Threading.Tasks;
using FrameWork.Sound;
using FrameWork.UI;
using UnityEngine;
using YooAsset;

public class AppEntrance : MonoBehaviour
{
    public EPlayMode PlayMode = EPlayMode.EditorSimulateMode;
    private static AppEntrance _ins;
    public static AppEntrance Instance => _ins;

    private bool inited;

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

        await LoadingStart();
        _lastIncomeMill = TimeUtil.GetCurrentUTCMilliSeconds();
        inited = true;
        SoundManager.Instance.PlayMusic("Sounds_bgm").Forget();
        UIManager.Instance.LoadLayer(ViewId.Main).Forget();

        LoadingView loadingView = UIManager.Instance.GetViewComp(ViewId.Loading) as LoadingView;
        loadingView?.WaitClose(0.1f);
    }

    private async UniTask LoadingStart()
    {
        await UIManager.Instance.LoadPopUp(ViewId.Loading);
        string packageName = "GameRes";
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

        var config = new LanguagePathConfig { Package = "GameRes" };
        await LocalizationMgr.Instance.Init(PlatformHelper.Platform.DeviceInfo().lan, config);
        await ConfigManager.Instance.Init();
        ModelMgr.Instance.Game.CheckOffline();
        ModelMgr.Instance.Task.Init();
        Debug.Log("当前语言和国家: " + PlatformHelper.Platform.DeviceInfo().lan + "," + PlatformHelper.Platform.DeviceInfo().cou);
        await Login();
    }

    private async UniTask InitEditorPackage(ResourcePackage package)
    {
        var buildResult = EditorSimulateModeHelper.SimulateBuild("GameRes");
        var packageRoot = buildResult.PackageRootDirectory;
        var editorFileSystemParams = FileSystemParameters.CreateDefaultEditorFileSystemParameters(packageRoot);
        var initParameters = new EditorSimulateModeParameters();
        initParameters.EditorFileSystemParameters = editorFileSystemParams;
        var initOperation = package.InitializeAsync(initParameters);
        await initOperation.ToUniTask();
        if (initOperation.Status == EOperationStatus.Succeed)
            Debug.Log("资源包初始化成功！");
        else
            Debug.LogError($"资源包初始化失败：{initOperation.Error}");

        var op = package.RequestPackageVersionAsync();
        await op;
        await package.UpdatePackageManifestAsync(op.PackageVersion);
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
            Debug.LogError($"资源包初始化失败：{initOperation.Error}");

        var op = package.RequestPackageVersionAsync();
        await op;
        await package.UpdatePackageManifestAsync(op.PackageVersion);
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
        if (UIManager.Instance.IsShowing(ViewId.NetErrView))
        {
            var netErrPop = UIManager.Instance.GetViewComp(ViewId.NetErrView) as NetErrView;
            netErrPop?.SetRetryAction(retryAction);
        }
        else
        {
            await UIManager.Instance.LoadPopUp(ViewId.NetErrView, new ViewContextData(retryAction));
        }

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
        if (inited && !_paused) SettleIncome(TimeUtil.GetCurrentUTCMilliSeconds());
        if (inited && !_paused) ModelMgr.Instance.Game.OnOffline();
        CustomPrefesUtil.ForceSave();
    }

    private void OnLowMemory()
    {
        SoundManager.Instance.ReleaseAudioCaches();
        SoundManager.Instance.StopAllLoopSounds();
        Resources.UnloadUnusedAssets();
    }
}

public class EntranceParam
{
    public const string packageName = "com.bitcoin.idleminer";
}

using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using FrameWork.Message;
using FrameWork.UI;
using UnityEngine;

public enum AdPlacement
{
    Checkin,
    MainRecruit,
    TavernRecruit,
    ShopDiamond,
    TaskStep,
    InterAd,
}

public class CommonModel
{

    private bool _removeAds = false;

    public bool removeAds
    {
        get => _removeAds;
        set
        {
            _removeAds = value;
        }
    }

    // Activity time tracking
    private float _activityTime = 0;
    private float _saveDt = 0;
    private float _activeDt = 0;

    // Interstitial tracking
    public int failIntersCheckNum = 0;
    public int winIntersCheckNum = 0;
    public bool isShownFailInter = false;
    public bool showWinInter = false;
    public int showWinInterLevel = 0;
    public int interAdCount = 0;
    public long lastInterstitialTime = 0;

    public int bonusInterAdInterval = 2;
    public int failAdInterval = 1;

    // Other stats
    public int enterHallTimes = 0;
    public int passTimesForRateus = 0;
    public int passLevel = 0;
    public long firstEnterTime = 0;
    public int todayRateShowTimes = 0;

    public MiscConfig miscConfig;

    public CommonModel()
    {
        lastInterstitialTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _activityTime = CustomPrefesUtil.GetCommonData("ActivityTime", 0f);
        firstEnterTime = CustomPrefesUtil.GetCommonData("FirstEnterTime", 0L);
        if (firstEnterTime == 0)
        {
            firstEnterTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            CustomPrefesUtil.SaveCommonData("FirstEnterTime", firstEnterTime);
        }
    }

    #region Activity Time

    public int activityTime => Mathf.CeilToInt(_activityTime);
    public int activityDt => Mathf.CeilToInt(_activeDt);

    #endregion

    #region Ad Methods

    public void SetMiscConfig(MiscConfig config)
    {
        miscConfig = config;
    }

    public bool IsCleanMode()
    {
        var config = GetMiscConfig();
        return config == null || config.vertrl == PlatformHelper.Platform.DeviceInfo().ver;
    }

    public MiscConfig GetMiscConfig()
    {
        return miscConfig;
    }


    public void PlayInterAds()
    {
    }

    public void PlayAd(string adFormat, string placementName, Action<AdInfo> act = null)
    {
        act?.Invoke(new AdInfo
        {
            adFormat = adFormat,
            placementName = StringUtil.ToSnakeCase(placementName),
            status = adFormat == AdFormat.REWARD ? AdStatus.RewardUser : AdStatus.Close
        });
    }

    #endregion

    #region Logging

    public string GenRandomId()
    {
        var id = Guid.NewGuid().ToString().Replace("-", "");
        return id;
    }

    public string GenUUID() => GenRandomId();

    public static string GetAppCode()
    {
#if UNITY_ANDROID
        return "Android@BitcoinMinerIdleEmpire";
#else
        return "iOS@BitcoinMinerIdleEmpire";
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern IntPtr GetKeychainItem(string key);

    [DllImport("__Internal")]
    private static extern void FreeKeychainItem(IntPtr ptr);

    [DllImport("__Internal")]
    private static extern void SetKeychainItem(string key, string value);
#endif

    private const string UuidKey = "unique_uuid";
    private const string SdkUuidKey = "sdk_unique_uuid";
    private static string _sdkUuid;

    public static string GetUuid()
    {
        if (!string.IsNullOrEmpty(_sdkUuid)) return _sdkUuid;
#if UNITY_IOS && !UNITY_EDITOR
        IntPtr ptr = GetKeychainItem(UuidKey);
        if (ptr != IntPtr.Zero)
        {
            try
            {
                _sdkUuid = Marshal.PtrToStringAnsi(ptr);
            }
            finally
            {
                FreeKeychainItem(ptr);
            }
            if (!string.IsNullOrEmpty(_sdkUuid)) return _sdkUuid;
        }
#endif
        // Retain the ID created before Keychain support was migrated.
        _sdkUuid = PlayerPrefs.GetString(SdkUuidKey, string.Empty);
        if (string.IsNullOrEmpty(_sdkUuid))
        {
            _sdkUuid = GetAppCode() + "@" + Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(SdkUuidKey, _sdkUuid);
            PlayerPrefs.Save();
        }
#if UNITY_IOS && !UNITY_EDITOR
        SetKeychainItem(UuidKey, _sdkUuid);
#endif
        return _sdkUuid;
    }


    #endregion

    #region Network

    /// <summary>
    /// 强制网络检查逻辑
    /// </summary>
    public async Task CheckForceNet(int times = 0)
    {
        if (GameConst.CheckForceNet == 0) return;
        var tcs = new System.Threading.Tasks.TaskCompletionSource<string>();
        string pingUrl = GameConfig.Network.NetworkConfigLoader.Instance.Ping;
        Network.Manager.NetworkManager.Instance.GetRequest(
            new Uri(pingUrl),
            null,
            (string result) => tcs.TrySetResult(result),
            (Network.Manager.NetworkError error) => tcs.TrySetResult(null)
        );
        var response = await tcs.Task;
        if (response != null)
        {
            if (UIManager.Instance.IsShowing(ViewId.NetErrView))
            {
                UIManager.Instance.CloseView(ViewId.NetErrView);
            }

            return;
        }

        times++;
        if (times >= 3)
        {
            if (!UIManager.Instance.IsShowing(ViewId.NetErrView))
            {
                await UIManager.Instance.LoadPopUp(ViewId.NetErrView);
            }
            else
            {
                UIManager.Instance.Tip("tips.network_request_failed");
            }

            return;
        }

        await CheckForceNet(times);
    }

    #endregion
}

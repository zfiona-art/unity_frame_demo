using System;
using System.Collections.Generic;
using GameConfig.Network;
using UnityEngine;
using System.Globalization;
using System.Runtime.InteropServices;

#if UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

#if UNITY_IOS
public class IosPlatform : IPlatform
{
    private DeviceInfo deviceInfo = new DeviceInfo();

#if UNITY_IOS && !UNITY_EDITOR
    private AuthorizationRequest notificationAuthorizationRequest;

    [DllImport("__Internal")]
    private static extern void NativeVibrate(int duration, int amplitude);
#endif

    public IosPlatform()
    {
        RegionInfo region = RegionInfo.CurrentRegion;

        var did = SystemInfo.deviceUniqueIdentifier;
        deviceInfo.pkg = Application.identifier;
        deviceInfo.brd = SystemInfo.deviceName;
        deviceInfo.mod = SystemInfo.deviceModel;
        deviceInfo.cou = region.TwoLetterISORegionName;
        deviceInfo.lan = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant(); 
        deviceInfo.ver = Application.version;
        deviceInfo.aid = did.Replace("-", "");
        deviceInfo.gaid = did;
        deviceInfo.uid = deviceInfo.aid;
        deviceInfo.os = SystemInfo.operatingSystem;
        var sid = DataHander.Instance.Sid;
        if (string.IsNullOrEmpty(sid))
        {
            sid = System.Guid.NewGuid().ToString();
        }
        deviceInfo.sid = sid;
        deviceInfo.bucket = (sid.GetHashCode() % 100).ToString();
    }

    public DeviceInfo DeviceInfo()
    {
        return deviceInfo;
    }


    public string Did()
    {
        return deviceInfo.gaid;

    }

    public string Uid()
    {
        return deviceInfo.uid;
    }

    public bool IsProd()
    {
        return true;
    }

    public void SetGaid(string gaid)
    {
        deviceInfo.gaid = gaid;
    }

    public string Platform()
    {
        return "ios";
    }

    public void Vibrate(int duration, int amplitude)
    {
#if UNITY_IOS && !UNITY_EDITOR
        try
        {
            amplitude = Mathf.Clamp(amplitude, 0, 255);
            duration = Mathf.Max(duration, 0);
            NativeVibrate(duration, amplitude);
        }
        catch (Exception e)
        {
            Debug.LogWarning("NativeVibrate failed: " + e.Message);
        }
#endif
    }


    public Dictionary<string, string> GetCommonLogParamDic()
    {
        Dictionary<string, string> dic = new Dictionary<string, string>();
        return dic;
    }

    public void SendAdjustEvent(string eventName, string jsonStr)
    {

    }
    public void SendFirebaseEvent(string eventName, string jsonStr)
    {

    }
    public void SendOursEvent(string eventName, string jsonStr)
    {

    }
    public void LoadAd(string adFormat)
    {

    }
    public bool IsAdReady(string adFormat, string placementName)
    {
        return true;
    }

    public void PlayAd(string adFormat, string placementName, string ext, Action<AdInfo> act = null)
    {

    }
    public void CopyStr(string str)
    {

    }
    public void RateUs()
    {

    }

    public void SetCustomData(string json)
    {

    }
    
    public bool IsNotificationEnabled()
    {
#if UNITY_IOS && !UNITY_EDITOR
        try
        {
            var status = iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
            return status == AuthorizationStatus.Authorized ||
                   status == AuthorizationStatus.Provisional ||
                   status == AuthorizationStatus.Ephemeral;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to check iOS notification permission: {exception}");
            return false;
        }
#else
        return true;
#endif
    }

    public void OpenNotificationSettings()
    {
#if UNITY_IOS && !UNITY_EDITOR
        try
        {
            // Keep repeated clicks from starting another request while the prompt is open.
            if (notificationAuthorizationRequest != null)
            {
                if (!notificationAuthorizationRequest.IsFinished)
                {
                    return;
                }

                notificationAuthorizationRequest.Dispose();
                notificationAuthorizationRequest = null;
            }

            if (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus ==
                AuthorizationStatus.NotDetermined)
            {
                notificationAuthorizationRequest = new AuthorizationRequest(
                    AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound,
                    false);
                return;
            }

            iOSNotificationCenter.OpenNotificationSettings();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Failed to open iOS notification settings: {exception}");
            Application.OpenURL("app-settings:");
        }
#endif
    }
    
    public string Token()
    {
        var str = deviceInfo.uid + ";" + deviceInfo.cou + ";" + deviceInfo.pkg + ";" + deviceInfo.ver;
        return AESUtils.AESEncrtyptToStr(str, NetworkConfigLoader.Instance.GetEnBytes(),
            NetworkConfigLoader.Instance.GetEnBytes());
    }
    
    public void Purchase(string productId, Action<bool> onComplete = null)
    {
        
    }
}
#endif
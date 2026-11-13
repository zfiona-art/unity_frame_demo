using System;
using Network.Base;

public partial class NetClient
{
    public static void RequestLogin(Action<NetLoginInfo> onSuccess, Action onFail = null)
    {
        var req = new ClientBaseRequest<LoginReqOp, LoginReqInput, LoginReqOutput>();
        req.ConfigHttpHeader(PlatformHelper.Platform.Token());
        req.RequestAPI.input.did = PlatformHelper.Platform.Did();
        req.RequestAPI.input.lan = PlatformHelper.Platform.DeviceInfo().lan;
        req.RequestAPI.input.bucket = PlatformHelper.Platform.DeviceInfo().bucket;

        req.RequestWithEnc((output) =>
        {
            if (output.Response != null)
            {
                if (output.Response.code != 0)
                {
                    // UIManager.Instance.Tip(LocalizationUtil.GetFillValue(output.Response.message));
                    onFail?.Invoke();
                }
                else
                {
                    onSuccess?.Invoke(output.Response.data);
                }
            }
            else
                onFail?.Invoke();
        }, (networkError) =>
        {
            onFail?.Invoke();
        });
    }
}

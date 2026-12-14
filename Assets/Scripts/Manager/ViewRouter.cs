using Cysharp.Threading.Tasks;
using FrameWork.Message;
using FrameWork.UI;

public sealed class ViewRouter : MessageBehaviour
{
    protected override string[] Events { get; } =
    {
        GameEvent.OpenSettings, GameEvent.CloseSettings, GameEvent.Notice,
        GameEvent.NetworkFailed, GameEvent.NetworkReady, GameEvent.RetryNetwork
    };

    public UniTask ShowLoading() => UIManager.Instance.LoadLayer(ViewId.Loading);

    public async UniTask ShowMain()
    {
        var ui = UIManager.Instance;
        await ui.LoadLayer(ViewId.Main);
        ui.CloseView(ViewId.Loading);
    }

    protected override void Receive(MessageBody message)
    {
        var ui = UIManager.Instance;
        switch (message.name)
        {
            case GameEvent.OpenSettings:
                ui.LoadPanel(ViewId.SettingView).Forget();
                break;
            case GameEvent.CloseSettings:
                if (!ui.IsShowing(ViewId.SettingView)) return;
                ui.CloseView(ViewId.SettingView);
                ModelMgr.Instance.Common.PlayInterAds();
                break;
            case GameEvent.Notice:
                ui.Tip((string)message.param[0]);
                break;
            case GameEvent.NetworkFailed:
                var request = message.param.Length > 0 ? message.param[0] as LoginRetryRequest : null;
                if (ui.IsShowing(ViewId.NetErrView))
                {
                    if (request == null)
                    {
                        ui.Tip("tips.network_request_failed");
                        return;
                    }
                    ui.CloseView(ViewId.NetErrView);
                }
                ui.LoadPopUp(ViewId.NetErrView, new NetworkErrorContext { Retry = request?.Retry }).Forget();
                break;
            case GameEvent.NetworkReady:
                ui.CloseView(ViewId.NetErrView);
                break;
            case GameEvent.RetryNetwork:
                _ = ModelMgr.Instance.Common.CheckForceNet();
                break;
        }
    }
}

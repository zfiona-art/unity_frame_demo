using FrameWork.Message;

public static class GameEvent
{
    public const string OpenSettings = "UI.OpenSettings";
    public const string CloseSettings = "UI.CloseSettings";
    public const string Notice = "UI.Notice";
    public const string LoadProgress = "Startup.Progress";
    public const string NetworkFailed = "Network.Failed";
    public const string NetworkReady = "Network.Ready";
    public const string RetryNetwork = "Network.Retry";

    public static void Send(string key, params object[] args) =>
        MessageManager.Instance.SendMessage(key, args);

    public const string Update_Money = "Update_Money";
    public const string Update_Diamond = "Update_Diamond";
    public const string TASK_CHANGE = "task_change";
    public const string MINER_CHANGE = "miner_change";

}

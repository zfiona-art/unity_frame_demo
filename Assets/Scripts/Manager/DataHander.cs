public class DataHander : Singleton<DataHander>
{
    public int LoginCount
    {
        get { return Get("login_count", 0); }
        set { Save("login_count", value); }
    }

    public int ShownGuide
    {
        get { return Get("shown_guide", 0); }
        set { Save("shown_guide", value); }
    }

    public long CashNum
    {
        get { return Get("coin_num", (long)0); }
        set { Save("coin_num", value); }
    }

     public long DiamondNum
    {
        get { return Get("diamond_num", 0); }
        set { Save("diamond_num", value); }
    }

    public long OfflineTime
    {
        get { return Get("offline_time", (long)0); }
        set { Save("offline_time", value); }
    }

    public string MinersSaveStr
    {
        get { return Get("miner_save_str", ""); }
        set { Save("miner_save_str", value); }
    }

    /// <summary>JSON-serialized task progress state for each task.</summary>
    public string TaskSaveStr
    {
        get { return Get("task_save_str", ""); }
        set { Save("task_save_str", value); }
    }

    /// <summary>Total accumulated task progress.</summary>
    public int TaskProgress
    {
        get { return Get("task_progress", 0); }
        set { Save("task_progress", value); }
    }
    
    public string Sid
    {
        get { return Get("sid", ""); }
        set { Save("sid", value); }
    }

    private void Save<T>(string key, T value)
    {
        CustomPrefesUtil.SaveCommonData(key, value);
    }

    private T Get<T>(string key, T defaultValue)
    {
        return CustomPrefesUtil.GetCommonData(key, defaultValue);
    }
}

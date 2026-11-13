using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitJson;
using UnityEngine;
using YooAsset;

public class ConfigManager : Singleton<ConfigManager>
{
    public List<MinerConfigItem> MinerConfigItems = new();
    public TaskConfigRoot TaskConfig = new();
    private readonly Dictionary<int, MinerConfigItem> _minersById = new();

    public async UniTask Init()
    {
        await UniTask.WhenAll(
            InitMinerConfig(),
            InitTaskConfig()
        );
    }

    public async UniTask InitMinerConfig()
    {
        var handle = YooAssets.LoadAssetAsync<TextAsset>("Config_MinerConfig");
        try
        {
            await handle.ToUniTask();
            var asset = handle.AssetObject as TextAsset;
            if (asset == null) throw new System.InvalidOperationException("Missing Miner config asset");
            MinerConfigItems = JsonMapper.ToObject<List<MinerConfigItem>>(asset.text);
            _minersById.Clear();
            foreach (var config in MinerConfigItems)
                if (config != null && !_minersById.ContainsKey(config.miner_id))
                    _minersById.Add(config.miner_id, config);
        }
        finally
        {
            if (handle.IsValid) handle.Release();
        }
    }

    public async UniTask InitTaskConfig()
    {
        var handle = YooAssets.LoadAssetAsync<TextAsset>("Config_TaskConfig");
        try
        {
            await handle.ToUniTask();
            var asset = handle.AssetObject as TextAsset;
            if (asset == null) throw new System.InvalidOperationException("Missing Task config asset");
            TaskConfig = JsonMapper.ToObject<TaskConfigRoot>(asset.text);
        }
        finally
        {
            if (handle.IsValid) handle.Release();
        }
    }

    public MinerConfigItem GetMinerConfigItem(int minerId)
    {
        return _minersById.TryGetValue(minerId, out var config) ? config : null;
    }
    
    public TaskConfigItem GetTaskConfigItem(int taskId)
    {
        return TaskConfig.tasks?.Find(x => x.id == taskId);
    }

    public TaskMilestoneItem GetMilestoneByProgress(int progress)
    {
        return TaskConfig.milestones?.Find(x => x.progress == progress);
    }
}

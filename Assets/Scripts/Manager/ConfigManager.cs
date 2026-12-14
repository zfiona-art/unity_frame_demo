using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitJson;
using UnityEngine;

public class ConfigManager : Singleton<ConfigManager>
{
    public List<MinerConfigItem> MinerConfigItems = new();
    public TaskConfigRoot TaskConfig = new();
    private readonly Dictionary<int, MinerConfigItem> _minersById = new();

    public async UniTask Init()
    {
        await UniTask.WhenAll(
            InitMinerConfig(),
            InitTaskConfig(),
            InitPoolConfig()
        );
    }

    public async UniTask InitMinerConfig()
    {
        var json = await GameAssets.ReadConfigAsync(GameAssets.MinerConfig);
        MinerConfigItems = JsonMapper.ToObject<List<MinerConfigItem>>(json);
        _minersById.Clear();
        foreach (var config in MinerConfigItems)
            if (config != null && !_minersById.ContainsKey(config.miner_id))
                _minersById.Add(config.miner_id, config);
    }

    public async UniTask InitTaskConfig()
    {
        TaskConfig = JsonMapper.ToObject<TaskConfigRoot>(await GameAssets.ReadConfigAsync(GameAssets.TaskConfig));
    }

    private PoolConfig pools;

    private async UniTask InitPoolConfig()
    {
        pools = JsonUtility.FromJson<PoolConfig>(await GameAssets.ReadConfigAsync(GameAssets.PoolConfig));
        if (pools?.defaultRule == null || pools.items == null)
            throw new System.InvalidOperationException("Invalid pool config");
    }

    public PoolRule PoolFor(string name) =>
        System.Array.Find(pools.items, rule => rule.item == name) ?? pools.defaultRule;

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

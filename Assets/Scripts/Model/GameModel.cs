using System;
using System.Collections.Generic;
using FrameWork.Message;
using LitJson;

public class GameConst
{
    //强联网检测开关
    public static int CheckForceNet = 0;
    public const int MaxMineDigrDisplayCount = 50;
}

public class MinerSaveModel
{
    public int MinerId;  // miner id
    public double EndMill;  // 倒计时结束时间  -1表示永久
    public int DigSlotId = -1;
    public bool IsNew = true;
}

public class GameModel
{
    private const int RandomDigSlotPoolSize = GameConst.MaxMineDigrDisplayCount;
    private static readonly Random SlotRandom = new();
    private long offlineTime = 0;
    public List<MinerSaveModel> SaveModels = new();
    public GameModel()
    {
        offlineTime = DataHander.Instance.OfflineTime;
        var str = DataHander.Instance.MinersSaveStr;
        if (!String.IsNullOrEmpty(str))
        {
            SaveModels = JsonMapper.ToObject<List<MinerSaveModel>>(str);
        }
        EnsureMinerDigSlots();
    }

    public long GetSpeed()
    {
        long speed = 0;
        for (int i = 0; i < SaveModels.Count; i++)
        {
            var it = SaveModels[i];
            var confItem = ConfigManager.Instance.GetMinerConfigItem(it.MinerId);
            if (confItem == null)
                continue;
            speed += confItem.speed;
        }
        return speed;
    }


    public int GetMinerCount(int minerId)
    {
        int count = 0;
        for (int i = 0; i < SaveModels.Count; i++)
        {
            if (SaveModels[i].MinerId == minerId)
                count++;
        }
        return count;
    }

    public bool IsMinerLimit(int minerId)
    {
        var configItem = ConfigManager.Instance.GetMinerConfigItem(minerId);
        if (configItem == null) return true;
        return GetMinerCount(minerId) >= configItem.limit;
    }


    public void CheckMiner()
    {
        RemoveExpiredMiners(TimeUtil.GetCurrentUTCMilliSeconds());
    }

    public void AddMiner(int minerId, int? durationHours = null)
    {
        var configItem = ConfigManager.Instance.GetMinerConfigItem(minerId);
        if (configItem == null) return;
        // Settle existing miners before the new miner changes the earning population.
        AppEntrance.Instance?.SettlePendingIncome();
        CheckMiner();
        var saveMiner = new MinerSaveModel()
        {
            MinerId = minerId,
        };
        var activeHours = durationHours ?? configItem.ad_time;
        if (activeHours <= 0)
            saveMiner.EndMill = -1;
        else
            saveMiner.EndMill = TimeUtil.GetCurrentUTCMilliSeconds() + activeHours * 3600L * 1000;
        AssignRandomDigSlot(saveMiner);
        SaveModels.Insert(0, saveMiner);
        SaveMinerData();
        MessageManager.Instance.SendMessage(GameEvent.MINER_CHANGE);
    }

    public void CheckOffline()
    {
        var offlineStart = offlineTime;
        if (offlineStart <= 0)
        {
            ResetOfflineTime();
            return;
        }

        var currentMill = TimeUtil.GetCurrentUTCMilliSeconds();
        if (currentMill <= offlineStart)
        {
            ResetOfflineTime();
            return;
        }

        var offlineCoin = CalculateCash(offlineStart, currentMill) / 5;
        RemoveExpiredMiners(currentMill);

        if (offlineCoin > 0)
        {
            ModelMgr.Instance.Currency.AddCash(offlineCoin);
        }

        ResetOfflineTime();
    }

    public void SettleOnlineCash(long startMill, long endMill)
    {
        if (endMill <= startMill) return;
        var cash = CalculateCash(startMill, endMill);
        if (cash > 0) ModelMgr.Instance.Currency.AddCash(cash);
        CheckMiner();
    }

    public void AddCashPerSecond()
    {
        CheckMiner();
        var speed = GetSpeed();
        if (speed <= 0)
        {
            return;
        }
        ModelMgr.Instance.Currency.AddCash(CalculateMiningCash(speed, 1000));
    }

    private static long CalculateMiningCash(long speed, long durationMilliseconds)
    {
        return speed * durationMilliseconds / 1000;
    }

    public void OnOffline()
    {
        offlineTime = TimeUtil.GetCurrentUTCMilliSeconds();
        DataHander.Instance.OfflineTime = offlineTime;
    }

    public void SaveMinerData()
    {
        DataHander.Instance.MinersSaveStr = JsonMapper.ToJson(SaveModels);
    }

    private void EnsureMinerDigSlots()
    {
        var occupiedSlots = new HashSet<int>();
        for (var i = 0; i < SaveModels.Count; i++)
        {
            var miner = SaveModels[i];
            if (miner.DigSlotId >= 0 && occupiedSlots.Add(miner.DigSlotId))
            {
                continue;
            }

            AssignRandomDigSlot(miner);
            occupiedSlots.Add(miner.DigSlotId);
        }
    }

    private void AssignRandomDigSlot(MinerSaveModel miner)
    {
        var usedSlots = new HashSet<int>();
        for (var i = 0; i < SaveModels.Count; i++)
        {
            var other = SaveModels[i];
            if (ReferenceEquals(other, miner) || other.DigSlotId < 0)
            {
                continue;
            }

            usedSlots.Add(other.DigSlotId);
        }

        miner.DigSlotId = GetRandomAvailableDigSlotId(usedSlots);
    }

    private int GetRandomAvailableDigSlotId(HashSet<int> usedSlots)
    {
        var availableSlots = new List<int>(RandomDigSlotPoolSize);
        for (var i = 0; i < RandomDigSlotPoolSize; i++)
        {
            if (!usedSlots.Contains(i))
            {
                availableSlots.Add(i);
            }
        }

        if (availableSlots.Count > 0)
        {
            return availableSlots[SlotRandom.Next(0, availableSlots.Count)];
        }

        var slotIndex = RandomDigSlotPoolSize;
        while (usedSlots.Contains(slotIndex))
        {
            slotIndex++;
        }

        return slotIndex;
    }

    private long CalculateCash(long startMill, long endMill)
    {
        long totalCoin = 0;
        for (int i = 0; i < SaveModels.Count; i++)
        {
            var miner = SaveModels[i];
            var confItem = ConfigManager.Instance.GetMinerConfigItem(miner.MinerId);
            if (confItem == null)
            {
                continue;
            }

            long activeEndMill = endMill;
            if (miner.EndMill > 0)
            {
                activeEndMill = Math.Min((long)miner.EndMill, endMill);
            }

            if (activeEndMill <= startMill)
            {
                continue;
            }

            totalCoin += CalculateMiningCash(confItem.speed, activeEndMill - startMill);
        }

        return totalCoin;
    }

    private void RemoveExpiredMiners(long currentMill)
    {
        bool change = false;
        for (int i = 0; i < SaveModels.Count; i++)
        {
            var it = SaveModels[i];
            if (it.EndMill > 0 && it.EndMill < currentMill)
            {
                SaveModels.RemoveAt(i);
                i--;
                change = true;
            }
        }

        if (!change)
            return;

        SaveMinerData();
        MessageManager.Instance.SendMessage(GameEvent.MINER_CHANGE);
    }

    private void ResetOfflineTime()
    {
        offlineTime = 0;
        DataHander.Instance.OfflineTime = 0;
    }


}

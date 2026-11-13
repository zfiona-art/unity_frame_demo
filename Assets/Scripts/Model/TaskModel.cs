using FrameWork.Message;
using System.Collections.Generic;
using LitJson;
using System;
using UnityEngine;

public class TaskModel
{
    private TaskSaveRoot _saveRoot;
    private int _totalProgress;
    private bool _inited;
    public const int MaxProgress = 100;

    public int TotalProgress
    {
        get { CheckDailyReset(); return _totalProgress; }
    }

    public long CurrentDay
    {
        get { CheckDailyReset(); return _saveRoot?.dayStart ?? 0; }
    }

    public List<TaskConfigItem> TaskConfigs =>
        ConfigManager.Instance.TaskConfig?.tasks ?? new List<TaskConfigItem>();

    public List<TaskMilestoneItem> Milestones =>
        ConfigManager.Instance.TaskConfig?.milestones ?? new List<TaskMilestoneItem>();

    /// <summary>Call after ConfigManager has finished loading.</summary>
    public void Init()
    {
        if (_inited) return;
        LoadSaveState();
        _inited = true;
        try
        {
            CheckDailyReset();
            RecalculateProgress();
        }
        catch
        {
            _inited = false;
            throw;
        }
    }

    /// <summary>Reset tasks and milestones once per UTC day, including legacy undated saves.</summary>
    public bool CheckDailyReset()
    {
        if (!_inited || _saveRoot == null) return false;
        var today = TimeUtil.GetTodayBeginUTCSconds();
        if (_saveRoot.dayStart >= today) return false;

        _saveRoot = new TaskSaveRoot { dayStart = today };
        foreach (var config in TaskConfigs)
        {
            _saveRoot.taskStates.Add(new TaskSaveItem
            {
                taskId = config.id,
                currentTriggerCount = config.type == (int)TaskType.DailyLogin && config.trigger_count > 0 ? 1 : 0
            });
        }
        foreach (var milestone in Milestones)
            _saveRoot.milestoneStates.Add(new TaskMilestoneSaveItem { progress = milestone.progress });

        _totalProgress = 0;
        DataHander.Instance.TaskProgress = 0;
        SaveState();
        return true;
    }

    #region Save State

    private void LoadSaveState()
    {
        var saveStr = DataHander.Instance.TaskSaveStr;
        if (string.IsNullOrEmpty(saveStr))
        {
            _saveRoot = new TaskSaveRoot();
            var configs = TaskConfigs;
            var milestones = Milestones;
            for (int i = 0; i < configs.Count; i++)
                _saveRoot.taskStates.Add(new TaskSaveItem { taskId = configs[i].id });
            for (int i = 0; i < milestones.Count; i++)
                _saveRoot.milestoneStates.Add(new TaskMilestoneSaveItem { progress = milestones[i].progress });
            SaveState();
        }
        else
        {
            try
            {
                _saveRoot = JsonMapper.ToObject<TaskSaveRoot>(saveStr);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Invalid task save; rebuilding task state: " + ex.Message);
            }
            _saveRoot ??= new TaskSaveRoot();
            _saveRoot.taskStates ??= new List<TaskSaveItem>();
            _saveRoot.milestoneStates ??= new List<TaskMilestoneSaveItem>();
            _saveRoot.taskStates.RemoveAll(x => x == null);
            _saveRoot.milestoneStates.RemoveAll(x => x == null);
            SyncStateWithConfig();
        }
    }

    private void SyncStateWithConfig()
    {
        bool changed = false;
        var configs = TaskConfigs;
        var milestones = Milestones;
        for (int i = 0; i < configs.Count; i++)
        {
            if (_saveRoot.taskStates.Find(x => x.taskId == configs[i].id) == null)
            {
                _saveRoot.taskStates.Add(new TaskSaveItem
                {
                    taskId = configs[i].id,
                    currentTriggerCount = configs[i].type == (int)TaskType.DailyLogin && configs[i].trigger_count > 0 ? 1 : 0
                });
                changed = true;
            }
        }
        foreach (var config in configs)
        {
            var state = _saveRoot.taskStates.Find(x => x.taskId == config.id);
            if (config.type == (int)TaskType.DailyLogin && config.trigger_count > 0 &&
                !state.claimed && state.currentTriggerCount < 1)
            {
                state.currentTriggerCount = 1;
                changed = true;
            }
        }
        for (int i = 0; i < milestones.Count; i++)
        {
            if (_saveRoot.milestoneStates.Find(x => x.progress == milestones[i].progress) == null)
            {
                _saveRoot.milestoneStates.Add(new TaskMilestoneSaveItem { progress = milestones[i].progress });
                changed = true;
            }
        }
        if (changed) SaveState();
    }

    public void SaveState()
    {
        DataHander.Instance.TaskSaveStr = JsonMapper.ToJson(_saveRoot);
    }

    public TaskSaveItem GetTaskState(int taskId)
    {
        CheckDailyReset();
        return _saveRoot?.taskStates?.Find(x => x.taskId == taskId);
    }

    public TaskMilestoneSaveItem GetMilestoneState(int progress)
    {
        CheckDailyReset();
        return _saveRoot?.milestoneStates?.Find(x => x.progress == progress);
    }

    public void RecalculateProgress()
    {
        CheckDailyReset();
        _totalProgress = 0;
        var configs = TaskConfigs;
        for (int i = 0; i < configs.Count; i++)
        {
            var state = GetTaskState(configs[i].id);
            if (state != null && state.claimed)
                _totalProgress += configs[i].progress_reward;
        }
        DataHander.Instance.TaskProgress = _totalProgress;
    }

    #endregion

    #region Task Trigger API

    /// <summary>Advance every unfinished task of this type. Call from successful game events.</summary>
    public bool IncrementTrigger(TaskType type)
    {
        CheckDailyReset();
        // Daily login is recorded exactly once when the day's state is created.
        if (type == TaskType.DailyLogin) return false;
        bool changed = false;
        foreach (var cfg in TaskConfigs)
        {
            if (cfg.type != (int)type) continue;
            var state = GetTaskState(cfg.id);
            if (state == null || state.claimed || state.currentTriggerCount >= cfg.trigger_count)
                continue;

            state.currentTriggerCount++;
            changed = true;
        }
        if (changed)
        {
            SaveState();
            MessageManager.Instance.SendMessage(GameEvent.TASK_CHANGE);
        }
        return changed;
    }

    /// <summary>Check whether a task can still be triggered.</summary>
    public bool CanTrigger(TaskType type)
    {
        foreach (var cfg in TaskConfigs)
        {
            if (cfg.type != (int)type) continue;
            var state = GetTaskState(cfg.id);
            if (state != null && !state.claimed && state.currentTriggerCount < cfg.trigger_count)
                return true;
        }
        return false;
    }

    /// <summary>Claim a completed task. Returns true if successful.</summary>
    public bool ClaimTask(int taskId)
    {
        var cfg = TaskConfigs.Find(x => x.id == taskId);
        if (cfg == null) return false;

        var state = GetTaskState(taskId);
        if (state == null || state.claimed || state.currentTriggerCount < cfg.trigger_count) return false;

        state.claimed = true;
        SaveState();
        RecalculateProgress();
        MessageManager.Instance.SendMessage(GameEvent.TASK_CHANGE);
        return true;
    }

    /// <summary>Claim a milestone reward. Returns the diamond amount, or -1 if failed.</summary>
    public int ClaimMilestone(int progress)
    {
        var state = GetMilestoneState(progress);
        if (state == null || state.claimed) return -1;
        if (_totalProgress < progress) return -1;

        var ms = Milestones.Find(x => x.progress == progress);
        if (ms == null) return -1;

        state.claimed = true;
        SaveState();
        MessageManager.Instance.SendMessage(GameEvent.TASK_CHANGE);
        return ms.diamond;
    }

    /// <summary>Check if a milestone is claimable.</summary>
    public bool CanClaimMilestone(int progress)
    {
        var state = GetMilestoneState(progress);
        return state != null && !state.claimed && _totalProgress >= progress;
    }

    #endregion
}

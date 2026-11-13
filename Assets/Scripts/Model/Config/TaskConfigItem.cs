using System.Collections.Generic;

public enum TaskType
{
    DailyLogin = 1,
    AdRecruit = 2,
    PremiumRecruit = 3,
    Withdraw = 4
}

[System.Serializable]
public class TaskConfigItem
{
    public int id;
    public int type; // TaskType; theme is display text only.
    public string theme;
    public int trigger_count;
    public int progress_reward;
}

[System.Serializable]
public class TaskMilestoneItem
{
    public int progress;
    public int diamond;
}

[System.Serializable]
public class TaskConfigRoot
{
    public List<TaskConfigItem> tasks;
    public List<TaskMilestoneItem> milestones;
}

/// <summary>Runtime save state for a single task.</summary>
[System.Serializable]
public class TaskSaveItem
{
    public int taskId;
    public int currentTriggerCount;
    public bool claimed;
}

/// <summary>Runtime save state for a progress milestone.</summary>
[System.Serializable]
public class TaskMilestoneSaveItem
{
    public int progress;
    public bool claimed;
}

/// <summary>Root object for serializing all task runtime state.</summary>
[System.Serializable]
public class TaskSaveRoot
{
    public long dayStart; // UTC day-start seconds; zero marks a legacy save.
    public List<TaskSaveItem> taskStates = new();
    public List<TaskMilestoneSaveItem> milestoneStates = new();
}

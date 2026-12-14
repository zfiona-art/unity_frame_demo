using System;

[Serializable]
public sealed class PoolRule
{
    public string item;
    public int warm;
    public int maxIdle;
}

[Serializable]
internal sealed class PoolConfig
{
    public PoolRule defaultRule;
    public PoolRule[] items;
}

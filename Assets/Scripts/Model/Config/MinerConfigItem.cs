public class MinerConfigItem
{
    public int miner_id;
    public string name;
    public int cost_typ; // 0: free, 1: rewarded ad, 2: diamonds
    public int cost;
    public int ad_time;
    public int limit;
    public int speed; // GH/s; also the online coin production per second
    public int level;

    public static string FormatSpeed(long speed)
    {
        string[] units = { "GH/s", "TH/s", "PH/s", "EH/s" };
        double value = System.Math.Max(0, speed);
        int unitIndex = 0;
        while (value >= 1000 && unitIndex < units.Length - 1)
        {
            value /= 1000;
            unitIndex++;
        }
        var number = value.ToString(unitIndex == 0 ? "F0" : "F2", System.Globalization.CultureInfo.InvariantCulture);
        return $"{number} {units[unitIndex]}";
    }
}

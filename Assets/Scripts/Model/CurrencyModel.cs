using FrameWork.Message;

public class CurrencyModel
{
    public long CashNum;

    public long DiamondNum;

    public CurrencyModel()
    {
        CashNum = ClampCashNum(DataHander.Instance.CashNum);
        DataHander.Instance.CashNum = CashNum;
        DiamondNum = DataHander.Instance.DiamondNum;
    }

    public bool IsCashEnough(long cost)
    {
        return CashNum >= cost;
    }

    public bool IsDiamondEnough(long cost)
    {
        return DiamondNum >= cost;
    }

    public void AddCash(long add)
    {
        CashNum = ClampCashNum(CashNum + add);
        DataHander.Instance.CashNum = CashNum;
        MessageManager.Instance.SendMessage(GameEvent.Update_Money);
    }

    public void MinusCash(long minus)
    {
        if (minus < 0) return;
        CashNum = ClampCashNum(CashNum - minus);
        DataHander.Instance.CashNum = CashNum;
        MessageManager.Instance.SendMessage(GameEvent.Update_Money);
    }

    public void AddDiamond(long add, string source = "unknown")
    {
        if (add <= 0) return;
        DiamondNum += add;
        DataHander.Instance.DiamondNum = DiamondNum;
        MessageManager.Instance.SendMessage(GameEvent.Update_Diamond);
    }

    public void MinusDiamond(long minus, string source = "unknown")
    {
        if (minus <= 0) return;
        var consumed = System.Math.Min(minus, DiamondNum);
        if (consumed <= 0) return;
        DiamondNum -= consumed;
        DataHander.Instance.DiamondNum = DiamondNum;
        MessageManager.Instance.SendMessage(GameEvent.Update_Diamond);
    }

    private long ClampCashNum(long cashNum)
    {
        return cashNum < 0 ? 0 : cashNum;
    }
}

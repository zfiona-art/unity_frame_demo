
public class ModelMgr : Singleton<ModelMgr>
{
    public CommonModel Common;
    public GameModel Game;
    public CurrencyModel Currency;
    public TaskModel Task;
    
    public void Init()
    {
        Common = new CommonModel();
        Currency = new CurrencyModel();
        Game = new GameModel();
        Task = new TaskModel();
    }
}

using System.Collections.Generic;
using FrameWork.UI;

public class ViewPath
{
    public static Dictionary<string, ViewConf> viewPathDic = new Dictionary<string, ViewConf>() {
        { ViewId.Loading, new ViewConf(1, "Resources", "Loading/LoadingView") },
        { ViewId.MsgTip, new ViewConf(2, "UI_MsgTip") },
        { ViewId.Main, new ViewConf(3, "UI_MainView") { CacheLayer = true } },
        { ViewId.NetErrView, new ViewConf(8, "UI_NetErrView") },
        
        { ViewId.SettingView, new ViewConf(9, "UI_SettingView") },
    };

}

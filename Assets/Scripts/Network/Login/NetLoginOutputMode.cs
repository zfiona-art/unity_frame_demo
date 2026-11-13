using System.Collections.Generic;
using Network.Base;

public class NetLoginRsp
{
    public int code;
    public string message;
    public NetLoginInfo data;
}

public class NetLoginInfo
{
    public Dictionary<string, object> dic;
}

public class MiscConfig
{
    public string vertrl;
}

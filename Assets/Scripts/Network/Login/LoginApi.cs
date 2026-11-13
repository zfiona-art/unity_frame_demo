using LitJson;
using Network.Base;

public class LoginReqOp : RequestOperation
{
    public override string Route
    {
        get { return "/api/v1/enter"; }
    }
    public override Method Method
    {
        get { return Method.Post; }
    }
}

public class LoginReqOutput : RequestOutput
{
    public NetLoginRsp Response
    {
        get
        {
            if (!string.IsNullOrEmpty(output))
            {
                return JsonMapper.ToObject<NetLoginRsp>(output);
            }
            return null;
        }
    }
}

public class LoginReqInput : RequestInput
{
    public string bucket;
    public string lan;
    public string did;
    public string fcm;
    public override string ToJson()
    {
        return JsonMapper.ToJson(this);
    }
}

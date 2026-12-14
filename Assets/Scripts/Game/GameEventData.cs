using System;

public sealed class LoginRetryRequest
{
    public readonly Action Retry;
    public LoginRetryRequest(Action retry) => Retry = retry;
}

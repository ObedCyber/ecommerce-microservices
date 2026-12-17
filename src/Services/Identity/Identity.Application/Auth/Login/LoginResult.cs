namespace Identity.Application.Auth.Login;

public sealed record LoginResult(
    bool Succeeded,
    bool IsLockedOut,
    bool RequiresTwoFactor)
{
    public static LoginResult Success() =>
        new(true, false, false);

    public static LoginResult Failed() =>
        new(false, false, false);

    public static LoginResult LockedOut() =>
        new(false, true, false);

    public static LoginResult TwoFactorRequired() =>
        new(false, false, true);
}
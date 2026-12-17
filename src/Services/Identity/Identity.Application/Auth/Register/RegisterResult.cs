namespace Identity.Application.Auth.Register;

public sealed record RegisterResult(
    bool Succeeded,
    Guid? UserId,
    string? Email,
    string[] Errors)
{
    public static RegisterResult Success(Guid userId, string email) =>
        new(true, userId, email, []);

    public static RegisterResult Failure(params string[] errors) =>
        new(false, null, null, errors);
}

using Identity.Application.Auth.Register;
using Identity.Application.Auth.Login;
using Identity.Application.Interfaces;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private SignInManager<ApplicationUser> _signInManager;
    private readonly IdentityDbContext _context;

    public AuthService(UserManager<ApplicationUser> userManager, IdentityDbContext context, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    public async Task<RegisterResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return RegisterResult.Failure(
                "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            FullName = request.FullName.Trim(),
            UserName = email,
            Email = email,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };


        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var CreateResult = await _userManager.CreateAsync(user, request.Password);

        if (!CreateResult.Succeeded)
        {
            return RegisterResult.Failure(CreateResult.Errors.Select(e => e.Description).ToArray());
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Customer");

        if (!roleResult.Succeeded)
        {
            return RegisterResult.Failure(roleResult.Errors.Select(e => e.Description).ToArray());
        }

        await transaction.CommitAsync(cancellationToken);

        return RegisterResult.Success(user.Id, user.Email!);
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _signInManager.PasswordSignInAsync(
            request.Email.Trim(),
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (result.IsLockedOut) return LoginResult.LockedOut();

        if (result.RequiresTwoFactor) return LoginResult.TwoFactorRequired();

        if (!result.Succeeded) return LoginResult.Failed();

        return LoginResult.Success();
    }
}
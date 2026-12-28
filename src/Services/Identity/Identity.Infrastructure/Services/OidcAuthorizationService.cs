using System.Security.Claims;
using Identity.Application.Interfaces;
using Identity.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace Identity.Infrastructure.Services;

public sealed class OidcAuthorizationService : IOidcAuthorizationService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public OidcAuthorizationService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ClaimsPrincipal?> CreatePrincipalAsync(ClaimsPrincipal authenticatedUser)
    {
        var user = await _userManager.GetUserAsync(authenticatedUser);

        if (user is null)
            return null;

        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        identity.AddClaim(
            OpenIddictConstants.Claims.Subject,
            user.Id.ToString());

        if (!string.IsNullOrEmpty(user.Email))
        {
            identity.AddClaim(
                OpenIddictConstants.Claims.Email,
                user.Email);
        }

        identity.AddClaim(
            OpenIddictConstants.Claims.Name,
            user.FullName);

        var roles = await _userManager.GetRolesAsync(user);

        foreach (var role in roles)
        {
            identity.AddClaim(new Claim(OpenIddictConstants.Claims.Role, role));
        }

        return new ClaimsPrincipal(identity);
    }
}
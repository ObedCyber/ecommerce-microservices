using System.Security.Claims;

namespace Identity.Application.Interfaces;

public interface IOidcAuthorizationService
{
    Task<ClaimsPrincipal?> CreatePrincipalAsync(ClaimsPrincipal authenticatedUser);
}
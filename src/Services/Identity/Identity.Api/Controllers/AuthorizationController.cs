using Identity.Application.Interfaces;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace Identity.Api.Controllers;

public sealed class AuthorizationController : Controller
{
    private readonly IOidcAuthorizationService _authorizationService;

    public AuthorizationController(
        IOidcAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService;
    }


    [HttpGet("~/connect/authorize")]
    public async Task<IActionResult> Authorize()
    {
        // retrieve the OpenIddict authorization request
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("OpenIddict request is missing.");

        // Checks whether the browser has a valid authentication cookie
        var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);

        if (!result.Succeeded)
        {
            // redirects an unauthenticated user to the login page
            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = Request.PathBase + Request.Path + Request.QueryString
                },
                IdentityConstants.ApplicationScheme
            );
        }

        // Call the authorization service to build the user principal.
        var principal = await _authorizationService.CreatePrincipalAsync(result.Principal!);

        if (principal is null)
        {
            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri =
                        Request.PathBase + Request.Path + Request.QueryString
                },
                IdentityConstants.ApplicationScheme);
        }

        // Sets the requested scopes
        principal.SetScopes(request.GetScopes());
        // Specify the API this access token is intended for.
        principal.SetResources("ecommerce-catalog-api");

        principal.SetDestinations(claim =>
        {
            // The user ID should appear in both tokens.
            if (claim.Type == OpenIddictConstants.Claims.Subject)
            {
                return new[]
                {
                    OpenIddictConstants.Destinations.AccessToken,
                    OpenIddictConstants.Destinations.IdentityToken
                };
            }

            // Email should appear in the ID token.
            if (claim.Type == OpenIddictConstants.Claims.Email)
            {
                return new[]
                {
                    OpenIddictConstants.Destinations.IdentityToken
                };
            }

            // Full name should appear in the ID token.
            if (claim.Type == OpenIddictConstants.Claims.Name)
            {
                return new[]
                {
                    OpenIddictConstants.Destinations.IdentityToken
                };
            }

            // Roles should appear in the access token.
            if (claim.Type == OpenIddictConstants.Claims.Role)
            {
                return new[]
                {
                    OpenIddictConstants.Destinations.AccessToken
                };
            }

            // Don't include other claims in either token.
            return Array.Empty<string>();
        });

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest();

        if (request is null)
        {
            return BadRequest("Invalid token request.");
        }

        // Checks whether the client is trying to exchange an authorization code.
        if (!request.IsAuthorizationCodeGrantType())
        {
            return Forbid(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var result = await HttpContext.AuthenticateAsync(
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        if (!result.Succeeded || result.Principal is null)
        {
            return Forbid(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return SignIn(
            result.Principal,
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}

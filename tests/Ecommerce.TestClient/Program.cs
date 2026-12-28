using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();

var app = builder.Build();

const string identityUrl = "https://localhost:7296";
const string clientId = "ecommerce-web";
const string redirectUri = "http://localhost:5173/callback";

// Display a simple login link.
app.MapGet("/", () =>
{
    return Results.Content(
        """
        <h1>Ecommerce Test Client</h1>
        <p>Test OpenIddict Authorization Code + PKCE</p>
        <a href="/login">Login with Identity</a>
        """,
        "text/html");
});

// Start the authorization process.
app.MapGet("/login", (
    HttpContext context,
    IMemoryCache cache) =>
{
    var state = GenerateRandomValue();
    var codeVerifier = GenerateRandomValue();

    var challengeBytes = SHA256.HashData(
        Encoding.ASCII.GetBytes(codeVerifier));

    var codeChallenge = Base64UrlEncode(challengeBytes);

    // Remember the verifier for the callback.
    cache.Set(
        state,
        codeVerifier,
        TimeSpan.FromMinutes(5));

    // Bind the callback to this browser.
    context.Response.Cookies.Append(
        "oidc_test_state",
        state,
        new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(5)
        });

    var parameters = new Dictionary<string, string?>
    {
        ["client_id"] = clientId,
        ["response_type"] = "code",
        ["redirect_uri"] = redirectUri,
        ["scope"] = "openid profile email roles",
        ["state"] = state,
        ["code_challenge"] = codeChallenge,
        ["code_challenge_method"] = "S256"
    };

    var authorizationUrl = QueryHelpers.AddQueryString(
        $"{identityUrl}/connect/authorize",
        parameters);

    return Results.Redirect(authorizationUrl);
});

// Receive the authorization code and exchange it.
app.MapGet("/callback", async (
    HttpContext context,
    IMemoryCache cache,
    IHttpClientFactory httpClientFactory) =>
{
    var code = context.Request.Query["code"].ToString();
    var state = context.Request.Query["state"].ToString();

    var expectedState =
        context.Request.Cookies["oidc_test_state"];

    context.Response.Cookies.Delete("oidc_test_state");

    if (string.IsNullOrEmpty(code) ||
        string.IsNullOrEmpty(state) ||
        string.IsNullOrEmpty(expectedState) ||
        state != expectedState)
    {
        return Results.BadRequest(
            "Invalid authorization response or state.");
    }

    if (!cache.TryGetValue<string>(
        state,
        out var codeVerifier) ||
        string.IsNullOrEmpty(codeVerifier))
    {
        return Results.BadRequest(
            "PKCE verifier was not found or has expired.");
    }

    cache.Remove(state);

    var client = httpClientFactory.CreateClient();

    var tokenRequest = new Dictionary<string, string>
    {
        ["grant_type"] = "authorization_code",
        ["client_id"] = clientId,
        ["code"] = code,
        ["redirect_uri"] = redirectUri,
        ["code_verifier"] = codeVerifier
    };

    using var response = await client.PostAsync(
        $"{identityUrl}/connect/token",
        new FormUrlEncodedContent(tokenRequest));

    var body = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        return Results.Problem(
            "Token exchange failed. Check the Identity Service logs.",
            statusCode: 502);
    }

    using var document =
        System.Text.Json.JsonDocument.Parse(body);

    var root = document.RootElement;

    // Get the access token from OpenIddict's response.
    var accessToken = root.GetProperty("access_token").GetString();

    if (string.IsNullOrEmpty(accessToken))
    {
        return Results.Problem("No access token was returned.");
    }

    // Create an HTTP request to our protected Test API.
    using var apiRequest = new HttpRequestMessage(
        HttpMethod.Get,
        "http://localhost:5100/api/test/profile");

    // Attach the access token.
    apiRequest.Headers.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            accessToken);

    // Send the request to the Test API.
    using var apiResponse = await client.SendAsync(apiRequest);

    // Read the API response.
    var apiResponseBody =
        await apiResponse.Content.ReadAsStringAsync();

    // Don't expose actual tokens in the browser.
    bool hasAccessToken =
        root.TryGetProperty("access_token", out _);

    bool hasIdToken =
        root.TryGetProperty("id_token", out _);

    return Results.Ok(new
{
    message = "Token exchange successful!",
    accessTokenReceived = hasAccessToken,
    idTokenReceived = hasIdToken,

    testApiStatus = (int)apiResponse.StatusCode,
    testApiResponse = apiResponseBody
});
});

app.Run();

static string GenerateRandomValue()
{
    return Base64UrlEncode(
        RandomNumberGenerator.GetBytes(32));
}

static string Base64UrlEncode(byte[] bytes)
{
    return Convert.ToBase64String(bytes)
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');
}

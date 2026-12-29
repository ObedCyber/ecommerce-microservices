using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Encodings.Web;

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

    var idToken = root.TryGetProperty("id_token", out var idTokenElement)
    ? idTokenElement.GetString()
    : null;

    // Only display tokens in Development.
    if (!app.Environment.IsDevelopment())
    {
        return Results.Ok(new
        {
            message = "Authentication successful."
        });
    }

    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.Pragma = "no-cache";

    if (!app.Environment.IsDevelopment())
    {
        return Results.Ok(new
        {
            message = "Authentication successful."
        });
    }

    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.Pragma = "no-cache";

    var safeAccessToken = HtmlEncoder.Default.Encode(accessToken);
    var safeIdToken = HtmlEncoder.Default.Encode(idToken ?? "");

    var html = $$"""
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Ecommerce Test Client</title>

    <style>
        body {
            font-family: Arial, sans-serif;
            max-width: 800px;
            margin: 50px auto;
            padding: 20px;
            background: #f5f5f5;
        }

        .card {
            background: white;
            padding: 25px;
            border-radius: 10px;
            margin-bottom: 20px;
        }

        textarea {
            width: 100%;
            box-sizing: border-box;
            height: 120px;
            padding: 10px;
            resize: vertical;
            overflow-wrap: anywhere;
        }

        button {
            background: #2563eb;
            color: white;
            border: none;
            padding: 10px 18px;
            border-radius: 5px;
            cursor: pointer;
            margin-top: 10px;
        }

        button:hover {
            background: #1d4ed8;
        }

        .success {
            color: green;
        }
    </style>
</head>

<body>
    <h1>Ecommerce Test Client</h1>

    <h3 class="success">Authentication Successful!</h3>

    <div class="card">
        <h2>Access Token</h2>

        <textarea id="accessToken" readonly>{{safeAccessToken}}</textarea>

        <button type="button" onclick="copyToken('accessToken', this)">
            Copy Access Token
        </button>
    </div>

    <div class="card">
        <h2>ID Token</h2>

        <textarea id="idToken" readonly>{{safeIdToken}}</textarea>

        <button type="button" onclick="copyToken('idToken', this)">
            Copy ID Token
        </button>
    </div>

    <script>
        async function copyToken(elementId, button) {
            const token = document.getElementById(elementId).value;

            if (!token) {
                button.textContent = "No token available";
                return;
            }

            try {
                await navigator.clipboard.writeText(token);

                button.textContent = "Copied!";

                setTimeout(() => {
                    button.textContent =
                        elementId === "accessToken"
                            ? "Copy Access Token"
                            : "Copy ID Token";
                }, 2000);
            } catch {
                button.textContent = "Copy failed";
            }
        }
    </script>
</body>
</html>
""";

    return Results.Content(html, "text/html");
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

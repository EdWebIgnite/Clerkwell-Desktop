using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Clerkwell.Core.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Services.Google;

/// <summary>What a sign-in came back with: the account and every scope Google has granted so far.</summary>
public sealed record GoogleSignIn(string? Account, IReadOnlySet<string> Granted);

/// <summary>
/// The one Google sign-in Clerkwell has, shared by Calendar, Gmail, Contacts and Drive. Sign-in is OAuth in the
/// person's own browser back to this PC (<see cref="RedirectPort"/>) with PKCE, asking only for the scopes of the
/// parts switched on and keeping what was granted before (<c>include_granted_scopes</c>), so switching a part on
/// later asks for that part alone. The refresh token lives in the secret store; the access token only in memory,
/// renewed a minute before it runs out. The client id and secret are the person's own Google app, typed in
/// Settings: none are in the code.
/// </summary>
public sealed class GoogleAccountSession(string clientId, string clientSecret, HttpClient http, ITokenStore store, TimeProvider? clock = null) : IDisposable
{
    public const int RedirectPort = 53682;
    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private readonly TimeProvider clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim gate = new(1, 1);
    private (string Token, DateTimeOffset Until)? access;

    public bool HasSavedSignIn => store.ReadRefreshToken() is not null;

    /// <summary>The scopes granted, as last told by Google (or as saved in Settings before this run's first sign-in or refresh).</summary>
    public IReadOnlySet<string> Granted { get; set; } = new HashSet<string>();

    /// <summary>Told whenever Google says which scopes are granted (a sign-in or a refresh), so Settings can keep them.</summary>
    public event Action<IReadOnlySet<string>>? GrantedChanged;

    public void Dispose() => gate.Dispose();

    private static string RedirectUri => $"http://localhost:{RedirectPort}/callback/";

    /// <summary>The address Google's sign-in opens at, for these scopes.</summary>
    public string SignInAddress(IEnumerable<string> scopes, string state, string challenge, string? hint = null)
    {
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = clientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = string.Join(' ', scopes),
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["access_type"] = "offline",
            ["include_granted_scopes"] = "true",
            // Consent each time, so Google sends a refresh token covering everything granted.
            ["prompt"] = "consent",
        };
        if (hint is { Length: > 0 })
            query["login_hint"] = hint;
        return "https://accounts.google.com/o/oauth2/v2/auth?" + string.Join("&", query.Select(p => p.Key + "=" + Uri.EscapeDataString(p.Value)));
    }

    /// <summary>
    /// Opens Google's sign-in in the person's browser for these scopes and waits for them to finish. Returns the
    /// account signed in and everything granted so far.
    /// </summary>
    public async Task<GoogleSignIn> SignInAsync(IEnumerable<string> scopes, Func<Uri, Task> openBrowser, CancellationToken cancel, string? hint = null)
    {
        var verifier = Pkce.NewVerifier();
        var state = Pkce.NewState();
        using var receiver = new LoopbackReceiver(RedirectPort, "Google");
        await openBrowser(new Uri(SignInAddress(scopes, state, Pkce.Challenge(verifier), hint)));
        var code = await receiver.WaitForCodeAsync(state, cancel);
        await ExchangeAsync(new()
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["code"] = code,
            ["redirect_uri"] = RedirectUri,
            ["code_verifier"] = verifier,
        }, cancel);
        return new GoogleSignIn(await AccountAsync(cancel), Granted);
    }

    /// <summary>Forgets the sign-in on this PC. <see cref="SignOutAsync"/> also tells Google to take it back.</summary>
    public void SignOut()
    {
        store.Clear();
        access = null;
        Granted = new HashSet<string>();
    }

    /// <summary>Takes the sign-in back at Google (best effort: offline it is still forgotten here), then forgets it.</summary>
    public async Task SignOutAsync(CancellationToken cancel)
    {
        if (store.ReadRefreshToken() is { } refresh)
        {
            try
            {
                using var reply = await http.PostAsync(new Uri("https://oauth2.googleapis.com/revoke"),
                    new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = refresh }), cancel);
            }
            catch (HttpRequestException)
            {
                // Forgotten here all the same; the person can remove the app at myaccount.google.com.
            }
        }
        SignOut();
    }

    /// <summary>A current access token, renewed with the refresh token when it is about to run out.</summary>
    public async Task<string> AccessTokenAsync(CancellationToken cancel)
    {
        await gate.WaitAsync(cancel);
        try
        {
            if (access is { } a && clock.GetUtcNow() < a.Until - TimeSpan.FromMinutes(1))
                return a.Token;
            var refresh = store.ReadRefreshToken() ?? throw new GoogleException("Not signed in to Google. Sign in under Settings, Google.");
            await ExchangeAsync(new()
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["refresh_token"] = refresh,
            }, cancel);
            return access!.Value.Token;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task ExchangeAsync(Dictionary<string, string> form, CancellationToken cancel)
    {
        using var response = await http.PostAsync(new Uri(TokenUrl), new FormUrlEncodedContent(form), cancel);
        if (!response.IsSuccessStatusCode)
        {
            if (form["grant_type"] == "refresh_token" && (int)response.StatusCode is 400 or 401)
            {
                SignOut();
                throw new GoogleException("The Google sign-in has expired or was taken back. Sign in again under Settings, Google.", (int)response.StatusCode);
            }
            throw new GoogleException($"Google sign-in failed ({(int)response.StatusCode}).", (int)response.StatusCode);
        }
        var token = await response.Content.ReadFromJsonAsync<TokenReply>(CancellationToken.None)
                    ?? throw new GoogleException("Google sent an empty sign-in reply.");
        // Google sends a refresh token on a sign-in only; a refresh keeps the one there is.
        if (token.RefreshToken is { Length: > 0 } refresh)
            store.WriteRefreshToken(refresh);
        access = (token.AccessToken, clock.GetUtcNow().AddSeconds(token.ExpiresIn));
        if (token.Scope is { Length: > 0 } scope)
        {
            Granted = GoogleScopes.Granted(scope);
            GrantedChanged?.Invoke(Granted);
        }
    }

    /// <summary>The address of the account signed in, from Google's user info; null if it can't be read.</summary>
    public async Task<string?> AccountAsync(CancellationToken cancel)
    {
        try
        {
            var me = await SendAsync(HttpMethod.Get, new Uri("https://openidconnect.googleapis.com/v1/userinfo"), null, cancel);
            return (string?)me["email"];
        }
        catch (GoogleException)
        {
            return null;
        }
    }

    /// <summary>
    /// Sends one request to a Google API with the access token and reads the JSON reply. A refusal is a
    /// <see cref="GoogleException"/> worded for a person, carrying Google's status.
    /// </summary>
    public async Task<JsonObject> SendAsync(HttpMethod method, Uri address, JsonNode? body, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(method, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await AccessTokenAsync(cancel));
        if (body is not null)
            request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request, cancel);
        if (!response.IsSuccessStatusCode)
            throw new GoogleException((int)response.StatusCode switch
            {
                401 => "Google didn't accept the sign-in. Sign in again under Settings, Google.",
                403 => "Google says this account can't do that. The part may need switching on again in Settings, Google, or your Workspace admin may not allow it.",
                404 => "Google doesn't have that any more.",
                409 or 412 => "It was changed in Google at the same time. It will be tried again.",
                429 => "Google asked Clerkwell to slow down. It will try again later.",
                _ => $"Google answered {(int)response.StatusCode}.",
            }, (int)response.StatusCode);
        if (response.Content.Headers.ContentLength == 0)
            return [];
        var text = await response.Content.ReadAsStringAsync(cancel);
        return text.Length == 0 ? [] : JsonNode.Parse(text) as JsonObject ?? [];
    }

    private sealed record TokenReply(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn,
        [property: JsonPropertyName("scope")] string? Scope);
}

/// <summary>A Google problem worded for a person, with the status Google answered when there was one.</summary>
public class GoogleException(string message, int? status = null) : Exception(message)
{
    public int? Status { get; } = status;
}

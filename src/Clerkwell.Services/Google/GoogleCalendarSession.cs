using System.Text.Json.Nodes;
using Clerkwell.Core.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Services.Google;

/// <summary>
/// Google Calendar for the diaries, over the one shared Google sign-in (<see cref="GoogleAccountSession"/>): reads
/// the calendars looked after and changes one event when the person clicks a change. Nothing else is written.
/// </summary>
public sealed class GoogleCalendarSession : IDisposable
{
    public const int RedirectPort = GoogleAccountSession.RedirectPort;
    private const string Api = "https://www.googleapis.com/calendar/v3/";
    private readonly bool ownsAccount;

    /// <summary>Calendar over the shared sign-in, which stays the caller's to dispose.</summary>
    public GoogleCalendarSession(GoogleAccountSession account) => Account = account;

    /// <summary>Calendar with a sign-in of its own (tests, and older callers).</summary>
    public GoogleCalendarSession(string clientId, string clientSecret, HttpClient http, ITokenStore store, TimeProvider? clock = null)
    {
        Account = new GoogleAccountSession(clientId, clientSecret, http, store, clock);
        ownsAccount = true;
    }

    public GoogleAccountSession Account { get; }

    public bool HasSavedSignIn => Account.HasSavedSignIn;

    public void Dispose()
    {
        if (ownsAccount)
            Account.Dispose();
    }

    /// <summary>Opens Google's sign-in for Calendar alone (and anything granted before) and waits for the person to finish.</summary>
    public Task<GoogleSignIn> SignInAsync(Func<Uri, Task> openBrowser, CancellationToken cancel) =>
        Account.SignInAsync(GoogleScopes.ToAsk([GooglePart.Calendar]), openBrowser, cancel);

    public void SignOut() => Account.SignOut();

    /// <summary>The calendars the signed-in account can see: id and name.</summary>
    public async Task<IReadOnlyList<(string Id, string Name)>> CalendarsAsync(CancellationToken cancel)
    {
        var reply = await SendAsync(HttpMethod.Get, "users/me/calendarList?minAccessRole=reader", null, cancel);
        return [.. (reply["items"] as JsonArray ?? []).OfType<JsonObject>()
            .Select(c => (Id: (string?)c["id"] ?? "", Name: (string?)c["summaryOverride"] ?? (string?)c["summary"] ?? ""))
            .Where(c => c.Id.Length > 0)];
    }

    /// <summary>A calendar's events between two days (the first included, the second not), repeating ones as each time.</summary>
    public async Task<IReadOnlyList<JsonObject>> EventsAsync(string calendarId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancel)
    {
        var items = new List<JsonObject>();
        string? page = null;
        do
        {
            var path = $"calendars/{Uri.EscapeDataString(calendarId)}/events?singleEvents=true&orderBy=startTime&maxResults=250"
                + $"&timeMin={Uri.EscapeDataString(from.ToString("o", System.Globalization.CultureInfo.InvariantCulture))}"
                + $"&timeMax={Uri.EscapeDataString(to.ToString("o", System.Globalization.CultureInfo.InvariantCulture))}"
                + (page is null ? "" : "&pageToken=" + Uri.EscapeDataString(page));
            var reply = await SendAsync(HttpMethod.Get, path, null, cancel);
            items.AddRange((reply["items"] as JsonArray ?? []).OfType<JsonObject>());
            page = (string?)reply["nextPageToken"];
        }
        while (page is not null && items.Count < 2000);
        return items;
    }

    /// <summary>Changes one event in Google: only the fields given. Used for a change the person clicked.</summary>
    public Task<JsonObject> PatchEventAsync(string calendarId, string eventId, JsonObject fields, CancellationToken cancel) =>
        SendAsync(HttpMethod.Patch, $"calendars/{Uri.EscapeDataString(calendarId)}/events/{Uri.EscapeDataString(eventId)}?sendUpdates=all", fields, cancel);

    private async Task<JsonObject> SendAsync(HttpMethod method, string path, JsonObject? body, CancellationToken cancel)
    {
        try
        {
            return await Account.SendAsync(method, new Uri(Api + path), body, cancel);
        }
        catch (GoogleException e) when (e.Status is 403 or 404)
        {
            throw new GoogleCalendarException(e.Status == 403 ? "Google says this account can't do that on this calendar." : "Google doesn't have that calendar or event any more.", e.Status);
        }
    }
}

public sealed class GoogleCalendarException(string message, int? status = null) : GoogleException(message, status);

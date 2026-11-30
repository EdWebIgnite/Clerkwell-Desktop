using System.Net;
using Clerkwell.Core.Google;
using Clerkwell.Services.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Tests;

/// <summary>One Google sign-in shared by every part: what each part asks for, refreshing, signing out, and Calendar still working on it.</summary>
public sealed class GoogleAccountTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public void Each_part_asks_for_its_own_scopes_once_with_who_is_signed_in()
    {
        var scopes = GoogleScopes.ToAsk([GooglePart.Mail, GooglePart.Calendar, GooglePart.Mail]);
        Assert.Equal(["openid", "email", GoogleScopes.CalendarEvents, GoogleScopes.CalendarRead, GoogleScopes.Mail], scopes);
        Assert.Contains(GoogleScopes.Contacts, GoogleScopes.ToAsk([GooglePart.Contacts]));
        Assert.Contains(GoogleScopes.DriveRead, GoogleScopes.ToAsk([GooglePart.Drive]));
    }

    [Fact]
    public void A_part_switched_on_but_not_granted_is_what_signing_in_again_asks_for()
    {
        var granted = GoogleScopes.Granted("openid email " + GoogleScopes.CalendarEvents + " " + GoogleScopes.CalendarRead);
        Assert.True(GoogleScopes.Has(GooglePart.Calendar, granted));
        Assert.Equal([GooglePart.Mail, GooglePart.Contacts], GoogleScopes.Missing([GooglePart.Contacts, GooglePart.Calendar, GooglePart.Mail], granted));
    }

    [Fact]
    public void Full_Drive_covers_reading_and_other_contacts_are_a_help_not_a_need()
    {
        Assert.True(GoogleScopes.Has(GooglePart.Drive, GoogleScopes.Granted(GoogleScopes.Drive)));
        Assert.False(GoogleScopes.Has(GooglePart.DriveSharing, GoogleScopes.Granted(GoogleScopes.DriveRead)));
        Assert.True(GoogleScopes.Has(GooglePart.Contacts, GoogleScopes.Granted(GoogleScopes.Contacts)));
    }

    [Fact]
    public void The_sign_in_keeps_what_was_granted_before_and_asks_only_for_the_new_part()
    {
        using var session = new GoogleAccountSession("client-1", "secret", new HttpClient(new FakeGoogle()), new MemoryTokenStore());
        var address = session.SignInAddress(GoogleScopes.ToAsk([GooglePart.Contacts]), "state", "challenge", "pa@mercerstudio.co.uk");
        Assert.Contains("include_granted_scopes=true", address);
        Assert.Contains("access_type=offline", address);
        Assert.Contains("code_challenge_method=S256", address);
        Assert.Contains(Uri.EscapeDataString(GoogleScopes.Contacts), address);
        Assert.DoesNotContain(Uri.EscapeDataString(GoogleScopes.Mail), address);
        Assert.Contains("login_hint=pa%40mercerstudio.co.uk", address);
    }

    [Fact]
    public async Task A_token_is_refreshed_once_and_reused_and_the_scopes_granted_are_told()
    {
        var google = new FakeGoogle("openid email " + GoogleScopes.Mail);
        var store = new MemoryTokenStore();
        store.WriteRefreshToken("refresh");
        using var session = new GoogleAccountSession("client-1", "secret", new HttpClient(google), store);
        IReadOnlySet<string>? told = null;
        session.GrantedChanged += g => told = g;

        Assert.Equal("access-1", await session.AccessTokenAsync(Cancel));
        Assert.Equal("access-1", await session.AccessTokenAsync(Cancel));

        Assert.Equal(1, google.TokenCalls);
        Assert.True(GoogleScopes.Has(GooglePart.Mail, told!));
        Assert.True(GoogleScopes.Has(GooglePart.Mail, session.Granted));
    }

    [Fact]
    public async Task A_sign_in_taken_back_at_Google_is_forgotten_with_a_plain_message()
    {
        var store = new MemoryTokenStore();
        store.WriteRefreshToken("refresh");
        using var session = new GoogleAccountSession("c", "s", new HttpClient(new FakeGoogle { TokenStatus = HttpStatusCode.BadRequest }), store);
        var e = await Assert.ThrowsAsync<GoogleException>(() => session.AccessTokenAsync(Cancel));
        Assert.Contains("Sign in again", e.Message);
        Assert.False(session.HasSavedSignIn);
    }

    [Fact]
    public async Task Signing_out_takes_the_sign_in_back_at_Google_and_forgets_it_here()
    {
        var google = new FakeGoogle();
        var store = new MemoryTokenStore();
        store.WriteRefreshToken("refresh");
        using var session = new GoogleAccountSession("c", "s", new HttpClient(google), store) { Granted = GoogleScopes.Granted(GoogleScopes.Mail) };
        await session.SignOutAsync(Cancel);
        Assert.Contains(google.Asked, a => a.Url.StartsWith("https://oauth2.googleapis.com/revoke", StringComparison.Ordinal));
        Assert.False(session.HasSavedSignIn);
        Assert.Empty(session.Granted);
    }

    [Fact]
    public async Task Calendar_works_on_the_shared_sign_in_as_before()
    {
        var google = new FakeGoogle
        {
            Answer = (_, url, _) => url.Contains("calendarList", StringComparison.Ordinal)
                ? (HttpStatusCode.OK, """{"items":[{"id":"sam@mercerstudio.co.uk","summary":"Sam Mercer"},{"id":"pa@mercerstudio.co.uk","summary":"Me"}]}""")
                : null,
        };
        var store = new MemoryTokenStore();
        store.WriteRefreshToken("refresh");
        using var account = new GoogleAccountSession("c", "s", new HttpClient(google), store);
        using var calendar = new GoogleCalendarSession(account);

        var calendars = await calendar.CalendarsAsync(Cancel);

        Assert.Equal([("sam@mercerstudio.co.uk", "Sam Mercer"), ("pa@mercerstudio.co.uk", "Me")], calendars);
        Assert.True(calendar.HasSavedSignIn);
        var missing = await Assert.ThrowsAsync<GoogleCalendarException>(() => calendar.PatchEventAsync("sam@mercerstudio.co.uk", "e1", [], Cancel));
        Assert.Contains("doesn't have that calendar or event", missing.Message);
    }
}

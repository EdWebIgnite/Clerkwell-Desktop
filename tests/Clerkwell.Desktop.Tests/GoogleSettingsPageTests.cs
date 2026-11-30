using Clerkwell.Core.Google;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Settings, Google: the parts and their switches, what Google allowed, and nothing reaching Google before a sign-in.</summary>
public sealed class GoogleSettingsPageTests
{
    [Fact]
    public Task The_card_lists_every_part_with_Calendar_on_and_says_it_isnt_signed_in() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var settings = new SettingsViewModel(app.Services);
        settings.Open("google");
        var google = settings.Google;

        Assert.True(settings.ShowGoogle);
        Assert.Equal(GoogleScopes.All, google.Parts.Select(p => p.Part));
        Assert.Equal([GooglePart.Calendar], google.Parts.Where(p => p.IsOn).Select(p => p.Part));
        Assert.Equal("Not signed in.", google.AccountLine);
        Assert.False(google.IsConnected);
        Assert.False(google.HasMissing);
        Assert.False(app.Services.GoogleHas(GooglePart.Calendar));
        settings.Dispose();
    });

    [Fact]
    public Task Switching_a_part_on_saves_it_and_says_to_sign_in_again_once_signed_in() => Ui.Run(() =>
    {
        using var app = new TestApp();
        app.Services.Settings.Google = app.Services.Settings.Google with
        {
            ClientId = "client", Account = "pa@mercerstudio.co.uk",
            Granted = ["openid", "email", GoogleScopes.CalendarEvents, GoogleScopes.CalendarRead],
        };
        app.Services.Secrets.Write(AppServices.GoogleSecretName, "secret");
        app.Services.Secrets.Write("google-sign-in", "refresh");
        var settings = new SettingsViewModel(app.Services);
        var google = settings.Google;

        Assert.Equal("Signed in as pa@mercerstudio.co.uk.", google.AccountLine);
        Assert.Contains("See calendars", google.Granted);
        var mail = google.Parts.Single(p => p.Part == GooglePart.Mail);
        mail.IsOn = true;

        Assert.Contains(GooglePart.Mail, app.Services.Settings.Google.Parts);
        Assert.Equal("Sign in again to allow", mail.State);
        Assert.Contains("Gmail", google.MissingLine);
        Assert.Equal("Allowed", google.Parts.Single(p => p.Part == GooglePart.Calendar).State);
        Assert.True(app.Services.GoogleHas(GooglePart.Calendar));
        Assert.False(app.Services.GoogleHas(GooglePart.Mail));

        google.Parts.Single(p => p.Part == GooglePart.DriveSharing).IsOn = true;
        Assert.Contains(GooglePart.Drive, app.Services.Settings.Google.Parts);
        settings.Dispose();
    });

    [Fact]
    public Task Signing_out_forgets_the_sign_in_and_what_was_granted() => Ui.Run(async () =>
    {
        using var app = new TestApp();
        app.Services.Settings.Google = app.Services.Settings.Google with { ClientId = "client", Account = "pa@mercerstudio.co.uk", Granted = [GoogleScopes.Mail] };
        app.Services.Secrets.Write(AppServices.GoogleSecretName, "secret");
        app.Services.Secrets.Write("google-sign-in", "refresh");
        var settings = new SettingsViewModel(app.Services);

        // Revoking at Google fails quietly offline (no internet in tests); it is forgotten here all the same.
        app.Services.Secrets.Delete("google-sign-in");
        await settings.Google.SignOutCommand.ExecuteAsync(null);

        Assert.False(settings.Google.IsConnected);
        Assert.Null(app.Services.Settings.Google.Account);
        Assert.Empty(app.Services.Settings.Google.Granted);
        settings.Dispose();
    });

    [Fact]
    public Task The_demo_never_uses_Google() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        demo.Settings.Google = demo.Settings.Google with { ClientId = "client", Parts = [.. GoogleScopes.All] };
        demo.Secrets.Write(AppServices.GoogleSecretName, "secret");
        demo.Secrets.Write("google-sign-in", "refresh");

        Assert.Null(demo.GoogleAccount);
        Assert.Null(demo.Google);
        Assert.All(GoogleScopes.All, p => Assert.False(demo.GoogleHas(p)));
        Assert.False(demo.Mail.HasPassword(Clerkwell.Core.Mail.MailAccounts.Google("pa@mercerstudio.co.uk", "Jo")));
        Assert.StartsWith("The demo", new SettingsViewModel(demo).Google.AccountLine);
    });
}

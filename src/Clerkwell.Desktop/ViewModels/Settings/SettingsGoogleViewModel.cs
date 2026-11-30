using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Calendar;
using Clerkwell.Core.Google;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Settings, Google: the person's own Google app (its id, and its secret kept in Credential Manager), the one
/// sign-in and the parts it serves (Calendar, Gmail, Send mail as, Contacts, Drive, Drive sharing), each switched
/// on here, with what Google has granted and when each last ran. Switching a part on that Google hasn't granted
/// asks to sign in again for that part alone. Also Settings, Diaries and hours, Google Calendar: which Google
/// calendar each diary is read from. Nothing is written to Google except what the person clicks.
/// </summary>
public sealed partial class SettingsGoogleViewModel : ObservableObject, IDisposable
{
    private readonly AppServices services;

    public SettingsGoogleViewModel(AppServices services)
    {
        this.services = services;
        ClientId = services.Settings.Google.ClientId ?? "";
        DriveFolder = services.Settings.Google.DriveFolder ?? "";
        Parts = [.. GoogleScopes.All.Select(p => new GooglePartRow(p, this))];
        ShowDiaries([]);
        services.GoogleContactsJob.Finished += ContactsFinished;
    }

    /// <summary>Lets go of what it follows, when the Settings page is let go.</summary>
    public void Dispose() => services.GoogleContactsJob.Finished -= ContactsFinished;

    private void ContactsFinished() => Changed();

    /// <summary>The parts with their switches.</summary>
    public IReadOnlyList<GooglePartRow> Parts { get; }

    /// <summary>The handover notes' steps for making the Google Cloud app (Desktop app, the scopes, Workspace admin trust).</summary>
    public const string HelpAddress = "https://github.com/EdWebIgnite/Clerkwell-Desktop/blob/main/docs/handover.md#google-workspace";

    [RelayCommand]
    private Task OpenHelp() => AppServices.OpenInBrowser(new Uri(HelpAddress));

    /// <summary>The account signed in, or what to do.</summary>
    public string AccountLine => services.IsDemo ? "The demo stays offline: Google isn't used."
        : !IsConnected ? "Not signed in."
        : services.Settings.Google.Account is { Length: > 0 } account ? $"Signed in as {account}."
        : "Signed in.";

    /// <summary>What Google has granted, in words, a line each.</summary>
    public IReadOnlyList<string> Granted => IsConnected
        ? [.. services.Settings.Google.Granted.Select(GoogleScopes.Describe).Distinct()]
        : [];

    public bool HasGranted => Granted.Count > 0;

    /// <summary>Parts switched on that Google hasn't granted yet: signing in again asks for them.</summary>
    public string MissingLine
    {
        get
        {
            var missing = GoogleScopes.Missing(services.Settings.Google.Parts, services.Settings.Google.Granted.ToHashSet(StringComparer.Ordinal));
            return !IsConnected || missing.Count == 0 ? ""
                : $"Sign in again to let Google allow {string.Join(", ", missing.Select(GoogleScopes.Label))}.";
        }
    }

    public bool HasMissing => MissingLine.Length > 0;

    /// <summary>When the diaries and contacts were last read.</summary>
    public string LastSyncLine
    {
        get
        {
            var lines = new List<string>();
            if (services.GoogleDiaries.LastRead is { } read)
                lines.Add($"Diaries read at {read:t}.");
            if (services.Settings.Google.ContactsSynced is { } synced)
                lines.Add($"Contacts synced {synced.LocalDateTime:g}.");
            if (services.GoogleContactsJob.Problem is { } problem)
                lines.Add(problem);
            return string.Join(" ", lines);
        }
    }

    /// <summary>What the last contacts sync changed, a line each (a sync can't be undone, so it is listed).</summary>
    public IReadOnlyList<string> ContactChanges => services.Settings.GoogleContactsSync.LastChanges;

    public bool HasContactChanges => ContactChanges.Count > 0;

    public bool ContactsOn => services.Settings.Google.Parts.Contains(GooglePart.Contacts);

    /// <summary>Where Drive for desktop keeps My Drive, when it isn't G:\My Drive.</summary>
    [ObservableProperty] public partial string DriveFolder { get; set; }

    partial void OnDriveFolderChanged(string value) =>
        services.Settings.Google = services.Settings.Google with { DriveFolder = string.IsNullOrWhiteSpace(value) ? null : value.Trim() };

    internal bool IsPartOn(GooglePart part) => services.Settings.Google.Parts.Contains(part);

    internal bool IsPartGranted(GooglePart part) => GoogleScopes.Has(part, services.Settings.Google.Granted.ToHashSet(StringComparer.Ordinal));

    /// <summary>Switches a part on or off. On, and not yet granted, it says to sign in again; off, nothing is taken back at Google.</summary>
    internal void SetPart(GooglePart part, bool on)
    {
        var parts = services.Settings.Google.Parts.Where(p => p != part).ToList();
        if (on)
            parts.Add(part);
        // Sharing Drive files needs Drive.
        if (on && part == GooglePart.DriveSharing && !parts.Contains(GooglePart.Drive))
            parts.Add(GooglePart.Drive);
        services.Settings.Google = services.Settings.Google with { Parts = [.. parts.Order()] };
        foreach (var row in Parts)
            row.Refresh();
        Changed();
    }

    /// <summary>
    /// Saves the app's details and signs in for every part switched on, keeping what was granted before. Google
    /// shows only what is new. The account and the scopes granted are kept in Settings (never a token).
    /// </summary>
    [RelayCommand]
    private async Task SignIn()
    {
        if (services.IsDemo)
            return;
        if (ClientId.Trim().Length == 0 || (Secret.Trim().Length == 0 && services.Secrets.Read(AppServices.GoogleSecretName) is null))
        {
            Message = "Type the client ID and secret of your Google app first. How to make one is in the handover notes (Help below).";
            return;
        }
        var appChanged = services.Settings.Google.ClientId != ClientId.Trim() || Secret.Trim().Length > 0;
        services.Settings.Google = services.Settings.Google with { ClientId = ClientId.Trim() };
        if (Secret.Trim().Length > 0)
            services.Secrets.Write(AppServices.GoogleSecretName, Secret.Trim());
        Secret = "";
        if (appChanged)
            services.ForgetGoogle();
        if (services.GoogleAccount is not { } google)
            return;
        Busy = true;
        Message = "Sign in to Google in your browser, then come back here.";
        try
        {
            using var wait = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            var signedIn = await google.SignInAsync(GoogleScopes.ToAsk(services.Settings.Google.Parts), AppServices.OpenInBrowser, wait.Token, services.Settings.Google.Account);
            services.Settings.Google = services.Settings.Google with
            {
                Account = signedIn.Account ?? services.Settings.Google.Account,
                Granted = [.. signedIn.Granted.Order(StringComparer.Ordinal)],
            };
            var missing = GoogleScopes.Missing(services.Settings.Google.Parts, signedIn.Granted);
            Message = missing.Count == 0 ? "Signed in." : $"Signed in, but Google didn't allow {string.Join(", ", missing.Select(GoogleScopes.Label))}. Your Workspace admin may need to trust the app.";
            if (IsPartOn(GooglePart.Calendar))
                await LoadCalendars();
        }
        catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or Clerkwell.Xero.XeroException or HttpRequestException or OperationCanceledException)
        {
            Message = e is OperationCanceledException ? "The sign-in took too long. Try again." : e.Message;
        }
        finally
        {
            Busy = false;
            foreach (var row in Parts)
                row.Refresh();
            Changed();
        }
    }

    /// <summary>Signs out: Google is told to take the sign-in back, and it is forgotten here. What was read stays.</summary>
    [RelayCommand]
    private async Task SignOut()
    {
        if (services.GoogleAccount is { } google)
            await google.SignOutAsync(CancellationToken.None);
        services.ForgetGoogle();
        services.Settings.Google = services.Settings.Google with { Account = null, Granted = [] };
        Message = "Signed out. Meetings, mail and contacts already here stay.";
        foreach (var row in Parts)
            row.Refresh();
        Changed();
    }

    /// <summary>Syncs Contacts with Google Contacts now.</summary>
    [RelayCommand]
    private async Task SyncContactsNow()
    {
        Busy = true;
        try
        {
            var result = await services.GoogleContactsJob.RunAsync(CancellationToken.None);
            Message = result.Problem ?? (result.Changes == 0 ? "Contacts and Google Contacts are in step." : $"Synced {result.Changes} changes.");
        }
        finally
        {
            Busy = false;
            Changed();
        }
    }

    public bool IsDemo => services.IsDemo;

    [ObservableProperty] public partial string ClientId { get; set; }
    [ObservableProperty] public partial string Secret { get; set; } = "";
    [ObservableProperty] public partial string Message { get; set; } = "";
    [ObservableProperty] public partial bool Busy { get; private set; }

    public bool IsConnected => services.GoogleAccount is { HasSavedSignIn: true };

    public string Status => services.IsDemo ? "The demo's diaries stay on this PC; Google isn't used."
        : !IsConnected ? "Not connected."
        : services.GoogleDiaries.Problem is { } problem ? problem
        : services.GoogleDiaries.LastRead is { } read ? $"Connected. Read at {read:HH:mm}; again every 15 minutes."
        : "Connected.";

    public ObservableCollection<GoogleDiaryRow> Diaries { get; } = [];

    private void ShowDiaries(IReadOnlyList<(string Id, string Name)> calendars)
    {
        Diaries.Clear();
        // Sam's and Alex's calendars shared with this account are named as theirs, by their address.
        var people = services.Team().People;
        var choices = new List<Choice<string?>> { new("Kept on this PC only", null) };
        choices.AddRange(calendars.Select(c => new Choice<string?>(SharedCalendars.Label(c.Id, c.Name, people), c.Id)));
        // A diary not yet given a calendar takes its person's shared calendar when Google lists it.
        if (calendars.Count > 0)
        {
            var settings = services.Settings.Diaries;
            var suggested = settings.Calendars.Select(d => d with { GoogleId = SharedCalendars.Suggest(d, calendars, people) }).ToList();
            if (!suggested.SequenceEqual(settings.Calendars))
                services.Settings.Diaries = settings with { Calendars = suggested };
        }
        foreach (var diary in services.Settings.Diaries.Calendars)
        {
            if (diary.GoogleId is { } id && choices.All(c => c.Value != id))
                choices.Add(new Choice<string?>(id, id));
            Diaries.Add(new GoogleDiaryRow(diary, choices, this));
        }
    }

    /// <summary>Connect on Diaries and hours: the shared sign-in, with Calendar switched on.</summary>
    [RelayCommand]
    private Task Connect()
    {
        if (!IsPartOn(GooglePart.Calendar))
            SetPart(GooglePart.Calendar, true);
        return SignIn();
    }

    /// <summary>Lists the Google calendars again, e.g. after one was shared with the account.</summary>
    [RelayCommand]
    private async Task LoadCalendars()
    {
        if (services.Google is not { HasSavedSignIn: true } google)
            return;
        try
        {
            ShowDiaries(await google.CalendarsAsync(CancellationToken.None));
        }
        catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
        {
            Message = e.Message;
        }
    }

    [RelayCommand]
    private Task Disconnect() => SignOut();

    /// <summary>Reads every diary from Google now.</summary>
    [RelayCommand]
    private async Task ReadNow()
    {
        Busy = true;
        try
        {
            Message = await services.GoogleDiaries.ReadAsync(CancellationToken.None) ?? "Read the diaries from Google.";
        }
        finally
        {
            Busy = false;
            Changed();
        }
    }

    internal void Pick(DiaryCalendar diary, string? googleId)
    {
        var settings = services.Settings.Diaries;
        services.Settings.Diaries = settings with { Calendars = [.. settings.Calendars.Select(c => c.Key == diary.Key ? c with { GoogleId = googleId } : c)] };
        if (googleId is not null && IsConnected)
            services.GoogleDiaries.ReadAsync(CancellationToken.None).Forget("Reading the diaries from Google", tell: true);
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(AccountLine));
        OnPropertyChanged(nameof(Granted));
        OnPropertyChanged(nameof(HasGranted));
        OnPropertyChanged(nameof(MissingLine));
        OnPropertyChanged(nameof(HasMissing));
        OnPropertyChanged(nameof(LastSyncLine));
        OnPropertyChanged(nameof(ContactChanges));
        OnPropertyChanged(nameof(HasContactChanges));
        OnPropertyChanged(nameof(ContactsOn));
    }
}

/// <summary>One diary and the Google calendar it is read from.</summary>
public sealed partial class GoogleDiaryRow : ObservableObject
{
    private readonly DiaryCalendar diary;
    private readonly SettingsGoogleViewModel owner;
    private readonly bool loading;

    public GoogleDiaryRow(DiaryCalendar diary, IReadOnlyList<Choice<string?>> choices, SettingsGoogleViewModel owner)
    {
        this.diary = diary;
        this.owner = owner;
        Choices = choices;
        loading = true;
        Picked = choices.FirstOrDefault(c => c.Value == diary.GoogleId) ?? choices[0];
        loading = false;
    }

    public string Name => diary.Name;
    public string Colour => diary.Colour;
    public IReadOnlyList<Choice<string?>> Choices { get; }

    [ObservableProperty] public partial Choice<string?> Picked { get; set; }

    partial void OnPickedChanged(Choice<string?> value)
    {
        if (!loading && value is not null)
            owner.Pick(diary, value.Value);
    }
}

/// <summary>One Google part in Settings, Google: its switch, what it does, and whether Google has allowed it.</summary>
public sealed partial class GooglePartRow : ObservableObject
{
    private readonly SettingsGoogleViewModel owner;
    private bool loading;

    public GooglePartRow(GooglePart part, SettingsGoogleViewModel owner)
    {
        Part = part;
        this.owner = owner;
        Refresh();
    }

    public GooglePart Part { get; }
    public string Label => GoogleScopes.Label(Part);
    public string What => GoogleScopes.What(Part);

    [ObservableProperty] public partial bool IsOn { get; set; }

    /// <summary>"Allowed" once Google granted it; "Sign in again to allow" when on but not granted.</summary>
    [ObservableProperty] public partial string State { get; private set; } = "";

    partial void OnIsOnChanged(bool value)
    {
        if (!loading)
            owner.SetPart(Part, value);
    }

    internal void Refresh()
    {
        loading = true;
        IsOn = owner.IsPartOn(Part);
        loading = false;
        State = !IsOn ? "" : owner.IsPartGranted(Part) ? "Allowed" : "Sign in again to allow";
    }
}

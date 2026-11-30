using Clerkwell.Core.Google;
using Clerkwell.Services.Google;

namespace Clerkwell.Desktop;

/// <summary>
/// Contacts kept in step with the PA's Google Contacts every 15 minutes from <see cref="BackgroundJobs"/>, and from
/// Sync now in Settings, Google (<see cref="GoogleContactSync"/> does the work). Only once Contacts is switched on
/// and granted; never in the demo. A sync can't be undone, so when it changed anything a note says how many, and
/// Settings lists each change.
/// </summary>
public sealed class GoogleContactsJob(AppServices services)
{
    private Task<ContactSyncResult>? running;

    /// <summary>What the last sync found wrong, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Told when a sync finishes, so Settings can show it.</summary>
    public event Action? Finished;

    /// <summary>Whether Contacts is switched on and granted (always false in the demo).</summary>
    public bool IsOn => services.GoogleHas(GooglePart.Contacts);

    /// <summary>The minute's look. Nothing about Google is touched unless Contacts is switched on in Settings.</summary>
    public void Tick(DateTimeOffset now)
    {
        if (services.IsDemo || !services.Settings.Google.Parts.Contains(GooglePart.Contacts) || running is { IsCompleted: false } || !IsOn)
            return;
        if (!GoogleContactSync.Due(services.Settings.GoogleContactsSync, now))
            return;
        RunAsync(CancellationToken.None).Forget("Syncing contacts with Google");
    }

    /// <summary>Syncs now, one at a time; a second ask while one runs waits for that one.</summary>
    public Task<ContactSyncResult> RunAsync(CancellationToken cancel)
    {
        if (running is { IsCompleted: false } busy)
            return busy;
        running = Run(cancel);
        return running;
    }

    private async Task<ContactSyncResult> Run(CancellationToken cancel)
    {
        if (!IsOn || services.GoogleContacts is not { } api)
            return new ContactSyncResult(0, [], Problem = "Switch Contacts on and sign in under Settings, Google.");
        var sync = new GoogleContactSync(services.Contacts, api, () => services.Settings.GoogleContactsSync, s => services.Settings.GoogleContactsSync = s);
        ContactSyncResult result;
        try
        {
            result = await sync.RunAsync(cancel);
        }
        catch (Exception e) when (e is GoogleException or HttpRequestException)
        {
            Clerkwell.Data.AppLog.Write("Syncing contacts with Google", e);
            result = new ContactSyncResult(0, [], e is HttpRequestException ? "Google couldn't be reached. It will try again in 15 minutes." : e.Message);
        }
        Problem = result.Problem;
        if (result.Problem is { } problem)
            Clerkwell.Data.AppLog.Write("Syncing contacts with Google: " + problem);
        services.Settings.Google = services.Settings.Google with { ContactsSynced = DateTimeOffset.Now };
        if (result.Changes > 0)
            services.ShowNote?.Invoke(result.Changes == 1 ? "Synced 1 change with Google Contacts" : $"Synced {result.Changes} changes with Google Contacts",
                string.Join("\n", result.Lines.Take(3)) + (result.Lines.Count > 3 ? $"\nand {result.Lines.Count - 3} more, listed in Settings, Google." : ""),
                () => services.Go.Settings("google"));
        Finished?.Invoke();
        return result;
    }
}

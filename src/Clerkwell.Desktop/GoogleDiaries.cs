using Clerkwell.Core.Calendar;
using Clerkwell.Services.Google;

namespace Clerkwell.Desktop;

/// <summary>
/// The diaries read from Google Calendar: each diary given a Google calendar (Settings, Diaries and hours) is read
/// into the Calendar every 15 minutes, a week back and four weeks ahead, and a change the person clicks (a
/// proposal on Overview, <see cref="DiaryProposals"/>) is written back to Google with Undo. Nothing else is ever
/// written to Google. Off in the demo, whose diaries stay on this PC.
/// </summary>
public sealed class GoogleDiaries(AppServices services)
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(15);
    public const int DaysBack = 7, DaysAhead = 28;

    private DateTimeOffset lastRead = DateTimeOffset.MinValue;
    private Task? reading;

    /// <summary>When the diaries were last read, and what was wrong if that failed.</summary>
    public DateTimeOffset? LastRead { get; private set; }
    public string? Problem { get; private set; }

    /// <summary>The diaries changed: the Calendar, Overview and My day show them again.</summary>
    public event Action? Changed;

    /// <summary>Whether any diary is read from Google and the sign-in is there.</summary>
    public bool IsOn => !services.IsDemo && services.Google is { HasSavedSignIn: true } && services.Settings.Diaries.Calendars.Any(c => c.GoogleId is { Length: > 0 });

    /// <summary>The minute's look: reads every 15 minutes, one read at a time.</summary>
    public void Tick(DateTimeOffset now)
    {
        if (!IsOn || now - lastRead < Every || reading is { IsCompleted: false })
            return;
        lastRead = now;
        reading = ReadAsync(CancellationToken.None);
        reading.Forget("Reading the diaries from Google");
    }

    /// <summary>Reads every diary given a Google calendar now. Returns a problem to show, or null.</summary>
    public async Task<string?> ReadAsync(CancellationToken cancel)
    {
        if (services.Google is not { } google)
            return "Connect Google first.";
        var settings = services.Settings.Diaries;
        var zone = Zone(settings.TheirZone);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var (from, to) = (today.AddDays(-DaysBack), today.AddDays(DaysAhead));
        try
        {
            foreach (var diary in settings.Calendars.Where(c => c.GoogleId is { Length: > 0 }))
            {
                var items = await google.EventsAsync(diary.GoogleId!, new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue)), new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue)), cancel);
                var read = items.Select(i => GoogleEvents.Read(i, diary.Key, diary.GoogleId!, zone)).OfType<CalendarEvent>().ToList();
                var (save, remove) = GoogleEvents.Merge(services.Store.ListEvents(from, to), read, diary.GoogleId!, from, to);
                foreach (var e in save)
                    services.Store.SaveEvent(e);
                foreach (var id in remove)
                    services.Store.DeleteEvent(id);
            }
            LastRead = DateTimeOffset.Now;
            Problem = null;
        }
        catch (Exception e) when (e is GoogleCalendarException or HttpRequestException or Clerkwell.Xero.XeroException)
        {
            Problem = e is HttpRequestException ? "Google couldn't be reached. It will try again in 15 minutes." : e.Message;
            Clerkwell.Data.AppLog.Write("Reading the diaries from Google", e);
        }
        Changed?.Invoke();
        return Problem;
    }

    /// <summary>
    /// Makes a proposed change: in Google first for an event read from there, then here, and offers Undo, which puts
    /// it back the same way. Returns a problem to show, or null when it is done.
    /// </summary>
    public async Task<string?> MakeAsync(DiaryProposal proposal)
    {
        if (await WriteAsync(proposal.After) is { } problem)
            return problem;
        services.OfferUndo(proposal.Text.Replace("Move ", "Moved ", StringComparison.Ordinal), () =>
            WriteAsync(proposal.Before).Forget("Putting the meeting back", tell: true));
        return null;
    }

    private async Task<string?> WriteAsync(CalendarEvent changed)
    {
        if (changed.GoogleId is { } googleId && changed.GoogleCalendarId is { } calendar)
        {
            if (services.Google is not { HasSavedSignIn: true } google)
                return "This meeting is in Google Calendar. Connect Google in Settings, Diaries and hours to change it.";
            try
            {
                await google.PatchEventAsync(calendar, googleId, GoogleEvents.Patch(changed, services.Settings.Diaries.TheirZone), CancellationToken.None);
            }
            catch (Exception e) when (e is GoogleCalendarException or HttpRequestException or Clerkwell.Xero.XeroException)
            {
                Clerkwell.Data.AppLog.Write("Changing a meeting in Google", e);
                return e is HttpRequestException ? "Google couldn't be reached, so nothing was changed." : e.Message;
            }
        }
        services.Store.SaveEvent(changed);
        Changed?.Invoke();
        return null;
    }

    private static TimeZoneInfo Zone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Local;
        }
    }
}

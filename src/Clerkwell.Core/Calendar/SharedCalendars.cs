using Clerkwell.Core.Projects;

namespace Clerkwell.Core.Calendar;

/// <summary>
/// The calendars Sam and Alex share with the PA's own Google account, known as theirs. Google lists a shared
/// calendar under its owner's address, so a calendar whose id is the address of someone worked for is theirs: it
/// is labelled so in Settings and offered for their diary. A meeting read from a calendar keeps that calendar's id
/// (<see cref="CalendarEvent.GoogleCalendarId"/>), so a change made to it is written back to the same calendar.
/// </summary>
public static class SharedCalendars
{
    /// <summary>The person worked for whose calendar this is, by their address; null for anyone else's.</summary>
    public static Principal? Owner(string calendarId, IEnumerable<Principal> people) =>
        people.FirstOrDefault(p => p.Email is { Length: > 0 } email && email.Trim().Equals(calendarId.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>How a Google calendar is named in the list: "Sam Mercer's calendar" for someone worked for, else Google's own name.</summary>
    public static string Label(string calendarId, string name, IEnumerable<Principal> people) =>
        Owner(calendarId, people) is { } owner ? $"{owner.Name}'s calendar ({calendarId})" : (name.Length > 0 ? name : calendarId);

    /// <summary>
    /// The Google calendar a diary should be read from: the one it has, else the shared calendar of the person the
    /// diary is for (a diary's key is its person's id) when Google lists it; null to leave it on this PC.
    /// </summary>
    public static string? Suggest(DiaryCalendar diary, IReadOnlyList<(string Id, string Name)> calendars, IEnumerable<Principal> people)
    {
        if (diary.GoogleId is { Length: > 0 } id)
            return id;
        var person = people.FirstOrDefault(p => p.Id == diary.Key);
        return person?.Email is { Length: > 0 } email && calendars.Any(c => c.Id.Equals(email, StringComparison.OrdinalIgnoreCase))
            ? calendars.First(c => c.Id.Equals(email, StringComparison.OrdinalIgnoreCase)).Id
            : null;
    }
}

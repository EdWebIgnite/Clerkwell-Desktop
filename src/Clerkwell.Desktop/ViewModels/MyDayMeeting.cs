using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Calendar;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>A meeting on My day: when, what, where, and Join when it is held online.</summary>
public sealed partial class MyDayMeeting(CalendarEvent meeting)
{
    public string Time => meeting.Start is { } start
        ? start.ToString("t", System.Globalization.CultureInfo.CurrentCulture)
        : "All day";

    public string Title => meeting.Title;
    public string Where => meeting.Location ?? "";
    public bool HasWhere => !string.IsNullOrWhiteSpace(meeting.Location);
    public bool CanJoin => meeting.JoinLink is { Length: > 0 };

    [RelayCommand]
    private Task Join() =>
        Uri.TryCreate(meeting.JoinLink, UriKind.Absolute, out var link) ? AppServices.OpenInBrowser(link) : Task.CompletedTask;
}

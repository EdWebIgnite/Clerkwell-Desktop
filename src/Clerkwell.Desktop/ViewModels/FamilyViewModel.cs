using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Family;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Family, in the Planner: the reminders due (a birthday with no gift yet, a holiday coming, an appointment
/// tomorrow), then the next eight weeks of school terms and holidays, clubs, appointments and birthdays, each one put
/// in the family diary on a click. Kept in setting <c>family</c>, shared. Family mail has its own group in Mail.
/// </summary>
public sealed partial class FamilyViewModel : ViewModelBase, IRefreshable
{
    public const int WeeksShown = 8;
    private readonly AppServices services;

    public FamilyViewModel(AppServices services)
    {
        this.services = services;
        Refresh();
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public ObservableCollection<FamilyReminderRow> Reminders { get; } = [];
    public ObservableCollection<FamilyOccasionRow> Coming { get; } = [];
    public bool HasReminders => Reminders.Count > 0;
    public bool IsEmpty => Coming.Count == 0;

    [ObservableProperty] public partial string Message { get; set; } = "";

    public static IReadOnlyList<Choice<FamilyKind>> Kinds { get; } =
    [
        new("Appointment", FamilyKind.Appointment), new("Birthday", FamilyKind.Birthday), new("Club (each week)", FamilyKind.Club),
        new("School term", FamilyKind.Term), new("Holiday", FamilyKind.Holiday), new("Other", FamilyKind.Other),
    ];

    [ObservableProperty] public partial Choice<FamilyKind> Kind { get; set; } = Kinds[0];
    [ObservableProperty] public partial string Title { get; set; } = "";
    [ObservableProperty] public partial string Who { get; set; } = "";
    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial DateTime? Until { get; set; }
    [ObservableProperty] public partial string Time { get; set; } = "";
    [ObservableProperty] public partial string Where { get; set; } = "";
    [ObservableProperty] public partial string Gift { get; set; } = "";

    public void Refresh()
    {
        var dates = services.Settings.Family;
        var today = Today;
        Reminders.Clear();
        foreach (var reminder in FamilyDates.Due(dates, today))
            Reminders.Add(new FamilyReminderRow(reminder, this));
        var inDiary = services.Store.ListEvents(today, today.AddDays(WeeksShown * 7)).Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        Coming.Clear();
        foreach (var occasion in FamilyDates.Between(dates, today, today.AddDays(WeeksShown * 7)))
            Coming.Add(new FamilyOccasionRow(occasion, inDiary.Contains(FamilyDates.ToEvent(occasion, "").Id), this));
        OnPropertyChanged(nameof(HasReminders));
        OnPropertyChanged(nameof(IsEmpty));
    }

    [RelayCommand]
    private void Add()
    {
        if (Title.Trim().Length == 0 || Date is not { } date)
        {
            Message = "Say what it is and the day.";
            return;
        }
        var added = new FamilyDate
        {
            Id = FamilyDate.NewId(), Kind = Kind.Value, Title = Title.Trim(), Date = DateOnly.FromDateTime(date),
            Who = Blank(Who), Until = Until is { } until ? DateOnly.FromDateTime(until) : null,
            Time = TimeOnly.TryParseExact(Time.Trim(), ["H:mm", "HH:mm", "%H"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null,
            Where = Blank(Where), Gift = Blank(Gift),
        };
        services.Settings.Family = [.. services.Settings.Family, added];
        Title = Who = Time = Where = Gift = Message = "";
        Date = Until = null;
        Refresh();
    }

    private static string? Blank(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    internal void Remove(FamilyDate date)
    {
        var before = services.Settings.Family;
        services.Settings.Family = [.. before.Where(d => d.Id != date.Id)];
        Refresh();
        services.OfferUndo($"Took {date.Title} off", () =>
        {
            services.Settings.Family = before;
            Refresh();
        });
    }

    internal void GiftBought(FamilyDate date)
    {
        services.Settings.Family = [.. services.Settings.Family.Select(d => d.Id == date.Id ? d with { GiftBought = true } : d)];
        Refresh();
        services.OfferUndo($"Gift bought for {date.Title}", () =>
        {
            services.Settings.Family = [.. services.Settings.Family.Select(d => d.Id == date.Id ? d with { GiftBought = false } : d)];
            Refresh();
        });
    }

    /// <summary>Puts one occasion in the family diary (the diary marked Family), with Undo.</summary>
    internal void PutInDiary(FamilyOccasion occasion)
    {
        if (services.Settings.Diaries.Calendars.FirstOrDefault(c => c.Family) is not { } diary)
        {
            Message = "Mark one diary as the family's first (Settings, People and companies, or Diaries and hours).";
            return;
        }
        var made = services.Store.SaveEvent(FamilyDates.ToEvent(occasion, diary.Key));
        Refresh();
        services.OfferUndo($"Put {made.Title} in the family diary", () =>
        {
            services.Store.DeleteEvent(made.Id);
            Refresh();
        });
    }
}

public sealed partial class FamilyReminderRow(FamilyReminder reminder, FamilyViewModel owner)
{
    public string Title => reminder.Title;
    public string Text => reminder.Text;
    public bool Soon => reminder.Soon;
    public bool IsBirthday => reminder.Occasion.Date.Kind == FamilyKind.Birthday;

    [RelayCommand]
    private void Bought() => owner.GiftBought(reminder.Occasion.Date);
}

public sealed partial class FamilyOccasionRow(FamilyOccasion occasion, bool inDiary, FamilyViewModel owner)
{
    public string Day => occasion.On.ToString("ddd d MMM", CultureInfo.CurrentCulture) + (occasion.Ends is { } end && end > occasion.On ? " to " + end.ToString("ddd d MMM", CultureInfo.CurrentCulture) : "");
    public string Title => (occasion.Date.Who is { Length: > 0 } who && occasion.Date.Kind != FamilyKind.Birthday ? who + ": " : "") + occasion.Date.Title
        + (FamilyDates.Age(occasion) is { } age ? $" ({age})" : "");
    public string Detail => string.Join(" · ", new[]
    {
        occasion.Date.Time?.ToString("HH:mm", CultureInfo.InvariantCulture), occasion.Date.Where,
        occasion.Date.Kind == FamilyKind.Birthday ? (occasion.Date.GiftBought ? "Gift bought" : occasion.Date.Gift is { } g ? "Gift: " + g : "No gift yet") : null,
    }.Where(s => !string.IsNullOrEmpty(s)));
    public bool HasDetail => Detail.Length > 0;
    public bool InDiary => inDiary;
    public bool CanPutInDiary => !inDiary && occasion.Date.Kind is not (FamilyKind.Term or FamilyKind.Holiday);

    [RelayCommand]
    private void PutInDiary() => owner.PutInDiary(occasion);

    [RelayCommand]
    private void Remove() => owner.Remove(occasion.Date);
}

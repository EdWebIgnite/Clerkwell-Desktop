using System.Security.Cryptography;
using Clerkwell.Core.Assistants;
using Clerkwell.Core.Calendar;
using Clerkwell.Data;
using Clerkwell.Services;

namespace Clerkwell.Tests;

/// <summary>Step 17: what Claude and ChatGPT read of the PA work, and what they prepare waits for the person.</summary>
public sealed class AssistantPaTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("clerkwell-").FullName;
    private readonly LocalStore store;
    private readonly AssistantPa pa;

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly DateOnly Today = new(2026, 12, 1);

    public AssistantPaTests()
    {
        store = new LocalStore(Path.Combine(folder, "test.db"), new Vault(RandomNumberGenerator.GetBytes(32)));
        pa = new AssistantPa(store, new FixedClock());
        store.SaveEvent(new CalendarEvent { Id = "a", Title = "Board", Date = Today, Start = new(10, 0), End = new(11, 0), Calendar = "sam", JoinLink = "https://zoom.us/j/1", Attendees = ["x"], Notes = "Agenda" });
        store.SaveEvent(new CalendarEvent { Id = "b", Title = "Supplier", Date = Today, Start = new(10, 30), End = new(11, 0), Calendar = "sam", JoinLink = "https://zoom.us/j/2", Attendees = ["y"], Notes = "Agenda" });
    }

    public void Dispose()
    {
        store.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, true);
    }

    [Fact]
    public void My_day_shows_today_s_meetings_with_their_problems()
    {
        var day = pa.MyDay();
        Assert.Equal("2026-12-01", day.Date);
        Assert.Contains(day.Meetings, m => m.Title == "Supplier" && m.Problems.Any(p => p.Contains("overlap", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_morning_sweep_reads_today_s_result_and_says_when_it_hasn_t_run()
    {
        Assert.Null(pa.MorningSweep().Date);
        store.SetSetting("morning-sweep", new Clerkwell.Core.Alerts.MorningResult
        {
            Day = Today, At = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero), Sorted = true, Groups = [new("decision", 2)],
            QuietChecked = true,
            Quiet = [new("acc", "Sent", 4, "m@x", "Daniel Ashby", "daniel@ashbycole.example", "Snagging dates", new DateTimeOffset(2026, 11, 26, 9, 0, 0, TimeSpan.Zero), 5, false)],
        });
        var morning = pa.MorningSweep();
        Assert.Equal("2026-12-01", morning.Date);
        Assert.Equal("08:00", morning.Ran);
        Assert.Equal(["Sorted 2 mails: 2 need a decision", "1 mail has gone quiet"], morning.Lines);
        Assert.Single(morning.GoneQuiet);
    }

    [Fact]
    public void The_friday_reconcile_reads_this_week_s_result_and_says_when_it_hasn_t_run()
    {
        Assert.Null(pa.FridayReconcile().Date);
        store.SetSetting("friday-reconcile", new Clerkwell.Core.Alerts.FridayResult
        {
            Day = Today.AddDays(-4), At = new DateTimeOffset(2026, 11, 27, 15, 0, 0, TimeSpan.Zero), From = Today.AddDays(-10),
            Spends = [new() { EntryId = "a", Date = Today.AddDays(-5), Party = "LNER", Amount = 42.80m }, new() { EntryId = "b", Date = Today.AddDays(-5), Party = "Zoom", Amount = 11.99m, HasReceipt = true, Category = "Software" }],
            MoneyChecked = true,
        });
        var friday = pa.FridayReconcile();
        Assert.Equal("2026-11-27", friday.Date);
        Assert.Equal("15:00", friday.Ran);
        Assert.Equal(["2 spends this week: 1 has a receipt, 1 missing; 1 needs a category", "Money in: nothing overdue"], friday.Lines);
        Assert.Single(friday.MissingReceipts);

        // More than a week old: not this week's.
        store.SetSetting("friday-reconcile", new Clerkwell.Core.Alerts.FridayResult { Day = Today.AddDays(-8), At = new DateTimeOffset(2026, 11, 23, 15, 0, 0, TimeSpan.Zero) });
        Assert.Null(pa.FridayReconcile().Date);
    }

    [Fact]
    public void A_prepared_task_and_meeting_move_wait_and_change_nothing()
    {
        pa.Who = "ChatGPT";
        pa.ProposeTask("Book Sam's train Friday @Sam", "Asked for in Sam's mail");
        pa.ProposeMove("b", "2026-12-01", "12:00", null, "Fixes the clash");

        var waiting = store.GetSetting<List<AssistantProposal>>("assistant-proposals")!;
        Assert.Equal([ProposalKind.Task, ProposalKind.MoveMeeting], waiting.Select(p => p.Kind));
        Assert.All(waiting, p => Assert.Equal("ChatGPT", p.From));
        Assert.Equal((new TimeOnly(12, 0), new TimeOnly(12, 30)), (waiting[1].NewStart!.Value, waiting[1].NewEnd!.Value));
        Assert.Equal(new TimeOnly(10, 30), store.ListEvents(Today, Today).Single(e => e.Id == "b").Start); // not moved yet
        Assert.Empty(store.ListTasks());
    }

    [Fact]
    public void A_move_for_a_meeting_that_isn_t_there_is_refused()
    {
        Assert.Throws<ArgumentException>(() => pa.ProposeMove("nope", "2026-12-01", "12:00", null, null));
        Assert.Throws<ArgumentException>(() => pa.ProposeMove("b", "1 Dec", "12:00", null, null));
    }

    [Fact]
    public void A_summary_is_written_from_the_app_with_the_assistant_s_opening()
    {
        pa.DraftSummary("A quiet day; the board meeting went well.", weekly: false);
        var summary = store.GetSetting<List<AssistantProposal>>("assistant-proposals")!.Single();
        Assert.Equal(ProposalKind.Summary, summary.Kind);
        Assert.StartsWith("Hi,\n\nA quiet day; the board meeting went well.\n\n", summary.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void No_more_than_thirty_wait_at_once()
    {
        for (var i = 0; i < 35; i++)
            pa.ProposeTask($"Task {i}", null);
        Assert.Equal(Proposals.Most, store.GetSetting<List<AssistantProposal>>("assistant-proposals")!.Count);
    }
}

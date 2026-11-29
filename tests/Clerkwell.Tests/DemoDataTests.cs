using Clerkwell.Core.Demo;
using Clerkwell.Core.Documents;
using Clerkwell.Core.Finance;

namespace Clerkwell.Tests;

public sealed class DemoDataTests
{
    private static readonly DateOnly Today = new(2026, 11, 25);
    private static readonly DemoSet Demo = DemoData.Build(Today);

    [Fact]
    public void Every_address_is_invented_and_can_reach_nobody()
    {
        var addresses = Demo.Mail.Select(m => m.FromAddress)
            .Concat(Demo.Contacts.SelectMany(c => c.Emails).Select(e => e.Value))
            .Concat(Demo.Clients.Select(c => c.Email!))
            .ToList();

        Assert.NotEmpty(addresses);
        Assert.All(addresses, a => Assert.EndsWith(".example", a, StringComparison.Ordinal));
    }

    [Fact]
    public void Quotes_and_invoices_come_in_every_state_for_both_companies_in_pounds()
    {
        var papers = Demo.Documents;

        Assert.All(papers, d => Assert.Equal("GBP", d.Document.Currency));
        Assert.Contains(papers, d => Receivables.IsOverdue(d, Today));
        Assert.Contains(papers, d => Receivables.IsOpenQuote(d, Today));
        Assert.Contains(papers, d => d.Settled?.As == Settlement.Paid);
        Assert.Contains(papers, d => d.CreditNotes.Count > 0);
        Assert.Contains(papers, d => d.Status == DocumentStatus.Draft);
        Assert.NotEmpty(Approvals.Waiting(papers));
        Assert.Equal([DemoData.Studio, DemoData.Homes], papers.Select(d => d.Document.Reference).Distinct().Order());
    }

    [Fact]
    public void The_card_spends_have_receipts_missing_and_one_on_the_wrong_companys_card()
    {
        Assert.InRange(Demo.Spends.Count(s => !s.HasReceipt), 3, 8);
        Assert.All(Demo.Spends, s => Assert.InRange(Today.DayNumber - s.Entry.Date.DayNumber, 0, 31));
        var timber = Assert.Single(Demo.Spends, s => s.Entry.Party == "Travis Perkins");
        Assert.Equal(DemoData.Studio, DemoData.CardOwner(timber.Card));
        Assert.Contains(Demo.Spends, s => DemoData.CardOwner(s.Card) == DemoData.Homes);
    }

    [Fact]
    public void The_diary_has_a_clash_a_call_with_no_link_and_meetings_with_no_time_to_travel()
    {
        var events = Demo.Events;
        var samToday = events.Where(e => e.Date == Today && e.Notes!.StartsWith(DemoData.CalendarNote("Sam"), StringComparison.Ordinal) && e.Start is not null)
            .OrderBy(e => e.Start).ToList();

        Assert.True(samToday[1].Start < samToday[0].End, "Sam's first two meetings today overlap.");
        Assert.Contains(events, e => e.Location == "Online" && e.JoinLink is null);
        var alexDay2 = events.Where(e => e.Date == Today.AddDays(2) && e.Notes!.StartsWith(DemoData.CalendarNote("Alex"), StringComparison.Ordinal)).OrderBy(e => e.Start).ToList();
        Assert.Equal(alexDay2[0].End, alexDay2[1].Start);
        Assert.NotEqual(alexDay2[0].Location, alexDay2[1].Location);
        Assert.All(DemoData.Calendars, c => Assert.Contains(events, e => e.Notes!.StartsWith(DemoData.CalendarNote(c), StringComparison.Ordinal)));
    }

    [Fact]
    public void Mail_falls_into_every_triage_group()
    {
        Assert.All(DemoData.MailGroups, g => Assert.Contains(Demo.Mail, m => m.Group == g.Keyword));
        Assert.Equal(Demo.Mail.Count, Demo.Mail.Select(m => m.Id).Distinct().Count());
    }

    [Fact]
    public void Ids_are_unique_and_marked_as_demo()
    {
        var ids = Demo.Clients.Select(c => c.Id).Concat(Demo.Contacts.Select(c => c.Id)).Concat(Demo.Documents.Select(d => d.Id))
            .Concat(Demo.Received.Select(e => e.Id)).Concat(Demo.Spends.Select(s => s.Entry.Id)).Concat(Demo.Events.Select(e => e.Id))
            .Concat(Demo.Projects.Select(p => p.Id)).Concat(Demo.Tasks.Select(t => t.Id)).Concat(Demo.Todos.Select(t => t.Id)).Concat(Demo.Renewals.Select(r => r.Id))
            .ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.StartsWith("demo-", id, StringComparison.Ordinal));
    }
}

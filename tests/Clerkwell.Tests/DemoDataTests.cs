using Clerkwell.Core.Calendar;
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
        Assert.Equal([DemoData.HomesId, DemoData.StudioId], papers.Select(d => d.Document.CompanyId).Distinct().Order());
        Assert.Contains(papers, d => d.Document is { CompanyId: DemoData.HomesId, VatRate: 20m, TaxTotal: > 0 });
    }

    [Fact]
    public void The_card_spends_have_receipts_missing_and_one_on_the_wrong_companys_card()
    {
        Assert.InRange(Demo.Spends.Count(s => !s.HasReceipt), 3, 8);
        // A month of spends, and two earlier ones that show Travis Perkins is usually Northfield's.
        Assert.All(Demo.Spends, s => Assert.InRange(Today.DayNumber - s.Entry.Date.DayNumber, 0, 45));
        var timber = Assert.Single(Demo.Spends, s => s.Entry.Party == "Travis Perkins" && Today.DayNumber - s.Entry.Date.DayNumber <= 31);
        Assert.Equal(DemoData.Studio, DemoData.CardOwner(timber.Card));
        Assert.Equal(2, Demo.Spends.Count(s => Shops.NameFor(s.Entry.Party, DemoData.ShopSetup) == "Travis Perkins" && DemoData.CardOwner(s.Card) == DemoData.Homes));
        // One of them is in the bank's own spelling, which the shop's spellings tie to Travis Perkins.
        Assert.Contains(Demo.Spends, s => s.Entry.Party == "TRAVISPERKINS.CO.UK");
        Assert.Contains(Demo.Spends, s => DemoData.CardOwner(s.Card) == DemoData.Homes);
    }

    [Fact]
    public void The_spends_renamed_by_the_demo_s_bank_rules_keep_the_card_s_text()
    {
        var renamed = Demo.Spends.Where(s => s.Entry.Original is not null).Select(s => s.Entry).ToList();
        Assert.Equal(["Adobe", "Uber", "Zoom"], renamed.Select(e => e.Party).Order(StringComparer.Ordinal));
        // Brought in again from their statements, the demo's rules give the same names and keep the same text.
        var card = DemoData.CardSetup.Cards[0];
        foreach (var e in renamed)
        {
            var made = Assert.Single(Cards.FromStatement([new BankLine(e.Date, -e.Amount, e.Original!, e.Id)], card, DemoData.BankSetup.Rules, [], DateTimeOffset.Now));
            Assert.Equal((e.Party, e.Original, e.Category), (made.Party, made.Original, made.Category));
        }
    }

    [Fact]
    public void The_diary_has_a_clash_a_call_with_no_link_a_meeting_with_nobody_and_no_time_to_travel()
    {
        var flags = Diaries.Check(Demo.Events, DemoData.DiarySetup, Today, Today.AddDays(14));
        var kinds = flags.Select(f => f.Kind).ToList();

        Assert.Contains(flags, f => f.Kind == DiaryFlagKind.Clash && f.Date == Today && f.Events.All(e => e.Calendar == "sam"));
        Assert.Contains(DiaryFlagKind.NoJoinLink, kinds);
        Assert.Contains(DiaryFlagKind.NoOneInvited, kinds);
        Assert.Contains(DiaryFlagKind.NoTravelTime, kinds);
        Assert.All(DemoData.Calendars, c => Assert.Contains(Demo.Events, e => e.Calendar == c.Key));
        Assert.DoesNotContain(flags, f => f.Events.Any(e => e.Calendar == "family"));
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

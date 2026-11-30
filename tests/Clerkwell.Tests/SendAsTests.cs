using System.Net;
using System.Text.Json.Nodes;
using Clerkwell.Core.Calendar;
using Clerkwell.Core.Mail;
using Clerkwell.Core.Projects;
using Clerkwell.Mail;
using Clerkwell.Services.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Tests;

/// <summary>Working for Sam and Alex from the PA's own Google account: sending as them, and their calendars known as theirs.</summary>
public sealed class SendAsTests
{
    private static readonly SendAsAddress Sam = new("sam@mercerstudio.co.uk", "Sam Mercer") { PersonId = "sam", Signature = "Sam Mercer\nMercer Studio" };
    private static readonly SendAsAddress Alex = new("alex@mercerstudio.co.uk", "Alex Mercer") { PersonId = "alex" };

    private static MailAccount Pa(params SendAsAddress[] aliases) =>
        MailAccounts.Google("pa@mercerstudio.co.uk", "Jo Bloggs") with { SendAs = aliases };

    [Fact]
    public void Compose_offers_the_mailbox_first_then_each_address_it_sends_as()
    {
        var choices = SendAs.Choices(Pa(Sam, Alex));
        Assert.Equal(["Jo Bloggs <pa@mercerstudio.co.uk>", "Sam Mercer <sam@mercerstudio.co.uk> (sent by you)", "Alex Mercer <alex@mercerstudio.co.uk> (sent by you)"],
            choices.Select(c => c.Label));
        Assert.Null(choices[0].Alias);
    }

    [Fact]
    public void A_reply_goes_from_the_address_the_mail_came_to_and_a_draft_for_Sam_goes_as_Sam()
    {
        var pa = Pa(Sam, Alex);
        Assert.Equal(Alex, SendAs.Pick(pa, "sam", [new MailPerson(null, "ALEX@mercerstudio.co.uk")]));
        Assert.Equal(Sam, SendAs.Pick(pa, "sam"));
        Assert.Null(SendAs.Pick(pa, "sam", [new MailPerson(null, "pa@mercerstudio.co.uk"), new MailPerson(null, "sam@mercerstudio.co.uk")]));
        Assert.Null(SendAs.Pick(pa, null));
        Assert.Null(SendAs.Pick(Pa(), "sam"));
    }

    [Fact]
    public void The_mail_goes_with_Sams_address_in_From_from_the_PAs_mailbox()
    {
        var message = MailComposer.Build(new OutgoingMail { AccountId = "pa", To = [new MailPerson(null, "client@example.com")], SendAs = Sam }, Pa(Sam));
        Assert.Equal("\"Sam Mercer\" <sam@mercerstudio.co.uk>", message.From.ToString());
        var own = MailComposer.Build(new OutgoingMail { AccountId = "pa" }, Pa(Sam));
        Assert.Equal("\"Jo Bloggs\" <pa@mercerstudio.co.uk>", own.From.ToString());
    }

    [Fact]
    public void Gmails_list_keeps_only_verified_addresses_other_than_the_mailbox()
    {
        var reply = JsonNode.Parse("""
            {"sendAs":[
              {"sendAsEmail":"pa@mercerstudio.co.uk","displayName":"Jo","isPrimary":true},
              {"sendAsEmail":"Sam@MercerStudio.co.uk","displayName":"Sam Mercer","verificationStatus":"accepted","signature":"<div>Sam Mercer<br>Mercer&nbsp;Studio</div>"},
              {"sendAsEmail":"alex@mercerstudio.co.uk","displayName":"Alex Mercer","verificationStatus":"pending"},
              {"sendAsEmail":"office@mercerstudio.co.uk","displayName":"Office"}
            ]}
            """);
        var read = SendAs.FromGmail(reply, "pa@mercerstudio.co.uk");
        Assert.Equal(["sam@mercerstudio.co.uk", "office@mercerstudio.co.uk"], read.Select(a => a.Address));
        Assert.Equal("Sam Mercer\nMercer Studio", read[0].Signature);
        Assert.All(read, a => Assert.True(a.FromGmail));
    }

    [Fact]
    public void Reading_Gmail_again_keeps_whose_each_is_and_typed_addresses_and_drops_ones_gone_from_Gmail()
    {
        var kept = new[]
        {
            new SendAsAddress("sam@mercerstudio.co.uk", "Sam") { PersonId = "sam", FromGmail = true },
            new SendAsAddress("old@mercerstudio.co.uk", "Old") { FromGmail = true },
            new SendAsAddress("typed@mercerstudio.co.uk", "Typed") { Signature = "Mine" },
        };
        var read = new[] { new SendAsAddress("sam@mercerstudio.co.uk", "Sam Mercer") { FromGmail = true }, new SendAsAddress("alex@mercerstudio.co.uk", "Alex") { FromGmail = true } };
        var merged = SendAs.MatchPeople(SendAs.Merge(kept, read), [("alex", "Alex@MercerStudio.co.uk"), ("sam", null)]);
        Assert.Equal(["sam@mercerstudio.co.uk", "alex@mercerstudio.co.uk", "typed@mercerstudio.co.uk"], merged.Select(a => a.Address));
        Assert.Equal(("Sam Mercer", "sam"), (merged[0].Name, merged[0].PersonId));
        Assert.Equal("alex", merged[1].PersonId);
    }

    [Fact]
    public void A_typed_address_is_checked()
    {
        var pa = Pa(Sam);
        Assert.NotNull(SendAs.Check(pa, "not an address"));
        Assert.NotNull(SendAs.Check(pa, "PA@mercerstudio.co.uk"));
        Assert.NotNull(SendAs.Check(pa, "sam@mercerstudio.co.uk"));
        Assert.Null(SendAs.Check(pa, "alex@mercerstudio.co.uk"));
    }

    [Fact]
    public async Task The_send_as_list_is_read_from_Gmails_settings()
    {
        var google = new FakeGoogle
        {
            Answer = (_, url, _) => url == "https://gmail.googleapis.com/gmail/v1/users/me/settings/sendAs"
                ? (HttpStatusCode.OK, """{"sendAs":[{"sendAsEmail":"sam@mercerstudio.co.uk","displayName":"Sam Mercer","verificationStatus":"accepted"}]}""")
                : null,
        };
        var store = new MemoryTokenStore();
        store.WriteRefreshToken("r");
        using var account = new GoogleAccountSession("c", "s", new HttpClient(google), store);
        var read = await new GmailSettingsApi(account).SendAsAsync("pa@mercerstudio.co.uk", TestContext.Current.CancellationToken);
        Assert.Equal("sam@mercerstudio.co.uk", Assert.Single(read).Address);
    }

    private static readonly Principal[] People =
        [new("sam", "Sam Mercer", "blue") { Email = "sam@mercerstudio.co.uk" }, new("alex", "Alex Mercer", "purple")];

    [Fact]
    public void A_calendar_shared_by_Sam_is_labelled_as_Sams()
    {
        Assert.Equal("Sam Mercer's calendar (SAM@mercerstudio.co.uk)", SharedCalendars.Label("SAM@mercerstudio.co.uk", "sam@mercerstudio.co.uk", People));
        Assert.Equal("Holidays in the UK", SharedCalendars.Label("en.uk#holiday", "Holidays in the UK", People));
        Assert.Equal("sam", SharedCalendars.Owner("sam@mercerstudio.co.uk", People)!.Id);
    }

    [Fact]
    public void Sams_diary_takes_Sams_shared_calendar_and_a_diary_already_set_keeps_its_own()
    {
        IReadOnlyList<(string, string)> calendars = [("sam@mercerstudio.co.uk", "Sam"), ("pa@mercerstudio.co.uk", "Me")];
        Assert.Equal("sam@mercerstudio.co.uk", SharedCalendars.Suggest(new DiaryCalendar("sam", "Sam", "blue"), calendars, People));
        Assert.Null(SharedCalendars.Suggest(new DiaryCalendar("alex", "Alex", "purple"), calendars, People));
        Assert.Equal("other", SharedCalendars.Suggest(new DiaryCalendar("sam", "Sam", "blue") { GoogleId = "other" }, calendars, People));
    }
}

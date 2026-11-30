using Clerkwell.Core.Mail;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Compose's Send as choice: a draft for Sam goes as Sam, the signature follows, and the mail carries it.</summary>
public sealed class GoogleSendAsPageTests
{
    private static MailAccount Pa(AppServices services)
    {
        var pa = MailAccounts.Google("pa@mercerstudio.co.uk", "Jo Bloggs") with
        {
            Id = "pa",
            Signature = "Jo, PA to Sam and Alex",
            SendAs = [new SendAsAddress("sam@mercerstudio.co.uk", "Sam Mercer") { PersonId = "sam", Signature = "Sam Mercer" }],
        };
        services.Store.SaveMailAccount(pa);
        return pa;
    }

    [Fact]
    public Task A_draft_for_Sam_starts_out_sent_as_Sam_with_Sams_signature() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var pa = Pa(app.Services);
        var mail = new MailViewModel(app.Services);
        var compose = new ComposeViewModel(app.Services, mail, [pa], new OutgoingMail { AccountId = "pa", Body = "Hello", ForPerson = "sam" });

        Assert.True(compose.CanSendAs);
        Assert.Equal("sam@mercerstudio.co.uk", compose.SendAsPicked.Alias?.Address);
        Assert.Contains("Sam Mercer", compose.Body);
        Assert.DoesNotContain("PA to Sam", compose.Body);

        compose.SendAsPicked = compose.SendAsChoices[0];

        Assert.Null(compose.SendAsPicked.Alias);
        Assert.Contains("Jo, PA to Sam and Alex", compose.Body);
        Assert.True(compose.HasChanges);
        mail.Dispose();
    });

    [Fact]
    public Task A_mail_with_no_one_in_particular_goes_from_the_mailbox_and_a_mailbox_without_aliases_shows_no_choice() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var pa = Pa(app.Services);
        var plain = new MailAccount { Id = "x", DisplayName = "X", Address = "x@example.com", ImapHost = "h", SmtpHost = "h" };
        var mail = new MailViewModel(app.Services);
        var compose = new ComposeViewModel(app.Services, mail, [pa, plain], new OutgoingMail { AccountId = "pa" });

        Assert.Null(compose.SendAsPicked.Alias);
        compose.From = plain;
        Assert.False(compose.CanSendAs);
        mail.Dispose();
    });
}

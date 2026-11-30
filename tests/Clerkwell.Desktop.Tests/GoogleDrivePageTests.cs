using Clerkwell.Core.Files;
using Clerkwell.Core.Mail;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Drive on the mail pages: offered only when Drive is on, a link instead of a copy, and cards for linked files.</summary>
public sealed class GoogleDrivePageTests
{
    [Fact]
    public Task A_Drive_file_picked_goes_in_as_a_link_and_nothing_is_shared() => Ui.Run(async () =>
    {
        using var app = new TestApp();
        var pa = new MailAccount { Id = "pa", DisplayName = "Jo", Address = "pa@mercerstudio.co.uk", ImapHost = "h", SmtpHost = "h", Signature = "Jo" };
        app.Store.SaveMailAccount(pa);
        var mail = new MailViewModel(app.Services);
        var compose = new ComposeViewModel(app.Services, mail, [pa], new OutgoingMail { AccountId = "pa", Body = "Here it is." });

        Assert.False(compose.CanAttachFromDrive);
        Assert.False(compose.CanShareWithCompany);
        var file = new DriveFile("f1", "Q4 plan", "application/vnd.google-apps.spreadsheet", "Sam Mercer", "https://docs.google.com/spreadsheets/d/f1/edit");
        compose.ShowDriveFiles([file]);
        await compose.LinkDriveFileCommand.ExecuteAsync(file);

        Assert.Contains("Q4 plan", compose.Body);
        Assert.Empty(compose.Attachments);
        Assert.Contains("as it is in Drive", compose.Message);
        Assert.True(compose.HasChanges);
        mail.Dispose();
    });

    [Fact]
    public Task Linked_Drive_files_show_as_cards_with_name_kind_and_owner() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var pa = new MailAccount { Id = "pa", DisplayName = "Jo", Address = "pa@mercerstudio.co.uk", ImapHost = "h", SmtpHost = "h" };
        var mail = new MailViewModel(app.Services);
        var reader = new MailReaderViewModel(new MailSummary { AccountId = "pa", Folder = "INBOX", Uid = 1 }, pa, app.Services, mail);

        reader.ShowDriveFiles([new DriveFile("f1", "Brief", "application/vnd.google-apps.document", "Alex Mercer", null)]);

        Assert.True(reader.HasDriveCards);
        Assert.Equal("Document · Alex Mercer", reader.DriveCards[0].Detail);
        mail.Dispose();
    });
}

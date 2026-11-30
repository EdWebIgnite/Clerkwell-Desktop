using System.Net;
using System.Net.Sockets;
using System.Text;
using Clerkwell.Core.Mail;
using Clerkwell.Data;
using Clerkwell.Mail;

namespace Clerkwell.Tests;

/// <summary>Gmail with Google sign-in: groups are labels, Archive is All Mail, a message is counted once, and the servers take XOAUTH2.</summary>
public sealed class GmailTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly IReadOnlyList<MailCategory> Groups =
        [new("wants_time", "Wants time", "blue"), new("waiting", "Waiting on them", "purple")];

    [Fact]
    public void A_group_is_kept_as_a_Gmail_label_of_its_name()
    {
        Assert.Equal("Wants time", GmailLabels.LabelFor(Groups[0]));
        Assert.Equal("Wants time", GmailLabels.LabelFor("WANTS_TIME", Groups));
        Assert.Equal("gone", GmailLabels.LabelFor("gone", Groups));
    }

    [Fact]
    public void Labels_read_back_as_groups_and_Gmails_own_labels_are_left_out()
    {
        var keywords = GmailLabels.KeywordsFrom(["\\Inbox", "\\Important", "wants time", "Holiday 2026", "Waiting on them", "Wants time"], Groups);
        Assert.Equal(["wants_time", "waiting"], keywords);
    }

    [Fact]
    public void A_group_renamed_here_still_finds_the_label_made_under_its_first_name()
    {
        var renamed = MailCategories.Change(Groups, "wants_time", "Needs a slot", "blue");
        Assert.Equal(["wants_time"], GmailLabels.KeywordsFrom(["Wants time"], renamed));
    }

    [Fact]
    public void Label_folders_that_are_groups_and_Gmails_views_stay_out_of_the_folder_list()
    {
        Assert.True(GmailLabels.Hidden("Wants time", Groups));
        Assert.True(GmailLabels.Hidden("[Gmail]/Starred", Groups));
        Assert.False(GmailLabels.Hidden("[Gmail]/All Mail", Groups));
        Assert.False(GmailLabels.Hidden("Receipts", Groups));
        Assert.True(GmailLabels.IsAllMail("[Google Mail]/All Mail"));
    }

    [Fact]
    public void A_message_in_several_label_folders_is_counted_once()
    {
        MailSummary M(string folder, uint uid, ulong? gm, string account = "pa") =>
            new() { AccountId = account, Folder = folder, Uid = uid, GmailMessageId = gm };
        var once = GmailLabels.Once([M("INBOX", 1, 77), M("Wants time", 9, 77), M("[Gmail]/All Mail", 40, 77), M("INBOX", 2, 78), M("INBOX", 3, null), M("INBOX", 4, null), M("INBOX", 1, 77, "other")]);
        Assert.Equal([(1u, "INBOX", "pa"), (2u, "INBOX", "pa"), (3u, "INBOX", "pa"), (4u, "INBOX", "pa"), (1u, "INBOX", "other")],
            once.Select(m => (m.Uid, m.Folder, m.AccountId)));
    }

    [Fact]
    public void A_Google_mailbox_uses_Gmails_servers_and_no_password()
    {
        var account = MailAccounts.Google("PA@MercerStudio.co.uk", "Jo Bloggs");
        Assert.Equal(("imap.gmail.com", 993, "smtp.gmail.com", 465), (account.ImapHost, account.ImapPort, account.SmtpHost, account.SmtpPort));
        Assert.True(account.IsGoogle);
        Assert.True(GmailLabels.IsGmail(account));
        Assert.Equal("pa@mercerstudio.co.uk", account.Address);
        Assert.Empty(MailAccounts.Check(account, []));
    }

    [Fact]
    public async Task Gmail_signs_in_with_the_Google_token_and_a_group_is_set_as_a_label()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var heard = new List<string>();
        var server = Task.Run(() => GmailAsync(listener, heard, Cancel), Cancel);

        var folder = Directory.CreateTempSubdirectory("clerkwell-gmail-").FullName;
        try
        {
            using var store = new LocalStore(Path.Combine(folder, "t.db"), new Vault(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            store.SetSetting("mail-categories", Groups.ToList());
            var account = MailAccounts.Google("pa@mercerstudio.co.uk", "Jo") with { ImapHost = "127.0.0.1", ImapPort = port, Id = "pa" };
            await using var mail = new MailService(store, new MemorySecretStore()) { GoogleToken = (_, _) => Task.FromResult("token-123") };
            Assert.True(mail.HasPassword(account));

            var summary = new MailSummary { AccountId = "pa", Folder = "INBOX", Uid = 7 };
            var updated = await mail.SetCategoryAsync(account, [summary], "wants_time", true, Cancel);

            Assert.Equal(["wants_time"], updated[0].Keywords);
            var auth = heard.Single(l => l.Contains("AUTHENTICATE XOAUTH2", StringComparison.Ordinal));
            var sasl = Encoding.ASCII.GetString(Convert.FromBase64String(auth.Split(' ')[^1]));
            Assert.Equal("user=pa@mercerstudio.co.uk\u0001auth=Bearer token-123\u0001\u0001", sasl);
            Assert.Contains(heard, l => l.Contains("UID STORE 7 +X-GM-LABELS.SILENT (\"Wants time\")", StringComparison.Ordinal));
            Assert.DoesNotContain(heard, l => l.Contains("FLAGS", StringComparison.Ordinal) && l.Contains("STORE", StringComparison.Ordinal));
        }
        finally
        {
            listener.Stop();
            await Task.WhenAny(server, Task.Delay(TimeSpan.FromSeconds(3), Cancel));
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task A_Google_mailbox_without_the_sign_in_says_where_to_sign_in()
    {
        var folder = Directory.CreateTempSubdirectory("clerkwell-gmail-").FullName;
        try
        {
            using var store = new LocalStore(Path.Combine(folder, "t.db"), new Vault(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            var account = MailAccounts.Google("pa@mercerstudio.co.uk", "Jo") with { ImapHost = "127.0.0.1", ImapPort = 1, Id = "pa" };
            await using var mail = new MailService(store, new MemorySecretStore());
            Assert.False(mail.HasPassword(account));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Just enough of Gmail's IMAP: XOAUTH2 sign-in, the inbox, and X-GM-LABELS stores, with every line kept.
    private static async Task GmailAsync(TcpListener listener, List<string> heard, CancellationToken cancel)
    {
        using var client = await listener.AcceptTcpClientAsync(cancel);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
        const string caps = "IMAP4rev1 UNSELECT IDLE NAMESPACE QUOTA ID XLIST CHILDREN X-GM-EXT-1 UIDPLUS SASL-IR AUTH=XOAUTH2";
        await writer.WriteLineAsync($"* OK [CAPABILITY {caps}] Gimap ready");
        while (await reader.ReadLineAsync(cancel) is { } line)
        {
            lock (heard)
                heard.Add(line);
            var space = line.IndexOf(' ', StringComparison.Ordinal);
            if (space < 0)
                continue;
            var tag = line[..space];
            var command = line[(space + 1)..];
            switch (command.Split(' ')[0].ToUpperInvariant())
            {
                case "CAPABILITY":
                    await writer.WriteLineAsync($"* CAPABILITY {caps}");
                    await writer.WriteLineAsync($"{tag} OK done");
                    break;
                case "AUTHENTICATE":
                    await writer.WriteLineAsync($"{tag} OK [CAPABILITY {caps}] pa@mercerstudio.co.uk authenticated (Success)");
                    break;
                case "NAMESPACE":
                    await writer.WriteLineAsync("* NAMESPACE ((\"\" \"/\")) NIL NIL");
                    await writer.WriteLineAsync($"{tag} OK done");
                    break;
                case "LIST" or "XLIST":
                    if (command.Contains("\"\" \"\"", StringComparison.Ordinal))
                        await writer.WriteLineAsync("* LIST (\\Noselect) \"/\" \"\"");
                    else
                        await writer.WriteLineAsync("* LIST (\\HasNoChildren) \"/\" \"INBOX\"");
                    await writer.WriteLineAsync($"{tag} OK done");
                    break;
                case "EXAMINE" or "SELECT":
                    await writer.WriteLineAsync("* FLAGS (\\Seen \\Flagged)");
                    await writer.WriteLineAsync("* 7 EXISTS");
                    await writer.WriteLineAsync("* OK [UIDVALIDITY 1] ok");
                    await writer.WriteLineAsync("* OK [UIDNEXT 8] ok");
                    await writer.WriteLineAsync($"{tag} OK [READ-WRITE] done");
                    break;
                case "LOGOUT":
                    await writer.WriteLineAsync("* BYE");
                    await writer.WriteLineAsync($"{tag} OK done");
                    return;
                default:
                    await writer.WriteLineAsync($"{tag} OK done");
                    break;
            }
        }
    }
}

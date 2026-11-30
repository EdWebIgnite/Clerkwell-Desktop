using System.Globalization;
using System.Text;
using Clerkwell.Core.Demo;
using Clerkwell.Core.Mail;

namespace Clerkwell.Desktop;

/// <summary>
/// Puts the demo (<see cref="DemoData"/>) into an empty data folder. Only ever run against the demo's own folder,
/// when it has nothing in it yet, so real data can't be added to by mistake.
/// </summary>
public static class DemoLoader
{
    public const string MailAccountId = "demo-mailbox";

    /// <summary>Whether there's nothing in the store yet: no clients, quotes, invoices or mailboxes.</summary>
    public static bool IsEmpty(AppServices services) =>
        services.Store.ListClients().Count == 0 && services.Store.ListMailAccounts().Count == 0
        && services.Store.List(Core.Documents.DocumentKind.Invoice).Count == 0 && services.Store.List(Core.Documents.DocumentKind.Quote).Count == 0;

    /// <summary>Loads the demo when this is the demo's folder and it is still empty. Says whether it loaded.</summary>
    public static bool LoadIfEmpty(AppServices services, DateOnly today)
    {
        if (!services.IsDemo || !IsEmpty(services))
            return false;
        Load(services, DemoData.Build(today));
        return true;
    }

    public static void Load(AppServices services, DemoSet demo)
    {
        var store = services.Store;
        foreach (var client in demo.Clients)
            store.SaveClient(client);
        foreach (var person in demo.Contacts)
            store.SaveContact(person);
        foreach (var document in demo.Documents)
            store.Save(document);
        foreach (var entry in demo.Received)
            store.SaveEntry(entry);
        foreach (var spend in demo.Spends)
        {
            var entry = spend.Entry;
            if (spend.HasReceipt)
                entry = entry with { Receipt = services.Receipts.Keep(entry.Id, $"Receipt {entry.Party}.txt", Encoding.UTF8.GetBytes(ReceiptText(spend))) };
            store.SaveEntry(entry);
        }
        foreach (var calendarEvent in demo.Events)
            store.SaveEvent(calendarEvent);
        services.Settings.Diaries = DemoData.DiarySetup;
        services.Settings.Team = services.Team() with { People = DemoData.People };
        services.Settings.Companies = DemoData.Companies;
        services.Settings.Cards = DemoData.CardSetup;
        services.Settings.Trips = demo.Trips;
        services.Settings.Family = demo.Family;
        // Two things Claude prepared, waiting on Overview for Confirm or Decline.
        var now = DateTimeOffset.UtcNow;
        services.Store.SetSetting("assistant-proposals", new List<Clerkwell.Core.Assistants.AssistantProposal>
        {
            new()
            {
                Id = "demo-proposal-1", Kind = Clerkwell.Core.Assistants.ProposalKind.Task, From = "Claude", Created = now.AddMinutes(-20),
                Title = "Add the task: Book a charge for Alex's drive to York Friday @Alex", TaskLine = "Book a charge for Alex's drive to York Friday @Alex",
                Why = "The trip planner shows his electric drive has no charge planned",
            },
            new()
            {
                Id = "demo-proposal-2", Kind = Clerkwell.Core.Assistants.ProposalKind.Chase, From = "Claude", Created = now.AddMinutes(-15),
                Title = "Chase Sam Mercer: Receipts for this week", To = "sam@mercerstudio.example", Subject = "Receipts for this week",
                Body = "Hi Sam,\n\nCould you send me the receipts for the LNER ticket and the Travis Perkins order? Photos are fine.\n\nThanks,\nEddie",
                Why = "Two card spends are past their 24 hours",
            },
        });
        foreach (var project in demo.Projects)
            services.Projects.Add(project);
        foreach (var task in demo.Tasks)
            services.Projects.AddTask(task);
        foreach (var todo in demo.Todos)
            store.SaveTask(todo);
        LoadMail(services, demo.Mail);
    }

    private static string ReceiptText(DemoSpend spend) => string.Create(CultureInfo.InvariantCulture,
        $"Demo receipt\n{spend.Entry.Party}\n{spend.Entry.Date:yyyy-MM-dd}\nGBP {spend.Entry.Amount:0.00}\nPaid with: {spend.Card}\n");

    // One made-up mailbox for the assistant, with the demo mail in its inbox, sorted into the triage groups.
    private static void LoadMail(AppServices services, IReadOnlyList<DemoMail> mail)
    {
        var store = services.Store;
        var me = new MailPerson("Me", "assistant@mercerstudio.example");
        store.SaveMailAccount(new MailAccount
        {
            Id = MailAccountId,
            DisplayName = "Assistant to Sam and Alex Mercer",
            Address = me.Address,
            ImapHost = "imap.mercerstudio.example",
            SmtpHost = "smtp.mercerstudio.example",
            Created = DateTimeOffset.Now,
            Signature = "Assistant to Sam and Alex Mercer",
        });
        foreach (var (path, name, role) in new[]
                 {
                     ("INBOX", "Inbox", FolderRole.Inbox), ("Drafts", "Drafts", FolderRole.Drafts), ("Sent", "Sent", FolderRole.Sent),
                     ("Archive", "Archive", FolderRole.Archive), ("Trash", "Trash", FolderRole.Trash),
                 })
        {
            store.SaveMailFolder(new MailFolder
            {
                AccountId = MailAccountId, Path = path, Name = name, Role = role,
                Unread = role == FolderRole.Inbox ? mail.Count(m => !m.Seen) : 0,
                Total = role == FolderRole.Inbox ? mail.Count : 0,
            });
        }
        services.Settings.MailCategories = [.. DemoData.MailGroups.Select(g => new MailCategory(g.Keyword, g.Name, g.Colour))];

        uint uid = 1;
        var summaries = new List<MailSummary>();
        foreach (var item in mail.OrderBy(m => m.Received))
        {
            var from = new MailPerson(item.FromName, item.FromAddress);
            var messageId = item.Id + "@demo.example";
            summaries.Add(new MailSummary
            {
                AccountId = MailAccountId, Folder = "INBOX", Uid = uid, MessageId = messageId, Date = item.Received,
                From = from, To = [me], Subject = item.Subject, Preview = Preview(item.Body), Seen = item.Seen,
                Flagged = item.Flagged, Keywords = [item.Group],
            });
            store.SaveMailBody(MailAccountId, "INBOX", uid, Message(from, me, item, messageId));
            uid++;
        }
        store.SaveMailSummaries(summaries);
    }

    private static string Preview(string body)
    {
        var flat = string.Join(' ', body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return flat.Length <= 140 ? flat : flat[..140];
    }

    private static byte[] Message(MailPerson from, MailPerson to, DemoMail item, string messageId)
    {
        var message = new MimeKit.MimeMessage();
        message.From.Add(new MimeKit.MailboxAddress(from.Name, from.Address));
        message.To.Add(new MimeKit.MailboxAddress(to.Name, to.Address));
        message.Subject = item.Subject;
        message.Date = item.Received;
        message.MessageId = messageId;
        message.Body = new MimeKit.TextPart("plain") { Text = item.Body };
        using var stream = new MemoryStream();
        message.WriteTo(stream);
        return stream.ToArray();
    }
}

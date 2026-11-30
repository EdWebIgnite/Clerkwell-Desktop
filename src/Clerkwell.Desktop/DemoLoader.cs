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
        foreach (var bill in demo.Bills)
            store.SaveSupplierBill(bill with { Receipt = services.Receipts.Keep(bill.Id, $"{bill.Supplier} {bill.Number}.txt", Encoding.UTF8.GetBytes(BillText(bill))) });
        foreach (var calendarEvent in demo.Events)
            store.SaveEvent(calendarEvent);
        services.Settings.Diaries = DemoData.DiarySetup;
        services.Settings.Team = services.Team() with { People = DemoData.People };
        services.Settings.Companies = DemoData.Companies;
        services.Settings.Cards = DemoData.CardSetup;
        services.Settings.Shops = DemoData.ShopSetup;
        services.Settings.Bank = DemoData.BankSetup;
        services.Settings.Trips = demo.Trips;
        services.Settings.Family = demo.Family;
        services.Settings.KitLists = demo.KitLists;
        services.Settings.TravelProfiles = demo.Profiles;
        // Numbers go to the password store; the demo's is in memory only (AppServices.ForDemo).
        if (services.IsDemo)
            foreach (var (name, number) in DemoData.ProfileNumbers)
                services.Secrets.Write(name, number);
        var renewals = demo.Renewals.ToList();
        foreach (var profile in demo.Profiles)
            renewals = [.. Clerkwell.Core.Travel.TravelProfiles.WithPassport(renewals, profile, DateTimeOffset.UtcNow)];
        foreach (var renewal in renewals)
            store.SaveRenewal(renewal);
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
        LoadMail(services, demo.Mail, demo.Sent);
        // Times offered to Megan for the lighting plan call yesterday, which she has answered: Find a time shows Book this.
        var options = Clerkwell.Core.Calendar.FindTime.Find(new Clerkwell.Core.Calendar.FindTimeAsk
        {
            Diaries = ["sam"], Minutes = 30, From = DateOnly.FromDateTime(DateTime.Today).AddDays(1), To = DateOnly.FromDateTime(DateTime.Today).AddDays(10), Count = 3,
            DayStarts = MeetingRequests.DayStarts, DayEnds = MeetingRequests.DayEnds,
        }, demo.Events);
        services.Settings.FindTimeOffers =
        [
            new Clerkwell.Core.Calendar.FindTimeOffer
            {
                Id = "demo-offer-lighting", Title = "Lighting plan call", Subject = "Lighting plan call", ToName = "Megan Doyle", ToAddress = "megan@harbourlane.example",
                Diaries = ["sam"], Attendees = ["megan@harbourlane.example"], Options = options, Made = now.AddDays(-1),
            },
        ];
        // The morning sweep as if it ran at 08:00 today, so My day opens on Your morning.
        var today = DateOnly.FromDateTime(DateTime.Today);
        var eight = today.ToDateTime(new TimeOnly(8, 0));
        services.MorningSweep.SeedDemo(new DateTimeOffset(eight, TimeZoneInfo.Local.GetUtcOffset(eight)));
        // The Friday reconcile as if it ran at 15:00 on the last Friday (today on a Friday), so My day shows its card.
        var three = today.AddDays(-DemoData.ReconcileDaysAgo(today)).ToDateTime(new TimeOnly(15, 0));
        services.FridayReconcile.SeedDemo(new DateTimeOffset(three, TimeZoneInfo.Local.GetUtcOffset(three)));
        // The studio card's statement as if brought in, then the month-end as if it ran at 09:00 today, so My day shows its card.
        var month = DemoData.MonthEndMonth(today);
        var studioSpends = demo.Spends.Where(s => s.Entry.CardId == "studio-cot" && s.Entry.Date >= month && s.Entry.Date < month.AddMonths(1)).Select(s => s.Entry).ToList();
        if (DemoData.CardSetup.Cards.FirstOrDefault(c => c.Id == "studio-cot") is { } studioCard && studioSpends.Count > 0)
            CardStatementKeeping.Keep(services, studioCard, "Statement " + Clerkwell.Core.Alerts.MonthEnd.ShowLast(month) + ".csv", StatementText(studioSpends),
                [.. studioSpends.Select(s => new Clerkwell.Core.Finance.BankLine(s.Date, -s.Amount, s.AsOnStatement ?? "", s.Id))]);
        var nine = today.ToDateTime(new TimeOnly(9, 0));
        services.MonthEnd.SeedDemo(new DateTimeOffset(nine, TimeZoneInfo.Local.GetUtcOffset(nine)), month);
    }

    private static string BillText(Clerkwell.Core.Finance.SupplierBill bill) => string.Create(CultureInfo.InvariantCulture,
        $"Demo bill\n{bill.Supplier}\n{bill.Number}\n{bill.Date:yyyy-MM-dd}\nGBP {bill.Total:0.00}\n{bill.Description}\n");

    // A made-up card statement: the bank's words in upper case, as statements write them (the text kept at import
    // when a bank rule renamed the spend).
    private static string StatementText(IEnumerable<Clerkwell.Core.Finance.MoneyEntry> spends) =>
        "Date,Description,Amount\n" + string.Concat(spends.Select(s => string.Create(CultureInfo.InvariantCulture,
            $"{s.Date:yyyy-MM-dd},\"{(s.AsOnStatement ?? "").ToUpperInvariant()}\",-{s.Amount:0.00}\n")));

    private static string ReceiptText(DemoSpend spend) => string.Create(CultureInfo.InvariantCulture,
        $"Demo receipt\n{spend.Entry.Party}\n{spend.Entry.Date:yyyy-MM-dd}\nGBP {spend.Entry.Amount:0.00}\nPaid with: {spend.Card}\n");

    // One made-up mailbox for the assistant, with the demo mail in its inbox, sorted into the triage groups.
    private static void LoadMail(AppServices services, IReadOnlyList<DemoMail> mail, IReadOnlyList<DemoSentMail> sent)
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
                Total = role == FolderRole.Inbox ? mail.Count : role == FolderRole.Sent ? sent.Count : 0,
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
                Flagged = item.Flagged, Keywords = [item.Group], HasAttachments = item.AttachmentName is not null,
            });
            store.SaveMailBody(MailAccountId, "INBOX", uid, Message(from, me, item, messageId));
            uid++;
        }
        uint sentUid = 1;
        foreach (var item in sent.OrderBy(m => m.Sent))
        {
            var to = new MailPerson(item.ToName, item.ToAddress);
            var messageId = item.Id + "@demo.example";
            summaries.Add(new MailSummary
            {
                AccountId = MailAccountId, Folder = "Sent", Uid = sentUid, MessageId = messageId, Date = item.Sent,
                From = me, To = [to], Subject = item.Subject, Preview = Preview(item.Body), Seen = true,
            });
            store.SaveMailBody(MailAccountId, "Sent", sentUid, Message(me, to, new DemoMail(item.Id, me.Name ?? "", me.Address, item.Subject, item.Body, item.Sent, ""), messageId));
            sentUid++;
        }
        store.SaveMailSummaries(summaries);
    }

    // A one-page PDF with a line of words on it, so the demo's receipts open in the PDF viewer.
    private static byte[] DemoPdf(string words)
    {
        var safe = new string([.. words.Where(c => c is >= ' ' and <= '~' && c is not '(' and not ')' and not '\\')]);
        var content = $"BT /F1 12 Tf 60 760 Td ({safe}) Tj ET";
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {content.Length} >>\nstream\n{content}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var xref = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            pdf.Append(CultureInfo.InvariantCulture, $"{offset:0000000000} 00000 n \n");
        pdf.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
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
        var text = new MimeKit.TextPart("plain") { Text = item.Body };
        if (item.AttachmentName is { } name)
        {
            var multipart = new MimeKit.Multipart("mixed") { text };
            multipart.Add(new MimeKit.MimePart("application", "pdf")
            {
                Content = new MimeKit.MimeContent(new MemoryStream(DemoPdf(item.AttachmentText ?? name))),
                ContentDisposition = new MimeKit.ContentDisposition(MimeKit.ContentDisposition.Attachment),
                ContentTransferEncoding = MimeKit.ContentEncoding.Base64,
                FileName = name,
            });
            message.Body = multipart;
        }
        else
            message.Body = text;
        using var stream = new MemoryStream();
        message.WriteTo(stream);
        return stream.ToArray();
    }
}

namespace Clerkwell.Core.Mail;

/// <summary>
/// How Clerkwell's mail habits map onto Gmail, which has labels rather than folders and keywords. Gmail keeps no
/// IMAP keywords, so a group (a category such as "Wants time") is a Gmail label of the same name, set and read
/// with Gmail's X-GM-LABELS. Archive takes the Inbox label off (the mail stays in All Mail); Delete puts the mail
/// in Gmail's Bin. A message carrying several labels shows in each label's folder, so mail read across folders is
/// counted once, by Gmail's own message id.
/// </summary>
public static class GmailLabels
{
    public const string ImapHost = "imap.gmail.com";
    public const string SmtpHost = "smtp.gmail.com";

    /// <summary>Whether a mailbox is on Gmail's servers (Google Workspace or a gmail.com address).</summary>
    public static bool IsGmail(MailAccount account) =>
        account.IsGoogle || account.ImapHost.Trim().Equals(ImapHost, StringComparison.OrdinalIgnoreCase);

    /// <summary>The Gmail label a group is kept under: its name as the person sees it, "Wants time".</summary>
    public static string LabelFor(MailCategory category) => category.Name.Trim();

    /// <summary>The label for a group's keyword, or the keyword itself when the group is no longer on the list.</summary>
    public static string LabelFor(string keyword, IReadOnlyList<MailCategory> categories) =>
        categories.FirstOrDefault(c => c.Keyword.Equals(keyword, StringComparison.OrdinalIgnoreCase)) is { } category ? LabelFor(category) : keyword;

    /// <summary>
    /// The groups a message is in, from its Gmail labels, as the keywords Clerkwell keeps on the mail. A label
    /// matches a group by name, or by the keyword its name makes (so a group renamed here still finds the label
    /// made under its first name). Gmail's own labels (\Inbox, \Important, \Starred…) and labels that aren't
    /// groups are left out.
    /// </summary>
    public static IReadOnlyList<string> KeywordsFrom(IEnumerable<string> labels, IReadOnlyList<MailCategory> categories)
    {
        var found = new List<string>();
        foreach (var label in labels.Select(l => l.Trim()).Where(l => l.Length > 0 && !IsSystem(l)))
        {
            var match = categories.FirstOrDefault(c => LabelFor(c).Equals(label, StringComparison.OrdinalIgnoreCase))
                ?? categories.FirstOrDefault(c => c.Keyword.Equals(MailCategories.KeywordFor(label, []), StringComparison.OrdinalIgnoreCase));
            if (match is not null && !found.Contains(match.Keyword, StringComparer.OrdinalIgnoreCase))
                found.Add(match.Keyword);
        }
        return found;
    }

    /// <summary>Gmail's own labels start with a backslash: \Inbox, \Sent, \Important, \Starred, \Draft.</summary>
    public static bool IsSystem(string label) => label.StartsWith('\\');

    /// <summary>
    /// Whether a Gmail folder stays out of the folder list: a label that is one of the groups already shows as
    /// the group, and Gmail's Important and Starred are views of mail kept elsewhere.
    /// </summary>
    public static bool Hidden(string path, IReadOnlyList<MailCategory> categories) =>
        path is "[Gmail]/Important" or "[Gmail]/Starred" or "[Google Mail]/Important" or "[Google Mail]/Starred"
        || categories.Any(c => LabelFor(c).Equals(path, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The folder Archive moves mail into on Gmail: All Mail. Moving a message from Inbox there takes the Inbox
    /// label off and keeps every other label, as Gmail's own Archive button does.
    /// </summary>
    public static bool IsAllMail(string path) =>
        path.Equals("[Gmail]/All Mail", StringComparison.OrdinalIgnoreCase) || path.Equals("[Google Mail]/All Mail", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Mail read across folders, each Gmail message once: the first time a message's Gmail id is seen it is kept,
    /// later copies (the same message in another label's folder, or in All Mail) are dropped. Mail off Gmail, with
    /// no Gmail id, is always kept. Keeps the order it is given.
    /// </summary>
    public static IReadOnlyList<MailSummary> Once(IEnumerable<MailSummary> mail)
    {
        var seen = new HashSet<(string, ulong)>();
        return [.. mail.Where(m => FirstTime(seen, m))];
    }

    /// <summary>The test <see cref="Once"/> uses, one message at a time, for readers that stop at a limit.</summary>
    public static bool FirstTime(HashSet<(string, ulong)> seen, MailSummary mail) =>
        mail.GmailMessageId is not { } id || seen.Add((mail.AccountId, id));
}

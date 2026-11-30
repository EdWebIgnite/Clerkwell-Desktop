namespace Clerkwell.Core.Google;

/// <summary>
/// The parts of Google Workspace Clerkwell can use, each switched on in Settings, Google. One sign-in serves them
/// all; switching a part on asks Google only for what that part needs (incremental consent), on top of what was
/// granted before.
/// </summary>
public enum GooglePart
{
    /// <summary>The diaries, read from Google Calendar and changed only when the person clicks a change.</summary>
    Calendar,

    /// <summary>The PA's own Gmail over IMAP and SMTP, signed in with Google rather than a password.</summary>
    Mail,

    /// <summary>The verified "Send mail as" addresses on the PA's Gmail, read so compose can offer them.</summary>
    SendAs,

    /// <summary>Contacts kept in step with the PA's Google Contacts.</summary>
    Contacts,

    /// <summary>Drive file names and owners for links in mail, and Drive files to link from compose.</summary>
    Drive,

    /// <summary>Changing who can open a Drive file, only when the person chooses to share one with the company.</summary>
    DriveSharing,
}

/// <summary>What each part asks Google for, what has been granted, and how it is worded in Settings.</summary>
public static class GoogleScopes
{
    /// <summary>Asked for every time, so Settings can say which account is signed in.</summary>
    public static readonly IReadOnlyList<string> Identity = ["openid", "email"];

    public const string CalendarEvents = "https://www.googleapis.com/auth/calendar.events";
    public const string CalendarRead = "https://www.googleapis.com/auth/calendar.readonly";
    public const string Mail = "https://mail.google.com/";
    public const string MailSettings = "https://www.googleapis.com/auth/gmail.settings.basic";
    public const string Contacts = "https://www.googleapis.com/auth/contacts";
    public const string OtherContacts = "https://www.googleapis.com/auth/contacts.other.readonly";
    public const string DriveRead = "https://www.googleapis.com/auth/drive.readonly";
    public const string Drive = "https://www.googleapis.com/auth/drive";

    /// <summary>The parts in the order Settings lists them.</summary>
    public static readonly IReadOnlyList<GooglePart> All = Enum.GetValues<GooglePart>();

    /// <summary>The scopes one part needs.</summary>
    public static IReadOnlyList<string> For(GooglePart part) => part switch
    {
        GooglePart.Calendar => [CalendarEvents, CalendarRead],
        GooglePart.Mail => [Mail],
        GooglePart.SendAs => [MailSettings],
        GooglePart.Contacts => [Contacts, OtherContacts],
        GooglePart.Drive => [DriveRead],
        GooglePart.DriveSharing => [Drive],
        _ => [],
    };

    /// <summary>Everything to ask for when signing in with these parts on: who is signed in, then each part's scopes, once each.</summary>
    public static IReadOnlyList<string> ToAsk(IEnumerable<GooglePart> parts) =>
        [.. Identity.Concat(parts.Distinct().OrderBy(p => p).SelectMany(For)).Distinct(StringComparer.Ordinal)];

    /// <summary>The scopes Google says it granted, from the space-separated <c>scope</c> in its token reply.</summary>
    public static IReadOnlySet<string> Granted(string? scopeField) =>
        (scopeField ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Whether a part can be used with what was granted. Google's full Drive scope covers reading too, so a
    /// person who granted sharing doesn't need to grant reading as well.
    /// </summary>
    public static bool Has(GooglePart part, IReadOnlySet<string> granted) => part switch
    {
        GooglePart.Drive => granted.Contains(DriveRead) || granted.Contains(Drive),
        // Other contacts (people mailed but not saved) are a help, not a need.
        GooglePart.Contacts => granted.Contains(Contacts),
        _ => For(part).All(granted.Contains),
    };

    /// <summary>The parts switched on that Google hasn't granted yet: signing in again asks for these.</summary>
    public static IReadOnlyList<GooglePart> Missing(IEnumerable<GooglePart> on, IReadOnlySet<string> granted) =>
        [.. on.Distinct().Where(p => !Has(p, granted)).OrderBy(p => p)];

    /// <summary>The name of a part in Settings.</summary>
    public static string Label(GooglePart part) => part switch
    {
        GooglePart.Calendar => "Calendar",
        GooglePart.Mail => "Gmail",
        GooglePart.SendAs => "Send mail as",
        GooglePart.Contacts => "Contacts",
        GooglePart.Drive => "Drive",
        GooglePart.DriveSharing => "Drive sharing",
        _ => part.ToString(),
    };

    /// <summary>What a part does, in a line, under its switch.</summary>
    public static string What(GooglePart part) => part switch
    {
        GooglePart.Calendar => "Reads the diaries every 15 minutes. A meeting is only moved when you click a change.",
        GooglePart.Mail => "Your Gmail in Mail, signed in with Google instead of a password. Groups are Gmail labels.",
        GooglePart.SendAs => "Reads the addresses you can send as (Gmail, Settings, Accounts, Send mail as), so compose offers them.",
        GooglePart.Contacts => "Keeps Contacts and your Google Contacts in step every 15 minutes.",
        GooglePart.Drive => "Shows the name and owner of Drive files linked in mail, and lets you link a Drive file in a mail.",
        GooglePart.DriveSharing => "Lets you share a file with everyone at the company who has the link, only when you choose to.",
        _ => "",
    };

    /// <summary>A scope as a person would read it in Settings' list of what was granted.</summary>
    public static string Describe(string scope) => scope switch
    {
        CalendarEvents => "Change calendar events",
        CalendarRead => "See calendars",
        Mail => "Read, send and file Gmail",
        MailSettings => "See Gmail's send-as addresses",
        Contacts => "See and change contacts",
        OtherContacts => "See people you've mailed",
        DriveRead => "See Drive files",
        Drive => "See and share Drive files",
        "openid" or "email" or "https://www.googleapis.com/auth/userinfo.email" => "Your email address",
        _ => scope,
    };
}

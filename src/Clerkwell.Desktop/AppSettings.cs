using Clerkwell.Core.Backups;
using Clerkwell.Core.Documents;
using Clerkwell.Core.Finance;
using Clerkwell.Core.Layout;
using Clerkwell.Core.Mail;
using Clerkwell.Core.Projects;
using Clerkwell.Core.Tasks;
using Clerkwell.Core.Web;
using Clerkwell.Core.Writing;
using Clerkwell.Data;

namespace Clerkwell.Desktop;

/// <summary>Saved Xero connection details. None of this is secret; the refresh token lives in Credential Manager.</summary>
public sealed record XeroSettings
{
    public string? ClientId { get; init; }
    public string? TenantId { get; init; }
    public string? TenantName { get; init; }

    /// <summary>The Xero sales account documents are coded to, e.g. 200 Sales.</summary>
    public string? AccountCode { get; init; }
    public string? AccountName { get; init; }

    /// <summary>The branding theme quotes and invoices use (its look and payment services, e.g. Payfast); null for Xero's default.</summary>
    public string? BrandingThemeId { get; init; }
    public string? BrandingThemeName { get; init; }

    /// <summary>The expense account bills were last coded to, picked again next time.</summary>
    public string? BillAccountCode { get; init; }

    /// <summary>The bank account payments were last recorded into, picked again next time.</summary>
    public string? PaymentAccountId { get; init; }
}

/// <summary>Clerkwell's own Google app, for reading the diaries. The id isn't secret; the secret is in Credential Manager.</summary>
public sealed record GoogleSettings
{
    public string? ClientId { get; init; }

    /// <summary>The Google account signed in, to show in Settings.</summary>
    public string? Account { get; init; }
}

/// <summary>
/// Everything the person has set up, each read from and written to the settings table as it's used. A new
/// setting is one property here: a record in Core (or here, when it's only about the app) with defaults, read
/// under a name, written under the same name.
/// </summary>
public sealed class AppSettings(LocalStore store)
{
    /// <summary>The diaries looked after, the two time zones and the working window (<see cref="Clerkwell.Core.Calendar.DiarySettings"/>).</summary>
    public Clerkwell.Core.Calendar.DiarySettings Diaries
    {
        get => store.GetSetting<Clerkwell.Core.Calendar.DiarySettings>("diaries") ?? new Clerkwell.Core.Calendar.DiarySettings();
        set => store.SetSetting("diaries", value);
    }

    /// <summary>The companies the assistant works for (<see cref="Clerkwell.Core.People.CompanySettings"/>).</summary>
    public Clerkwell.Core.People.CompanySettings Companies
    {
        get => store.GetSetting<Clerkwell.Core.People.CompanySettings>("companies") ?? new Clerkwell.Core.People.CompanySettings();
        set => store.SetSetting("companies", value);
    }

    /// <summary>Clerkwell's Google app for the diaries (<see cref="GoogleSettings"/>). On this PC.</summary>
    public GoogleSettings Google
    {
        get => store.GetSetting<GoogleSettings>("google") ?? new GoogleSettings();
        set => store.SetSetting("google", value);
    }

    /// <summary>Where ClickUp tasks go both ways (<see cref="Clerkwell.Core.Projects.ClickUpSettings"/>). The token is in Credential Manager.</summary>
    public Clerkwell.Core.Projects.ClickUpSettings ClickUp
    {
        get => store.GetSetting<Clerkwell.Core.Projects.ClickUpSettings>("clickup") ?? new Clerkwell.Core.Projects.ClickUpSettings();
        set => store.SetSetting("clickup", value);
    }

    /// <summary>The family's dates: terms, clubs, appointments, birthdays (<see cref="Clerkwell.Core.Family.FamilyDate"/>). Shared with the other PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Family.FamilyDate> Family
    {
        get => store.GetSetting<List<Clerkwell.Core.Family.FamilyDate>>("family") ?? [];
        set => store.SetSetting("family", value.ToList());
    }

    /// <summary>The trips planned (<see cref="Clerkwell.Core.Travel.Trip"/>). Shared with the other PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Travel.Trip> Trips
    {
        get => store.GetSetting<List<Clerkwell.Core.Travel.Trip>>("trips") ?? [];
        set => store.SetSetting("trips", value.ToList());
    }

    /// <summary>How each person travels (<see cref="Clerkwell.Core.Travel.TravelProfile"/>); their passport and card numbers are in the password store, not here. Shared with the other PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Travel.TravelProfile> TravelProfiles
    {
        get => store.GetSetting<List<Clerkwell.Core.Travel.TravelProfile>>("travel-profiles") ?? [];
        set => store.SetSetting("travel-profiles", value.ToList());
    }

    /// <summary>Kit and packing lists for clubs, weekdays and trips (<see cref="Clerkwell.Core.Family.KitList"/>). Shared with the other PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Family.KitList> KitLists
    {
        get => store.GetSetting<List<Clerkwell.Core.Family.KitList>>("kit-lists") ?? [];
        set => store.SetSetting("kit-lists", value.ToList());
    }

    /// <summary>The cards and their budgets (<see cref="Clerkwell.Core.Finance.CardSettings"/>). Shared with the other PC.</summary>
    public Clerkwell.Core.Finance.CardSettings Cards
    {
        get => store.GetSetting<Clerkwell.Core.Finance.CardSettings>("cards") ?? new Clerkwell.Core.Finance.CardSettings();
        set => store.SetSetting("cards", value);
    }

    /// <summary>The shops named with their spellings (<see cref="Clerkwell.Core.Finance.Shops"/>). Shared with the other PC.</summary>
    public Clerkwell.Core.Finance.ShopSettings Shops
    {
        get => store.GetSetting<Clerkwell.Core.Finance.ShopSettings>(Clerkwell.Core.Finance.Shops.SettingName) ?? new Clerkwell.Core.Finance.ShopSettings();
        set => store.SetSetting(Clerkwell.Core.Finance.Shops.SettingName, value);
    }

    /// <summary>What inbox triage has learned from the person's corrections (<see cref="Clerkwell.Core.Mail.TriageLearning"/>). Shared with the other PC.</summary>
    public Clerkwell.Core.Mail.TriageLearning TriageLearned
    {
        get => store.GetSetting<Clerkwell.Core.Mail.TriageLearning>("triage-learned") ?? new Clerkwell.Core.Mail.TriageLearning();
        set => store.SetSetting("triage-learned", value);
    }

    /// <summary>When the sweep runs and whether it keeps quiet outside the working day (<see cref="Clerkwell.Core.Alerts.SweepSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Alerts.SweepSettings Sweep
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.SweepSettings>("sweep-settings") ?? new Clerkwell.Core.Alerts.SweepSettings();
        set => store.SetSetting("sweep-settings", value);
    }

    /// <summary>The morning sweep's time, days and steps (<see cref="Clerkwell.Core.Alerts.MorningSweepSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Alerts.MorningSweepSettings MorningSweep
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.MorningSweepSettings>("morning-sweep-settings") ?? new Clerkwell.Core.Alerts.MorningSweepSettings();
        set => store.SetSetting("morning-sweep-settings", value);
    }

    /// <summary>Times offered by mail from Find a time, newest first, so the answer can be booked (<see cref="Clerkwell.Core.Calendar.FindTimeOffer"/>). On this PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Calendar.FindTimeOffer> FindTimeOffers
    {
        get => store.GetSetting<List<Clerkwell.Core.Calendar.FindTimeOffer>>("find-time-offers") ?? [];
        set => store.SetSetting("find-time-offers", value.Take(Clerkwell.Core.Calendar.FindTimeOffer.Kept).ToList());
    }

    /// <summary>What today's morning sweep did and found (<see cref="MorningSweeper"/>), for My day, Overview and the connector. On this PC.</summary>
    public Clerkwell.Core.Alerts.MorningResult Morning
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.MorningResult>("morning-sweep") ?? new Clerkwell.Core.Alerts.MorningResult();
        set => store.SetSetting("morning-sweep", value);
    }

    /// <summary>The day the morning sweep last ran, kept as yyyy-MM-dd so it never runs twice a day. On this PC.</summary>
    public DateOnly? MorningLastRun
    {
        get => Clerkwell.Core.Alerts.MorningSweepSchedule.ReadLast(store.GetSetting<string>("morning-sweep-last"));
        set => store.SetSetting("morning-sweep-last", value is { } day ? Clerkwell.Core.Alerts.MorningSweepSchedule.ShowLast(day) : "");
    }

    /// <summary>The Friday reconcile's day, time and steps (<see cref="Clerkwell.Core.Alerts.FridayReconcileSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Alerts.FridayReconcileSettings FridayReconcile
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.FridayReconcileSettings>("friday-reconcile-settings") ?? new Clerkwell.Core.Alerts.FridayReconcileSettings();
        set => store.SetSetting("friday-reconcile-settings", value);
    }

    /// <summary>What the latest Friday reconcile did and found (<see cref="FridayReconciler"/>), for My day, Overview and the connector. On this PC.</summary>
    public Clerkwell.Core.Alerts.FridayResult Friday
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.FridayResult>("friday-reconcile") ?? new Clerkwell.Core.Alerts.FridayResult();
        set => store.SetSetting("friday-reconcile", value);
    }

    /// <summary>The day the Friday reconcile last ran, kept as yyyy-MM-dd so it never runs twice for one week. On this PC.</summary>
    public DateOnly? FridayLastRun
    {
        get => Clerkwell.Core.Alerts.FridayReconcile.ReadLast(store.GetSetting<string>("friday-reconcile-last"));
        set => store.SetSetting("friday-reconcile-last", value is { } day ? Clerkwell.Core.Alerts.FridayReconcile.ShowLast(day) : "");
    }

    /// <summary>The month-end's day, time and steps (<see cref="Clerkwell.Core.Alerts.MonthEndSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Alerts.MonthEndSettings MonthEnd
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.MonthEndSettings>("month-end-settings") ?? new Clerkwell.Core.Alerts.MonthEndSettings();
        set => store.SetSetting("month-end-settings", value);
    }

    /// <summary>What the latest month-end did and found (<see cref="MonthEndRunner"/>), for My day, Overview and the connector. On this PC.</summary>
    public Clerkwell.Core.Alerts.MonthEndResult MonthEndResult
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.MonthEndResult>("month-end") ?? new Clerkwell.Core.Alerts.MonthEndResult();
        set => store.SetSetting("month-end", value);
    }

    /// <summary>The last month the month-end did, kept as yyyy-MM so it never runs twice for one month. On this PC.</summary>
    public DateOnly? MonthEndLast
    {
        get => Clerkwell.Core.Alerts.MonthEnd.ReadLast(store.GetSetting<string>("month-end-last"));
        set => store.SetSetting("month-end-last", value is { } month ? Clerkwell.Core.Alerts.MonthEnd.ShowLast(month) : "");
    }

    /// <summary>Card statements brought in on the Cards tab, kept as copies for the month-end packs (<see cref="Clerkwell.Core.Finance.CardStatementFile"/>). On this PC.</summary>
    public IReadOnlyList<Clerkwell.Core.Finance.CardStatementFile> CardStatements
    {
        get => store.GetSetting<List<Clerkwell.Core.Finance.CardStatementFile>>("card-statements") ?? [];
        set => store.SetSetting("card-statements", value.ToList());
    }

    /// <summary>Sent mail waited on: nudges asked for and mail no longer waited for (<see cref="Clerkwell.Core.Mail.WaitingSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Mail.WaitingSettings Waiting
    {
        get => store.GetSetting<Clerkwell.Core.Mail.WaitingSettings>("reply-waiting") ?? new Clerkwell.Core.Mail.WaitingSettings();
        set => store.SetSetting("reply-waiting", value);
    }

    /// <summary>Receipt matches turned down with Not this (<see cref="Clerkwell.Core.Finance.ReceiptMatchSettings"/>). On this PC.</summary>
    public Clerkwell.Core.Finance.ReceiptMatchSettings ReceiptMatches
    {
        get => store.GetSetting<Clerkwell.Core.Finance.ReceiptMatchSettings>("receipt-matches") ?? new Clerkwell.Core.Finance.ReceiptMatchSettings();
        set => store.SetSetting("receipt-matches", value);
    }

    /// <summary>What the last sweep found and which of it has been told (<see cref="SweepWatch"/>).</summary>
    public Clerkwell.Core.Alerts.SweepResult SweepFound
    {
        get => store.GetSetting<Clerkwell.Core.Alerts.SweepResult>("sweep") ?? new Clerkwell.Core.Alerts.SweepResult();
        set => store.SetSetting("sweep", value);
    }

    /// <summary>
    /// The company picked on Quotes, Invoices, Money and Bills: those pages show only its documents, and a new quote
    /// or invoice starts as its. Null shows every company. Kept on this PC.
    /// </summary>
    public string? BillingCompany
    {
        get => store.GetSetting<string>("billing-company") is { Length: > 0 } id ? id : null;
        set => store.SetSetting("billing-company", value ?? "");
    }

    /// <summary>
    /// The light look moved once from the plain one to Clerkwell's own (Nov 2026), so a PC that had the plain
    /// one saved by default gets the new look; picking Plain in Settings after that keeps it.
    /// </summary>
    public void MoveToClerkwellLook()
    {
        if (store.GetSetting<bool?>("light-look-moved") == true)
            return;
        if (Appearance.LightPalette == LightPalette.Standard)
            Appearance = Appearance with { LightPalette = LightPalette.Clerkwell };
        store.SetSetting("light-look-moved", true);
    }

    /// <summary>
    /// The dark look moved once from Graphite to Clerkwell's own dark look, the brand colours on graphite (Nov 2026),
    /// so a PC that had Graphite saved by default gets the new look; picking Graphite in Settings after that keeps it.
    /// </summary>
    public void MoveToClerkwellDark()
    {
        if (store.GetSetting<bool?>("dark-look-moved") == true)
            return;
        if (Appearance.DarkPalette == DarkPalette.Graphite)
            Appearance = Appearance with { DarkPalette = DarkPalette.Clerkwell };
        store.SetSetting("dark-look-moved", true);
    }

    /// <summary>The first-run card was answered or skipped, so it doesn't come back.</summary>
    public bool FirstRunDone
    {
        get => store.GetSetting<bool?>("first-run-done") ?? false;
        set => store.SetSetting("first-run-done", value);
    }

    public DocumentSettings Documents
    {
        get => store.GetSetting<DocumentSettings>("documents") ?? new DocumentSettings();
        set => store.SetSetting("documents", value);
    }

    public TaskSettings Tasks
    {
        get => store.GetSetting<TaskSettings>("tasks") ?? new TaskSettings();
        set => store.SetSetting("tasks", value);
    }

    /// <summary>Whether the sidebar is tucked away and which of its groups are folded.</summary>
    public SidebarLayout? Sidebar
    {
        get => store.GetSetting<SidebarLayout>("sidebar");
        set => store.SetSetting("sidebar", value);
    }

    /// <summary>The file explorer: where client folders live, and how folders are shown.</summary>
    public Clerkwell.Core.Files.FileSettings Files
    {
        get => store.GetSetting<Clerkwell.Core.Files.FileSettings>("files") ?? new Clerkwell.Core.Files.FileSettings();
        set => store.SetSetting("files", value);
    }

    /// <summary>The screenshot shortcut and where screenshots are saved.</summary>
    public Clerkwell.Core.Notes.NoteSettings Notes
    {
        get => store.GetSetting<Clerkwell.Core.Notes.NoteSettings>("notes") ?? new Clerkwell.Core.Notes.NoteSettings();
        set => store.SetSetting("notes", value);
    }

    /// <summary>The palette being built in the Colours tool.</summary>
    public Clerkwell.Core.Tools.PaletteSettings Palette
    {
        get => store.GetSetting<Clerkwell.Core.Tools.PaletteSettings>("palette") ?? new Clerkwell.Core.Tools.PaletteSettings();
        set => store.SetSetting("palette", value);
    }

    /// <summary>Saved blocks of text to paste anywhere.</summary>
    public Clerkwell.Core.Tools.SnippetSettings Snippets
    {
        get => store.GetSetting<Clerkwell.Core.Tools.SnippetSettings>("snippets") ?? new Clerkwell.Core.Tools.SnippetSettings();
        set => store.SetSetting("snippets", value);
    }

    public Clerkwell.Core.Tools.ScreenshotSettings Screenshots
    {
        get => store.GetSetting<Clerkwell.Core.Tools.ScreenshotSettings>("screenshots") ?? new Clerkwell.Core.Tools.ScreenshotSettings();
        set => store.SetSetting("screenshots", value);
    }

    /// <summary>The signature drawn once for signing PDFs, as a PNG with a see-through background. Kept encrypted with the rest.</summary>
    public byte[]? Signature
    {
        get => store.GetSetting<SignatureSetting>("signature")?.Png;
        set => store.SetSetting("signature", new SignatureSetting(value));
    }

    /// <summary>Files opened lately from Files, newest first, for Recents in its side list.</summary>
    /// <summary>Colours picked lately, newest first, as codes like #E8590C.</summary>
    public IReadOnlyList<string> RecentColours
    {
        get => store.GetSetting<List<string>>("recent-colours") ?? [];
        set => store.SetSetting("recent-colours", value.ToList());
    }

    /// <summary>Mark-up's pen colours picked lately, newest first (hex); the three starting pens until one is picked.</summary>
    public IReadOnlyList<string> MarkupColours
    {
        get => store.GetSetting<List<string>>("markup-colours") ?? [.. Clerkwell.Core.Tools.MarkColour.Starting];
        set => store.SetSetting("markup-colours", value.ToList());
    }

    /// <summary>Mark-up's colour wheel shows the soft (pastel) versions of its colours.</summary>
    public bool MarkupPastel
    {
        get => store.GetSetting<bool?>("markup-pastel") ?? false;
        set => store.SetSetting("markup-pastel", value);
    }

    public IReadOnlyList<string> FileRecents
    {
        get => store.GetSetting<List<string>>("file-recents") ?? [];
        set => store.SetSetting("file-recents", value.ToList());
    }

    /// <summary>The tags for files and folders in Files, with their colours. Which files carry them is in the file_tags table.</summary>
    public IReadOnlyList<Clerkwell.Core.Files.FileTag> FileTags
    {
        get => store.GetSetting<List<Clerkwell.Core.Files.FileTag>>("file-tags") ?? [.. Clerkwell.Core.Files.FileTags.Defaults];
        set => store.SetSetting("file-tags", value.ToList());
    }

    /// <summary>The tabs that were open and which was showing.</summary>
    public Clerkwell.Core.Layout.TabSettings Tabs
    {
        get => store.GetSetting<Clerkwell.Core.Layout.TabSettings>("tabs") ?? new Clerkwell.Core.Layout.TabSettings();
        set => store.SetSetting("tabs", value);
    }

    /// <summary>Window size, position and last page, saved when the app closes.</summary>
    public WindowPlacement? Window
    {
        get => store.GetSetting<WindowPlacement>("window");
        set => store.SetSetting("window", value);
    }

    /// <summary>The mail categories you made, with their colours. The mail itself carries them as keywords on the server.</summary>
    /// <summary>The projects Mail's folder list shows (picked by hand) and whether the list is folded.</summary>
    public MailProjectSettings MailProjects
    {
        get => store.GetSetting<MailProjectSettings>("mail-projects") ?? new MailProjectSettings();
        set => store.SetSetting("mail-projects", value);
    }

    /// <summary>Bank statement lines already brought in, and what was learnt from corrections (on this PC).</summary>
    public Clerkwell.Core.Finance.BankSettings Bank
    {
        get => store.GetSetting<Clerkwell.Core.Finance.BankSettings>("bank") ?? new Clerkwell.Core.Finance.BankSettings();
        set => store.SetSetting("bank", value);
    }

    /// <summary>The colours the person added to the shared list offered everywhere a colour is picked (<see cref="Clerkwell.Core.Layout.ColourLibrary"/>). Shared with the other PC.</summary>
    public Clerkwell.Core.Layout.ColourLibrarySettings ColourLibrary
    {
        get => store.GetSetting<Clerkwell.Core.Layout.ColourLibrarySettings>(Clerkwell.Core.Layout.ColourLibrary.SettingName) ?? new Clerkwell.Core.Layout.ColourLibrarySettings();
        set
        {
            store.SetSetting(Clerkwell.Core.Layout.ColourLibrary.SettingName, value);
            ColoursChanged?.Invoke();
        }
    }

    /// <summary>The colours of the top bar's areas, entry kinds and task labels, and what calendar chips are coloured by (<see cref="Clerkwell.Core.Layout.ColourCoding"/>). Shared with the other PC.</summary>
    public Clerkwell.Core.Layout.ColourCodingSettings ColourCoding
    {
        get => store.GetSetting<Clerkwell.Core.Layout.ColourCodingSettings>(Clerkwell.Core.Layout.ColourCoding.SettingName) ?? new Clerkwell.Core.Layout.ColourCodingSettings();
        set
        {
            store.SetSetting(Clerkwell.Core.Layout.ColourCoding.SettingName, value);
            ColoursChanged?.Invoke();
        }
    }

    /// <summary>Raised when the colour list or a colour-coding choice changes here, so the top bar takes an area's new colour at once.</summary>
    public event Action? ColoursChanged;

    public IReadOnlyList<MailCategory> MailCategories
    {
        get => store.GetSetting<List<MailCategory>>("mail-categories") ?? [];
        set => store.SetSetting("mail-categories", value.ToList());
    }

    /// <summary>Standard packages and items, for filling in quotes and invoices with one click.</summary>
    public IReadOnlyList<PriceEntry> PriceList
    {
        get => store.GetSetting<List<PriceEntry>>("price-list") ?? [];
        set => store.SetSetting("price-list", value.ToList());
    }

    /// <summary>When each customer last had a statement, so it's offered once a month.</summary>
    /// <summary>People whose mail needs no reply, up to the mail waved off (see <c>MorningSummary.NoReply</c>).</summary>
    public IReadOnlyDictionary<string, DateTimeOffset> NoReplyNeeded
    {
        get => store.GetSetting<Dictionary<string, DateTimeOffset>>("no-reply-needed") ?? [];
        set => store.SetSetting("no-reply-needed", new Dictionary<string, DateTimeOffset>(value));
    }

    public IReadOnlyDictionary<string, DateOnly> StatementsSent
    {
        get => store.GetSetting<Dictionary<string, DateOnly>>("statements-sent") ?? [];
        set => store.SetSetting("statements-sent", new Dictionary<string, DateOnly>(value));
    }

    /// <summary>The invoice and quote email wording, pasted from Xero.</summary>
    public EmailTemplates EmailTemplates
    {
        get => store.GetSetting<EmailTemplates>("email-templates") ?? new EmailTemplates();
        set => store.SetSetting("email-templates", value);
    }

    /// <summary>How the income projection works out what is expected and what came in.</summary>
    public IncomePlan IncomePlan
    {
        get => store.GetSetting<IncomePlan>("income-plan") ?? new IncomePlan();
        set => store.SetSetting("income-plan", value);
    }

    public XeroSettings Xero
    {
        get => store.GetSetting<XeroSettings>("xero") ?? new XeroSettings();
        set
        {
            var clientChanged = value.ClientId != Xero.ClientId;
            store.SetSetting("xero", value);
            if (clientChanged)
                XeroClientChanged?.Invoke();
        }
    }

    /// <summary>Raised when the Xero Client ID changes, so the sign-in session is started afresh.</summary>
    public event Action? XeroClientChanged;

    public BackupSettings Backups
    {
        get => store.GetSetting<BackupSettings>("backups") ?? new BackupSettings();
        set => store.SetSetting("backups", value);
    }

    /// <summary>
    /// The colours the person gave to cards around the app, by the name each card is known under
    /// (<see cref="Controls.TileColours"/>). Widgets on their own pages keep theirs with the page.
    /// </summary>
    public IReadOnlyDictionary<string, Clerkwell.Core.Layout.TileLook> TileLooks
    {
        get => store.GetSetting<Dictionary<string, Clerkwell.Core.Layout.TileLook>>("tile-looks") ?? [];
        set => store.SetSetting("tile-looks", value.ToDictionary(l => l.Key, l => l.Value));
    }

    /// <summary>How the person is reminded of tasks and events with a time, and whether notes also show as Windows notifications.</summary>
    public Clerkwell.Core.Calendar.ReminderSettings Reminders
    {
        get => store.GetSetting<Clerkwell.Core.Calendar.ReminderSettings>("reminders") ?? new Clerkwell.Core.Calendar.ReminderSettings();
        set => store.SetSetting("reminders", value);
    }

    /// <summary>Light or dark, which dark look, and how much the app moves.</summary>
    public AppearanceSettings Appearance
    {
        // A PC that had the Menu button, which is no longer offered, gets the dock.
        get => store.GetSetting<AppearanceSettings>("appearance") is { } saved
            ? saved with { Menu = Clerkwell.Core.Layout.MenuKinds.Offered(saved.Menu) } : new AppearanceSettings();
        set
        {
            store.SetSetting("appearance", value);
            AppearanceChanged?.Invoke(value);
        }
    }

    /// <summary>The main window listens, so a change in Settings shows straight away.</summary>
    public event Action<AppearanceSettings>? AppearanceChanged;

    /// <summary>The column widths dragged in a table's heading, by table (<see cref="Clerkwell.Core.Layout.TableColumns.Save"/>). On this PC.</summary>
    public string? TableWidths(string table) =>
        store.GetSetting<Dictionary<string, string>>("tables")?.GetValueOrDefault(table);

    public void SetTableWidths(string table, string widths)
    {
        var all = store.GetSetting<Dictionary<string, string>>("tables") ?? [];
        all[table] = widths;
        store.SetSetting("tables", all);
    }

    /// <summary>How the panes of a page are arranged, by page, for pages that have panes.</summary>
    public PanelLayout? PanelLayout(string page) =>
        store.GetSetting<Dictionary<string, PanelLayout>>("panels")?.GetValueOrDefault(page);

    public SectionLayout? SectionLayout(string page) =>
        store.GetSetting<Dictionary<string, SectionLayout>>("sections")?.GetValueOrDefault(page);

    public void SetSectionLayout(string page, SectionLayout layout)
    {
        var all = store.GetSetting<Dictionary<string, SectionLayout>>("sections") ?? [];
        all[page] = layout;
        store.SetSetting("sections", all);
    }

    public void SetPanelLayout(string page, PanelLayout layout)
    {
        var all = store.GetSetting<Dictionary<string, PanelLayout>>("panels") ?? [];
        all[page] = layout;
        store.SetSetting("panels", all);
    }

    /// <summary>People mail was sent to from this PC, the newest first, so they are suggested when an address is typed.</summary>
    public IReadOnlyList<Clerkwell.Core.Mail.Mailed> MailedTo
    {
        get => store.GetSetting<List<Clerkwell.Core.Mail.Mailed>>("mail-sent-to") ?? [];
        set => store.SetSetting("mail-sent-to", value.ToList());
    }

    /// <summary>Money that may come in, typed by hand on Money's Expected tab. This PC's own: not one of the shared settings, so it never syncs.</summary>
    public IReadOnlyList<Clerkwell.Core.Finance.ExpectedIncome> ExpectedIncome
    {
        get => store.GetSetting<List<Clerkwell.Core.Finance.ExpectedIncome>>("expected-income") ?? [];
        set => store.SetSetting("expected-income", value.ToList());
    }

    /// <summary>Lines dismissed from Needs you, by what each is about, with the day it was dismissed. This PC's own.</summary>
    public IReadOnlyDictionary<string, DateOnly> NeedsYouDismissed
    {
        get => store.GetSetting<Dictionary<string, DateOnly>>("needs-you-dismissed") ?? [];
        set => store.SetSetting("needs-you-dismissed", value.ToDictionary(d => d.Key, d => d.Value));
    }

    /// <summary>Things on Today's list hidden for the day they were on: "2026-11-17|Event|id". This PC's own.</summary>
    public IReadOnlyList<string> TodayDismissed
    {
        get => store.GetSetting<List<string>>("today-dismissed") ?? [];
        set => store.SetSetting("today-dismissed", value.ToList());
    }

    /// <summary>The notes the app showed, kept under the bell until dismissed. This PC's own.</summary>
    public IReadOnlyList<Clerkwell.Core.Overview.KeptNote> NoteHistory
    {
        get => store.GetSetting<List<Clerkwell.Core.Overview.KeptNote>>("note-history") ?? [];
        set => store.SetSetting("note-history", value.ToList());
    }

    /// <summary>A mail being written opens in a window of its own; off keeps it inside the Mail page. On until switched off. This PC's own.</summary>
    public bool ComposeInWindow
    {
        get => store.GetSetting<bool?>("mail-compose-window") ?? true;
        set => store.SetSetting<bool?>("mail-compose-window", value);
    }

    /// <summary>The showcase tour shows its keys (Space, the arrows, Esc) faintly in a corner; off for a clean recording.</summary>
    public bool TourShowsKeys
    {
        get => store.GetSetting<bool?>("tour-shows-keys") ?? true;
        set => store.SetSetting<bool?>("tour-shows-keys", value);
    }

    /// <summary>Mail set to send later, waiting as drafts.</summary>
    public SendLaterSettings SendLater
    {
        get => store.GetSetting<SendLaterSettings>("mail-send-later") ?? new SendLaterSettings();
        set => store.SetSetting("mail-send-later", value);
    }

    /// <summary>Text written often, put into a mail from the editor.</summary>
    public IReadOnlyList<SavedReply> SavedReplies
    {
        get => store.GetSetting<List<SavedReply>>("mail-saved-replies") ?? [];
        set => store.SetSetting("mail-saved-replies", value.ToList());
    }

    /// <summary>You and your partner, for projects: who made and changed what.</summary>
    public TeamSettings Team
    {
        get => store.GetSetting<TeamSettings>("team") ?? new TeamSettings();
        set => store.SetSetting("team", value);
    }

    /// <summary>Projects kept to start others from.</summary>
    /// <summary>The person's own pages and the widgets on each, in the order the sidebar lists them.</summary>
    public IReadOnlyList<MyPage> MyPages
    {
        get => store.GetSetting<List<MyPage>>("my-pages") ?? [];
        set => store.SetSetting("my-pages", value.ToList());
    }

    /// <summary>The widgets the person put on Overview, under its own parts; null until they add one.</summary>
    public MyPage? OverviewBoard
    {
        get => store.GetSetting<MyPage>("overview-board");
        set => store.SetSetting("overview-board", value ?? OverviewParts.EmptyBoard());
    }

    /// <summary>Which of Overview's own parts show.</summary>
    public OverviewParts OverviewParts
    {
        get => store.GetSetting<OverviewParts>("overview-parts") ?? new OverviewParts();
        set => store.SetSetting("overview-parts", value);
    }

    /// <summary>How quote and invoice mails look: logo, footer details, banking details and terms. Shared with the other PC.</summary>
    public MailBrand MailBrand
    {
        get => store.GetSetting<MailBrand>("mail-brand") ?? new MailBrand();
        set => store.SetSetting("mail-brand", value);
    }

    /// <summary>Each company's own branding for its quotes and invoices (logo, footer, bank details), by company id. Shared with the other PC.</summary>
    public IReadOnlyDictionary<string, MailBrand> CompanyBrands
    {
        get => store.GetSetting<Dictionary<string, MailBrand>>("company-brands") ?? [];
        set => store.SetSetting("company-brands", value.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
    }

    /// <summary>A company's own branding; the shared one until it has its own.</summary>
    public MailBrand BrandFor(string? companyId) =>
        companyId is { Length: > 0 } id && CompanyBrands.TryGetValue(id, out var own) ? own : MailBrand;

    /// <summary>Saves a company's own branding; no company saves the shared one.</summary>
    public void SetBrandFor(string? companyId, MailBrand brand)
    {
        if (companyId is not { Length: > 0 } id)
        {
            MailBrand = brand;
            return;
        }
        var all = CompanyBrands.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
        all[id] = brand;
        CompanyBrands = all;
    }

    /// <summary>Where this PC is in the setup guide; null when it was never started here.</summary>
    public Clerkwell.Core.Accounts.SetupProgress? SetupGuide
    {
        get => store.GetSetting<Clerkwell.Core.Accounts.SetupProgress>("setup-guide");
        set => store.SetSetting("setup-guide", value);
    }

    public IReadOnlyList<ProjectTemplate> ProjectTemplates
    {
        get => store.GetSetting<List<ProjectTemplate>>("project-templates") ?? [];
        set => store.SetSetting("project-templates", value.ToList());
    }

    /// <summary>How Calendar and Planner were sized by dragging.</summary>
    public CalendarSizes CalendarSizes
    {
        get => store.GetSetting<CalendarSizes>("calendar-sizes") ?? new CalendarSizes();
        set => store.SetSetting("calendar-sizes", value);
    }

    /// <summary>How Planner's Home was left: which projects its Projects card shows.</summary>
    /// <summary>ChatGPT's tunnel on this PC: its id and whether it runs. The key is in Windows Credential Manager.</summary>
    public ChatGptTunnelSettings ChatGptTunnel
    {
        get => store.GetSetting<ChatGptTunnelSettings>("chatgpt-tunnel") ?? new ChatGptTunnelSettings();
        set => store.SetSetting("chatgpt-tunnel", value);
    }

    /// <summary>The mailboxes folded up to their name and Inbox in Mail's folder list, by id.</summary>
    public IReadOnlyList<string> FoldedMailboxes
    {
        get => store.GetSetting<List<string>>("mail-folded") ?? [];
        set => store.SetSetting("mail-folded", value.ToList());
    }

    public HomeSettings Home
    {
        get => store.GetSetting<HomeSettings>("planner-home") ?? new HomeSettings();
        set => store.SetSetting("planner-home", value);
    }

    /// <summary>Each project's own list or board, sort, grouping and folded headings, by project id.</summary>
    public IReadOnlyDictionary<string, ProjectLayout> ProjectLayouts
    {
        get => store.GetSetting<Dictionary<string, ProjectLayout>>("project-layouts") ?? [];
        set => store.SetSetting("project-layouts", value.ToDictionary(p => p.Key, p => p.Value));
    }

    /// <summary>List or board on the Projects page, for a project not yet shown either way.</summary>
    public ProjectViewSettings ProjectView
    {
        get => store.GetSetting<ProjectViewSettings>("project-view") ?? new ProjectViewSettings();
        set => store.SetSetting("project-view", value);
    }

    /// <summary>Spell check while writing a mail.</summary>
    public SpellCheckSettings SpellCheck
    {
        get => store.GetSetting<SpellCheckSettings>("spell-check") ?? new SpellCheckSettings();
        set => store.SetSetting("spell-check", value);
    }

    /// <summary>Whole mails kept to start others from, put in from the editor's Templates menu.</summary>
    public IReadOnlyList<MailTemplate> MailTemplates
    {
        get => store.GetSetting<List<MailTemplate>>("mail-templates") ?? [];
        set => store.SetSetting("mail-templates", value.ToList());
    }

    /// <summary>Snoozed mail waiting in the Snoozed folder, and mail that came back from snooze lately.</summary>
    public SnoozeSettings Snooze
    {
        get => store.GetSetting<SnoozeSettings>("mail-snooze") ?? new SnoozeSettings();
        set => store.SetSetting("mail-snooze", value);
    }

    /// <summary>Mail rules and how far through each inbox they have looked.</summary>
    public MailRuleSettings MailRules
    {
        get => store.GetSetting<MailRuleSettings>("mail-rules") ?? new MailRuleSettings();
        set => store.SetSetting("mail-rules", value);
    }

    /// <summary>How the message list looks: which lists show one row per mail rather than conversations.</summary>
    public MailViewSettings MailView
    {
        get => store.GetSetting<MailViewSettings>("mail-view") ?? new MailViewSettings();
        set => store.SetSetting("mail-view", value);
    }

    /// <summary>How often mail is checked in the background, and what was already announced.</summary>
    public MailCheckSettings MailCheck
    {
        get => store.GetSetting<MailCheckSettings>("mail-check") ?? new MailCheckSettings();
        set => store.SetSetting("mail-check", value);
    }
}

/// <summary>The saved signature, as stored.</summary>
public sealed record SignatureSetting(byte[]? Png);

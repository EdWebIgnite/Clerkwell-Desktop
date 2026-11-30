using Clerkwell.Core.Calendar;
using Clerkwell.Core.Clients;
using Clerkwell.Core.Documents;
using Clerkwell.Core.Finance;
using Clerkwell.Core.Projects;
using Clerkwell.Core.Renewals;
using Clerkwell.Core.Tasks;
using Clerkwell.Core.Xero;

namespace Clerkwell.Core.Demo;

/// <summary>A mail in the demo inbox: who sent it, what it says, and the triage group it belongs to.</summary>
public sealed record DemoMail(string Id, string FromName, string FromAddress, string Subject, string Body, DateTimeOffset Received, string Group, bool Seen = false, bool Flagged = false)
{
    /// <summary>A PDF the mail carries (a receipt or an invoice), with the words printed on it.</summary>
    public string? AttachmentName { get; init; }
    public string? AttachmentText { get; init; }
}

/// <summary>A mail the assistant sent, in the Sent folder: some answered, some gone quiet.</summary>
public sealed record DemoSentMail(string Id, string ToName, string ToAddress, string Subject, string Body, DateTimeOffset Sent);

/// <summary>A card spend, with whether a receipt is in and which company's card paid for it.</summary>
public sealed record DemoSpend(MoneyEntry Entry, string Card, bool HasReceipt);

/// <summary>Everything the demo puts in an empty data folder.</summary>
public sealed record DemoSet
{
    public IReadOnlyList<Client> Clients { get; init; } = [];
    public IReadOnlyList<Person> Contacts { get; init; } = [];
    public IReadOnlyList<StoredDocument> Documents { get; init; } = [];
    public IReadOnlyList<MoneyEntry> Received { get; init; } = [];
    public IReadOnlyList<DemoSpend> Spends { get; init; } = [];

    /// <summary>Supplier's bills for the month-end packs, one per company.</summary>
    public IReadOnlyList<SupplierBill> Bills { get; init; } = [];
    public IReadOnlyList<Clerkwell.Core.Travel.Trip> Trips { get; init; } = [];
    public IReadOnlyList<Clerkwell.Core.Family.FamilyDate> Family { get; init; } = [];
    public IReadOnlyList<CalendarEvent> Events { get; init; } = [];
    public IReadOnlyList<DemoMail> Mail { get; init; } = [];
    public IReadOnlyList<DemoSentMail> Sent { get; init; } = [];
    public IReadOnlyList<Project> Projects { get; init; } = [];
    public IReadOnlyList<ProjectTask> Tasks { get; init; } = [];
    public IReadOnlyList<TaskItem> Todos { get; init; } = [];
    public IReadOnlyList<Renewal> Renewals { get; init; } = [];
    public IReadOnlyList<Clerkwell.Core.Travel.TravelProfile> Profiles { get; init; } = [];
    public IReadOnlyList<Clerkwell.Core.Family.KitList> KitLists { get; init; } = [];
}

/// <summary>
/// The demo: two invented business owners, Sam and Alex Mercer, their two companies, and a fortnight of work for
/// their assistant. Every name, address and number is made up; addresses use the reserved .example ending, so
/// nothing here can reach anyone. It is built around the day it is loaded, so it always looks current.
/// </summary>
public static class DemoData
{
    public const string Currency = "GBP";
    public const string Sam = "Sam Mercer";
    public const string Alex = "Alex Mercer";
    public const string Studio = "Mercer Studio Ltd";
    public const string Homes = "Northfield Homes Ltd";
    public const string Family = "Family";
    public const string StudioId = "studio";
    public const string HomesId = "homes";

    /// <summary>The people the assistant works for: Sam, Alex, and the family for family tasks.</summary>
    public static IReadOnlyList<Principal> People { get; } =
        [new("sam", "Sam", "blue"), new("alex", "Alex", "green"), new("family", Family, "pink", Family: true)];

    /// <summary>
    /// The two companies, each in its own colour and billing its own way: the studio isn't VAT registered and numbers
    /// as QU- and INV-; Northfield Homes is, at 20%, with its own NH- numbers.
    /// </summary>
    public static Clerkwell.Core.People.CompanySettings Companies { get; } = new()
    {
        Companies =
        [
            new(StudioId, Studio, "purple")
            {
                Currency = Currency, XeroTenantName = Studio, AccountantName = "Hannah Lowe", AccountantEmail = "hannah@loweandpartners.example",
            },
            new(HomesId, Homes, "orange")
            {
                Currency = Currency, XeroTenantName = Homes, VatRegistered = true, VatRate = 20m, VatNumber = "GB 987 6543 21",
                QuotePrefix = "NHQ-", InvoicePrefix = "NH-", AccountantName = "Ravi Shah", AccountantEmail = "ravi@shahandco.example",
            },
        ],
    };

    /// <summary>The three diaries looked after: Sam's, Alex's and the family's.</summary>
    public static IReadOnlyList<DiaryCalendar> Calendars { get; } =
        [new("sam", "Sam", "blue"), new("alex", "Alex", "green"), new("family", Family, "pink", Family: true)];

    /// <summary>The diaries with the UK clock and the assistant's 1pm to 5pm SAST, as the demo runs on.</summary>
    public static DiarySettings DiarySetup { get; } = new() { Calendars = Calendars };

    /// <summary>The triage groups the demo mail falls into, as mail categories (keyword, name, colour).</summary>
    public static IReadOnlyList<(string Keyword, string Name, string Colour)> MailGroups { get; } =
    [
        ("wants-time", "Wants time", "blue"),
        ("wants-money", "Wants money", "orange"),
        ("decision", "Needs a decision", "purple"),
        ("family", "Family", "pink"),
        ("fyi", "FYI", "grey"),
    ];

    /// <summary>The company a card belongs to: Capital on Tap for the studio, the bank card for Northfield.</summary>
    public static string CardOwner(string card) => card.Contains("Northfield", StringComparison.Ordinal) ? Homes : Studio;

    /// <summary>The two cards, each paid by its company, with budgets for the month.</summary>
    public static CardSettings CardSetup { get; } = new()
    {
        Cards =
        [
            new("studio-cot", StudioCard) { CompanyId = StudioId, Holder = Sam, HolderEmail = "sam@mercerstudio.example" },
            new("homes-debit", HomesCard) { CompanyId = HomesId, Holder = Alex, HolderEmail = "alex@northfieldhomes.example" },
        ],
        Budgets =
        [
            new("studio-cot", "Travel", 150m),
            new("studio-cot", "Software and subscriptions", 80m),
            new("homes-debit", "Equipment", 500m),
            new("homes-debit", "Travel", 400m),
            new("homes-debit", "Office", 100m),
        ],
    };

    /// <summary>
    /// Two shops named with the spellings their card statements use, so this week's PRET*A*MANGER LDN takes Pret's
    /// usual category and the Travis Perkins spends written TRAVISPERKINS.CO.UK count as Travis Perkins.
    /// </summary>
    public static ShopSettings ShopSetup { get; } = new()
    {
        Shops =
        [
            new("Pret A Manger") { Spellings = ["PRET A MANGER", "PRET*A*MANGER"] },
            new("Travis Perkins") { Spellings = ["TRAVIS PERKINS", "TRAVISPERKINS", "travisperkins.co.uk"] },
        ],
    };

    /// <summary>
    /// What the bank statement import learnt before: three statement texts renamed at import, so their spends show
    /// Adobe, Zoom and Uber with the bank's own text (kept as <see cref="MoneyEntry.Original"/>) beside them.
    /// </summary>
    public static BankSettings BankSetup { get; } = new()
    {
        Rules =
        [
            new(BankMatching.Key(AdobeText), "Software and subscriptions", "Adobe"),
            new(BankMatching.Key(ZoomText), "Software and subscriptions", "Zoom"),
            new(BankMatching.Key(UberText), "Travel", "Uber"),
        ],
    };

    /// <summary>The card statements' own text for the spends the bank rules rename.</summary>
    public const string AdobeText = "ADOBE *CREATIVE CLD 0800 028 0472", ZoomText = "ZOOM.US 888-799-9666 SAN JOSE", UberText = "UBER *TRIP HELP.UBER.COM";

    /// <summary>
    /// A trip in three days: Sam by train to York for the site visit, a night in a hotel, dinner, and Alex driving the
    /// electric car up the next morning with no charge planned yet, which the planner flags.
    /// </summary>
    public static IReadOnlyList<Clerkwell.Core.Travel.Trip> TripsFor(DateOnly today)
    {
        var day = today.AddDays(3);
        Clerkwell.Core.Travel.Leg L(string id, Clerkwell.Core.Travel.LegKind kind, string title, DateOnly date, int? start, int? end, string? from = null, string? to = null,
            string? provider = null, string? reference = null, DateOnly? until = null, bool electric = false) => new()
        {
            Id = id, Kind = kind, Title = title, Date = date, Starts = start is { } s ? new TimeOnly(s / 100, s % 100) : null,
            Ends = end is { } e ? new TimeOnly(e / 100, e % 100) : null, From = from, To = to, Provider = provider, Reference = reference, EndDate = until, Electric = electric,
        };
        return
        [
            new()
            {
                Id = "demo-trip-york", Name = "Sam to York, Hollins Road site visit", For = "sam", CompanyId = HomesId, Starts = day, Ends = day.AddDays(1),
                Legs =
                [
                    L("demo-leg-1", Clerkwell.Core.Travel.LegKind.Train, "LNER 08:00 to York", day, 800, 1012, "King's Cross", "York", "LNER", "ABX7Q2P"),
                    L("demo-leg-2", Clerkwell.Core.Travel.LegKind.Taxi, "Taxi to the site", day, 1030, 1055, "York", "14 Hollins Road", "York Cars"),
                    L("demo-leg-3", Clerkwell.Core.Travel.LegKind.Venue, "Site visit with Tom Reid", day, 1100, 1500, to: "14 Hollins Road"),
                    L("demo-leg-4", Clerkwell.Core.Travel.LegKind.Hotel, "Hotel Indigo York", day, null, null, to: "York", provider: "Hotel Indigo", reference: "47821993", until: day.AddDays(1)),
                    L("demo-leg-5", Clerkwell.Core.Travel.LegKind.Restaurant, "Dinner with Alex at Skosh", day, 1930, 2130, to: "Micklegate, York", reference: "RT55A1"),
                    L("demo-leg-6", Clerkwell.Core.Travel.LegKind.Car, "Alex drives up in the electric car", day.AddDays(1), 700, 945, "Leeds", "York", electric: true),
                    L("demo-leg-7", Clerkwell.Core.Travel.LegKind.Train, "LNER 16:30 home", day.AddDays(1), 1630, 1840, "York", "King's Cross", "LNER", "ABX7Q2P"),
                ],
            },
        ];
    }

    /// <summary>
    /// The Mercers' family dates (two invented children, Ella and Noah): the end of term and the Christmas holidays,
    /// swimming each week, a dentist tomorrow, and Ella's birthday in ten days with the gift not bought yet.
    /// </summary>
    public static IReadOnlyList<Clerkwell.Core.Family.FamilyDate> FamilyFor(DateOnly today)
    {
        Clerkwell.Core.Family.FamilyDate F(string id, Clerkwell.Core.Family.FamilyKind kind, string title, DateOnly date, string? who = null, DateOnly? until = null,
            int? hour = null, string? where = null, string? gift = null) => new()
        {
            Id = id, Kind = kind, Title = title, Who = who, Date = date, Until = until, Time = hour is { } h ? new TimeOnly(h, 0) : null, Where = where, Gift = gift,
        };
        var birthday = today.AddDays(10);
        return
        [
            F("demo-fam-1", Clerkwell.Core.Family.FamilyKind.Term, "Autumn term at St Anne's", today.AddDays(-80), until: today.AddDays(18)),
            F("demo-fam-2", Clerkwell.Core.Family.FamilyKind.Holiday, "Christmas holidays", today.AddDays(19), until: today.AddDays(34)),
            F("demo-fam-3", Clerkwell.Core.Family.FamilyKind.Club, "Swimming", today.AddDays(2 - 21), "Ella", today.AddDays(16), 16, "Leeds Aquatics Centre"),
            F("demo-fam-4", Clerkwell.Core.Family.FamilyKind.Club, "Football", today.AddDays(5 - 21), "Noah", today.AddDays(16), 10, "Roundhay Park"),
            F("demo-fam-5", Clerkwell.Core.Family.FamilyKind.Appointment, "Dentist", today.AddDays(1), "Noah", hour: 9, where: "Oakwood Dental"),
            F("demo-fam-6", Clerkwell.Core.Family.FamilyKind.Birthday, "Ella's birthday", new DateOnly(birthday.Year - 8, birthday.Month, Math.Min(birthday.Day, 28)), gift: "The Lego treehouse"),
            F("demo-fam-7", Clerkwell.Core.Family.FamilyKind.Other, "Nativity play", today.AddDays(12), "Noah", hour: 14, where: "St Anne's hall"),
        ];
    }

    public const string StudioCard = "Capital on Tap, Mercer Studio";
    public const string HomesCard = "Business debit card, Northfield Homes";

    public static DemoSet Build(DateOnly today)
    {
        var now = new DateTimeOffset(today.ToDateTime(new TimeOnly(8, 30)), TimeSpan.Zero);
        return new DemoSet
        {
            Clients = Clients(),
            Contacts = Contacts(today),
            Documents = Documents(today, now),
            Received = Received(today),
            Spends = Spends(today),
            Bills = Bills(today),
            Trips = TripsFor(today),
            Family = FamilyFor(today),
            Events = Events(today),
            Mail = Mail(now),
            Sent = SentMail(now),
            Projects = Projects(),
            Tasks = Tasks(today),
            Todos = Todos(today, now),
            Renewals = RenewalsFor(today),
            Profiles = ProfilesFor(today),
            KitLists = KitListsFor(today),
        };
    }

    /// <summary>
    /// What expires or renews: Sam's car insurance in six days (its 7-day reminder due), Alex's car's MOT, the TV
    /// licence, home insurance, a dishwasher's warranty and Northfield's van lease. Sam's passport comes from his
    /// travel profile.
    /// </summary>
    public static IReadOnlyList<Renewal> RenewalsFor(DateOnly today)
    {
        Renewal R(string id, RenewalKind kind, string name, int inDays, string? who, string? company, int months, decimal? cost, string? provider, string? notes = null) => new()
        {
            Id = id, Kind = kind, Name = name, RenewsOn = today.AddDays(inDays), For = who, CompanyId = company, PeriodMonths = months, Cost = cost,
            Provider = provider, Notes = notes,
        };
        return
        [
            R("demo-ren-1", RenewalKind.CarInsurance, "Car insurance (the Volvo)", 6, "sam", null, 12, 612.40m, "Direct Line", "Renewal quote came by post; compare before it rolls over."),
            R("demo-ren-2", RenewalKind.Mot, "MOT for the electric car", 45, "alex", null, 12, 54.85m, "Kwik Fit Leeds"),
            R("demo-ren-3", RenewalKind.TvLicence, "TV licence", 120, "family", null, 12, 174.50m, "TV Licensing"),
            R("demo-ren-4", RenewalKind.HomeInsurance, "Home insurance", 200, "family", null, 12, 486.00m, "Aviva"),
            R("demo-ren-5", RenewalKind.Warranty, "Dishwasher warranty", 90, "family", null, 0, null, "Bosch"),
            R("demo-ren-6", RenewalKind.Contract, "Van lease", 300, null, HomesId, 0, 3600.00m, "Leeds Van Hire"),
        ];
    }

    /// <summary>The passport and card numbers on the demo profiles, kept in the demo's own password store (in memory) by name.</summary>
    public static IReadOnlyList<(string Name, string Number)> ProfileNumbers { get; } =
    [
        ("Travel/demo-tp-sam/passport", "548812345"), ("Travel/demo-tp-sam/demo-card-ba", "88123456"), ("Travel/demo-tp-sam/demo-card-rail", "TT2026441"),
        ("Travel/demo-tp-alex/passport", "561177889"), ("Travel/demo-tp-ella/passport", "570022113"),
    ];

    /// <summary>Travel profiles for Sam, Alex and Ella. Sam's passport runs out about five months from now, inside six months of the York trip.</summary>
    public static IReadOnlyList<Clerkwell.Core.Travel.TravelProfile> ProfilesFor(DateOnly today) =>
    [
        new()
        {
            Id = "demo-tp-sam", Name = "Sam", PrincipalId = "sam", For = "sam", PassportName = "Samuel James Mercer", PassportCountry = "United Kingdom",
            PassportExpires = today.AddDays(150), Seat = Clerkwell.Core.Travel.SeatChoice.Window, Airports = "Leeds Bradford, Manchester", Stations = "Leeds",
            Hotels = "Quiet room, away from the lift",
            Cards =
            [
                new() { Id = "demo-card-ba", Kind = Clerkwell.Core.Travel.CardKind.FrequentFlyer, Name = "BA Executive Club" },
                new() { Id = "demo-card-rail", Kind = Clerkwell.Core.Travel.CardKind.Railcard, Name = "Two Together Railcard", Expires = today.AddDays(210) },
            ],
        },
        new()
        {
            Id = "demo-tp-alex", Name = "Alex", PrincipalId = "alex", For = "alex", PassportName = "Alexandra Mercer", PassportCountry = "United Kingdom",
            PassportExpires = today.AddDays(2100), Seat = Clerkwell.Core.Travel.SeatChoice.Aisle, Dietary = "Vegetarian", Stations = "Leeds, York",
        },
        new()
        {
            Id = "demo-tp-ella", Name = "Ella", For = "family", PassportName = "Ella Rose Mercer", PassportCountry = "United Kingdom",
            PassportExpires = today.AddDays(1300), Seat = Clerkwell.Core.Travel.SeatChoice.Window, Dietary = "No nuts",
        },
    ];

    /// <summary>Ella's swimming kit on her swimming days, Noah's PE kit on today's weekday (so My day shows it), and packing for York.</summary>
    public static IReadOnlyList<Clerkwell.Core.Family.KitList> KitListsFor(DateOnly today) =>
    [
        new() { Id = "demo-kit-swim", Name = "Swimming kit", Who = "Ella", For = Clerkwell.Core.Family.KitFor.Club, ClubId = "demo-fam-3", Items = ["Costume", "Towel", "Goggles", "Swim hat", "Snack"] },
        new() { Id = "demo-kit-pe", Name = "PE kit", Who = "Noah", For = Clerkwell.Core.Family.KitFor.Weekday, Day = today.DayOfWeek, Items = ["Shorts", "T-shirt", "Trainers", "Water bottle"] },
        new() { Id = "demo-kit-york", Name = "Packing for York", Who = "Sam", For = Clerkwell.Core.Family.KitFor.Trip, TripId = "demo-trip-york", Items = ["Hard hat", "Site boots", "Laptop charger", "Tablet with the plans"] },
    ];

    // The companies' own customers, who quotes and invoices go to.
    private static List<Client> Clients() =>
    [
        new() { Id = "demo-harbour", Name = "Harbour Lane Cafe", ContactPerson = "Megan Doyle", Email = "megan@harbourlane.example", Phone = "0113 496 0101", Notes = "Customer of " + Studio + ". Refit of the cafe's front room." },
        new() { Id = "demo-ashby", Name = "Ashby and Cole Architects", ContactPerson = "Daniel Ashby", Email = "daniel@ashbycole.example", Phone = "0113 496 0102", Notes = "Customer of " + Studio + ". Interior schemes for their show flats." },
        new() { Id = "demo-greenway", Name = "Greenway Lettings", ContactPerson = "Leah Patel", Email = "leah@greenway.example", Phone = "01423 496 0103", Notes = "Customer of " + Homes + ". Lets the finished houses." },
        new() { Id = "demo-oakridge", Name = "Oakridge Parish Council", ContactPerson = "Graham Hollis", Email = "clerk@oakridgepc.example", Phone = "01423 496 0104", Notes = "Customer of " + Homes + ". The village hall extension." },
    ];

    // The people around Sam and Alex, with what their assistant keeps in the little black book: how they take their
    // coffee, allergies, their own assistants, birthdays (Priya's in nine days), and who to keep in touch with (Grace,
    // every three months, not mailed or met yet, so she shows under Haven't been in touch).
    private static List<Person> Contacts(DateOnly today)
    {
        Birthday In(int days, int? year = null)
        {
            var on = today.AddDays(days);
            return new Birthday(on.Day, on.Month, year);
        }
        return
        [
            Contact("demo-p-sam", Sam, Studio, "Director", "sam@mercerstudio.example", "07700 900101") with
            {
                Preferences = ["Takes coffee black, no sugar", "Prefers calls after 10", "No meetings on Friday afternoons"],
                Birthday = In(40, 1981),
            },
            Contact("demo-p-alex", Alex, Homes, "Director", "alex@northfieldhomes.example", "07700 900102") with
            {
                Preferences = ["Tea, milk and one sugar", "Drives an electric car: book hotels with charging"],
                Birthday = In(75, 1979),
            },
            Contact("demo-p-priya", "Priya Shah", Studio, "Studio manager", "priya@mercerstudio.example", "07700 900103") with
            {
                Preferences = ["Vegetarian"],
                Birthday = In(9, 1990),
                KeepInTouchMonths = 1,
            },
            Contact("demo-p-tom", "Tom Reid", Homes, "Site manager", "tom@northfieldhomes.example", "07700 900104") with { Notes = "On site most mornings: a call before 9 gets him. Prefers a call to a long mail." },
            Contact("demo-p-hannah", "Hannah Lowe", "Lowe and Partners", "Accountant, " + Studio, "hannah@loweandpartners.example", "0113 496 0105") with
            {
                Assistant = new PersonAssistant("Ben Carter", "ben@loweandpartners.example", "0113 496 0115"),
                Preferences = ["Closes the month on the 5th working day"],
                KeepInTouchMonths = 3,
            },
            Contact("demo-p-ravi", "Ravi Shah", "Shah and Co Accountants", "Accountant, " + Homes, "ravi@shahandco.example", "01423 496 0107"),
            Contact("demo-p-daniel", "Daniel Ashby", "Ashby and Cole Architects", "Partner", "daniel@ashbycole.example", "0113 496 0102") with
            {
                ClientId = "demo-ashby",
                Preferences = ["Allergic to nuts", "Likes drawings printed, not sent as PDFs"],
                Assistant = new PersonAssistant("Chloe Hart", "chloe@ashbycole.example", null),
                KeepInTouchMonths = 1,
            },
            Contact("demo-p-grace", "Grace Whitfield", "Whitfield Consulting", "Sam's business mentor", "grace@whitfieldconsulting.example", "07700 900107") with
            {
                Preferences = ["Lunch at Fallow, never before 1pm"],
                KeepInTouchMonths = 3,
            },
            Contact("demo-p-school", "St Anne's Primary, office", "St Anne's Primary", "School office", "office@stannes.example", "0113 496 0106") with { Groups = ["Family"] },
            Contact("demo-p-jordan", "Jordan Blake", "Hudson Fabrics", "Sales, New York", "jordan@hudsonfabrics.example", "+1 212 555 0147") with { TimeZone = "America/New_York" },
            Contact("demo-p-mia", "Mia Chen", "Harbour Light Studio", "Showroom, Sydney", "mia@harbourlight.example", "+61 2 5550 1234") with { TimeZone = "Australia/Sydney" },
        ];
    }

    private static Person Contact(string id, string name, string company, string role, string email, string phone) =>
        new() { Id = id, Name = name, Company = company, Role = role, Emails = [new ContactWay("Work", email)], Phones = [new ContactWay("Mobile", phone)] };

    private static List<StoredDocument> Documents(DateOnly today, DateTimeOffset now)
    {
        StoredDocument Paper(string id, DocumentKind kind, string customer, DateOnly date, int dueIn, string company, params (string What, decimal Qty, decimal Price)[] lines)
        {
            var billedBy = Companies.Companies.First(c => c.Name == company);
            var document = DocumentDefaults.Complete(new Document
            {
                Kind = kind,
                Origin = DocumentOrigin.New,
                Customer = new Customer { Name = customer },
                Date = date,
                DueOrExpiryDate = date.AddDays(dueIn),
                Currency = Currency,

                Lines = [.. lines.Select(l => new Line { Description = l.What, Quantity = l.Qty, UnitPrice = l.Price })],
            }, new DocumentSettings(), today, billedBy);
            return new StoredDocument { Id = id, Document = document };
        }

        var paid = Paper("demo-d-paid", DocumentKind.Invoice, "Harbour Lane Cafe", today.AddDays(-34), 30, Studio, ("Design scheme, front room", 1, 1800m), ("Sourcing and ordering (hours)", 8, 75m));
        var overdue = Paper("demo-d-overdue", DocumentKind.Invoice, "Ashby and Cole Architects", today.AddDays(-42), 30, Studio, ("Show flat styling, Plot 4", 1, 3850m));
        var quote = Paper("demo-d-quote", DocumentKind.Quote, "Harbour Lane Cafe", today.AddDays(-6), 30, Studio, ("Front room refit, design and project management", 1, 4900m), ("Lighting plan", 1, 1300m));
        var toApprove = Paper("demo-d-approve", DocumentKind.Invoice, "Ashby and Cole Architects", today.AddDays(-1), 30, Studio, ("Colour consultation, Plot 6", 1, 950m));
        var homesPaid = Paper("demo-d-homes-paid", DocumentKind.Invoice, "Greenway Lettings", today.AddDays(-20), 14, Homes, ("Handover pack and snagging, 12 Hollins Road", 1, 1750m));
        var homesOpen = Paper("demo-d-homes-open", DocumentKind.Invoice, "Greenway Lettings", today.AddDays(-3), 30, Homes, ("Garden landscaping, 14 Hollins Road", 1, 2100m));
        var homesDraft = Paper("demo-d-homes-draft", DocumentKind.Quote, "Oakridge Parish Council", today, 45, Homes, ("Village hall extension, groundworks", 1, 8600m), ("Village hall extension, roof and finishes", 1, 3800m));
        var credited = Paper("demo-d-credited", DocumentKind.Invoice, "Ashby and Cole Architects", today.AddDays(-25), 30, Studio, ("Soft furnishings, Plot 2", 1, 1200m));

        return
        [
            paid with
            {
                Status = DocumentStatus.InXero,
                Settled = new SettledState { On = now.AddDays(-5), As = Settlement.Paid },
                Delivery = new Delivery { Approved = now.AddDays(-34), Emailed = now.AddDays(-34), EmailedTo = "Megan Doyle" },
                Xero = paid.Xero with { Number = "INV-0412", Id = "demo-x-0412", Status = "PAID", AmountDue = 0, AmountPaid = 2400m, PaidOn = today.AddDays(-5), Checked = now, State = XeroWriteState.Verified },
            },
            overdue with
            {
                Status = DocumentStatus.InXero,
                Delivery = new Delivery { Approved = now.AddDays(-42), Emailed = now.AddDays(-42), EmailedTo = "Daniel Ashby" },
                Xero = overdue.Xero with { Number = "INV-0409", Id = "demo-x-0409", Status = "AUTHORISED", AmountDue = 3850m, AmountPaid = 0, Checked = now, State = XeroWriteState.Verified },
            },
            quote with
            {
                Status = DocumentStatus.InXero,
                Delivery = new Delivery { Emailed = now.AddDays(-6), EmailedTo = "Megan Doyle" },
                Xero = quote.Xero with { Number = "QU-0118", Id = "demo-x-q0118", Status = "SENT", Checked = now, State = XeroWriteState.Verified },
            },
            toApprove with { Status = DocumentStatus.AwaitingApproval, Source = DocumentSource.Claude },
            homesPaid with
            {
                Status = DocumentStatus.InXero,
                Settled = new SettledState { On = now.AddDays(-8), As = Settlement.Paid },
                Delivery = new Delivery { Approved = now.AddDays(-20), Emailed = now.AddDays(-20), EmailedTo = "Leah Patel" },
                Xero = homesPaid.Xero with { Number = "NH-1088", Id = "demo-x-1088", Status = "PAID", AmountDue = 0, AmountPaid = 2100m, PaidOn = today.AddDays(-8), Checked = now, State = XeroWriteState.Verified },
            },
            homesOpen with
            {
                Status = DocumentStatus.InXero,
                Delivery = new Delivery { Approved = now.AddDays(-3), Emailed = now.AddDays(-3), EmailedTo = "Leah Patel" },
                Xero = homesOpen.Xero with { Number = "NH-1090", Id = "demo-x-1090", Status = "AUTHORISED", AmountDue = 2520m, AmountPaid = 0, Checked = now, State = XeroWriteState.Verified },
            },
            homesDraft,
            credited with
            {
                Status = DocumentStatus.InXero,
                Delivery = new Delivery { Approved = now.AddDays(-25), Emailed = now.AddDays(-25), EmailedTo = "Daniel Ashby" },
                Xero = credited.Xero with { Number = "INV-0410", Id = "demo-x-0410", Status = "AUTHORISED", AmountDue = 750m, AmountPaid = 0, Checked = now, State = XeroWriteState.Verified },
                CreditNotes = [new CreditNoteLink { Id = "demo-cn-1", Number = "CN-0021", Amount = 450m, Reason = "Two cushions came back damaged", Drafted = now.AddDays(-10) }],
            },
        ];
    }

    private static List<MoneyEntry> Received(DateOnly today) =>
    [
        new() { Id = "demo-m-in-1", Kind = EntryKind.Received, Date = today.AddDays(-5), Amount = 2400m, Party = "Harbour Lane Cafe", Note = "INV-0412", DocumentId = "demo-d-paid", CompanyId = StudioId },
        new() { Id = "demo-m-in-2", Kind = EntryKind.Received, Date = today.AddDays(-8), Amount = 2100m, Party = "Greenway Lettings", Note = "NH-1088", DocumentId = "demo-d-homes-paid", CompanyId = HomesId },
    ];

    /// <summary>
    /// The month the demo's month-end covers: in the first week of a month the month just ended, as a real run would,
    /// else this month so far, so the card has the demo's spends to show (on 30 November 2026, November).
    /// </summary>
    public static DateOnly MonthEndMonth(DateOnly today) => today.Day <= 7 ? Dates.MonthStart(today).AddMonths(-1) : Dates.MonthStart(today);

    // A bill from each company's supplier in the month-end's month, each with its PDF kept (a short text file in the demo).
    private static List<SupplierBill> Bills(DateOnly today)
    {
        var month = MonthEndMonth(today);
        DateOnly Day(int day) => month.AddDays(day - 1) is var d && d <= today ? d : today;
        return
        [
            new() { Id = "demo-bill-print", Supplier = "Wexford Print Ltd", Number = "WP-2291", Date = Day(10), Due = Day(10).AddDays(30), Total = 145m, Category = "Marketing", Description = "Sample books", CompanyId = StudioId },
            new() { Id = "demo-bill-skips", Supplier = "Dales Skip Hire", Number = "DS-0418", Date = Day(12), Due = Day(12).AddDays(14), Total = 280m, Category = "Equipment", Description = "Two skips, Hollins Road", CompanyId = HomesId },
        ];
    }

    /// <summary>How many days ago the demo's Friday reconcile ran: today on a Friday, else the last Friday.</summary>
    public static int ReconcileDaysAgo(DateOnly today) => ((int)today.DayOfWeek - (int)DayOfWeek.Friday + 7) % 7;

    // A month of card spends. Most have their receipt; a few don't yet, and one on the studio's card is for building materials.
    private static List<DemoSpend> Spends(DateOnly today)
    {
        var list = new List<DemoSpend>();
        void Spend(int daysAgo, decimal amount, string party, string category, string card, bool receipt, string? note = null, string? original = null) =>
            list.Add(new DemoSpend(new MoneyEntry
            {
                Id = $"demo-m-{list.Count + 1:00}",
                Kind = EntryKind.Expense,
                Date = today.AddDays(-daysAgo),
                Amount = amount,
                Party = party,
                Original = MoneyEntry.OriginalFor(original, party),
                Category = category,
                Note = note is null ? card : card + ". " + note,
                CompanyId = card == HomesCard ? HomesId : StudioId,
                CardId = card == HomesCard ? "homes-debit" : "studio-cot",
            }, card, receipt));

        Spend(1, 42.80m, "LNER", "Travel", StudioCard, false, "Sam's train to York");
        Spend(1, 418.60m, "Travis Perkins", "Equipment", StudioCard, false, "Timber and fixings");
        // Adobe, Uber and Zoom came in from the card statements and were renamed by bank rules; their bank text is kept.
        Spend(2, 18.99m, "Adobe", "Software and subscriptions", StudioCard, true, original: AdobeText);
        Spend(3, 64.50m, "The Ivy Leeds", "Marketing", StudioCard, false, "Lunch with Ashby and Cole");
        Spend(4, 129.00m, "Screwfix", "Equipment", HomesCard, true, "Site tools");
        Spend(5, 23.40m, "Uber", "Travel", HomesCard, true, original: UberText);
        Spend(6, 11.99m, "Zoom", "Software and subscriptions", StudioCard, true, original: ZoomText);
        Spend(8, 236.00m, "Premier Inn", "Travel", HomesCard, false, "Alex, two nights in London");
        Spend(9, 48.00m, "Instant EV charging", "Travel", HomesCard, true);
        Spend(11, 89.95m, "Fabric House", "Office", StudioCard, true, "Samples");
        Spend(12, 15.00m, "ClickUp", "Software and subscriptions", StudioCard, true);
        Spend(14, 312.40m, "Jewson", "Equipment", HomesCard, true, "Plasterboard");
        Spend(16, 9.60m, "Costa", "Office", StudioCard, true);
        Spend(19, 74.00m, "Royal Mail", "Office", StudioCard, true, "Samples to Ashby and Cole");
        Spend(21, 55.20m, "Shell", "Travel", HomesCard, false, "Fuel");
        Spend(24, 199.00m, "Apple", "Equipment", StudioCard, true, "Keyboard and mouse");
        Spend(27, 32.50m, "Google Workspace", "Software and subscriptions", HomesCard, true);
        // Earlier building materials for Northfield, which is why the timber on the studio's card looks wrong.
        Spend(33, 265.10m, "Travis Perkins", "Equipment", HomesCard, true, "Joists");
        Spend(41, 184.75m, "TRAVISPERKINS.CO.UK", "Equipment", HomesCard, true, "Sand and cement");

        // The week the demo's Friday reconcile covers (to the last Friday, or today on a Friday): receipts missing,
        // Wickes on the studio's card though it is usually Northfield's, Pret brought in as Other (its past spends say
        // Office, so the reconcile sets it, its bank text matched by one of Pret's spellings), Hobbycraft with nothing to go on, and Northfield's office budget nearly used.
        var friday = today.AddDays(-ReconcileDaysAgo(today));
        int Before(int days) => today.DayNumber - friday.AddDays(-days).DayNumber;
        Spend(Before(0), 92.40m, "Viking", "Office", HomesCard, false, "Printer paper and toner");
        Spend(Before(1), 38.75m, "Wickes", "Equipment", StudioCard, true, "Sealant");
        Spend(Before(2), 12.60m, "PRET*A*MANGER LDN", "Other", StudioCard, true);
        Spend(Before(3), 27.30m, "Hobbycraft", "Other", StudioCard, false, "Mood board card");
        Spend(Before(3), 64.20m, "Trainline", "Travel", StudioCard, false, "Sam to Manchester");
        Spend(Before(9), 8.45m, "Pret A Manger", "Office", StudioCard, true);
        Spend(Before(16), 9.10m, "PRET A MANGER 0231 LEEDS", "Office", StudioCard, true);
        Spend(Before(35), 46.00m, "Wickes", "Equipment", HomesCard, true, "Paint");
        Spend(Before(38), 71.25m, "Wickes", "Equipment", HomesCard, true, "Fence panels");
        return list;
    }

    private static List<CalendarEvent> Events(DateOnly today)
    {
        var list = new List<CalendarEvent>();
        void Add(string calendar, string title, int day, int? h = null, int m = 0, int minutes = 60, string? where = null, string? link = null, string? notes = null,
            string? customer = null, string[]? who = null)
        {
            TimeOnly? start = h is null ? null : new TimeOnly(h.Value, m);
            list.Add(new CalendarEvent
            {
                Id = $"demo-e-{list.Count + 1:00}",
                Title = title,
                Date = today.AddDays(day),
                Start = start,
                End = start?.AddMinutes(minutes),
                Location = where,
                JoinLink = link,
                Customer = customer,
                Notes = notes,
                Calendar = calendar,
                Attendees = who ?? [],
            });
        }

        const string Zoom = "https://zoom.us/j/5550100200";
        // Today: Sam's client call runs into a supplier visit, which has no agenda.
        Add("sam", "Call with Ashby and Cole about Plot 6", 0, 9, 30, 60, "Zoom", Zoom, "Agenda: colour boards, snagging, next invoice.", "Ashby and Cole Architects", ["Daniel Ashby"]);
        Add("sam", "Fabric supplier visit", 0, 10, 0, 60, "Mercer Studio, Leeds", who: ["Fabric House"]);
        Add("alex", "Site meeting, Oakridge village hall", 0, 13, 0, 90, "Oakridge Village Hall", notes: "Agenda: groundworks start date, parking.", who: ["Tom Reid", "Graham Hollis"]);
        Add("family", "Ruby: swimming lesson", 0, 16, 30, 45, "Leeds Aquatics Centre");
        // Tomorrow: an online call with nowhere to join, and a meeting nobody is invited to.
        Add("alex", "Planning officer call", 1, 11, 0, 30, "Online", notes: "Agenda: the extension drawings.", who: ["Planning officer, Harrogate council"]);
        Add("sam", "Studio team meeting", 1, 14, 0, 60, "Mercer Studio, Leeds", notes: "Agenda: the month ahead.");
        // Two in-person meetings in different towns with no time to get between them.
        Add("alex", "Site visit, 14 Hollins Road", 2, 9, 0, 60, "14 Hollins Road, Leeds", notes: "Agenda: landscaping sign-off.", who: ["Tom Reid"]);
        Add("alex", "Viewing with Greenway Lettings", 2, 10, 0, 45, "Station Parade, Harrogate", notes: "Agenda: the handover pack.", customer: "Greenway Lettings", who: ["Leah Patel"]);
        Add("sam", "Harbour Lane Cafe: quote follow-up", 3, 15, 0, 30, "Harbour Lane Cafe, Leeds", notes: "Agenda: the lighting plan.", customer: "Harbour Lane Cafe", who: ["Megan Doyle"]);
        Add("family", "Jamie: school inset day", 4);
        Add("alex", "Train to London (07:15 from Leeds)", 5, 7, 15, 140, notes: "Booking LNER-DEMO-4471. Hotel and the drive home still to sort.");
        Add("alex", "Investor lunch", 5, 12, 30, 90, "Covent Garden, London", notes: "Agenda: the Oakridge numbers.", who: ["Northfield's investors"]);
        Add("family", "Grandma Jean's birthday", 9, notes: "Gift still to choose.");
        Add("family", "Parents' evening", 10, 18, 0, 60, "St Anne's Primary");
        // Tomorrow afternoon: a client call with an agenda, so the morning sweep has a brief ready for it.
        Add("alex", "Greenway Lettings: handover review", 1, 15, 30, 45, "Zoom", Zoom, "Agenda: the handover pack for 14 Hollins Road.\nThe turf question on NH-1090.\nKeys and meter readings.",
            "Greenway Lettings", ["Leah Patel", "Tom Reid"]);
        // The weekly Zoom with both of them, on the next two Mondays.
        var toMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        foreach (var week in new[] { 0, 7 })
            Add("sam", "Weekly catch-up with Sam and Alex", toMonday + week, 8, 30, 30, "Zoom", Zoom, "Agenda: done, coming up, needs a decision.", who: ["Sam Mercer", "Alex Mercer"]);
        // People abroad, whose contacts carry their time zone: New York's time shows beside the call, and the one with
        // Sydney falls at 3am for her, which the diary check flags.
        Add("sam", "Call with Hudson Fabrics", 0, 15, 0, 30, "Zoom", Zoom, "Agenda: the spring samples.", who: ["Jordan Blake"]);
        Add("sam", "Showroom catch-up with Harbour Light", 2, 16, 0, 30, "Zoom", Zoom, "Agenda: the lighting range for Plot 6.", who: ["Mia Chen"]);
        return list;
    }

    private static List<DemoMail> Mail(DateTimeOffset now)
    {
        var list = new List<DemoMail>();
        void Add(int hoursAgo, string name, string address, string subject, string body, string group, bool seen = false, bool flagged = false) =>
            list.Add(new DemoMail($"demo-mail-{list.Count + 1:00}", name, address, subject, body, now.AddHours(-hoursAgo), group, seen, flagged));

        Add(1, Sam, "sam@mercerstudio.example", "Train to London next week", "Hi,\n\nCan you book me on the early train to London next Thursday and back the same evening? Standard is fine.\n\nThanks,\nSam", "wants-time", flagged: true);
        Add(2, "Daniel Ashby", "daniel@ashbycole.example", "Snagging list for Plot 6", "Hello,\n\nCould we find an hour next week to go through the snagging list with Sam? Tuesday or Wednesday morning suits us best.\n\nDaniel", "wants-time");
        Add(4, Alex, "alex@northfieldhomes.example", "Dinner with the Hollises", "Hi,\n\nCould you find an evening next week for dinner with Graham and Sue Hollis? Not Wednesday. Somewhere near Harrogate.\n\nThanks,\nAlex", "wants-time");
        Add(3, "Tom Reid", "tom@northfieldhomes.example", "Kitchen supplier: need a decision by Friday", "Alex,\n\nThe two kitchen quotes for Hollins Road are attached. The cheaper one has a six-week lead time. I need a yes on one of them by Friday to hold the slot.\n\nTom", "decision", flagged: true);
        Add(5, "Leah Patel", "leah@greenway.example", "Query on invoice NH-1090", "Hi,\n\nBefore we pay NH-1090, can you confirm whether the landscaping figure includes the turf for the back garden?\n\nThanks,\nLeah", "wants-money");
        Add(6, "Hannah Lowe", "hannah@loweandpartners.example", "Missing receipts for last month", "Hi,\n\nI'm closing the month for both companies and I'm still missing receipts for a few card spends, including LNER, The Ivy and Premier Inn. Could you send them over by Wednesday?\n\nHannah", "wants-money");
        Add(8, "St Anne's Primary", "office@stannes.example", "Inset day reminder", "Dear parents,\n\nA reminder that school is closed to pupils for staff training this week. After-school club will not run.\n\nSt Anne's Primary", "family");
        Add(9, "Leeds Aquatics Centre", "bookings@leedsaquatics.example", "Ruby's swimming: new term dates", "Hello,\n\nThe spring term of lessons starts after half term. Please confirm Ruby's place by the end of the month.", "family", seen: true);
        Add(20, "Graham Hollis", "clerk@oakridgepc.example", "Village hall extension: can Alex present to the council?", "Dear Alex,\n\nThe council meets on the first Tuesday of next month. Would you be able to present the extension plans for twenty minutes at 7pm?\n\nGraham Hollis, Parish Clerk", "decision");
        Add(26, "LNER", "tickets@lner.example", "Your booking LNER-DEMO-4471", "Booking confirmed.\n\nLeeds to London King's Cross, 07:15, Coach C seat 22.\nReturn: open.\n\nThis is a demo booking.", "fyi", seen: true);
        Add(30, "Capital on Tap", "statements@capitalontap.example", "Your statement is ready", "Your monthly statement for the Mercer Studio card is ready to view. 17 transactions this month.", "fyi", seen: true);
        Add(34, "Megan Doyle", "megan@harbourlane.example", "Re: Front room refit quote", "Thanks for the quote. We're keen but would like to talk through the lighting plan before we say yes. Is Sam free one afternoon this week?", "wants-time");
        // A long conversation to summarise: the Plot 6 show flat's furniture, between Daniel, Priya and Sam.
        Add(62, "Daniel Ashby", "daniel@ashbycole.example", "Plot 6 show flat: furniture delivery",
            "Hi all,\n\nThe furniture for the Plot 6 show flat can come on Tuesday or Thursday next week. Which day suits you? We need to confirm with the van company by Friday.\n\nDaniel", "wants-time", seen: true);
        Add(50, "Priya Shah", "priya@mercerstudio.example", "Re: Plot 6 show flat: furniture delivery",
            "Thursday is better for the studio, as the rugs arrive on Wednesday. Could someone check the lift is booked for the morning?\n\nPriya", "wants-time", seen: true);
        Add(28, Sam, "sam@mercerstudio.example", "Re: Plot 6 show flat: furniture delivery",
            "Agreed, let's go with Thursday. Can you also send me the photographer's quote before the 12th?\n\nSam", "wants-time", seen: true);
        Add(4, "Daniel Ashby", "daniel@ashbycole.example", "Re: Plot 6 show flat: furniture delivery",
            "Thursday is confirmed with the van company and the lift is booked from 9am. I still need the code for the side gate. Can you send it over by end of the day?\n\nDaniel", "wants-time");
        Add(2, "Megan Doyle", "megan@harbourlane.example", "Re: Lighting plan call", "Hi Eddie,\n\nThe second one works for us. See you then.\n\nMegan", "wants-time", seen: true);
        Add(48, "Instant EV charging", "receipts@instantev.example", "Charging receipt", "Thanks for charging with us. 38.4 kWh at Wetherby services.", "fyi", seen: true);
        // Two receipts the morning sweep matches to card spends: The Ivy's for certain (amount, day and shop), the
        // timber order from a sender it can't tie to Travis Perkins, so it is left to check.
        list.Add(new DemoMail($"demo-mail-{list.Count + 1:00}", "The Ivy Leeds", "receipts@theivyleeds.example", "Your receipt from The Ivy Leeds",
            "Thank you for dining with us.\n\nTotal paid: £64.50 by card.\n\nYour receipt is attached.", now.AddHours(-70), "fyi", Seen: true)
        {
            AttachmentName = "Receipt-IVY-20931.pdf", AttachmentText = "The Ivy Leeds. Receipt 20931. Lunch for 2. Total £64.50. Paid by card.",
        });
        list.Add(new DemoMail($"demo-mail-{list.Count + 1:00}", "TP Online", "noreply@tp-online.example", "Your order confirmation",
            "Order TP-88214: timber and fixings, for delivery to 14 Hollins Road.\n\nOrder total: £418.60\n\nYour invoice is attached.", now.AddHours(-20), "fyi", Seen: true)
        {
            AttachmentName = "Invoice-TP-88214.pdf", AttachmentText = "Invoice TP-88214. Timber and fixings. Total £418.60.",
        });
        return list;
    }

    // What the assistant sent lately: two questions gone quiet, one answered, and one that asked nothing.
    private static List<DemoSentMail> SentMail(DateTimeOffset now) =>
    [
        new("demo-sent-01", "Daniel Ashby", "daniel@ashbycole.example", "Plot 6: which colour board?",
            "Hi Daniel,\n\nCould you let me know which of the two colour boards you'd like for the Plot 6 show flat? Sam would like to order the fabrics this week.\n\nThanks,\nEddie",
            now.AddHours(-5 * 24 - 2)),
        new("demo-sent-02", "Oakwood Dental", "reception@oakwooddental.example", "Noah's check-up: can we move it?",
            "Hello,\n\nCould Noah's check-up be moved to a Friday afternoon? Please let me know which dates you have.\n\nKind regards,\nEddie",
            now.AddHours(-4 * 24 - 1)),
        new("demo-sent-03", "Megan Doyle", "megan@harbourlane.example", "Front room refit quote",
            "Hi Megan,\n\nHere is Sam's quote for the front room. Could you let us know if you'd like to go ahead?\n\nEddie",
            now.AddHours(-3 * 24 - 4)),
        new("demo-sent-04", "Hannah Lowe", "hannah@loweandpartners.example", "October receipts",
            "Hi Hannah,\n\nHere are the receipts for October for both companies.\n\nEddie", now.AddHours(-6 * 24)),
    ];

    private static List<Project> Projects() =>
    [
        new() { Id = "demo-proj-studio", Name = "Mercer Studio admin", Notes = "Everything for Sam and the studio that isn't a client job." },
        new() { Id = "demo-proj-homes", Name = "Northfield Homes admin", Notes = "Everything for Alex and Northfield Homes that isn't on site." },
        new() { Id = "demo-proj-family", Name = "Family", Notes = "School, clubs, birthdays and the house." },
        new() { Id = "demo-proj-harbour", Name = "Harbour Lane Cafe refit", ClientId = "demo-harbour" },
    ];

    private static List<ProjectTask> Tasks(DateOnly today)
    {
        var list = new List<ProjectTask>();
        // Each task is for one of the people the assistant works for, and belongs to a company (none for the family).
        void Add(string project, string title, int? due, string tag, TaskPriority priority = TaskPriority.Normal, bool done = false,
            string? waitingFor = null, int waitingDays = 0, int? minutes = null) =>
            list.Add(new ProjectTask
            {
                Id = $"demo-t-{list.Count + 1:00}",
                ProjectId = project,
                Title = title,
                Due = due is null ? null : today.AddDays(due.Value),
                For = tag == Studio ? "sam" : tag == Homes ? "alex" : "family",
                CompanyId = tag == Studio ? StudioId : tag == Homes ? HomesId : null,
                Priority = priority,
                Done = done,
                WaitingFor = waitingFor,
                WaitingSince = waitingFor is null ? null : today.AddDays(-waitingDays),
                Minutes = minutes,
                Order = list.Count,
            });

        Add("demo-proj-studio", "Book Sam's train to London", 1, Studio, TaskPriority.High, minutes: 20);
        Add("demo-proj-studio", "Find a time for the Plot 6 snagging walk-round", 2, Studio);
        Add("demo-proj-studio", "Send receipts to Hannah", 3, Studio);
        Add("demo-proj-studio", "Signed LNER refund form", 6, Studio, waitingFor: "LNER customer services", waitingDays: 5);
        Add("demo-proj-studio", "Friday reconcile", (5 - (int)today.DayOfWeek + 7) % 7, Studio);
        Add("demo-proj-homes", "Get Alex's decision on the kitchen supplier", 3, Homes, TaskPriority.High, waitingFor: "Alex Mercer", waitingDays: 1);
        Add("demo-proj-homes", "Answer Greenway's query on NH-1090", 1, Homes, minutes: 15);
        list[^1] = list[^1] with { ClientId = "demo-greenway" };
        Add("demo-proj-homes", "Add a Zoom link to the planning officer call", 0, Homes);
        Add("demo-proj-homes", "Hotel and drive home for Alex's London trip", 4, Homes, minutes: 45);
        Add("demo-proj-homes", "Move the Leeds-Harrogate meetings so there's time to travel", 1, Homes);
        Add("demo-proj-family", "Childcare for Jamie on inset day", 3, Family, TaskPriority.High);
        Add("demo-proj-family", "Confirm Ruby's swimming place", 7, Family);
        Add("demo-proj-family", "Choose and order Grandma Jean's present", 6, Family);
        Add("demo-proj-harbour", "Set up a call about the lighting plan", 2, Studio);
        Add("demo-proj-harbour", "Order fabric samples", null, Studio, done: true);
        // Done this week, for Sam's and Alex's lists.
        Add("demo-proj-studio", "Renew the studio's contents insurance", null, Studio, done: true);
        Add("demo-proj-homes", "Send Oakridge the revised drawings", null, Homes, done: true);
        return list;
    }

    private static List<TaskItem> Todos(DateOnly today, DateTimeOffset now) =>
    [
        new() { Id = "demo-todo-1", Title = "Morning sweep: mail, diary, card spends", Due = today, Created = now },
        new() { Id = "demo-todo-3", Title = "Renew Alex's railcard", Due = today.AddDays(4), For = "alex", Created = now },
        new() { Id = "demo-todo-2", Title = "Weekly agenda for Monday's Zoom", Due = today.AddDays(2), Created = now },
    ];

}

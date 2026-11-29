using Clerkwell.Core.Projects;

namespace Clerkwell.Core.People;

/// <summary>
/// One of the companies the assistant works for. Tasks, and later quotes, invoices, bills and spends, belong to one.
/// Step 8 gives each its own Xero organisation, numbering, branding, mailbox, currency and VAT.
/// </summary>
public sealed record Company(string Id, string Name, string Colour);

public sealed record CompanySettings
{
    public IReadOnlyList<Company> Companies { get; init; } = [];
}

/// <summary>
/// The people and companies on tasks: their names and colours, what a filter keeps, and the choices offered.
/// </summary>
public static class WhoFor
{
    /// <summary>The colours offered for a person or company: the mail category colours, which are the person's own pick.</summary>
    public static readonly IReadOnlyList<string> Colours = ["blue", "green", "purple", "orange", "pink", "teal", "indigo", "yellow", "brown", "grey"];

    public static string NewId(string name)
    {
        var key = new string([.. name.ToLowerInvariant().Where(char.IsLetterOrDigit)]);
        return key.Length > 0 ? key : "id" + Guid.NewGuid().ToString("N")[..6];
    }

    /// <summary>An id not used yet: "sam", then "sam2".</summary>
    public static string FreeId(string name, IEnumerable<string> taken)
    {
        var used = new HashSet<string>(taken, StringComparer.Ordinal);
        var id = NewId(name);
        var free = id;
        for (var n = 2; used.Contains(free); n++)
            free = id + n;
        return free;
    }

    /// <summary>The next colour not yet used, going round when all are.</summary>
    public static string NextColour(IEnumerable<string> used)
    {
        var taken = used.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Colours.FirstOrDefault(c => !taken.Contains(c)) ?? Colours[taken.Count % Colours.Count];
    }

    /// <summary>
    /// Whether a task passes the For and Company filters: null lets everything through; <see cref="Nobody"/> keeps
    /// only those with none.
    /// </summary>
    public static bool Passes(string? taskFor, string? taskCompany, string? filterFor, string? filterCompany) =>
        Pass(taskFor, filterFor) && Pass(taskCompany, filterCompany);

    /// <summary>The filter value for "for nobody" or "no company".</summary>
    public const string Nobody = "";

    private static bool Pass(string? value, string? filter) =>
        filter is null || (filter == Nobody ? value is null : value == filter);

    public static Principal? Person(TeamSettings team, string? id) => id is null ? null : team.People.FirstOrDefault(p => p.Id == id);

    public static Company? Of(CompanySettings companies, string? id) => id is null ? null : companies.Companies.FirstOrDefault(c => c.Id == id);
}

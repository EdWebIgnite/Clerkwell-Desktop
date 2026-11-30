using System.Globalization;
using System.Text.Json.Nodes;

namespace Clerkwell.Core.Clients;

/// <summary>A contact as Google's People API gave it: where it is, its version, when it last changed and the person in it.</summary>
public sealed record GoogleContact(string ResourceName, string? Etag, DateTimeOffset Updated, Person Person, bool Deleted = false);

/// <summary>A Clerkwell person and the Google contact it is kept in step with, as both stood after the last sync.</summary>
/// <param name="PersonId">The person here.</param>
/// <param name="LocalChanged">The person's <see cref="Person.Changed"/> after the last sync, so a later change here shows.</param>
/// <param name="RemoteUpdated">Google's update time after the last sync, so a later change there shows.</param>
/// <param name="Etag">Google's version, which an update must send back.</param>
public sealed record ContactLink(string PersonId, DateTimeOffset LocalChanged, DateTimeOffset RemoteUpdated, string? Etag);

/// <summary>Where the sync with Google Contacts stands on this PC: Google's sync token and each link.</summary>
public sealed record GoogleContactSyncState
{
    /// <summary>Google's token for "changes since"; null before the first sync, or after Google lets it expire.</summary>
    public string? SyncToken { get; init; }

    /// <summary>Each linked contact by Google's resource name ("people/c123").</summary>
    public IReadOnlyDictionary<string, ContactLink> Links { get; init; } = new Dictionary<string, ContactLink>();

    public DateTimeOffset? LastSync { get; init; }

    /// <summary>The last sync's list of what changed, for Settings to show.</summary>
    public IReadOnlyList<string> LastChanges { get; init; } = [];
}

/// <summary>What one sync does, worked out before anything is written, and the lines that say so.</summary>
public sealed record ContactSyncPlan
{
    /// <summary>People to save here, each with the Google contact it now matches.</summary>
    public IReadOnlyList<(Person Person, GoogleContact Remote)> SaveHere { get; init; } = [];
    public IReadOnlyList<(string PersonId, string ResourceName)> DeleteHere { get; init; } = [];
    public IReadOnlyList<Person> CreateThere { get; init; } = [];
    public IReadOnlyList<(Person Person, string ResourceName, string? Etag)> UpdateThere { get; init; } = [];
    public IReadOnlyList<string> DeleteThere { get; init; } = [];

    /// <summary>Links made without anything to write (first sync: the same person on both sides already).</summary>
    public IReadOnlyList<(string ResourceName, ContactLink Link)> Linked { get; init; } = [];

    /// <summary>One line per change, for "Synced N changes" and the log.</summary>
    public IReadOnlyList<string> Log { get; init; } = [];

    public int Count => SaveHere.Count + DeleteHere.Count + CreateThere.Count + UpdateThere.Count + DeleteThere.Count;
}

/// <summary>
/// Keeping Contacts and the PA's Google Contacts in step (People API). Google gets the name, emails, phones,
/// company and role, birthday and notes; what only Clerkwell knows (things to remember, keep in touch, their
/// assistant, the client they're with, groups) stays here and is never overwritten by Google. The rules:
/// the newest change wins, and says so in the log; nothing is deleted on either side unless the other side's
/// delete was seen (Google reported it, or a person linked last time is gone from here); the first sync matches
/// people by email before making anyone new.
/// </summary>
public static class GoogleContacts
{
    /// <summary>The fields Clerkwell reads and writes on a Google contact (personFields and updatePersonFields).</summary>
    public const string Fields = "names,emailAddresses,phoneNumbers,organizations,birthdays,biographies,metadata";

    /// <summary>One contact from Google's list (connections.list), as a person here; null for one that can't be.</summary>
    public static GoogleContact? Read(JsonNode? node, DateTimeOffset now)
    {
        if (node is not JsonObject p || (string?)p["resourceName"] is not { Length: > 0 } resource)
            return null;
        var metadata = p["metadata"] as JsonObject;
        var deleted = (bool?)metadata?["deleted"] == true;
        var updated = (metadata?["sources"] as JsonArray)?.OfType<JsonObject>()
            .Where(s => (string?)s["type"] == "CONTACT")
            .Select(s => DateTimeOffset.TryParse((string?)s["updateTime"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t) ? t : (DateTimeOffset?)null)
            .FirstOrDefault(t => t is not null) ?? now;
        var name = First(p["names"], "displayName") ?? JoinName(p["names"]) ?? First(p["emailAddresses"], "value") ?? "";
        var org = (p["organizations"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault();
        var person = new Person
        {
            Id = "",
            Name = name.Trim(),
            Emails = Ways(p["emailAddresses"], ContactRules.EmailLabels),
            Phones = Ways(p["phoneNumbers"], ContactRules.PhoneLabels),
            Company = Blank((string?)org?["name"]),
            Role = Blank((string?)org?["title"]),
            Notes = Blank(First(p["biographies"], "value")),
            Birthday = ReadBirthday(p["birthdays"]),
        };
        return new GoogleContact(resource, (string?)p["etag"], updated, person, deleted);
    }

    /// <summary>A person as the body Google's createContact and updateContact take. Fields left empty are sent empty, so they are cleared there too.</summary>
    public static JsonObject Write(Person person, string? etag = null)
    {
        var body = new JsonObject
        {
            ["names"] = new JsonArray(NameParts(person.Name)),
            ["emailAddresses"] = new JsonArray([.. person.Emails.Select(e => (JsonNode)new JsonObject { ["value"] = e.Value, ["type"] = e.Label.ToLowerInvariant() })]),
            ["phoneNumbers"] = new JsonArray([.. person.Phones.Select(e => (JsonNode)new JsonObject { ["value"] = e.Value, ["type"] = e.Label.ToLowerInvariant() })]),
            ["organizations"] = person.Company is null && person.Role is null ? new JsonArray()
                : new JsonArray(new JsonObject { ["name"] = person.Company, ["title"] = person.Role }),
            ["biographies"] = person.Notes is { Length: > 0 } notes ? new JsonArray(new JsonObject { ["value"] = notes, ["contentType"] = "TEXT_PLAIN" }) : new JsonArray(),
            ["birthdays"] = person.Birthday is { } b
                ? new JsonArray(new JsonObject { ["date"] = b.Year is { } y ? new JsonObject { ["year"] = y, ["month"] = b.Month, ["day"] = b.Day } : new JsonObject { ["month"] = b.Month, ["day"] = b.Day } })
                : new JsonArray(),
        };
        if (etag is not null)
            body["etag"] = etag;
        return body;
    }

    /// <summary>
    /// A person here with what Google has: Google's fields taken, what only Clerkwell keeps left as it was.
    /// </summary>
    public static Person Merge(Person here, Person fromGoogle) => here with
    {
        Name = fromGoogle.Name.Length > 0 ? fromGoogle.Name : here.Name,
        Emails = fromGoogle.Emails,
        Phones = fromGoogle.Phones,
        Company = fromGoogle.Company,
        Role = fromGoogle.Role,
        Notes = fromGoogle.Notes,
        Birthday = fromGoogle.Birthday,
    };

    /// <summary>Whether the fields Google holds are the same on both, so nothing needs writing.</summary>
    public static bool Same(Person a, Person b) =>
        a.Name.Trim() == b.Name.Trim() && a.Company == b.Company && a.Role == b.Role && (a.Notes ?? "") == (b.Notes ?? "") && a.Birthday == b.Birthday
        && a.Emails.Select(e => e.Value.ToLowerInvariant()).SequenceEqual(b.Emails.Select(e => e.Value.ToLowerInvariant()))
        && a.Phones.Select(p => p.Value).SequenceEqual(b.Phones.Select(p => p.Value));

    /// <summary>
    /// Works out one sync. <paramref name="remote"/> is every contact (a full read: one missing has been deleted
    /// there) or only what changed since the sync token (<paramref name="full"/> false: deletes come marked).
    /// </summary>
    public static ContactSyncPlan Plan(IReadOnlyList<Person> here, IReadOnlyList<GoogleContact> remote, GoogleContactSyncState state, bool full)
    {
        var people = here.ToDictionary(p => p.Id);
        var links = state.Links;
        var linkedIds = links.Values.Select(l => l.PersonId).ToHashSet();
        var save = new List<(Person, GoogleContact)>();
        var deleteHere = new List<(string, string)>();
        var create = new List<Person>();
        var update = new List<(Person, string, string?)>();
        var deleteThere = new List<string>();
        var linked = new List<(string, ContactLink)>();
        var log = new List<string>();
        var claimed = new HashSet<string>();
        var seen = new HashSet<string>();

        // A full read that no longer has a linked contact: Google deleted it.
        var incoming = remote.ToList();
        if (full)
        {
            var there = remote.Select(r => r.ResourceName).ToHashSet();
            incoming.AddRange(links.Keys.Where(k => !there.Contains(k))
                .Select(k => new GoogleContact(k, null, DateTimeOffset.MinValue, new Person { Id = "", Name = "" }, Deleted: true)));
        }

        foreach (var r in incoming)
        {
            seen.Add(r.ResourceName);
            links.TryGetValue(r.ResourceName, out var link);
            var mine = link is not null ? people.GetValueOrDefault(link.PersonId) : null;
            if (r.Deleted)
            {
                if (link is null || mine is null)
                    continue;
                if (mine.Changed > link.LocalChanged)
                {
                    create.Add(mine);
                    claimed.Add(mine.Id);
                    log.Add($"{mine.Name} was deleted in Google but changed here since, so it goes back to Google.");
                }
                else
                {
                    deleteHere.Add((mine.Id, r.ResourceName));
                    claimed.Add(mine.Id);
                    log.Add($"Removed {mine.Name}: deleted in Google.");
                }
                continue;
            }
            if (link is not null)
            {
                if (mine is null)
                {
                    // Gone from here since the last sync: deleted here, unless Google changed it since.
                    if (r.Updated > link.RemoteUpdated)
                    {
                        save.Add((r.Person with { Id = Person.NewId() }, r));
                        log.Add($"{r.Person.Name} was deleted here but changed in Google since, so it's back.");
                    }
                    else
                    {
                        deleteThere.Add(r.ResourceName);
                        log.Add($"Removed {r.Person.Name} from Google: deleted here.");
                    }
                    continue;
                }
                claimed.Add(mine.Id);
                var changedHere = mine.Changed > link.LocalChanged;
                var changedThere = r.Updated > link.RemoteUpdated;
                if (changedThere && (!changedHere || r.Updated >= mine.Changed))
                {
                    if (!Same(mine, r.Person))
                    {
                        save.Add((Merge(mine, r.Person), r));
                        log.Add(changedHere ? $"{mine.Name}: changed on both, Google's is newer and was kept." : $"Updated {mine.Name} from Google.");
                    }
                    else
                        linked.Add((r.ResourceName, link with { RemoteUpdated = r.Updated, Etag = r.Etag }));
                }
                else if (changedHere)
                {
                    update.Add((mine, r.ResourceName, r.Etag ?? link.Etag));
                    log.Add(changedThere ? $"{mine.Name}: changed on both, this PC's is newer and went to Google." : $"Updated {mine.Name} in Google.");
                }
                continue;
            }
            // Not linked yet: the same person here (by email) is linked, else they are new here.
            var match = Match(here, r.Person, linkedIds, claimed);
            if (match is not null)
            {
                claimed.Add(match.Id);
                if (Same(match, r.Person))
                    linked.Add((r.ResourceName, new ContactLink(match.Id, match.Changed, r.Updated, r.Etag)));
                else if (r.Updated >= match.Changed)
                {
                    save.Add((Merge(match, r.Person), r));
                    log.Add($"Matched {match.Name} by email and took Google's details, which are newer.");
                }
                else
                {
                    linked.Add((r.ResourceName, new ContactLink(match.Id, DateTimeOffset.MinValue, r.Updated, r.Etag)));
                    update.Add((match, r.ResourceName, r.Etag));
                    log.Add($"Matched {match.Name} by email and sent this PC's details, which are newer.");
                }
                continue;
            }
            if (r.Person.Name.Length == 0 && r.Person.Emails.Count == 0)
                continue;
            save.Add((r.Person with { Id = Person.NewId() }, r));
            log.Add($"Added {r.Person.Name} from Google.");
        }

        foreach (var (resource, link) in links)
        {
            if (seen.Contains(resource))
                continue;
            if (!people.TryGetValue(link.PersonId, out var mine))
            {
                deleteThere.Add(resource);
                log.Add("Removed a contact from Google: deleted here.");
            }
            else if (mine.Changed > link.LocalChanged)
            {
                claimed.Add(mine.Id);
                update.Add((mine, resource, link.Etag));
                log.Add($"Updated {mine.Name} in Google.");
            }
            else
                claimed.Add(mine.Id);
        }

        foreach (var person in here.Where(p => !linkedIds.Contains(p.Id) && !claimed.Contains(p.Id)))
        {
            create.Add(person);
            log.Add($"Added {person.Name} to Google.");
        }

        return new ContactSyncPlan
        {
            SaveHere = save, DeleteHere = deleteHere, CreateThere = create, UpdateThere = update, DeleteThere = deleteThere, Linked = linked, Log = log,
        };
    }

    /// <summary>The person here with an email the Google contact has, not linked to anyone else yet.</summary>
    private static Person? Match(IReadOnlyList<Person> here, Person google, HashSet<string> linkedIds, HashSet<string> claimed)
    {
        var emails = google.Emails.Select(e => e.Value.Trim()).Where(e => e.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return emails.Count == 0 ? null
            : here.FirstOrDefault(p => !linkedIds.Contains(p.Id) && !claimed.Contains(p.Id) && p.Emails.Any(e => emails.Contains(e.Value.Trim())));
    }

    private static JsonObject NameParts(string name)
    {
        var trimmed = name.Trim();
        var space = trimmed.LastIndexOf(' ');
        return space < 0
            ? new JsonObject { ["givenName"] = trimmed }
            : new JsonObject { ["givenName"] = trimmed[..space], ["familyName"] = trimmed[(space + 1)..] };
    }

    private static string? First(JsonNode? list, string field) =>
        (list as JsonArray)?.OfType<JsonObject>().Select(o => (string?)o[field]).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    private static string? JoinName(JsonNode? names) =>
        (names as JsonArray)?.OfType<JsonObject>().Select(n => string.Join(' ', new[] { (string?)n["givenName"], (string?)n["familyName"] }.Where(x => !string.IsNullOrWhiteSpace(x))))
            .FirstOrDefault(n => n.Length > 0);

    private static IReadOnlyList<ContactWay> Ways(JsonNode? list, IReadOnlyList<string> labels) =>
        [.. (list as JsonArray ?? []).OfType<JsonObject>()
            .Select(o => (Value: ((string?)o["value"] ?? "").Trim(), Type: (string?)o["type"] ?? (string?)o["formattedType"] ?? ""))
            .Where(w => w.Value.Length > 0)
            .Select(w => new ContactWay(labels.FirstOrDefault(l => l.Equals(w.Type, StringComparison.OrdinalIgnoreCase)) ?? labels[^1], w.Value))];

    private static Birthday? ReadBirthday(JsonNode? list)
    {
        var date = (list as JsonArray)?.OfType<JsonObject>().Select(b => b["date"] as JsonObject).FirstOrDefault(d => d is not null);
        return date is not null && (int?)date["day"] is { } day and > 0 && (int?)date["month"] is { } month and > 0
            ? new Birthday(day, month, (int?)date["year"] is { } y and > 0 ? y : null)
            : null;
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

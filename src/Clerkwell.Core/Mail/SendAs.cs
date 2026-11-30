using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Clerkwell.Core.Mail;

/// <summary>
/// An address a mailbox may send as besides its own: on Gmail, a verified "Send mail as" address such as the
/// person worked for (Sam's own address, once Sam has let the PA send as them). Mail then goes from the PA's own
/// mailbox with this address in From, which Gmail allows only once the address is verified.
/// </summary>
/// <param name="Address">The address mail goes from.</param>
/// <param name="Name">The name people see, e.g. "Sam Mercer".</param>
public sealed record SendAsAddress(string Address, string Name)
{
    /// <summary>The signature under mail sent as this address; null to use none.</summary>
    public string? Signature { get; init; }

    /// <summary>The person worked for this address is (<c>Principal.Id</c>), so a draft for them goes as them.</summary>
    public string? PersonId { get; init; }

    /// <summary>Read from Gmail's settings, rather than typed by the person.</summary>
    public bool FromGmail { get; init; }
}

/// <summary>One line in compose's From list: the mailbox's own address (<see cref="Alias"/> null) or one it sends as.</summary>
public sealed record SendAsChoice(SendAsAddress? Alias, string Label)
{
    public override string ToString() => Label;
}

/// <summary>The rules for sending as someone: what compose offers, which one a draft starts with, and Gmail's list read in.</summary>
public static partial class SendAs
{
    /// <summary>What compose's From offers for a mailbox: its own address first, then each address it sends as.</summary>
    public static IReadOnlyList<SendAsChoice> Choices(MailAccount account) =>
        [new SendAsChoice(null, Label(account.DisplayName, account.Address)),
         .. account.SendAs.Select(a => new SendAsChoice(a, Label(a.Name, a.Address) + " (sent by you)"))];

    private static string Label(string name, string address) => string.IsNullOrWhiteSpace(name) ? address : $"{name.Trim()} <{address}>";

    /// <summary>
    /// The address a mail starts out going from. A reply goes from the address the mail was sent to, when the
    /// mailbox can send as it (mail to Sam answered as Sam); otherwise a draft made for someone worked for goes as
    /// them; otherwise from the mailbox's own address (null).
    /// </summary>
    public static SendAsAddress? Pick(MailAccount account, string? forPerson, IEnumerable<MailPerson>? sentTo = null)
    {
        var to = (sentTo ?? []).Select(p => p.Address).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (to.Contains(account.Address))
            return null;
        return account.SendAs.FirstOrDefault(a => to.Contains(a.Address))
            ?? (forPerson is { Length: > 0 } ? account.SendAs.FirstOrDefault(a => a.PersonId == forPerson) : null);
    }

    /// <summary>The person a mail is from, as it goes: the address sent as, or the mailbox's own.</summary>
    public static MailPerson From(MailAccount account, SendAsAddress? alias) =>
        alias is null
            ? new MailPerson(string.IsNullOrWhiteSpace(account.DisplayName) ? null : account.DisplayName, account.Address)
            : new MailPerson(string.IsNullOrWhiteSpace(alias.Name) ? null : alias.Name, alias.Address);

    /// <summary>What's wrong with an address typed to send as, or null when it can be added.</summary>
    public static string? Check(MailAccount account, string address)
    {
        var typed = address.Trim();
        if (!Addresses.LooksValid(typed))
            return "That doesn't look like an email address.";
        if (typed.Equals(account.Address, StringComparison.OrdinalIgnoreCase))
            return "That's this mailbox's own address.";
        if (account.SendAs.Any(a => a.Address.Equals(typed, StringComparison.OrdinalIgnoreCase)))
            return "That address is already on the list.";
        return null;
    }

    /// <summary>
    /// Gmail's send-as list (users.settings.sendAs.list) as addresses to send as: the mailbox's own address is left
    /// out, and so is any address Gmail hasn't verified yet, as Gmail would put the mailbox's own address in From.
    /// </summary>
    public static IReadOnlyList<SendAsAddress> FromGmail(JsonNode? reply, string ownAddress) =>
        [.. (reply?["sendAs"] as JsonArray ?? []).OfType<JsonObject>()
            .Where(s => (bool?)s["isPrimary"] != true)
            .Where(s => (string?)s["verificationStatus"] is null or "accepted")
            .Select(s => (Address: ((string?)s["sendAsEmail"] ?? "").Trim(), Item: s))
            .Where(s => Addresses.LooksValid(s.Address) && !s.Address.Equals(ownAddress, StringComparison.OrdinalIgnoreCase))
            .Select(s => new SendAsAddress(s.Address.ToLowerInvariant(), ((string?)s.Item["displayName"] ?? "").Trim())
            {
                Signature = SignatureText((string?)s.Item["signature"]),
                FromGmail = true,
            })];

    /// <summary>
    /// Gmail's list read again, laid over the one kept: what Gmail has comes first, keeping the person and a typed
    /// signature already given to it; addresses the person typed stay; ones read from Gmail before and gone there now go.
    /// </summary>
    public static IReadOnlyList<SendAsAddress> Merge(IReadOnlyList<SendAsAddress> kept, IReadOnlyList<SendAsAddress> read)
    {
        var before = kept.ToDictionary(a => a.Address, StringComparer.OrdinalIgnoreCase);
        var merged = read.Select(r => before.TryGetValue(r.Address, out var k)
            ? r with { PersonId = k.PersonId ?? r.PersonId, Signature = k.FromGmail ? r.Signature : k.Signature ?? r.Signature }
            : r).ToList();
        merged.AddRange(kept.Where(k => !k.FromGmail && merged.All(m => !m.Address.Equals(k.Address, StringComparison.OrdinalIgnoreCase))));
        return merged;
    }

    /// <summary>Gives each address the person worked for whose address it is, unless it already has someone.</summary>
    public static IReadOnlyList<SendAsAddress> MatchPeople(IReadOnlyList<SendAsAddress> aliases, IEnumerable<(string Id, string? Email)> people)
    {
        var byEmail = people.Where(p => p.Email is { Length: > 0 })
            .GroupBy(p => p.Email!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
        return [.. aliases.Select(a => a.PersonId is null && byEmail.TryGetValue(a.Address, out var id) ? a with { PersonId = id } : a)];
    }

    /// <summary>Gmail keeps signatures as HTML; Clerkwell's are plain text, a line each.</summary>
    public static string? SignatureText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return null;
        var text = LineBreaks().Replace(html, "\n");
        text = Tags().Replace(text, "");
        text = WebUtility.HtmlDecode(text).Replace(' ', ' ');
        var lines = text.Split('\n').Select(l => l.TrimEnd()).ToList();
        var joined = string.Join('\n', lines).Trim('\n', ' ');
        return joined.Length == 0 ? null : joined;
    }

    [GeneratedRegex(@"<br\s*/?>|</(div|p|li|tr)>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreaks();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}

using System.Text.Json.Nodes;
using Clerkwell.Core.Clients;

namespace Clerkwell.Services.Google;

/// <summary>
/// The PA's Google Contacts through the People API: the connections list (all of it, or only what changed since
/// a sync token), and creating, changing and deleting one contact. The rules for what goes where are in
/// <see cref="GoogleContacts"/>; this only talks to Google.
/// </summary>
public sealed class GoogleContactsApi(GoogleAccountSession account, TimeProvider? clock = null)
{
    private const string Api = "https://people.googleapis.com/v1/";
    private readonly TimeProvider clock = clock ?? TimeProvider.System;

    /// <summary>
    /// The contacts: every one when <paramref name="syncToken"/> is null, else only what changed since (deletes
    /// marked). Gives the token for next time. A token Google no longer takes (410) comes back as
    /// <see cref="GoogleException"/> with status 410, and the caller reads everything again.
    /// </summary>
    public async Task<(IReadOnlyList<GoogleContact> Contacts, string? NextSyncToken)> ListAsync(string? syncToken, CancellationToken cancel)
    {
        var found = new List<GoogleContact>();
        string? page = null, next = null;
        do
        {
            var path = $"people/me/connections?personFields={GoogleContacts.Fields}&pageSize=500&requestSyncToken=true"
                + (syncToken is null ? "" : "&syncToken=" + Uri.EscapeDataString(syncToken))
                + (page is null ? "" : "&pageToken=" + Uri.EscapeDataString(page));
            var reply = await account.SendAsync(HttpMethod.Get, new Uri(Api + path), null, cancel);
            found.AddRange((reply["connections"] as JsonArray ?? []).Select(c => GoogleContacts.Read(c, clock.GetUtcNow())).OfType<GoogleContact>());
            page = (string?)reply["nextPageToken"];
            next = (string?)reply["nextSyncToken"] ?? next;
        }
        while (page is not null && found.Count < 20_000);
        return (found, next);
    }

    public async Task<GoogleContact?> CreateAsync(Person person, CancellationToken cancel) =>
        GoogleContacts.Read(await account.SendAsync(HttpMethod.Post, new Uri(Api + $"people:createContact?personFields={GoogleContacts.Fields}"), GoogleContacts.Write(person), cancel), clock.GetUtcNow());

    public async Task<GoogleContact?> UpdateAsync(string resourceName, Person person, string? etag, CancellationToken cancel) =>
        GoogleContacts.Read(await account.SendAsync(HttpMethod.Patch,
            new Uri(Api + $"{resourceName}:updateContact?updatePersonFields=names,emailAddresses,phoneNumbers,organizations,birthdays,biographies&personFields={GoogleContacts.Fields}"),
            GoogleContacts.Write(person, etag), cancel), clock.GetUtcNow());

    public Task DeleteAsync(string resourceName, CancellationToken cancel) =>
        account.SendAsync(HttpMethod.Delete, new Uri(Api + $"{resourceName}:deleteContact"), null, cancel);
}

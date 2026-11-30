using Clerkwell.Core.Clients;

namespace Clerkwell.Services.Google;

/// <summary>What one contacts sync did: how many changes, a line each, and a problem if it stopped part way.</summary>
public sealed record ContactSyncResult(int Changes, IReadOnlyList<string> Lines, string? Problem = null);

/// <summary>
/// Keeps Contacts and the PA's Google Contacts in step: reads what changed in Google since last time (or all of it
/// the first time, or when Google's sync token has run out), works out the plan with <see cref="GoogleContacts.Plan"/>
/// and carries it out, then keeps the new links and token (<see cref="GoogleContactSyncState"/>). A sync can't be
/// undone (Google has moved on), so it says what it did, a line per change. Run every 15 minutes from
/// <c>BackgroundJobs</c> and from Sync now in Settings, Google.
/// </summary>
public sealed class GoogleContactSync(ContactService contacts, GoogleContactsApi google, Func<GoogleContactSyncState> read, Action<GoogleContactSyncState> keep,
    TimeProvider? clock = null)
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(15);
    private readonly TimeProvider clock = clock ?? TimeProvider.System;

    /// <summary>Whether it is time for the next sync.</summary>
    public static bool Due(GoogleContactSyncState state, DateTimeOffset now) => state.LastSync is not { } last || now - last >= Every;

    public async Task<ContactSyncResult> RunAsync(CancellationToken cancel)
    {
        var state = read();
        IReadOnlyList<GoogleContact> remote;
        string? next;
        var full = state.SyncToken is null;
        try
        {
            (remote, next) = await google.ListAsync(state.SyncToken, cancel);
        }
        catch (GoogleException e) when (e.Status == 410 && !full)
        {
            // Google lets a sync token run out after a while; read everything again.
            full = true;
            (remote, next) = await google.ListAsync(null, cancel);
        }

        var plan = GoogleContacts.Plan(contacts.List(), remote, state, full);
        var links = state.Links.ToDictionary(l => l.Key, l => l.Value);
        var lines = plan.Log.ToList();
        string? problem = null;

        foreach (var (resource, link) in plan.Linked)
            links[resource] = link;
        foreach (var (person, from) in plan.SaveHere)
        {
            if (contacts.Save(person).Saved is { } saved)
                links[from.ResourceName] = new ContactLink(saved.Id, saved.Changed, from.Updated, from.Etag);
            else
                lines.Add($"{person.Name} from Google couldn't be saved here (check the email address).");
        }
        foreach (var (personId, resource) in plan.DeleteHere)
        {
            contacts.Delete(personId);
            links.Remove(resource);
        }
        try
        {
            foreach (var person in plan.CreateThere)
            {
                if (await google.CreateAsync(person, cancel) is { } made)
                {
                    foreach (var old in links.Where(l => l.Value.PersonId == person.Id).Select(l => l.Key).ToList())
                        links.Remove(old);
                    links[made.ResourceName] = new ContactLink(person.Id, person.Changed, made.Updated, made.Etag);
                }
            }
            foreach (var (person, resource, etag) in plan.UpdateThere)
            {
                try
                {
                    if (await google.UpdateAsync(resource, person, etag, cancel) is { } changed)
                        links[resource] = new ContactLink(person.Id, person.Changed, changed.Updated, changed.Etag);
                }
                catch (GoogleException e) when (e.Status is 400 or 409 or 412)
                {
                    // Changed in Google at the same moment: the next sync sees Google's change and decides again.
                    lines.Add($"{person.Name} changed in Google at the same time; it will be checked again next sync.");
                }
            }
            foreach (var resource in plan.DeleteThere)
            {
                try
                {
                    await google.DeleteAsync(resource, cancel);
                }
                catch (GoogleException e) when (e.Status == 404)
                {
                    // Already gone there.
                }
                links.Remove(resource);
            }
        }
        catch (Exception e) when (e is GoogleException or HttpRequestException)
        {
            // What was done is kept; the token isn't moved on, so the rest is worked out again next time.
            problem = e is HttpRequestException ? "Google couldn't be reached. It will try again in 15 minutes." : e.Message;
            next = state.SyncToken;
        }

        keep(state with
        {
            SyncToken = next,
            Links = links,
            LastSync = clock.GetUtcNow(),
            LastChanges = lines.Count > 0 ? lines : state.LastChanges,
        });
        return new ContactSyncResult(plan.Count, lines, problem);
    }
}

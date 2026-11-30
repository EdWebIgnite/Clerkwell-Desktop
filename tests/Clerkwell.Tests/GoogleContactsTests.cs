using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Clerkwell.Core.Clients;
using Clerkwell.Data;
using Clerkwell.Services;
using Clerkwell.Services.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Tests;

/// <summary>Contacts and Google Contacts in step: what is mapped, the newest change winning, deletes only when seen, first sync by email.</summary>
public sealed class GoogleContactsTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);

    private static Person Ann(DateTimeOffset changed, string id = "ann") => new()
    {
        Id = id,
        Name = "Ann Hart",
        Emails = [new ContactWay("Work", "ann@northfield.example")],
        Phones = [new ContactWay("Mobile", "+44 7700 900123")],
        Company = "Northfield Homes Ltd",
        Role = "Director",
        Preferences = ["Takes tea, no sugar"],
        KeepInTouchMonths = 3,
        Changed = changed,
    };

    private static GoogleContact Remote(Person p, DateTimeOffset updated, string resource = "people/c1", bool deleted = false) =>
        new(resource, "etag-" + updated.Ticks, updated, p with { Id = "", Preferences = [], KeepInTouchMonths = 0 }, deleted);

    private static GoogleContactSyncState Linked(DateTimeOffset local, DateTimeOffset remote, string person = "ann") =>
        new() { SyncToken = "t", Links = new Dictionary<string, ContactLink> { ["people/c1"] = new(person, local, remote, "e") } };

    [Fact]
    public void A_Google_contact_reads_into_a_person_with_name_emails_phones_role_birthday_and_notes()
    {
        var json = JsonNode.Parse("""
            {"resourceName":"people/c9","etag":"%Eg","metadata":{"sources":[{"type":"CONTACT","updateTime":"2026-11-02T10:00:00Z"}]},
             "names":[{"displayName":"Ann Hart","givenName":"Ann","familyName":"Hart"}],
             "emailAddresses":[{"value":"ann@northfield.example","type":"work"},{"value":"ann@home.example","type":"home"}],
             "phoneNumbers":[{"value":"+44 7700 900123","type":"mobile"}],
             "organizations":[{"name":"Northfield Homes Ltd","title":"Director"}],
             "birthdays":[{"date":{"month":4,"day":12}}],
             "biographies":[{"value":"Prefers calls after 10"}]}
            """);
        var read = GoogleContacts.Read(json, T0)!;
        Assert.Equal(("people/c9", "%Eg", new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero)), (read.ResourceName, read.Etag, read.Updated));
        var p = read.Person;
        Assert.Equal(("Ann Hart", "Northfield Homes Ltd", "Director", "Prefers calls after 10"), (p.Name, p.Company, p.Role, p.Notes));
        Assert.Equal([new ContactWay("Work", "ann@northfield.example"), new ContactWay("Other", "ann@home.example")], p.Emails);
        Assert.Equal([new ContactWay("Mobile", "+44 7700 900123")], p.Phones);
        Assert.Equal(new Birthday(12, 4), p.Birthday);
        Assert.True(GoogleContacts.Read(JsonNode.Parse("""{"resourceName":"people/c2","metadata":{"deleted":true}}"""), T0)!.Deleted);
    }

    [Fact]
    public void A_person_is_written_with_only_what_Google_holds()
    {
        var body = GoogleContacts.Write(Ann(T0) with { Birthday = new Birthday(12, 4, 1980), Notes = "Calls after 10" }, "etag-1");
        Assert.Equal("Ann", (string?)body["names"]![0]!["givenName"]);
        Assert.Equal("Hart", (string?)body["names"]![0]!["familyName"]);
        Assert.Equal("ann@northfield.example", (string?)body["emailAddresses"]![0]!["value"]);
        Assert.Equal("Director", (string?)body["organizations"]![0]!["title"]);
        Assert.Equal(1980, (int?)body["birthdays"]![0]!["date"]!["year"]);
        Assert.Equal("etag-1", (string?)body["etag"]);
        Assert.DoesNotContain("tea", body.ToJsonString());
    }

    [Fact]
    public void Google_changes_come_in_and_what_only_Clerkwell_keeps_stays()
    {
        var here = Ann(T0);
        var plan = GoogleContacts.Plan([here], [Remote(here with { Role = "Chair" }, T0.AddHours(2))], Linked(T0, T0.AddHours(1)), full: false);
        var saved = Assert.Single(plan.SaveHere).Person;
        Assert.Equal("Chair", saved.Role);
        Assert.Equal(["Takes tea, no sugar"], saved.Preferences);
        Assert.Equal(3, saved.KeepInTouchMonths);
        Assert.Equal(1, plan.Count);
    }

    [Fact]
    public void Changed_on_both_sides_the_newest_wins_and_says_so()
    {
        var googleNewer = GoogleContacts.Plan([Ann(T0.AddHours(2)) with { Role = "Here" }], [Remote(Ann(T0) with { Role = "There" }, T0.AddHours(3))], Linked(T0, T0), full: false);
        Assert.Equal("There", Assert.Single(googleNewer.SaveHere).Person.Role);
        Assert.Contains("Google's is newer", Assert.Single(googleNewer.Log));

        var hereNewer = GoogleContacts.Plan([Ann(T0.AddHours(4)) with { Role = "Here" }], [Remote(Ann(T0) with { Role = "There" }, T0.AddHours(3))], Linked(T0, T0), full: false);
        Assert.Equal("Here", Assert.Single(hereNewer.UpdateThere).Person.Role);
        Assert.Empty(hereNewer.SaveHere);
        Assert.Contains("this PC's is newer", Assert.Single(hereNewer.Log));
    }

    [Fact]
    public void A_delete_in_Google_removes_the_person_here_unless_changed_here_since()
    {
        var gone = GoogleContacts.Plan([Ann(T0)], [Remote(Ann(T0), T0, deleted: true)], Linked(T0, T0), full: false);
        Assert.Equal([("ann", "people/c1")], gone.DeleteHere);

        var kept = GoogleContacts.Plan([Ann(T0.AddHours(1))], [Remote(Ann(T0), T0, deleted: true)], Linked(T0, T0), full: false);
        Assert.Empty(kept.DeleteHere);
        Assert.Single(kept.CreateThere);
    }

    [Fact]
    public void A_full_read_missing_a_linked_contact_counts_as_deleted_there_and_nothing_else_is_deleted()
    {
        var plan = GoogleContacts.Plan([Ann(T0), Ann(T0, "bob") with { Name = "Bob", Emails = [] }], [], Linked(T0, T0), full: true);
        Assert.Equal([("ann", "people/c1")], plan.DeleteHere);
        Assert.Equal(["Bob"], plan.CreateThere.Select(p => p.Name));
        Assert.Empty(plan.DeleteThere);
    }

    [Fact]
    public void A_person_deleted_here_is_deleted_in_Google_only_when_they_were_linked()
    {
        var plan = GoogleContacts.Plan([], [], Linked(T0, T0), full: false);
        Assert.Equal(["people/c1"], plan.DeleteThere);
        var never = GoogleContacts.Plan([], [Remote(Ann(T0), T0, "people/c5")], new GoogleContactSyncState(), full: true);
        Assert.Empty(never.DeleteThere);
        Assert.Single(never.SaveHere);
    }

    [Fact]
    public void The_first_sync_matches_people_by_email_instead_of_making_them_twice()
    {
        var here = Ann(T0);
        var remote = Remote(here with { Emails = [new ContactWay("Work", "ANN@northfield.example")] }, T0.AddHours(-1), "people/c7");
        var plan = GoogleContacts.Plan([here], [remote], new GoogleContactSyncState(), full: true);
        Assert.Empty(plan.CreateThere);
        Assert.Empty(plan.SaveHere);
        Assert.Equal("ann", Assert.Single(plan.Linked).Link.PersonId);
    }

    [Fact]
    public async Task A_sync_runs_against_Google_and_keeps_the_links_and_token()
    {
        var folder = Directory.CreateTempSubdirectory("clerkwell-contacts-").FullName;
        try
        {
            using var store = new LocalStore(Path.Combine(folder, "t.db"), new Vault(RandomNumberGenerator.GetBytes(32)));
            var contacts = new ContactService(store);
            contacts.Save(new Person { Id = "bob", Name = "Bob Lane", Emails = [new ContactWay("Work", "bob@lane.example")] });
            var google = new FakeGoogle
            {
                Answer = (method, url, _) => (method.Method, url) switch
                {
                    ("GET", var u) when u.Contains("connections", StringComparison.Ordinal) => (HttpStatusCode.OK,
                        """{"connections":[{"resourceName":"people/c1","etag":"e1","metadata":{"sources":[{"type":"CONTACT","updateTime":"2026-11-02T10:00:00Z"}]},"names":[{"displayName":"Ann Hart"}],"emailAddresses":[{"value":"ann@northfield.example"}]}],"nextSyncToken":"tok-1"}"""),
                    ("POST", var u) when u.Contains("createContact", StringComparison.Ordinal) => (HttpStatusCode.OK,
                        """{"resourceName":"people/c2","etag":"e2","metadata":{"sources":[{"type":"CONTACT","updateTime":"2026-11-02T11:00:00Z"}]},"names":[{"displayName":"Bob Lane"}]}"""),
                    _ => null,
                },
            };
            var tokens = new MemoryTokenStore();
            tokens.WriteRefreshToken("r");
            using var account = new GoogleAccountSession("c", "s", new HttpClient(google), tokens);
            var state = new GoogleContactSyncState();
            var sync = new GoogleContactSync(contacts, new GoogleContactsApi(account), () => state, s => state = s);

            var result = await sync.RunAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, result.Changes);
            Assert.Null(result.Problem);
            Assert.Contains(contacts.List(), p => p.Name == "Ann Hart");
            Assert.Equal("tok-1", state.SyncToken);
            Assert.Equal(["people/c1", "people/c2"], state.Links.Keys.Order());
            Assert.Equal("bob", state.Links["people/c2"].PersonId);
            Assert.Contains(google.Asked, a => a.Url.Contains("requestSyncToken=true", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}

using System.Net;
using System.Text.Json.Nodes;
using Clerkwell.Core.Files;
using Clerkwell.Core.Writing;
using Clerkwell.Services.Google;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Tests;

/// <summary>Drive links in mail, Drive files linked from compose, and Drive for desktop's folder.</summary>
public sealed class DriveLinkTests
{
    [Fact]
    public void Drive_and_Docs_links_give_their_file_ids_once_each_in_order()
    {
        var html = """
            <a href="https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/edit?usp=sharing">Brief</a>
            https://drive.google.com/file/d/0BxYz123456789_-AB/view
            <a href="https://drive.google.com/open?id=1QwErTyUiOp12345">old style</a>
            https://docs.google.com/spreadsheets/u/0/d/1SheetSheet123456/edit
            https://drive.google.com/drive/folders/1FolderFolder9876
            https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/edit again
            https://drive.google.com/uc?export=download&amp;id=1Download123456
            https://example.com/file/d/notdrive1234567
            """;
        Assert.Equal(["1AbCdEfGhIjKlMnOp", "0BxYz123456789_-AB", "1QwErTyUiOp12345", "1SheetSheet123456", "1FolderFolder9876", "1Download123456"], DriveLinks.FileIds(html));
        Assert.Empty(DriveLinks.FileIds(null));
    }

    [Fact]
    public void A_file_reads_its_name_owner_and_kind_from_Drive()
    {
        var file = DriveLinks.Read(JsonNode.Parse("""{"id":"f1","name":"Q4 plan","mimeType":"application/vnd.google-apps.spreadsheet","owners":[{"displayName":"Sam Mercer"}],"webViewLink":"https://docs.google.com/spreadsheets/d/f1/edit"}"""))!;
        Assert.Equal(("Q4 plan", "Sam Mercer", "Spreadsheet", "Icon.Table"), (file.Name, file.Owner, file.Kind, file.Icon));
        Assert.Equal("PDF", DriveLinks.KindOf("application/pdf"));
        Assert.Equal("Word document", DriveLinks.KindOf("application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        Assert.Null(DriveLinks.Read(JsonNode.Parse("{}")));
    }

    [Fact]
    public void A_search_escapes_quotes_and_leaves_out_the_bin()
    {
        Assert.Equal("trashed = false", DriveLinks.Query(" "));
        Assert.Equal("name contains 'Sam\\'s brief' and trashed = false", DriveLinks.Query("Sam's brief"));
    }

    [Fact]
    public void Sharing_with_the_company_is_only_offered_for_a_company_domain()
    {
        Assert.Equal("mercerstudio.co.uk", DriveLinks.CompanyDomain("PA@MercerStudio.co.uk"));
        Assert.Null(DriveLinks.CompanyDomain("someone@gmail.com"));
        Assert.Null(DriveLinks.CompanyDomain(null));
    }

    [Fact]
    public void Drive_for_desktop_is_found_where_it_is_set_or_usually_kept()
    {
        var there = new HashSet<string> { Path.Combine("G:", "My Drive"), "/typed", Path.Combine("/home/jo", "Google Drive", "My Drive") };
        Assert.Equal("/typed", DriveLinks.DesktopFolder("/typed", there.Contains, ["C:", "G:"], "/home/jo"));
        Assert.Equal(Path.Combine("G:", "My Drive"), DriveLinks.DesktopFolder("/missing", there.Contains, ["C:", "G:"], "/home/jo"));
        Assert.Equal(Path.Combine("/home/jo", "Google Drive", "My Drive"), DriveLinks.DesktopFolder(null, there.Contains, [], "/home/jo"));
        Assert.Null(DriveLinks.DesktopFolder(null, _ => false, ["G:"], "/home/jo"));
    }

    [Fact]
    public void A_link_goes_in_above_the_signature()
    {
        var doc = RichText.Starting("Hello Ann,", RichText.Signature("Jo", null, null));
        RichEditing.AddLinkLine(doc, "Q4 plan", "https://docs.google.com/spreadsheets/d/f1/edit");
        var signature = doc.Blocks.FindIndex(b => b.IsSignature);
        var link = doc.Blocks.FindIndex(b => b is TextBlock t && t.Runs.Any(r => r.Format.Link == "https://docs.google.com/spreadsheets/d/f1/edit"));
        Assert.True(link >= 0 && link < signature);
        Assert.Equal("Q4 plan", ((TextBlock)doc.Blocks[link]).Text);
    }

    [Fact]
    public async Task Drive_is_asked_for_a_file_and_sharing_with_the_company_is_a_domain_reader_not_findable()
    {
        var google = new FakeGoogle
        {
            Answer = (method, url, _) => method == HttpMethod.Get && url.Contains("/files/f1?", StringComparison.Ordinal)
                ? (HttpStatusCode.OK, """{"id":"f1","name":"Brief","mimeType":"application/vnd.google-apps.document","owners":[{"displayName":"Alex Mercer"}]}""")
                : method == HttpMethod.Post ? (HttpStatusCode.OK, "{}") : null,
        };
        var tokens = new MemoryTokenStore();
        tokens.WriteRefreshToken("r");
        using var account = new GoogleAccountSession("c", "s", new HttpClient(google), tokens);
        var drive = new GoogleDriveApi(account);
        var cancel = TestContext.Current.CancellationToken;

        var file = await drive.FileAsync("f1", cancel);
        await drive.ShareWithCompanyAsync("f1", "mercerstudio.co.uk", cancel);

        Assert.Equal(("Brief", "Alex Mercer"), (file!.Name, file.Owner));
        var share = google.Asked.Single(a => a.Method == HttpMethod.Post);
        Assert.Contains("/files/f1/permissions", share.Url);
        var body = JsonNode.Parse(share.Body!)!;
        Assert.Equal(("domain", "reader", "mercerstudio.co.uk", false), ((string?)body["type"], (string?)body["role"], (string?)body["domain"], (bool?)body["allowFileDiscovery"]));
    }
}

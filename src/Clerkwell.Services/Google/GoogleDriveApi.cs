using System.Text.Json.Nodes;
using Clerkwell.Core.Files;

namespace Clerkwell.Services.Google;

/// <summary>
/// Drive, for cards and links: a file's name, owner and kind; recent files and a name search for Attach from
/// Drive; and, only when the person chooses it with the warning shown, letting everyone at the company with the
/// link open a file. Files are never copied or downloaded.
/// </summary>
public sealed class GoogleDriveApi(GoogleAccountSession account)
{
    private const string Api = "https://www.googleapis.com/drive/v3/";
    private const string FileFields = "id,name,mimeType,owners(displayName,emailAddress),webViewLink";

    public async Task<DriveFile?> FileAsync(string id, CancellationToken cancel) =>
        DriveLinks.Read(await account.SendAsync(HttpMethod.Get, new Uri(Api + $"files/{Uri.EscapeDataString(id)}?supportsAllDrives=true&fields={FileFields}"), null, cancel));

    /// <summary>The newest files changed, or those whose name holds the words typed.</summary>
    public async Task<IReadOnlyList<DriveFile>> FindAsync(string? typed, CancellationToken cancel)
    {
        var path = $"files?pageSize=20&supportsAllDrives=true&includeItemsFromAllDrives=true&orderBy=modifiedTime desc&fields=files({FileFields})&q="
            + Uri.EscapeDataString(DriveLinks.Query(typed));
        var reply = await account.SendAsync(HttpMethod.Get, new Uri(Api + path), null, cancel);
        return [.. (reply["files"] as JsonArray ?? []).Select(DriveLinks.Read).OfType<DriveFile>()];
    }

    /// <summary>
    /// Lets everyone at the company's domain who has the link open the file (reader, not findable in search). Only
    /// ever called after the person chose it; existing sharing is left as it is.
    /// </summary>
    public Task ShareWithCompanyAsync(string id, string domain, CancellationToken cancel) =>
        account.SendAsync(HttpMethod.Post, new Uri(Api + $"files/{Uri.EscapeDataString(id)}/permissions?supportsAllDrives=true"),
            new JsonObject { ["type"] = "domain", ["role"] = "reader", ["domain"] = domain, ["allowFileDiscovery"] = false }, cancel);
}

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Clerkwell.Core.Files;

/// <summary>A Drive file as a mail shows it on a small card: its name, owner and kind, and where it opens.</summary>
public sealed record DriveFile(string Id, string Name, string MimeType, string? Owner, string? Link)
{
    /// <summary>What kind of file it is, in a word: Document, Spreadsheet, Slides, PDF…</summary>
    public string Kind => DriveLinks.KindOf(MimeType);

    /// <summary>The icon it shows with (a key in Styles/Icons.axaml).</summary>
    public string Icon => DriveLinks.IconOf(MimeType);
}

/// <summary>
/// Google Drive links in mail and the Drive for desktop folder on this PC. A link is only read for the file's id;
/// the name and owner come from Drive when signed in, so nothing in the link itself is trusted.
/// </summary>
public static partial class DriveLinks
{
    /// <summary>The most cards a mail shows, however many links it has.</summary>
    public const int MostCards = 4;

    /// <summary>The Drive file ids linked in a mail's text or HTML, in the order they appear, each once.</summary>
    public static IReadOnlyList<string> FileIds(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return [];
        var ids = new List<string>();
        foreach (Match m in Links().Matches(text))
        {
            var id = m.Groups["id"].Success ? m.Groups["id"].Value : m.Groups["qid"].Value;
            if (id.Length >= 10 && !ids.Contains(id))
                ids.Add(id);
        }
        return ids;
    }

    // drive.google.com/file/d/ID, docs.google.com/document|spreadsheets|presentation|forms|drawings/d/ID,
    // drive.google.com/drive/(u/0/)folders/ID, and drive.google.com/open?id=ID or uc?id=ID.
    [GeneratedRegex(@"https?://(?:drive|docs)\.google\.com/(?:(?:file|document|spreadsheets|presentation|forms|drawings)/(?:u/\d+/)?d/(?:e/)?(?<id>[A-Za-z0-9_-]+)|drive/(?:u/\d+/)?folders/(?<id>[A-Za-z0-9_-]+)|(?:open|uc)\?(?:[^""'\s<>]*&(?:amp;)?)?id=(?<qid>[A-Za-z0-9_-]+))", RegexOptions.IgnoreCase)]
    private static partial Regex Links();

    /// <summary>A file from Drive's files.get reply (fields id, name, mimeType, owners, webViewLink); null when it isn't one.</summary>
    public static DriveFile? Read(JsonNode? file)
    {
        if (file is not JsonObject f || (string?)f["id"] is not { Length: > 0 } id)
            return null;
        var owner = (f["owners"] as JsonArray)?.OfType<JsonObject>().Select(o => (string?)o["displayName"] ?? (string?)o["emailAddress"]).FirstOrDefault(n => n is { Length: > 0 });
        return new DriveFile(id, (string?)f["name"] ?? "Untitled", (string?)f["mimeType"] ?? "", owner, (string?)f["webViewLink"]);
    }

    /// <summary>A file's kind in a word, from its type.</summary>
    public static string KindOf(string mimeType) => mimeType switch
    {
        "application/vnd.google-apps.document" => "Document",
        "application/vnd.google-apps.spreadsheet" => "Spreadsheet",
        "application/vnd.google-apps.presentation" => "Slides",
        "application/vnd.google-apps.form" => "Form",
        "application/vnd.google-apps.folder" => "Folder",
        "application/vnd.google-apps.drawing" => "Drawing",
        "application/pdf" => "PDF",
        _ when mimeType.StartsWith("image/", StringComparison.Ordinal) => "Picture",
        _ when mimeType.StartsWith("video/", StringComparison.Ordinal) => "Video",
        _ when mimeType.Contains("wordprocessingml", StringComparison.Ordinal) || mimeType == "application/msword" => "Word document",
        _ when mimeType.Contains("spreadsheetml", StringComparison.Ordinal) || mimeType == "application/vnd.ms-excel" => "Excel workbook",
        _ when mimeType.Contains("presentationml", StringComparison.Ordinal) => "PowerPoint",
        _ => "File",
    };

    /// <summary>The icon for a file's kind: a key in Styles/Icons.axaml that is already there.</summary>
    public static string IconOf(string mimeType) => KindOf(mimeType) switch
    {
        "Folder" => "Icon.Folder",
        "Picture" => "Icon.Picture",
        "Spreadsheet" or "Excel workbook" => "Icon.Table",
        "PDF" => "Icon.PdfFile",
        "Video" => "Icon.Play",
        _ => "Icon.Notes",
    };

    /// <summary>
    /// Drive's search words for the Attach from Drive list: a name search when something is typed (quotes in it
    /// escaped), else everything; never what's in the bin.
    /// </summary>
    public static string Query(string? typed)
    {
        var words = (typed ?? "").Trim();
        return words.Length == 0 ? "trashed = false"
            : $"name contains '{words.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal)}' and trashed = false";
    }

    /// <summary>The line put in a mail for a linked file: its name and the link Drive gave.</summary>
    public static string MailLine(DriveFile file) => $"{file.Name}: {file.Link ?? $"https://drive.google.com/file/d/{file.Id}/view"}";

    /// <summary>
    /// The company's domain for "anyone at the company with the link": the part after @ in the signed-in account,
    /// but never a public mail service, where it would mean everyone on that service.
    /// </summary>
    public static string? CompanyDomain(string? account)
    {
        var at = account?.LastIndexOf('@') ?? -1;
        if (at < 0)
            return null;
        var domain = account![(at + 1)..].Trim().ToLowerInvariant();
        return domain.Length == 0 || domain is "gmail.com" or "googlemail.com" ? null : domain;
    }

    /// <summary>
    /// Where Drive for desktop keeps My Drive on this PC: the folder typed in Settings when it exists, else the
    /// usual places ("G:\My Drive" and the other drive letters it picks, or a "Google Drive" folder in the home
    /// folder on a Mac-style set-up). Given the folders that exist, so it can be tried without a disk.
    /// </summary>
    public static string? DesktopFolder(string? typed, Func<string, bool> exists, IEnumerable<string> driveRoots, string home)
    {
        if (typed is { Length: > 0 } && exists(typed))
            return typed;
        foreach (var root in driveRoots)
        {
            var myDrive = Path.Combine(root, "My Drive");
            if (exists(myDrive))
                return myDrive;
        }
        var inHome = Path.Combine(home, "Google Drive", "My Drive");
        return exists(inHome) ? inHome : null;
    }
}

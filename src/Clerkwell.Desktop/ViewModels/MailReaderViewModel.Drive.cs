using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Files;
using Clerkwell.Core.Google;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Google Drive links in the open mail, each shown as a small card with the file's name, owner and kind, read from
/// Drive when Drive is switched on in Settings, Google. Only the file's id is taken from the link; what the card
/// says comes from Drive, so a link dressed up as something else shows what it really is.
/// </summary>
public partial class MailReaderViewModel
{
    public ObservableCollection<DriveCardViewModel> DriveCards { get; } = [];
    public bool HasDriveCards => DriveCards.Count > 0;

    private void FindDriveLinks(string? html)
    {
        DriveCards.Clear();
        OnPropertyChanged(nameof(HasDriveCards));
        if (!services.GoogleHas(GooglePart.Drive) || services.GoogleDrive is not { } drive)
            return;
        var ids = DriveLinks.FileIds(html).Take(DriveLinks.MostCards).ToList();
        if (ids.Count > 0)
            ReadDriveFilesAsync(drive, ids).Forget("Reading Drive files linked in a mail");
    }

    private async Task ReadDriveFilesAsync(Clerkwell.Services.Google.GoogleDriveApi drive, IReadOnlyList<string> ids)
    {
        var found = new List<DriveFile>();
        foreach (var id in ids)
        {
            try
            {
                if (await drive.FileAsync(id, CancellationToken.None) is { } file)
                    found.Add(file);
            }
            catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
            {
                // A file the account can't open, or no internet: the link in the mail still works.
            }
        }
        ShowDriveFiles(found);
    }

    /// <summary>Shows cards for these Drive files (also how the screenshot tool shows them without Google).</summary>
    public void ShowDriveFiles(IEnumerable<DriveFile> files)
    {
        DriveCards.Clear();
        foreach (var file in files)
            DriveCards.Add(new DriveCardViewModel(file));
        OnPropertyChanged(nameof(HasDriveCards));
    }
}

/// <summary>One Drive file linked in a mail: what it is and who owns it, opened in the browser.</summary>
public sealed partial class DriveCardViewModel(DriveFile file) : ViewModelBase
{
    public string Name => file.Name;
    public string Detail => file.Owner is { Length: > 0 } owner ? $"{file.Kind} · {owner}" : file.Kind;
    public string? Link => file.Link;

    [RelayCommand]
    private Task Open() => file.Link is { } link ? AppServices.OpenInBrowser(new Uri(link)) : Task.CompletedTask;
}

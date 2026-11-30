using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Files;
using Clerkwell.Core.Google;
using Clerkwell.Core.Writing;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Attach from Drive: pick a recent or searched Drive file and its link goes in the mail instead of a copy of the
/// file. Who can open it stays as Drive has it, unless the person ticks "anyone at the company with the link"
/// (shown only with Drive sharing switched on in Settings, Google), which is done in Drive as the link goes in.
/// </summary>
public partial class ComposeViewModel
{
    public bool CanAttachFromDrive => services.GoogleHas(GooglePart.Drive);

    [ObservableProperty] public partial bool PickingDrive { get; set; }
    [ObservableProperty] public partial string DriveSearch { get; set; } = "";
    [ObservableProperty] public partial string DriveMessage { get; set; } = "";
    [ObservableProperty] public partial bool ShareWithCompany { get; set; }

    public ObservableCollection<DriveFile> DriveFiles { get; } = [];

    /// <summary>The company's domain for sharing; null for a gmail.com account, where it would mean everyone on Gmail.</summary>
    public string? CompanyDomain => DriveLinks.CompanyDomain(services.Settings.Google.Account);

    public bool CanShareWithCompany => CompanyDomain is not null && services.GoogleHas(GooglePart.DriveSharing);

    public string ShareWarning => $"Anyone signed in at {CompanyDomain} who gets the link can open it, not only the people on this mail. Leave this off to keep who can open it as it is in Drive.";

    [RelayCommand]
    private async Task OpenDrive()
    {
        PickingDrive = !PickingDrive;
        if (PickingDrive && DriveFiles.Count == 0)
            await FindInDrive();
    }

    [RelayCommand]
    private async Task FindInDrive()
    {
        if (services.GoogleDrive is not { } drive || !CanAttachFromDrive)
        {
            DriveMessage = "Switch Drive on and sign in under Settings, Google.";
            return;
        }
        DriveMessage = "Looking in Drive…";
        try
        {
            ShowDriveFiles(await drive.FindAsync(DriveSearch, CancellationToken.None));
            DriveMessage = DriveFiles.Count == 0 ? "Nothing in Drive by that name." : "";
        }
        catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
        {
            DriveMessage = e is HttpRequestException ? "Google couldn't be reached." : e.Message;
        }
    }

    /// <summary>Shows these files to pick from (also how the screenshot tool fills the list without Google).</summary>
    public void ShowDriveFiles(IEnumerable<DriveFile> files)
    {
        DriveFiles.Clear();
        foreach (var file in files)
            DriveFiles.Add(file);
    }

    /// <summary>Puts the file's link in the mail, sharing it with the company first only when that is ticked.</summary>
    [RelayCommand]
    private async Task LinkDriveFile(DriveFile file)
    {
        if (ShareWithCompany && CanShareWithCompany && services.GoogleDrive is { } drive)
        {
            try
            {
                await drive.ShareWithCompanyAsync(file.Id, CompanyDomain!, CancellationToken.None);
            }
            catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
            {
                DriveMessage = "Drive didn't share it, so the link wasn't added: " + (e is HttpRequestException ? "Google couldn't be reached." : e.Message);
                return;
            }
        }
        var shared = ShareWithCompany && CanShareWithCompany;
        var writing = Document.Clone();
        RichEditing.AddLinkLine(writing, file.Name, file.Link ?? $"https://drive.google.com/file/d/{file.Id}/view");
        Document = writing;
        BodyRevision++;
        PickingDrive = false;
        ShareWithCompany = false;
        Say(shared ? $"Linked {file.Name}, shared with everyone at {CompanyDomain}." : $"Linked {file.Name}. Who can open it is as it is in Drive.", false);
    }
}

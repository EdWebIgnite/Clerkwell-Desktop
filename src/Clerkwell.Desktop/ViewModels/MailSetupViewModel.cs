using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Mail;
using Clerkwell.Mail;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Adding and changing mailboxes. The password is typed here, checked against the server, and kept in
/// Windows Credential Manager. It is never written to the database or shown again.
/// </summary>
public partial class MailSetupViewModel(AppServices services, Action<bool> done) : ViewModelBase
{
    private MailAccount? editing;

    /// <summary>The addresses a Google mailbox sends as (Sam's, Alex's), with whose each is.</summary>
    public MailSendAsPart SendAsPart => field ??= new MailSendAsPart(services, () => Address.Trim().ToLowerInvariant());

    public ObservableCollection<MailAccount> Existing { get; } = [];
    public bool HasExisting => Existing.Count > 0;
    public bool IsOpen { get; private set; }

    [ObservableProperty] public partial string Heading { get; set; } = "";
    [ObservableProperty] public partial string Address { get; set; } = "";
    [ObservableProperty] public partial string DisplayName { get; set; } = "";
    [ObservableProperty] public partial string Password { get; set; } = "";
    [ObservableProperty] public partial string ImapHost { get; set; } = "";
    [ObservableProperty] public partial string ImapPort { get; set; } = "993";
    [ObservableProperty] public partial string SmtpHost { get; set; } = "";
    [ObservableProperty] public partial string SmtpPort { get; set; } = "465";
    [ObservableProperty] public partial string Signature { get; set; } = "";
    [ObservableProperty] public partial bool SendsInvoices { get; set; }
    [ObservableProperty] public partial bool AssistantsMayRead { get; set; } = true;
    [ObservableProperty] public partial bool ShowServers { get; set; }
    [ObservableProperty] public partial string Message { get; set; } = "";
    [ObservableProperty] public partial bool MessageIsProblem { get; set; }
    [ObservableProperty] public partial bool IsChecking { get; set; }

    /// <summary>A Google Workspace or Gmail mailbox, signed in with Google (Settings, Google) instead of a password.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPasswordKind), nameof(GoogleStatus))]
    public partial bool IsGoogle { get; set; }

    public bool IsPasswordKind => !IsGoogle;

    [RelayCommand]
    private void UsePassword() => IsGoogle = false;

    [RelayCommand]
    private void UseGoogle() => IsGoogle = true;

    partial void OnIsGoogleChanged(bool value)
    {
        if (value)
        {
            ImapHost = GmailLabels.ImapHost;
            ImapPort = "993";
            SmtpHost = GmailLabels.SmtpHost;
            SmtpPort = "465";
            if (Address.Length == 0 && services.Settings.Google.Account is { Length: > 0 } signedIn)
                Address = signedIn;
        }
        else if (editing is null && Address.Contains('@'))
        {
            var suggested = MailAccounts.Suggest(Address, DisplayName);
            ImapHost = suggested.ImapHost;
            SmtpHost = suggested.SmtpHost;
        }
    }

    /// <summary>Where the Google sign-in stands, for a Google mailbox: what to do in Settings, Google first, or that it's ready.</summary>
    public string GoogleStatus =>
        services.IsDemo ? "The demo stays offline, so a Google mailbox can't be added here."
        : services.GoogleAccount is not { HasSavedSignIn: true } ? "Sign in to Google first, under Settings, Google, with Gmail switched on."
        : !services.GoogleHas(Clerkwell.Core.Google.GooglePart.Mail) ? "Switch Gmail on under Settings, Google, and sign in again so Google allows mail."
        : $"Signed in to Google as {services.Settings.Google.Account ?? "your account"}. No password is kept: the Google sign-in is used.";

    [RelayCommand]
    private void OpenGoogleSettings() => services.Go.Settings("google");

    /// <summary>The signature picture, if one is chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSignatureImage), nameof(SignaturePreview))]
    public partial byte[]? SignatureImage { get; set; }

    private string? signatureImageType;
    public bool HasSignatureImage => SignatureImage is not null;

    public Avalonia.Media.Imaging.Bitmap? SignaturePreview
    {
        get
        {
            if (SignatureImage is null)
                return null;
            try
            {
                using var stream = new MemoryStream(SignatureImage);
                return new Avalonia.Media.Imaging.Bitmap(stream);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException)
            {
                return null;
            }
        }
    }

    /// <summary>Takes a picture file chosen in the file picker.</summary>
    public void SetSignatureImage(string path)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (IOException e)
        {
            Say("Couldn't read that picture: " + e.Message, true);
            return;
        }
        var (type, problem) = SignatureImages.Check(bytes);
        if (problem is not null)
        {
            Say(problem, true);
            return;
        }
        signatureImageType = type;
        SignatureImage = bytes;
        Say("", false);
    }

    [RelayCommand]
    private void RemoveSignatureImage()
    {
        SignatureImage = null;
        signatureImageType = null;
    }

    public bool IsEditing => editing is not null;
    public string PasswordHint => editing is null ? "The mailbox password" : "Leave empty to keep the saved password";
    public bool CanCancel => services.Store.ListMailAccounts().Count > 0;

    partial void OnAddressChanged(string value)
    {
        if (editing is not null || IsGoogle || !value.Contains('@'))
            return;
        var suggested = MailAccounts.Suggest(value, DisplayName);
        ImapHost = suggested.ImapHost;
        SmtpHost = suggested.SmtpHost;
        SendsInvoices = suggested.SendsInvoices;
    }

    public void StartNew()
    {
        editing = null;
        IsOpen = true;
        Heading = services.Store.ListMailAccounts().Count == 0 ? "Add your first mailbox" : "Add a mailbox";
        Address = DisplayName = Password = Signature = Message = "";
        SignatureImage = null;
        signatureImageType = null;
        ImapHost = SmtpHost = "";
        ImapPort = "993";
        SmtpPort = "465";
        SendsInvoices = false;
        AssistantsMayRead = true;
        ShowServers = false;
        IsGoogle = false;
        SendAsPart.Load([]);
        Refresh();
    }

    public void Edit(MailAccount account)
    {
        editing = account;
        IsOpen = true;
        Heading = account.Address;
        Address = account.Address;
        DisplayName = account.DisplayName;
        Password = "";
        ImapHost = account.ImapHost;
        ImapPort = account.ImapPort.ToString();
        SmtpHost = account.SmtpHost;
        SmtpPort = account.SmtpPort.ToString();
        Signature = account.Signature ?? "";
        SignatureImage = account.SignatureImage;
        signatureImageType = account.SignatureImageType;
        SendsInvoices = account.SendsInvoices;
        AssistantsMayRead = account.AssistantsMayRead;
        ShowServers = false;
        IsGoogle = account.IsGoogle;
        SendAsPart.Load(account.SendAs);
        ImapHost = account.ImapHost;
        SmtpHost = account.SmtpHost;
        Message = account.IsGoogle || services.Mail.HasPassword(account) ? "" : "The password isn't saved on this PC yet.";
        MessageIsProblem = Message.Length > 0;
        Refresh();
    }

    private void Refresh()
    {
        Existing.Clear();
        foreach (var account in services.Store.ListMailAccounts())
            Existing.Add(account);
        OnPropertyChanged(nameof(HasExisting));
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(PasswordHint));
        OnPropertyChanged(nameof(CanCancel));
    }

    [RelayCommand]
    private void Pick(MailAccount account) => Edit(account);

    [RelayCommand]
    private void AddAnother() => StartNew();

    private MailAccount Build() => (editing ?? new MailAccount
    {
        Id = MailAccount.NewId(),
        DisplayName = "",
        Address = "",
        ImapHost = "",
        SmtpHost = "",
        Created = DateTimeOffset.UtcNow,
    }) with
    {
        Address = Address.Trim().ToLowerInvariant(),
        DisplayName = DisplayName.Trim(),
        ImapHost = ImapHost.Trim(),
        ImapPort = int.TryParse(ImapPort, out var imap) ? imap : 0,
        SmtpHost = SmtpHost.Trim(),
        SmtpPort = int.TryParse(SmtpPort, out var smtp) ? smtp : 0,
        Signature = string.IsNullOrWhiteSpace(Signature) ? null : Signature.TrimEnd(),
        SignatureImage = SignatureImage,
        SignatureImageType = SignatureImage is null ? null : signatureImageType,
        SendsInvoices = SendsInvoices,
        AssistantsMayRead = AssistantsMayRead,
        SignIn = IsGoogle ? MailSignIn.Google : MailSignIn.Password,
        // Only Gmail lets a mailbox send with another address in From.
        SendAs = IsGoogle ? SendAsPart.Current : [],
    };

    [RelayCommand]
    private async Task Save()
    {
        var account = Build();
        if (MailAccounts.Check(account, services.Store.ListMailAccounts()).FirstOrDefault() is { } problem)
        {
            Say(problem, true);
            return;
        }
        if (account.IsGoogle)
        {
            await SaveGoogle(account);
            return;
        }
        var needsPassword = editing is null || !services.Mail.HasPassword(account);
        if (Password.Length == 0 && needsPassword)
        {
            Say("Type the mailbox password.", true);
            return;
        }

        var serverChanged = editing is null || editing.ImapHost != account.ImapHost || editing.SmtpHost != account.SmtpHost
            || editing.ImapPort != account.ImapPort || editing.SmtpPort != account.SmtpPort || editing.Address != account.Address;
        if (Password.Length > 0 || serverChanged)
        {
            IsChecking = true;
            Say("Checking with the mail server…", false);
            var password = Password.Length > 0 ? Password : services.Secrets.Read(MailService.SecretName(editing!)) ?? "";
            string? error;
            try
            {
                error = await MailService.TestAsync(account, password);
            }
            finally
            {
                IsChecking = false; // a surprise error still frees the Save button
            }
            if (error is not null)
            {
                Say(error, true);
                return;
            }
            if (editing is not null && editing.Address != account.Address)
                services.Secrets.Delete(MailService.SecretName(editing));
            services.Mail.SavePassword(account, password);
        }

        services.Store.SaveMailAccount(account);
        Password = "";
        IsOpen = false;
        done(true);
    }

    /// <summary>
    /// A Google mailbox: checked by signing in to Gmail's IMAP and SMTP with the Google sign-in (XOAUTH2), then
    /// saved with no password. Gmail only lets the signed-in account in, so the address must be that account's.
    /// </summary>
    private async Task SaveGoogle(MailAccount account)
    {
        if (services.IsDemo || services.GoogleAccount is not { HasSavedSignIn: true } google || !services.GoogleHas(Clerkwell.Core.Google.GooglePart.Mail))
        {
            Say(GoogleStatus, true);
            return;
        }
        if (services.Settings.Google.Account is { Length: > 0 } signedIn && !signedIn.Equals(account.Address, StringComparison.OrdinalIgnoreCase))
        {
            Say($"Google is signed in as {signedIn}, so only that mailbox can be added this way. Mail delegated to you by others can't be read over IMAP; see Mailboxes delegated to you below.", true);
            return;
        }
        var changed = editing is null || editing.Address != account.Address || !editing.IsGoogle;
        if (changed)
        {
            IsChecking = true;
            Say("Checking with Gmail…", false);
            string? error;
            try
            {
                error = await MailService.TestGoogleAsync(account, await google.AccessTokenAsync(CancellationToken.None));
            }
            catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
            {
                error = e is HttpRequestException ? "Google couldn't be reached. Check the internet connection." : e.Message;
            }
            finally
            {
                IsChecking = false;
            }
            if (error is not null)
            {
                Say(error, true);
                return;
            }
            if (editing is not null && !editing.IsGoogle)
                services.Secrets.Delete(MailService.SecretName(editing));
        }
        services.Store.SaveMailAccount(account);
        IsOpen = false;
        done(true);
    }

    // With no mailbox yet there is nothing to go back to (the button is hidden), so Esc leaves the form as it is.
    [RelayCommand]
    private void Cancel()
    {
        if (!CanCancel)
            return;
        Password = "";
        IsOpen = false;
        done(false);
    }

    /// <summary>
    /// Removes the mailbox and its copy from this PC, after the yes in the flyout on "Remove this mailbox"
    /// (Controls/ConfirmFlyout). The mail on the server is not touched.
    /// </summary>
    [RelayCommand]
    private async Task Remove()
    {
        if (editing is null)
            return;
        await services.Mail.RemoveAccountAsync(editing);
        IsOpen = false;
        done(true);
    }

    private void Say(string message, bool problem)
    {
        Message = message;
        MessageIsProblem = problem;
    }
}

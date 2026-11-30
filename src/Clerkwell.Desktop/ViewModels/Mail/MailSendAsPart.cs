using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Google;
using Clerkwell.Core.Mail;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>
/// Mail setup's "Send mail as" for a Google mailbox: the addresses the PA may send as (Sam's, Alex's), read from
/// Gmail's verified send-as list when Send mail as is switched on in Settings, Google, or typed. Each has its own
/// name, signature and the person it is for, so a draft for Sam starts out going as Sam. Gmail only puts an
/// address in From once it is verified there; until then it sends with the mailbox's own.
/// </summary>
public sealed partial class MailSendAsPart(AppServices services, Func<string> ownAddress) : ObservableObject
{
    public ObservableCollection<SendAsRow> Rows { get; } = [];
    public bool HasRows => Rows.Count > 0;

    [ObservableProperty] public partial string NewAddress { get; set; } = "";
    [ObservableProperty] public partial string NewName { get; set; } = "";
    [ObservableProperty] public partial string Message { get; set; } = "";

    /// <summary>Whether Gmail's list can be read: Send mail as switched on and granted in Settings, Google.</summary>
    public bool CanRead => services.GoogleHas(GooglePart.SendAs);

    /// <summary>The people worked for, to say whose an address is.</summary>
    public IReadOnlyList<Choice<string?>> People =>
        [new Choice<string?>("Nobody in particular", null), .. services.Team().People.Select(p => new Choice<string?>(p.Name, p.Id))];

    public void Load(IReadOnlyList<SendAsAddress> addresses)
    {
        Rows.Clear();
        foreach (var address in addresses)
            Rows.Add(new SendAsRow(address, this));
        Message = "";
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(CanRead));
    }

    public IReadOnlyList<SendAsAddress> Current => [.. Rows.Select(r => r.Value)];

    private MailAccount Owner => new() { Id = "", DisplayName = "", Address = ownAddress(), ImapHost = "", SmtpHost = "", SendAs = Current };

    [RelayCommand]
    private void Add()
    {
        if (SendAs.Check(Owner, NewAddress) is { } problem)
        {
            Message = problem;
            return;
        }
        var typed = new SendAsAddress(NewAddress.Trim().ToLowerInvariant(), NewName.Trim());
        var matched = SendAs.MatchPeople([typed], services.Team().People.Select(p => (p.Id, p.Email)))[0];
        Rows.Add(new SendAsRow(matched, this));
        NewAddress = NewName = "";
        Message = "Added. Gmail sends as it once the address is verified in Gmail, Settings, Accounts, Send mail as.";
        OnPropertyChanged(nameof(HasRows));
    }

    /// <summary>Reads the verified send-as addresses from Gmail and lays them over the list (people and typed signatures kept).</summary>
    [RelayCommand]
    private async Task ReadFromGmail()
    {
        if (services.GmailSettings is not { } gmail || !CanRead)
        {
            Message = "Switch Send mail as on under Settings, Google, and sign in again, or type the addresses here.";
            return;
        }
        try
        {
            var read = await gmail.SendAsAsync(ownAddress(), CancellationToken.None);
            var merged = SendAs.MatchPeople(SendAs.Merge(Current, read), services.Team().People.Select(p => (p.Id, p.Email)));
            Load(merged);
            Message = read.Count == 0 ? "Gmail has no other verified addresses for this mailbox yet." : $"Read {read.Count} from Gmail.";
        }
        catch (Exception e) when (e is Clerkwell.Services.Google.GoogleException or HttpRequestException)
        {
            Message = e is HttpRequestException ? "Google couldn't be reached." : e.Message;
        }
    }

    internal void Remove(SendAsRow row)
    {
        Rows.Remove(row);
        OnPropertyChanged(nameof(HasRows));
    }
}

/// <summary>One address the mailbox sends as: its name, signature and whose it is.</summary>
public sealed partial class SendAsRow : ObservableObject
{
    private readonly MailSendAsPart owner;
    private readonly SendAsAddress start;

    public SendAsRow(SendAsAddress address, MailSendAsPart owner)
    {
        this.owner = owner;
        start = address;
        Name = address.Name;
        Signature = address.Signature ?? "";
        People = owner.People;
        Person = People.FirstOrDefault(p => p.Value == address.PersonId) ?? People[0];
    }

    public string Address => start.Address;
    public string Source => start.FromGmail ? "From Gmail" : "Typed";
    public IReadOnlyList<Choice<string?>> People { get; }

    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial string Signature { get; set; }
    [ObservableProperty] public partial Choice<string?> Person { get; set; }

    public SendAsAddress Value => start with
    {
        Name = Name.Trim(),
        Signature = string.IsNullOrWhiteSpace(Signature) ? null : Signature.TrimEnd(),
        PersonId = Person?.Value,
    };

    [RelayCommand]
    private void Remove() => owner.Remove(this);
}

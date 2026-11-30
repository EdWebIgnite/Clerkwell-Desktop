using Clerkwell.Core.Mail;

namespace Clerkwell.Services.Google;

/// <summary>
/// Gmail's settings, read only: the "Send mail as" addresses on the PA's own mailbox (gmail.settings.basic). Gmail
/// lets a mailbox send with another address in From only once that address is verified there, so this is what
/// compose offers. Nothing is changed in Gmail.
/// </summary>
public sealed class GmailSettingsApi(GoogleAccountSession account)
{
    private const string Api = "https://gmail.googleapis.com/gmail/v1/users/me/settings/";

    /// <summary>The verified addresses the mailbox may send as, its own left out.</summary>
    public async Task<IReadOnlyList<SendAsAddress>> SendAsAsync(string ownAddress, CancellationToken cancel) =>
        SendAs.FromGmail(await account.SendAsync(HttpMethod.Get, new Uri(Api + "sendAs"), null, cancel), ownAddress);
}

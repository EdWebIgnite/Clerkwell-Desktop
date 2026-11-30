using CommunityToolkit.Mvvm.Input;
using Clerkwell.Core.Mail;

namespace Clerkwell.Desktop.ViewModels;

// Inbox triage: Sort into groups puts each inbox mail not yet in a group into the one suggested (Wants time, Wants
// money, Needs a decision, Family, FYI), as mail categories kept on the server. Moving a mail to another group
// teaches it for that sender (MailTriage.Learn). Nothing is sorted until the button is clicked.
public partial class MailViewModel
{
    [RelayCommand]
    private async Task SortIntoGroups()
    {
        // The groups are categories: add the ones missing, keeping any the person renamed.
        var withGroups = Triage.WithGroups(services.Settings.MailCategories);
        if (withGroups.Count != services.Settings.MailCategories.Count)
        {
            services.Settings.MailCategories = withGroups;
            LoadCategories();
        }
        var toSort = Triage.ToSort(Summaries.Inbox(services, 300), services.Settings.TriageLearned, MailTriage.FamilyAddresses(services));
        if (toSort.Count == 0)
        {
            SetStatus("Everything in the inbox is in a group already.", false);
            return;
        }
        foreach (var group in toSort.GroupBy(s => s.Group))
            await SetCategory(Triage.Keyword(group.Key), true, [.. group.Select(s => s.Mail)], learn: false);
        SetStatus($"Sorted {Count(toSort.Count)}: " + string.Join(", ", toSort.GroupBy(s => s.Group).OrderByDescending(g => g.Count())
            .Select(g => $"{g.Count()} {Triage.Name(g.Key)}")) + ". Move any that are wrong and it learns.", false);
    }

    // Putting mail in a group takes it out of the others, and teaches the group for its senders.
    private async Task Regroup(TriageGroup group, IReadOnlyList<MailSummary> mail, bool learn)
    {
        foreach (var other in Triage.Groups.Where(g => g.Group != group))
        {
            var inOther = mail.Where(m => MailCategories.Has(m, other.Keyword)).ToList();
            if (inOther.Count > 0)
                await SetCategory(other.Keyword, false, inOther);
        }
        if (learn)
            MailTriage.Learn(services, mail, group);
    }
}

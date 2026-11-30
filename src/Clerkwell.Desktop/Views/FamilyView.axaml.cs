using Avalonia.Controls;
using Avalonia.Input;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Views;

/// <summary>Family: reminders, the next eight weeks, and adding dates.</summary>
public partial class FamilyView : UserControl
{
    public FamilyView() => InitializeComponent();

    // A reminder's or a date's right-click menu: the family diary, the gift, Remove.
    private void RowMenu(object? sender, ContextRequestedEventArgs e)
    {
        var lines = (sender as Control)?.DataContext switch
        {
            FamilyOccasionRow row => row.Menu(),
            FamilyReminderRow row => row.Menu(),
            _ => null,
        };
        if (lines is not null)
            e.Handled = Menus.Show(sender as Control, lines);
    }
}

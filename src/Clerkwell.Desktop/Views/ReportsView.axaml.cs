using Avalonia.Controls;
using Avalonia.Input;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Views;

public partial class ReportsView : UserControl
{
    public ReportsView() => InitializeComponent();

    // A month's row opens that month under the Month tab.
    private void MonthPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Control)?.DataContext is MonthRowViewModel row && DataContext is ReportsViewModel reports
            && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            e.Handled = true;
            reports.OpenMonth(row);
        }
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Views;

public partial class PlannerView : UserControl
{
    public PlannerView() => InitializeComponent();

    // A day's add line: Enter adds the task on that day, Esc or leaving it empty closes it.
    private void AddKey(object? sender, KeyEventArgs e)
    {
        if ((sender as Control)?.DataContext is not PlannerDayViewModel day)
            return;
        if (e.Key == Key.Enter)
        {
            day.AddCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            day.NewTask = "";
            day.IsAdding = false;
            e.Handled = true;
        }
    }

    private void AddLost(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is PlannerDayViewModel { NewTask.Length: 0 } day)
            day.IsAdding = false;
    }
}

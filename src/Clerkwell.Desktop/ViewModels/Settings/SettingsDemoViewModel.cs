using CommunityToolkit.Mvvm.Input;
using Clerkwell.Data;

namespace Clerkwell.Desktop.ViewModels;

// Settings, Demo data: switch between the real data and the demo, which lives in a folder of its own. Switching
// restarts Clerkwell, the same way restoring a backup does, so open work is saved first.
public sealed partial class SettingsDemoViewModel(AppServices services) : ViewModelBase
{
    public bool IsDemo => services.IsDemo;

    public string State => IsDemo
        ? "Clerkwell is showing demo data: two invented companies, their diary, mail, quotes, invoices and card spends. Nothing connects to Xero, mail or anything else real, and nothing is sent."
        : "Demo data fills Clerkwell with two invented companies, their diary, mail, quotes, invoices and card spends, to show what it does. It is kept in a folder of its own; your own data is left exactly as it is.";

    public string SwitchText => IsDemo ? "Back to my own data" : "Show demo data";

    /// <summary>Set by tests and the screenshot tool, which have no app to restart.</summary>
    internal Action<bool>? Switched { get; set; }

    [RelayCommand]
    private void Switch()
    {
        DataPaths.UseDemo(!IsDemo);
        if (Switched is { } told)
        {
            told(!IsDemo);
            return;
        }
        App.RestartAfterExit = true;
        if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow?.Close(); // the usual way out, so open work is saved first
    }
}

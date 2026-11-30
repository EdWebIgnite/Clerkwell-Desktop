namespace Clerkwell.Desktop.ViewModels;

public partial class SettingsViewModel
{
    public bool ShowShops => Current.Key == "shops";

    /// <summary>The Shops section, made the first time it shows and read again each time it does.</summary>
    public SettingsShopsViewModel Shops => field ??= new SettingsShopsViewModel(services);

    partial void OnCurrentChanged(Section oldValue, Section newValue)
    {
        OnPropertyChanged(nameof(ShowShops));
        if (newValue.Key == "shops")
            Shops.Refresh();
    }
}

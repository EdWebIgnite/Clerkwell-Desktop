namespace Clerkwell.Desktop.Tests;

/// <summary>
/// The default looks moved once to Clerkwell's own light and dark palettes: a PC on the old default moves over the
/// first time the app opens, and a look picked after that stays picked.
/// </summary>
public sealed class LookMoveTests
{
    [Fact]
    public void A_new_install_starts_on_the_Clerkwell_light_and_dark_looks()
    {
        var look = new AppearanceSettings();
        Assert.Equal(LightPalette.Clerkwell, look.LightPalette);
        Assert.Equal(DarkPalette.Clerkwell, look.DarkPalette);
    }

    [Fact]
    public void Graphite_saved_by_default_moves_to_Clerkwell_dark_once()
    {
        using var app = new TestApp();
        var settings = app.Services.Settings;
        settings.Appearance = settings.Appearance with { DarkPalette = DarkPalette.Graphite };

        settings.MoveToClerkwellDark();
        Assert.Equal(DarkPalette.Clerkwell, settings.Appearance.DarkPalette);

        // Picking Graphite again in Settings keeps it.
        settings.Appearance = settings.Appearance with { DarkPalette = DarkPalette.Graphite };
        settings.MoveToClerkwellDark();
        Assert.Equal(DarkPalette.Graphite, settings.Appearance.DarkPalette);
    }

    [Fact]
    public void Another_dark_look_is_left_as_it_is()
    {
        using var app = new TestApp();
        var settings = app.Services.Settings;
        settings.Appearance = settings.Appearance with { DarkPalette = DarkPalette.Midnight };

        settings.MoveToClerkwellDark();
        Assert.Equal(DarkPalette.Midnight, settings.Appearance.DarkPalette);
    }
}

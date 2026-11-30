using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Clerkwell.Core.Layout;

namespace Clerkwell.Desktop.Controls;

/// <summary>
/// What a <see cref="ColourButton"/> opens: the shared colour list as dots (the presets, then the person's own; one
/// click picks it), then "Other colour…", which shows the picker for any colour with "Add to my colours" under it.
/// Made when the button opens and let go when it closes.
/// </summary>
public sealed class ColourChoices : UserControl
{
    private readonly ColourButton button;
    private readonly WrapPanel dots = new() { ItemSpacing = 4, LineSpacing = 4 };
    private readonly StackPanel other = new() { Spacing = 6, IsVisible = false };
    private readonly Button otherLink = new() { Content = "Other colour…" };
    private readonly Button add = new() { Content = "Add to my colours" };
    private readonly TextBlock added = new() { Text = "In your colours", VerticalAlignment = VerticalAlignment.Center };

    public ColourChoices(ColourButton button)
    {
        this.button = button;
        Classes.Add("colourchoices");
        Width = SimpleColourPicker.Wide;
        otherLink.Classes.Add("link");
        otherLink.HorizontalAlignment = HorizontalAlignment.Left;
        otherLink.Click += (_, _) => ShowOther(!other.IsVisible);
        add.Classes.Add("quiet");
        add.HorizontalAlignment = HorizontalAlignment.Left;
        add.Click += (_, _) => AddMine();
        added.Classes.Add("muted");
        ToolTip.SetTip(add, "Keep this colour in the list offered everywhere a colour is picked, on both PCs");
        Avalonia.Automation.AutomationProperties.SetName(dots, "Colours");
        var picker = button.Picture();
        picker.Picked += (_, _) => ShowAdd();
        other.Children.Add(picker);
        other.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { add, added } });
        Content = new StackPanel { Spacing = 8, Children = { dots, otherLink, other } };
        ShowDots();
        // A colour that isn't in the list is shown in the picker straight away.
        ShowOther(!InList(button.Kept));
    }

    /// <summary>The dots as shown, for tests and the screenshot tool.</summary>
    public IReadOnlyList<Button> Dots => [.. dots.Children.OfType<Button>()];

    public bool ShowsPicker => other.IsVisible;

    private static ColourLibrarySettings Library => App.Services?.Settings.ColourLibrary ?? new ColourLibrarySettings();

    private static bool InList(string colour) => ColourLibrary.Hex(colour) is { } hex && ColourLibrary.All(Library).Any(c => c.Hex == hex);

    private void ShowDots()
    {
        dots.Children.Clear();
        var now = ColourLibrary.Hex(button.Kept);
        foreach (var colour in ColourLibrary.All(Library))
        {
            var rgb = Clerkwell.Core.Tools.Colours.Parse(colour.Hex)!.Value;
            var dot = new Button { Tag = colour.Hex, Content = new ColourSwatch { Colour = Color.FromRgb(rgb.R, rgb.G, rgb.B), Width = 20, Height = 20, Corner = 10 } };
            dot.Classes.Add("pickerdot");
            dot.Classes.Set("on", colour.Hex == now);
            ToolTip.SetTip(dot, ColourLibrary.IsPreset(colour.Hex) ? colour.Name : $"{colour.Name} (yours)");
            Avalonia.Automation.AutomationProperties.SetName(dot, colour.Name);
            dot.Click += (_, _) => Pick(colour.Hex);
            dots.Children.Add(dot);
        }
    }

    /// <summary>Picks a colour from the list and closes, as one click on a dot does.</summary>
    public void Pick(string hex)
    {
        var rgb = Clerkwell.Core.Tools.Colours.Parse(hex)!.Value;
        button.SetCurrentValue(ColourButton.ColourProperty, Color.FromRgb(rgb.R, rgb.G, rgb.B));
        button.Close();
    }

    private void ShowOther(bool show)
    {
        other.IsVisible = show;
        otherLink.Content = show ? "Fewer colours" : "Other colour…";
        ShowAdd();
    }

    private void ShowAdd()
    {
        var mine = InList(button.Kept);
        add.IsVisible = !mine && App.Services is not null && ColourLibrary.Hex(button.Kept) is not null;
        added.IsVisible = mine;
    }

    /// <summary>Adds the colour in the picker to the person's own, as "Add to my colours" does.</summary>
    public void AddMine()
    {
        if (App.Services is { } services && MyColours.Add(services, button.Kept, ShowDots))
            ShowAdd();
    }
}

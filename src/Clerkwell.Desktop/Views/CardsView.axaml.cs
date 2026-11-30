using Avalonia.Controls;
using Avalonia.Interactivity;
using Clerkwell.Desktop.Files;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Views;

/// <summary>Money's Cards tab: cards, budgets, receipts due and spends on the wrong company.</summary>
public partial class CardsView : UserControl
{
    public CardsView() => InitializeComponent();

    private void PickStatement(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CardsViewModel cards)
            BringIn(cards).Forget("Bringing in a card statement", tell: true);
    }

    private async Task BringIn(CardsViewModel cards)
    {
        var picked = await Picker.Files(this, "Pick the card statement", ["*.csv", "*.ofx", "*.qfx"], kindName: "Card statements");
        if (picked.Count > 0)
            cards.BringIn(Path.GetFileName(picked[0]), await File.ReadAllTextAsync(picked[0]));
    }

    private void SaveSheet(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CardsViewModel cards)
            Save(cards).Forget("Saving the personal spending sheet", tell: true);
    }

    private async Task Save(CardsViewModel cards)
    {
        if (await Picker.Save(this, "Save the personal spending sheet", cards.PersonalSheetName, ["*.csv"]) is { } path)
        {
            await File.WriteAllTextAsync(path, cards.PersonalSheet());
            cards.Message = $"Saved {Path.GetFileName(path)}.";
        }
    }
}

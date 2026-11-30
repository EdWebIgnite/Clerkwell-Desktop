using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Step 12: Money's Cards tab on the demo.</summary>
public sealed class CardsPageTests
{
    [Fact]
    public Task The_cards_tab_shows_receipts_due_and_flags_the_timber_on_the_studio_card() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        DemoLoader.LoadIfEmpty(demo, DateOnly.FromDateTime(DateTime.Today));
        var money = new MoneyViewModel(demo);
        money.ShowCardsCommand.Execute(null);
        var cards = money.CardsTab!;

        Assert.Equal(2, cards.Cards.Count);
        Assert.True(cards.HasReceipts);
        Assert.Contains(cards.Receipts, r => r.Late);
        var wrong = Assert.Single(cards.Wrong, w => w.What.StartsWith("Travis Perkins", StringComparison.Ordinal));
        Assert.Contains("Northfield Homes Ltd", wrong.Why, StringComparison.Ordinal);

        wrong.MoveCommand.Execute(null);
        Assert.DoesNotContain(cards.Wrong, w => w.What.StartsWith("Travis Perkins", StringComparison.Ordinal));
        Assert.True(demo.UndoLast());
        Assert.Contains(cards.Wrong, w => w.What.StartsWith("Travis Perkins", StringComparison.Ordinal));
        money.Dispose();
    });

    [Fact]
    public Task A_budget_is_added_and_shown_with_what_is_left() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        DemoLoader.LoadIfEmpty(demo, DateOnly.FromDateTime(DateTime.Today));
        var cards = new CardsViewModel(demo) { BudgetCategory = "Office", BudgetAmount = "250" };
        cards.AddBudgetCommand.Execute(null);
        Assert.Contains(cards.Budgets, b => b.Title == "Office" && b.Spent.Contains("left", StringComparison.Ordinal));
    });
}

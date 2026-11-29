using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>The drawers under the tabs across the top: each holds its area's pages, and picking one opens it.</summary>
public sealed class AreaDrawerTests
{
    [Fact]
    public Task Each_drawer_holds_its_areas_pages_in_the_order_the_area_lists_them() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var main = new MainViewModel(app.Services);
        string[] Titles(AppArea area) => [.. main.DrawerPart.For(area).Select(i => i.Title)];

        Assert.Equal(["Overview", "Clients", "Quotes", "Invoices", "Money", "Recurring", "All my pages", "Contacts", "Studio"], Titles(AppArea.Business));
        Assert.Equal(["My day", "Inbox", "Projects", "Calendar", "Time", "Templates"], Titles(AppArea.Planner));
        Assert.Equal(["Mail", "Contacts"], Titles(AppArea.Mail));
        Assert.Contains("Calculator", Titles(AppArea.Computer));
        Assert.Contains("Mark-up", Titles(AppArea.Tools));
    });

    [Fact]
    public Task Picking_a_page_in_a_drawer_opens_it_and_closes_the_drawer() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var main = new MainViewModel(app.Services);

        main.DrawerPart.Show(AppArea.Business);
        Assert.True(main.DrawerPart.IsOpen);
        main.DrawerPart.Items.Single(i => i.Title == "Invoices").OpenCommand.Execute(null);

        Assert.Equal(Page.Invoices, main.Selected.Key);
        Assert.False(main.DrawerPart.IsOpen);
    });
}

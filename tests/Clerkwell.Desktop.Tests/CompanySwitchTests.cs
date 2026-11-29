using Clerkwell.Core.Documents;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Step 8: the company switch on the billing pages and the company on a new quote or invoice.</summary>
public sealed class CompanySwitchTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public Task The_switch_shows_one_company_and_a_new_invoice_takes_its_vat() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        DemoLoader.LoadIfEmpty(demo, Today);
        var main = new MainViewModel(demo);
        main.GoTo(Page.Invoices);
        var invoices = main.Invoices;

        Assert.All(invoices.Rows, r => Assert.NotNull(r.Badge));
        invoices.Companies.Picked = invoices.Companies.Choices.Single(c => c.Value == "homes");
        Assert.All(invoices.Rows, r => Assert.Equal(("homes", (CompanyBadge?)null), (r.Stored.Document.CompanyId, r.Badge)));
        Assert.Equal("homes", demo.Settings.BillingCompany);

        invoices.NewCommand.Execute(null);
        var editor = invoices.Editor!;
        editor.CustomerName = "Greenway Lettings";
        editor.Lines[0].Description = "Kitchen fit";
        editor.Lines[0].Price = "1500";
        Assert.Equal("homes", editor.Company?.Value.Id);
        Assert.True(editor.HasVat);
        Assert.Contains("1,800.00", editor.Total, StringComparison.Ordinal);

        editor.Keep();
        editor.DeleteCommand.Execute(null);
        invoices.Companies.Picked = invoices.Companies.Choices[0];
        main.GoTo(Page.Quotes);
        main.GoTo(Page.Money);
        Assert.IsType<MoneyViewModel>(main.Current.Page);
    });
}

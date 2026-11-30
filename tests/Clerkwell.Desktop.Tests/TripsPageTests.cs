using Clerkwell.Core.Travel;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Tests;

/// <summary>Step 15: the travel planner on the demo.</summary>
public sealed class TripsPageTests
{
    [Fact]
    public Task The_demo_trip_flags_the_electric_drive_and_a_charge_fills_it() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        DemoLoader.LoadIfEmpty(demo, DateOnly.FromDateTime(DateTime.Today));
        var trips = new TripsViewModel(demo);

        Assert.Equal("Sam to York, Hollins Road site visit", trips.Open?.Name);
        Assert.Contains(trips.Gaps, g => g.Contains("no charge planned", StringComparison.Ordinal));

        trips.LegKindPicked = TripsViewModel.Kinds.Single(k => k.Value == LegKind.EvCharging);
        trips.LegTitle = "Gridserve, Wetherby";
        trips.LegDate = trips.Open!.Ends.ToDateTime(TimeOnly.MinValue);
        trips.LegStarts = "08:00";
        trips.LegEnds = "08:25";
        trips.AddLegCommand.Execute(null);

        Assert.DoesNotContain(trips.Gaps, g => g.Contains("charge", StringComparison.Ordinal));
        Assert.Contains(demo.Settings.Trips.Single().Legs, l => l.Title == "Gridserve, Wetherby");
    });

    [Fact]
    public Task The_travel_document_is_a_pdf() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var demo = AppServices.ForDemo(app.Store);
        DemoLoader.LoadIfEmpty(demo, DateOnly.FromDateTime(DateTime.Today));
        var pdf = new TripsViewModel(demo).MakeDocument()!;
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    });

    [Fact]
    public Task A_booking_mail_fills_the_boxes() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var trips = new TripsViewModel(app.Services) { NewName = "London", NewStarts = new DateTime(2026, 12, 8) };
        trips.AddTripCommand.Execute(null);
        trips.BookingText = "Your LNER e-tickets\nBooking reference: ABX7Q2P. Departs 8 December 09:00";
        trips.ReadBookingCommand.Execute(null);
        Assert.Equal((LegKind.Train, "ABX7Q2P", "09:00"), (trips.LegKindPicked.Value, trips.LegReference, trips.LegStarts));
    });
}

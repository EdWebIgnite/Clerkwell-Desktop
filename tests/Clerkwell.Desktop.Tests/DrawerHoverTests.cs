using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Clerkwell.Desktop.Controls;
using Clerkwell.Desktop.ViewModels;
using Clerkwell.Desktop.Views;

namespace Clerkwell.Desktop.Tests;

/// <summary>
/// Resting the pointer on a top tab opens its drawer, and it stays open while the pointer is on the tab or in the
/// drawer. It once shut the moment it opened (its light-dismiss layer took the pointer off the tab), so it opened
/// and shut over and over on Windows.
/// </summary>
public sealed class DrawerHoverTests
{
    // The app's timers only run while the screen thread's loop does.
    private static void Wait(int ms)
    {
        using var stop = new CancellationTokenSource(ms);
        Dispatcher.UIThread.MainLoop(stop.Token);
    }

    [Fact]
    public Task The_drawer_stays_open_with_the_pointer_still_on_its_tab_then_in_the_drawer_and_shuts_after_leaving_both() => Ui.Run(() =>
    {
        using var app = new TestApp();
        var main = new MainViewModel(app.Services);
        var window = new MainWindow { DataContext = main, Width = 1280, Height = 860 };
        window.Show();
        try
        {
            Wait(100);
            var areas = window.GetVisualDescendants().OfType<AreaBar>().First(a => a.Name == "Areas");
            var drawer = window.GetVisualDescendants().OfType<Popup>().First(p => p.Name == "Drawer");
            var tab = main.AreaTabs.Single(t => t.Area == AppArea.Planner);
            var onTab = areas.TranslatePoint(areas.PlaceOf(tab).Center, window)!.Value;

            window.MouseMove(onTab);
            Wait(1200);
            Assert.True(drawer.IsOpen);
            Assert.True(areas.IsPointerOver);

            var card = Assert.IsAssignableFrom<Control>(drawer.Child);
            var tabLeft = areas.TranslatePoint(areas.PlaceOf(tab).TopLeft, window)!.Value.X;
            Assert.InRange(card.TranslatePoint(default, window)!.Value.X, tabLeft - 1, tabLeft + 1); // under the tab, from its left edge
            window.MouseMove(card.TranslatePoint(new Point(40, 40), window)!.Value);
            Wait(800);
            Assert.True(drawer.IsOpen);

            window.MouseMove(new Point(640, 600));
            Wait(800);
            Assert.False(drawer.IsOpen);
        }
        finally
        {
            window.Close();
        }
    });
}

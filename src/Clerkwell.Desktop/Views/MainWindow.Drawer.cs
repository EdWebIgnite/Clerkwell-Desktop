using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Clerkwell.Desktop.ViewModels;

namespace Clerkwell.Desktop.Views;

// The drawers under the tabs across the top: resting the pointer on a tab for a moment opens a small drawer of
// that area's pages and tools, each an icon over a short name. It closes a moment after the pointer leaves both the
// tab and the drawer, or when one is picked. What it shows is made each time it opens, so a drawer nobody opens
// costs nothing.
public partial class MainWindow
{
    private static readonly TimeSpan DrawerOpensAfter = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan DrawerClosesAfter = TimeSpan.FromMilliseconds(300);

    private DispatcherTimer? drawerTimer;
    private AreaTab? drawerTab;
    private Rect drawerFrom;
    private bool overDrawer;

    private void WireDrawer(MainViewModel main)
    {
        Areas.Hovered += (tab, at) =>
        {
            drawerTab = tab as AreaTab;
            drawerFrom = at;
            if (drawerTab is not null)
                After(DrawerOpensAfter, () => OpenDrawer(main));
            else if (!overDrawer)
                After(DrawerClosesAfter, () => CloseDrawer(main));
        };
        // A click on the tab itself opens the whole area, and the drawer goes.
        Areas.AddHandler(PointerPressedEvent, (_, _) => CloseDrawer(main), Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Drawer.Closed += (_, _) => main.DrawerPart.Close();
        main.DrawerPart.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainDrawerPart.IsOpen) && !main.DrawerPart.IsOpen && Drawer.IsOpen)
                Drawer.IsOpen = false;
        };
    }

    private void After(TimeSpan wait, Action then)
    {
        drawerTimer?.Stop();
        drawerTimer = new DispatcherTimer { Interval = wait };
        drawerTimer.Tick += (_, _) =>
        {
            drawerTimer?.Stop();
            then();
        };
        drawerTimer.Start();
    }

    /// <summary>Opens a tab's drawer straight away, as resting the pointer on it would: for the screenshot tool.</summary>
    public void ShowDrawer(MainViewModel main, AreaTab tab)
    {
        drawerTab = tab;
        drawerFrom = Areas.PlaceOf(tab);
        OpenDrawer(main);
    }

    /// <summary>Opens the drawer for the tab under the pointer, below that tab.</summary>
    internal void OpenDrawer(MainViewModel main)
    {
        if (drawerTab is not { } tab)
            return;
        main.DrawerPart.Show(tab.Area);
        if (!main.DrawerPart.IsOpen)
        {
            Drawer.IsOpen = false;
            return;
        }
        Drawer.PlacementRect = drawerFrom;
        Drawer.Child = DrawerCard(main.DrawerPart.Items);
        Drawer.IsOpen = true;
    }

    private void CloseDrawer(MainViewModel main)
    {
        drawerTimer?.Stop();
        overDrawer = false;
        main.DrawerPart.Close();
        Drawer.IsOpen = false;
        Drawer.Child = null;
    }

    public Border DrawerCard(IReadOnlyList<DrawerItem> items)
    {
        var row = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = 92 * 6 };
        foreach (var item in items)
        {
            var tile = new Border
            {
                Classes = { "grouptile" },
                Child = new Controls.Icon { Data = this.FindResource("Icon." + item.Icon) as Geometry, Size = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            row.Children.Add(new Button
            {
                Classes = { "drawerentry" },
                Command = item.OpenCommand,
                Content = new StackPanel { Children = { tile, new TextBlock { Classes = { "drawername" }, Text = item.Title } } },
            });
        }
        var card = new Border { Classes = { "dockpopcard" }, Child = row, Margin = new Thickness(0, 6, 0, 0) };
        Looks.PopUps(card);
        card.PointerEntered += (_, _) =>
        {
            overDrawer = true;
            drawerTimer?.Stop();
        };
        card.PointerExited += (_, _) =>
        {
            overDrawer = false;
            if (DataContext is MainViewModel main)
                After(DrawerClosesAfter, () => { if (!overDrawer && drawerTab is null) CloseDrawer(main); });
        };
        return card;
    }
}

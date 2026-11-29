using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
            {
                // Already open on this tab: leave it be, so moving about on the tab doesn't open it again.
                if (Drawer.IsOpen && main.DrawerPart.Area == drawerTab.Area)
                    drawerTimer?.Stop();
                else
                    After(DrawerOpensAfter, () => OpenDrawer(main));
            }
            else
            {
                CloseSoon(main);
            }
        };
        // A click anywhere but in the drawer closes it (on the tab itself, the whole area opens as well), as do Esc
        // and the window going to the back.
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (Drawer.IsOpen && !(Drawer.Child is Visual card && e.Source is Visual hit && (hit == card || card.IsVisualAncestorOf(hit))))
                CloseDrawer(main);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (Drawer.IsOpen && e.Key == Key.Escape)
            {
                CloseDrawer(main);
                e.Handled = true;
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Deactivated += (_, _) => CloseDrawer(main);
        Drawer.Closed += (_, _) => main.DrawerPart.Close();
        main.DrawerPart.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainDrawerPart.IsOpen) && !main.DrawerPart.IsOpen && Drawer.IsOpen)
                Drawer.IsOpen = false;
        };
    }

    /// <summary>Closes the drawer in a moment, unless the pointer is back on the tabs or in the drawer by then.</summary>
    private void CloseSoon(MainViewModel main) => After(DrawerClosesAfter, () =>
    {
        if (!overDrawer && !Areas.IsPointerOver && Drawer.Child?.IsPointerOver != true)
            CloseDrawer(main);
    });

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

    public Border DrawerCard(IReadOnlyList<DrawerItem> items, bool hover = true)
    {
        var row = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = 92 * 6 };
        foreach (var item in items)
        {
            var tile = new Border
            {
                Classes = { "grouptile" },
                Child = new Controls.Icon { Data = this.FindResource("Icon." + item.Icon) as Geometry, Size = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            var entry = new Button
            {
                Classes = { "drawerentry" },
                Command = item.OpenCommand,
                Content = new StackPanel { Children = { tile, new TextBlock { Classes = { "drawername" }, Text = item.Title } } },
            };
            // The middle button opens the page in a window of its own instead.
            entry.AddHandler(PointerPressedEvent, (_, e) =>
            {
                if (e.GetCurrentPoint(entry).Properties.IsMiddleButtonPressed)
                {
                    item.PopOut();
                    e.Handled = true;
                }
            }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
            row.Children.Add(entry);
        }
        var card = new Border { Classes = { "dockpopcard" }, Child = row, Margin = new Thickness(0, 6, 0, 0) };
        Looks.PopUps(card);
        if (!hover)
            return card;
        card.PointerEntered += (_, _) =>
        {
            overDrawer = true;
            drawerTimer?.Stop();
        };
        card.PointerExited += (_, _) =>
        {
            overDrawer = false;
            if (DataContext is MainViewModel main)
                CloseSoon(main);
        };
        return card;
    }
}

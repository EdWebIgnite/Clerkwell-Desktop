using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clerkwell.Desktop.ViewModels;

/// <summary>A page or tool in a tab's drawer: an icon over a short name.</summary>
public sealed partial class DrawerItem(string title, string icon, Action open, Action close, Action? popOut = null)
{
    /// <summary>The middle button: the page in a window of its own. A tool has a window of its own already.</summary>
    public void PopOut()
    {
        close();
        (popOut ?? open)();
    }

    public string Title { get; } = title;
    public string Icon { get; } = icon;

    [RelayCommand]
    private void Open()
    {
        close();
        open();
    }
}

/// <summary>
/// The drawers under the tabs across the top. Resting the pointer on a tab opens a small drawer of that area's
/// pages and tools, each an icon with a short name; clicking the tab itself still opens the whole area. This is the
/// way round the app in place of a side tray. What a drawer holds is made when it opens.
/// </summary>
public sealed partial class MainDrawerPart(MainViewModel main, AppServices services) : ObservableObject
{
    /// <summary>The tab whose drawer is open, or null when none is.</summary>
    [ObservableProperty] public partial AppArea? Area { get; private set; }

    /// <summary>What the open drawer holds.</summary>
    [ObservableProperty] public partial IReadOnlyList<DrawerItem> Items { get; private set; } = [];

    public bool IsOpen => Area is not null;

    partial void OnAreaChanged(AppArea? value) => OnPropertyChanged(nameof(IsOpen));

    /// <summary>Opens a tab's drawer. An area with one page only has no drawer: its tab is enough.</summary>
    public void Show(AppArea area)
    {
        var items = For(area);
        if (items.Count < 2)
        {
            Close();
            return;
        }
        Items = items;
        Area = area;
    }

    public void Close()
    {
        Area = null;
        Items = [];
    }

    /// <summary>What a tab's drawer holds, in the order the area's own page lists it.</summary>
    public IReadOnlyList<DrawerItem> For(AppArea area)
    {
        var items = new List<DrawerItem>();
        void Page(string title, string icon, Desktop.Page page) => items.Add(new DrawerItem(title, icon, () => services.Go.To(page), Close, () => main.OpenInWindow(main[page])));
        void Tool(string title, string icon, ToolKind kind) => items.Add(new DrawerItem(title, icon, () => services.Go.Tool(kind), Close));

        switch (area)
        {
            case AppArea.Mail:
                Page("Mail", "Mail", Desktop.Page.Mail);
                Page("Contacts", "Contacts", Desktop.Page.Contacts);
                break;
            case AppArea.Planner:
                // The Planner's own pages, as its menu lists them, then the template gallery for a new project.
                foreach (var module in main.Modules.Where(m => m.InPlanner))
                    Page(module.Title, module.Icon, module.Key);
                items.Add(new DrawerItem("Templates", "Tiles", services.Go.NewProject, Close));
                break;
            case AppArea.Business:
                // Clients and billing is five pages in one: each gets its own place, as they're what's used most.
                Page("Overview", "Overview", Desktop.Page.Overview);
                foreach (var tab in main.BillingTabs)
                    Page(tab.Module.Title, tab.Module.Icon, tab.Module.Key);
                foreach (var entry in ToolCatalogue.All.Where(e => e.Area == AppArea.Business && e.Page is { } p && p != Desktop.Page.Overview && p != Desktop.Page.Billing))
                    Page(entry.Title, entry.Icon, entry.Page!.Value);
                break;
            default:
                foreach (var entry in ToolCatalogue.All.Where(e => e.Area == area))
                {
                    if (entry.Kind is { } kind)
                        Tool(entry.Title, entry.Icon, kind);
                    else if (entry.Page is { } page)
                        Page(entry.Title, entry.Icon, page);
                }
                break;
        }
        return items;
    }
}

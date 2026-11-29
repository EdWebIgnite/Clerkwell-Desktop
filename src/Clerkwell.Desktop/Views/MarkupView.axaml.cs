using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Clerkwell.Desktop.ViewModels;

using Clerkwell.Desktop.Files;

namespace Clerkwell.Desktop.Views;

public partial class MarkupView : UserControl
{
    // The window the Ctrl+V and Ctrl+Z handler went on. Asking for the window again when the page is taken
    // off screen finds nothing, which left the handler, and the whole page, held by the window for good.
    private TopLevel? keysOn;

    public MarkupView()
    {
        InitializeComponent();
        SnipButton.IsVisible = OperatingSystem.IsWindows();
        RecordButton.IsVisible = OperatingSystem.IsWindows();
        Canvas.MarkDrawn = mark => Markup?.Add(mark);
        Canvas.TextAsked = AskForText;
        DragDrop.SetAllowDrop(Canvas, true);
        Canvas.AddHandler(DragDrop.DragOverEvent, (_, e) => e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None);
        Canvas.AddHandler(DragDrop.DropEvent, Dropped);
    }

    private MarkupViewModel? Markup => DataContext as MarkupViewModel;

    // The wheel for any colour, made each time it opens: drag on it to try a colour, let go to keep it; a darker
    // or lighter slider; Pastel colours for the soft versions; and a box for a hex code.
    private void OpenWheel(object? sender, RoutedEventArgs e)
    {
        if (Markup is not { } markup || sender is not Control button)
            return;
        var wheel = new Controls.ColourWheel { Width = 180, Height = 180, Pastel = markup.Pastel, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
        var shade = new Slider { Minimum = 0.2, Maximum = 0.8, Value = 0.5, IsVisible = !markup.Pastel };
        Avalonia.Controls.ToolTip.SetTip(shade, "Darker or lighter");
        var pastel = new CheckBox { Content = "Pastel colours", IsChecked = markup.Pastel };
        var swatch = new Border { Width = 28, Height = 28, CornerRadius = new Avalonia.CornerRadius(6), Background = markup.PenBrush };
        var hex = new TextBox { Text = markup.PenHex, Width = 110, PlaceholderText = "#E03131" };
        var note = new TextBlock { Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        note.Bind(TextBlock.FontSizeProperty, note.GetResourceObservable("Text12"));
        void Shown()
        {
            swatch.Background = markup.PenBrush;
            hex.Text = markup.PenHex;
        }
        wheel.Picked += (colour, keep) =>
        {
            markup.UsePen(colour, keep);
            Shown();
        };
        shade.PropertyChanged += (_, change) =>
        {
            if (change.Property == Slider.ValueProperty)
                wheel.Lightness = 1 - shade.Value;
        };
        pastel.IsCheckedChanged += (_, _) =>
        {
            markup.Pastel = pastel.IsChecked == true;
            wheel.Pastel = markup.Pastel;
            shade.IsVisible = !markup.Pastel;
        };
        void TypedHex()
        {
            if (hex.Text is { Length: > 0 } text && text != markup.PenHex)
            {
                note.Text = markup.UseHex(text) ? "" : "Write a colour code like #E03131.";
                Shown();
            }
        }
        hex.KeyDown += (_, k) =>
        {
            if (k.Key == Key.Enter)
            {
                TypedHex();
                k.Handled = true;
            }
        };
        hex.LostFocus += (_, _) => TypedHex();
        var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8, Children = { swatch, hex } };
        var flyout = new Flyout
        {
            Placement = PlacementMode.BottomEdgeAlignedRight,
            Content = new StackPanel { Spacing = 10, Width = 200, Children = { wheel, shade, pastel, row, note } },
        };
        flyout.Closed += (_, _) =>
        {
            flyout.Content = null;
            if (wheelOpen == flyout)
                wheelOpen = null;
        };
        wheelOpen = flyout;
        flyout.ShowAt(button);
    }

    private Flyout? wheelOpen;

    /// <summary>Closes the colour wheel if it is open: for the screenshot tool.</summary>
    public void CloseWheel() => wheelOpen?.Hide();



    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Markup?.LoadClients();
        keysOn = TopLevel.GetTopLevel(this);
        keysOn?.AddHandler(KeyDownEvent, Keys, RoutingStrategies.Tunnel);
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        keysOn?.RemoveHandler(KeyDownEvent, Keys);
        keysOn = null;
        base.OnDetachedFromVisualTree(e);
    }

    // Ctrl+V pastes a screenshot, unless the cursor is in a text box. Ctrl+Z undoes the last mark.
    private void Keys(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control || TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox)
            return;
        if (e.Key == Key.V)
        {
            PasteImage(null, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Z && Markup?.UndoCommand.CanExecute(null) == true)
        {
            Markup.UndoCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void PasteImage(object? sender, RoutedEventArgs e) => PasteImageAsync(sender, e).Forget("Pasting the picture", tell: true);

    private async Task PasteImageAsync(object? sender, RoutedEventArgs e)
    {
        if (Markup is not { } markup || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;
        if (await clipboard.TryGetBitmapAsync() is { } bitmap)
            markup.Show(bitmap);
        else
            markup.Say("There's no picture to paste. Press Win+Shift+S, drag over the site, then Paste.", problem: true);
    }

    // Windows: the screen freezes; drag over the part wanted, click a window, or press Enter for all of it.
    private void TakeScreenshot(object? sender, RoutedEventArgs e) => App.Services?.Go.Screenshot(hideApp: true);

    // A client picked from either list. One-way, as a list being taken down clears its pick, which would
    // otherwise wipe the client chosen.
    private void ClientPicked(object? sender, SelectionChangedEventArgs e)
    {
        if (Markup is { } markup && (sender as ComboBox)?.SelectedItem is Clerkwell.Core.Clients.Client client)
            markup.Client = client;
    }

    private void RecordScreen(object? sender, RoutedEventArgs e) => App.Services?.Go.Record(hideApp: true);

    private void SaveRecordingAs(object? sender, RoutedEventArgs e) => SaveRecordingAsAsync().Forget("Saving the recording", tell: true);

    private async Task SaveRecordingAsAsync()
    {
        if (Markup?.Recording is not { } recording)
            return;
        if (await Picker.Save(this, "Save the recording", Clerkwell.Core.Tools.Recordings.FileName(Markup.Client?.Name, DateTime.Now), ["*.mp4"], "MP4 video", Markup.SaveFolder()) is { } path)
            await recording.SaveTo(path);
    }

    private void OpenImage(object? sender, RoutedEventArgs e) => OpenImageAsync(sender, e).Forget("Opening the picture", tell: true);

    private async Task OpenImageAsync(object? sender, RoutedEventArgs e)
    {
        if (Markup is null)
            return;
        if ((await Picker.Files(this, "Open a screenshot", ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif"], kindName: "Images")).FirstOrDefault() is { } path)
            Load(path);
    }

    private void Dropped(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath() is { } path)
            Load(path);
    }

    private void Load(string path)
    {
        try
        {
            Markup?.Show(new Bitmap(path));
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Markup?.Say("Couldn't open that as a picture.", problem: true);
        }
    }

    private void SavePng(object? sender, RoutedEventArgs e) => SavePngAsync(sender, e).Forget("Saving the picture", tell: true);

    private async Task SavePngAsync(object? sender, RoutedEventArgs e)
    {
        if (Markup is not { } markup || markup.Png() is not { } png)
            return;
        if (await Picker.Save(this, "Save the marked-up picture", markup.FileName, ["*.png"], "PNG image", markup.SaveFolder()) is not { } path)
            return;
        await File.WriteAllBytesAsync(path, png);
        markup.Say($"Saved {System.IO.Path.GetFileName(path)}.");
    }

    // The Text tool: a box where the picture was clicked; the words go on the picture at that spot.
    private Clerkwell.Core.Tools.MarkPoint textAt;

    private void AskForText(Clerkwell.Core.Tools.MarkPoint at, Avalonia.Point onCanvas)
    {
        textAt = at;
        TextEntry.Text = "";
        Avalonia.Controls.Canvas.SetLeft(TextEntry, Math.Min(onCanvas.X, Math.Max(0, Canvas.Bounds.Width - 220)));
        Avalonia.Controls.Canvas.SetTop(TextEntry, Math.Min(onCanvas.Y, Math.Max(0, Canvas.Bounds.Height - 40)));
        TextEntry.IsVisible = true;
        Dispatcher.UIThread.Post(() => TextEntry.Focus(), DispatcherPriority.Input);
    }

    private void TextEntryKeys(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            KeepText();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            TextEntry.IsVisible = false;
            e.Handled = true;
        }
    }

    private void TextEntryLost(object? sender, RoutedEventArgs e) => KeepText();

    private void KeepText()
    {
        if (!TextEntry.IsVisible)
            return;
        TextEntry.IsVisible = false;
        if (!string.IsNullOrWhiteSpace(TextEntry.Text))
            Markup?.AddText(textAt, TextEntry.Text);
    }
}

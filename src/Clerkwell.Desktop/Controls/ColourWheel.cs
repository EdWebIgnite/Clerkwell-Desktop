using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Clerkwell.Core.Tools;

namespace Clerkwell.Desktop.Controls;

/// <summary>
/// A colour wheel: hue round the edge, strength from the soft middle out. Click or drag to pick; with Pastel on it
/// shows the soft version of every colour. The picture is drawn when it is first shown or changes, and let go with
/// the control.
/// </summary>
public sealed class ColourWheel : Control
{
    public static readonly StyledProperty<bool> PastelProperty = AvaloniaProperty.Register<ColourWheel, bool>(nameof(Pastel));
    public static readonly StyledProperty<double> LightnessProperty = AvaloniaProperty.Register<ColourWheel, double>(nameof(Lightness), 0.5);

    private WriteableBitmap? picture;
    private Point? marker;
    private bool dragging;

    static ColourWheel() => AffectsRender<ColourWheel>(PastelProperty, LightnessProperty);

    public bool Pastel { get => GetValue(PastelProperty); set => SetValue(PastelProperty, value); }
    public double Lightness { get => GetValue(LightnessProperty); set => SetValue(LightnessProperty, value); }

    /// <summary>A colour is being tried (dragging) or picked (let go).</summary>
    public event Action<Rgb, bool>? Picked;

    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(availableSize.Width, availableSize.Height);
        return double.IsInfinity(side) ? new Size(180, 180) : new Size(side, side);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PastelProperty || change.Property == LightnessProperty)
        {
            picture?.Dispose();
            picture = null;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        picture?.Dispose();
        picture = null;
    }

    private double Size => Math.Min(Bounds.Width, Bounds.Height);

    /// <summary>The colour at a point, or null outside the wheel.</summary>
    public Rgb? ColourAt(Point point)
    {
        var radius = Size / 2;
        var dx = point.X - radius;
        var dy = point.Y - radius;
        var distance = Math.Sqrt(dx * dx + dy * dy) / radius;
        if (distance > 1.02)
            return null;
        var hue = (Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360;
        return MarkColour.OnWheel(hue, Math.Min(distance, 1), Lightness, Pastel);
    }

    private WriteableBitmap Draw(int size)
    {
        var bitmap = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var frame = bitmap.Lock();
        var row = new byte[frame.RowBytes];
        var radius = size / 2.0;
        for (var y = 0; y < size; y++)
        {
            Array.Clear(row);
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5 - radius;
                var dy = y + 0.5 - radius;
                var distance = Math.Sqrt(dx * dx + dy * dy) / radius;
                if (distance > 1)
                    continue;
                var hue = (Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360;
                var c = MarkColour.OnWheel(hue, distance, Lightness, Pastel);
                // A soft edge, so the circle isn't jagged.
                var alpha = Math.Clamp((1 - distance) * radius, 0, 1);
                var i = x * 4;
                row[i] = (byte)(c.B * alpha);
                row[i + 1] = (byte)(c.G * alpha);
                row[i + 2] = (byte)(c.R * alpha);
                row[i + 3] = (byte)(255 * alpha);
            }
            System.Runtime.InteropServices.Marshal.Copy(row, 0, frame.Address + y * frame.RowBytes, row.Length);
        }
        return bitmap;
    }

    public override void Render(DrawingContext context)
    {
        var size = (int)Math.Round(Size);
        if (size <= 0)
            return;
        if (picture is null || picture.PixelSize.Width != size)
        {
            picture?.Dispose();
            picture = Draw(size);
        }
        context.DrawImage(picture, new Rect(0, 0, size, size));
        if (marker is { } at)
        {
            context.DrawEllipse(null, new Pen(Brushes.White, 3), at, 7, 7);
            context.DrawEllipse(null, new Pen(Brushes.Black, 1), at, 8.5, 8.5);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        dragging = true;
        e.Pointer.Capture(this);
        Pick(e.GetPosition(this), keep: false);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (dragging)
            Pick(e.GetPosition(this), keep: false);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!dragging)
            return;
        dragging = false;
        e.Pointer.Capture(null);
        Pick(e.GetPosition(this), keep: true);
    }

    private void Pick(Point point, bool keep)
    {
        // Held to the edge while dragging past it.
        var radius = Size / 2;
        var dx = point.X - radius;
        var dy = point.Y - radius;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance > radius && distance > 0)
            point = new Point(radius + dx / distance * radius, radius + dy / distance * radius);
        if (ColourAt(point) is not { } colour)
            return;
        marker = point;
        InvalidateVisual();
        Picked?.Invoke(colour, keep);
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Clerkwell.Desktop.Controls;

/// <summary>
/// A line icon from Styles/Icons.axaml, drawn on a 24px grid and scaled to its size. It takes the text colour
/// of whatever it sits in, so an icon in the sidebar is white and one on a page is the page's text colour.
/// </summary>
public sealed class Icon : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty = AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<Icon>();
    public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<Icon, double>(nameof(Size), 18);

    /// <summary>A colour inside the lines, e.g. a folder's yellow in Files; none for the usual line icon.</summary>
    public static readonly StyledProperty<IBrush?> FillProperty = AvaloniaProperty.Register<Icon, IBrush?>(nameof(Fill));

    /// <summary>The line's width on the 24px grid: 2 as drawn, thinner for a big icon so it doesn't look heavy.</summary>
    public static readonly StyledProperty<double> StrokeWidthProperty = AvaloniaProperty.Register<Icon, double>(nameof(StrokeWidth), 2);

    static Icon()
    {
        AffectsRender<Icon>(DataProperty, ForegroundProperty, FillProperty, StrokeWidthProperty);
        AffectsMeasure<Icon>(SizeProperty);
    }

    public Geometry? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public double StrokeWidth { get => GetValue(StrokeWidthProperty); set => SetValue(StrokeWidthProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data || Foreground is not { } brush)
            return;
        var scale = Size / 24;
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
            context.DrawGeometry(Fill, new Pen(brush, StrokeWidth, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), data);
    }
}

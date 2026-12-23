using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Controls;

/// <summary>A drive drawn as one bar. Each part of the used space is a shade of the same colour.</summary>
public sealed class UsageBar : FrameworkElement
{
    private const double Gap = 2;
    private const double Radius = 4;
    private static readonly double[] Shades = [1, 0.75, 0.5];

    public static readonly DependencyProperty PartsProperty = Register<IReadOnlyList<UsagePart>>(nameof(Parts));

    public static readonly DependencyProperty FillProperty = Register<Brush>(nameof(Fill));

    public static readonly DependencyProperty OutlineProperty = Register<Brush>(nameof(Outline));

    public IReadOnlyList<UsagePart>? Parts
    {
        get => (IReadOnlyList<UsagePart>?)GetValue(PartsProperty);
        set => SetValue(PartsProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>Drawn around the whole drive, so free space is visible too.</summary>
    public Brush? Outline
    {
        get => (Brush?)GetValue(OutlineProperty);
        set => SetValue(OutlineProperty, value);
    }

    private static DependencyProperty Register<T>(string name) => DependencyProperty.Register(
        name, typeof(T), typeof(UsageBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>How strong the colour of a part is. "Other" is always the faintest.</summary>
    public static double Shade(int index, string name) => name == "Other" ? 0.35 : Shades[Math.Min(index, Shades.Length - 1)];

    public static IReadOnlyList<(double Left, double Width, double Opacity)> Layout(IReadOnlyList<UsagePart> parts, double width)
    {
        var segments = new List<(double, double, double)>();
        var left = 0.0;
        for (var i = 0; i < parts.Count && left < width; i++)
        {
            var room = Math.Min(parts[i].Share * width, width - left);

            // A gap separates the parts. The last part of a full bar needs none.
            var drawn = left + room >= width ? room : room - Gap;
            if (drawn > 0)
            {
                segments.Add((left, drawn, Shade(i, parts[i].Name)));
            }

            left += room;
        }

        return segments;
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var bounds = new Rect(RenderSize);
        if (bounds.Width < 2 || bounds.Height < 2)
        {
            return;
        }

        drawing.PushClip(new RectangleGeometry(bounds, Radius, Radius));
        foreach (var (left, width, opacity) in Layout(Parts ?? [], bounds.Width))
        {
            drawing.PushOpacity(opacity);
            drawing.DrawRectangle(Fill, null, new Rect(left, 0, width, bounds.Height));
            drawing.Pop();
        }

        drawing.Pop();
        bounds.Inflate(-0.5, -0.5);
        drawing.DrawRoundedRectangle(null, new Pen(Outline, 1), bounds, Radius, Radius);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(UsageBar owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override string GetClassNameCore() => nameof(UsageBar);
    }
}

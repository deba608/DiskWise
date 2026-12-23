using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Controls;

/// <summary>
/// Draws the open folder as tiles sized by space used. The list beside it holds the same rows for keyboard and
/// screen reader users, so this control is mouse only.
/// </summary>
public sealed class Treemap : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = Register<TreemapData>(
        nameof(Data), TreemapData.Empty, FrameworkPropertyMetadataOptions.AffectsRender);

    public static readonly DependencyProperty SelectedRowProperty = Register<SpaceRow?>(
        nameof(SelectedRow),
        null,
        FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault);

    public static readonly DependencyProperty OpenCommandProperty = Register<ICommand?>(nameof(OpenCommand), null);

    public static readonly DependencyProperty TileBrushProperty = Register<Brush?>(
        nameof(TileBrush), null, FrameworkPropertyMetadataOptions.AffectsRender);

    public static readonly DependencyProperty TextBrushProperty = Register<Brush?>(
        nameof(TextBrush), null, FrameworkPropertyMetadataOptions.AffectsRender);

    public static readonly DependencyProperty OutlinedProperty = Register<bool>(
        nameof(Outlined), false, FrameworkPropertyMetadataOptions.AffectsRender);

    private const double Gap = 2;
    private const double Padding = 6;
    private const double StrongestShade = 0.45;
    private const double WeakestShade = 0.12;

    private Rect[] _tiles = [];

    public TreemapData Data
    {
        get => (TreemapData)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public SpaceRow? SelectedRow
    {
        get => (SpaceRow?)GetValue(SelectedRowProperty);
        set => SetValue(SelectedRowProperty, value);
    }

    public ICommand? OpenCommand
    {
        get => (ICommand?)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    public Brush? TileBrush
    {
        get => (Brush?)GetValue(TileBrushProperty);
        set => SetValue(TileBrushProperty, value);
    }

    public Brush? TextBrush
    {
        get => (Brush?)GetValue(TextBrushProperty);
        set => SetValue(TextBrushProperty, value);
    }

    /// <summary>Draws borders in place of tints, for high contrast.</summary>
    public bool Outlined
    {
        get => (bool)GetValue(OutlinedProperty);
        set => SetValue(OutlinedProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        // An invisible background, so the mouse is noticed between tiles too.
        drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

        // Everything that is not a row of its own is one tile at the end.
        _tiles = TreemapLayout.Calculate([.. Data.Rows.Select(r => (double)r.Size), Data.RestSize], RenderSize);

        for (var i = 0; i < _tiles.Length; i++)
        {
            var tile = _tiles[i];
            if (tile.IsEmpty || tile.Width <= Gap || tile.Height <= Gap)
            {
                continue;
            }

            tile = new Rect(tile.X, tile.Y, tile.Width - Gap, tile.Height - Gap);
            var row = i < Data.Rows.Count ? Data.Rows[i] : null;
            var shade = StrongestShade - ((StrongestShade - WeakestShade) * i / _tiles.Length);

            if (Outlined)
            {
                var edge = new Rect(tile.X + 0.5, tile.Y + 0.5, tile.Width - 1, tile.Height - 1);
                drawing.DrawRoundedRectangle(null, new Pen(TextBrush, 1), edge, 4, 4);
            }
            else
            {
                drawing.PushOpacity(shade);
                drawing.DrawRoundedRectangle(TileBrush, null, tile, 4, 4);
                drawing.Pop();
            }

            if (row is not null && row == SelectedRow && tile.Width > 4 && tile.Height > 4)
            {
                var border = new Rect(tile.X + 1, tile.Y + 1, tile.Width - 2, tile.Height - 2);
                drawing.DrawRoundedRectangle(null, new Pen(TileBrush, 2), border, 4, 4);
            }

            DrawLabel(drawing, tile, row?.Name ?? "Everything else", row?.SizeLabel);
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (RowAt(e.GetPosition(this)) is not { } row)
        {
            return;
        }

        SelectedRow = row;
        if (e.ClickCount == 2)
        {
            OpenCommand?.Execute(row);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var text = RowAt(e.GetPosition(this))?.ToString();
        if (!Equals(ToolTip, text))
        {
            ToolTip = text;
        }
    }

    private static DependencyProperty Register<T>(
        string name, T defaultValue, FrameworkPropertyMetadataOptions options = FrameworkPropertyMetadataOptions.None) =>
        DependencyProperty.Register(name, typeof(T), typeof(Treemap), new FrameworkPropertyMetadata(defaultValue, options));

    private SpaceRow? RowAt(Point point)
    {
        var index = Array.FindIndex(_tiles, t => t.Contains(point));
        return index >= 0 && index < Data.Rows.Count ? Data.Rows[index] : null;
    }

    private void DrawLabel(DrawingContext drawing, Rect tile, string name, string? size)
    {
        var width = tile.Width - (2 * Padding);
        var title = Text(name, FontWeights.SemiBold);
        if (width < 32 || tile.Height < title.Height + (2 * Padding))
        {
            return;
        }

        title.MaxTextWidth = width;
        drawing.DrawText(title, new Point(tile.X + Padding, tile.Y + Padding));

        if (size is not null && tile.Height >= (2 * title.Height) + (2 * Padding))
        {
            var label = Text(size, FontWeights.Normal);
            label.MaxTextWidth = width;
            drawing.DrawText(label, new Point(tile.X + Padding, tile.Y + Padding + title.Height));
        }
    }

    private FormattedText Text(string text, FontWeight weight) => new(
        text,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface(TextBlock.GetFontFamily(this), FontStyles.Normal, weight, FontStretches.Normal),
        12,
        TextBrush ?? SystemColors.ControlTextBrush,
        VisualTreeHelper.GetDpi(this).PixelsPerDip)
    {
        MaxLineCount = 1,
        Trimming = TextTrimming.CharacterEllipsis,
    };
}

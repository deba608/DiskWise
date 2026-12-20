using System.Windows;
using System.Windows.Controls;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Controls;

/// <summary>Lays partitions side by side, with widths that follow their size.</summary>
public sealed class PartitionPanel : Panel
{
    private const double MinimumWidth = 84;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? Children.Count * MinimumWidth : availableSize.Width;
        var widths = Widths(width);
        double height = 0;

        for (var i = 0; i < widths.Length; i++)
        {
            Children[i].Measure(new Size(widths[i], availableSize.Height));
            height = Math.Max(height, Children[i].DesiredSize.Height);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var widths = Widths(finalSize.Width);
        double left = 0;

        for (var i = 0; i < widths.Length; i++)
        {
            Children[i].Arrange(new Rect(left, 0, widths[i], finalSize.Height));
            left += widths[i];
        }

        return finalSize;
    }

    private double[] Widths(double available) => PartitionWidths.Calculate(
        [.. Children.Cast<FrameworkElement>().Select(c => c.DataContext is PartitionItem item ? (double)item.Size : 0)],
        available,
        MinimumWidth);
}

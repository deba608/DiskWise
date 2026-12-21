using System.Windows;

namespace DiskWise.App.Controls;

/// <summary>Divides an area into tiles whose areas follow the sizes, keeping tiles close to square.</summary>
public static class TreemapLayout
{
    /// <param name="sizes">Biggest first.</param>
    /// <returns>One tile per size. Empty when the size is zero or there is no room.</returns>
    public static Rect[] Calculate(IReadOnlyList<double> sizes, Size area)
    {
        var tiles = new Rect[sizes.Count];
        Array.Fill(tiles, Rect.Empty);

        var total = sizes.Sum();
        if (total <= 0 || area.Width <= 0 || area.Height <= 0)
        {
            return tiles;
        }

        var scale = area.Width * area.Height / total;
        var free = new Rect(area);
        var start = 0;

        while (start < sizes.Count && sizes[start] > 0 && free.Width > 0 && free.Height > 0)
        {
            var side = Math.Min(free.Width, free.Height);
            var end = start + 1;
            var sum = sizes[start] * scale;
            var worst = WorstRatio(sizes[start] * scale, sizes[start] * scale, sum, side);

            // Add tiles to this strip while that makes its longest tile less stretched.
            while (end < sizes.Count && sizes[end] > 0)
            {
                var nextSum = sum + (sizes[end] * scale);
                var next = WorstRatio(sizes[start] * scale, sizes[end] * scale, nextSum, side);
                if (next > worst)
                {
                    break;
                }

                (sum, worst) = (nextSum, next);
                end++;
            }

            free = PlaceStrip(sizes, tiles, start, end, scale, sum, free);
            start = end;
        }

        return tiles;
    }

    private static double WorstRatio(double biggest, double smallest, double sum, double side) => Math.Max(
        side * side * biggest / (sum * sum),
        sum * sum / (side * side * smallest));

    private static Rect PlaceStrip(
        IReadOnlyList<double> sizes, Rect[] tiles, int start, int end, double scale, double sum, Rect free)
    {
        var isColumn = free.Width >= free.Height;
        var thickness = sum / (isColumn ? free.Height : free.Width);
        double offset = 0;

        for (var i = start; i < end; i++)
        {
            var length = sizes[i] * scale / thickness;
            tiles[i] = isColumn
                ? new Rect(free.X, free.Y + offset, thickness, length)
                : new Rect(free.X + offset, free.Y, length, thickness);
            offset += length;
        }

        return isColumn
            ? new Rect(free.X + thickness, free.Y, Math.Max(0, free.Width - thickness), free.Height)
            : new Rect(free.X, free.Y + thickness, free.Width, Math.Max(0, free.Height - thickness));
    }
}

namespace DiskWise.App.Controls;

public static class PartitionWidths
{
    /// <summary>Shares a width by size, while keeping every part at least <paramref name="minimum"/> wide.</summary>
    public static double[] Calculate(IReadOnlyList<double> sizes, double available, double minimum)
    {
        if (sizes.Count * minimum >= available)
        {
            return [.. sizes.Select(_ => available / sizes.Count)];
        }

        var widths = new double[sizes.Count];
        var open = Enumerable.Range(0, sizes.Count).ToList();

        // Raising one part to the minimum leaves less for the others, so repeat until none is too small.
        while (true)
        {
            var width = available - ((sizes.Count - open.Count) * minimum);
            var total = open.Sum(i => sizes[i]);
            var tooSmall = open.Where(i => total <= 0 || sizes[i] / total * width < minimum).ToList();

            if (tooSmall.Count == 0)
            {
                open.ForEach(i => widths[i] = sizes[i] / total * width);
                return widths;
            }

            tooSmall.ForEach(i => widths[i] = minimum);
            open.RemoveAll(tooSmall.Contains);
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using DiskWise.Core;
using DiskWise.Core.Disks;

namespace DiskWise.App.ViewModels;

/// <summary>One physical disk with its partitions, and the partition the user selected.</summary>
public sealed class DiskMap(DiskInfo disk) : ObservableObject
{
    private PartitionItem? _selected;

    public string Title { get; } = $"Disk {disk.Number}";

    public string Detail { get; } =
        $"{disk.Model ?? "Model not available"}, {(disk.Size is null ? "size not available" : SizeText.Format(disk.Size))}";

    public string Health { get; } = DiskHealthText.Explain(disk.Health);

    /// <summary>True when Windows reports a warning or a problem.</summary>
    public bool NeedsAttention { get; } = disk.Health is DiskHealth.Warning or DiskHealth.Unhealthy;

    public override string ToString() => $"{Title}, {Detail}. {Health}";

    public IReadOnlyList<PartitionItem> Partitions { get; } = [.. disk.Partitions.Select(p => new PartitionItem(p))];

    public PartitionItem? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                OnPropertyChanged(nameof(SelectedText));
            }
        }
    }

    public string SelectedText => Selected is { } item
        ? $"{item}. {item.Explanation}"
        : "Select a partition to see what it is for.";
}

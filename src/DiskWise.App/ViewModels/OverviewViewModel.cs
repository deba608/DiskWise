using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Disks;

namespace DiskWise.App.ViewModels;

/// <summary>Drives, disks and partitions shown on the Overview page.</summary>
public sealed class OverviewViewModel : ObservableObject
{
    private readonly IDiskInfoProvider _disks;

    private IReadOnlyList<DriveRow> _drives = [];
    private IReadOnlyList<DiskMap> _diskMaps = [];
    private string? _notice;

    public OverviewViewModel(IDiskInfoProvider disks)
    {
        _disks = disks;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    public IReadOnlyList<DriveRow> Drives
    {
        get => _drives;
        private set => SetProperty(ref _drives, value);
    }

    public IReadOnlyList<DiskMap> Disks
    {
        get => _diskMaps;
        private set => SetProperty(ref _diskMaps, value);
    }

    /// <summary>What could not be shown, or null when everything could.</summary>
    public string? Notice
    {
        get => _notice;
        private set => SetProperty(ref _notice, value);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var report = await _disks.ReadAsync(cancellationToken);

            Drives = [.. report.Drives.Select(d => new DriveRow(d))];
            Disks = [.. report.Disks.Select(d => new DiskMap(d))];
            Notice = report.PartitionsAvailable
                ? null
                : "Partition details are not available. Windows did not share them.";
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            Notice = "Could not read your drives. Press F5 to try again.";
        }
    }
}

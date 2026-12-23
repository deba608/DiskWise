using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public sealed partial class HistoryViewModel(IRunHistory history, IFileMover mover) : ObservableObject
{
    public event Action<PastRun>? UndoRequested;

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<HistoryRow> Runs { get; private set; } = [];

    [RelayCommand]
    private void Undo(PastRun run)
    {
        if (run.CanUndo && Runs.Any(row => row.Run == run))
        {
            UndoRequested?.Invoke(run);
        }
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task RefreshAsync(CancellationToken token)
    {
        Status = "Reading local history…";
        Runs = [];
        try
        {
            await mover.RecoverAsync(token);
            Runs = [.. (await history.ReadAsync(token)).Select(run => new HistoryRow(run))];
            Status = Runs.Count == 0 ? "Runs appear here after you clean or organize."
                : "Permanent deletions cannot be undone. Restore recycled files from the Recycle Bin. "
                    + "Undo moves back unchanged files when their original names are free.";
        }
        catch (OperationCanceledException)
        {
            Status = "Stopped loading history. Refresh to try again.";
        }
        catch (Exception)
        {
            Status = "Could not read local history. Refresh to try again.";
        }
    }
}

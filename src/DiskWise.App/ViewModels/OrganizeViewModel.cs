using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public sealed partial class MoveChoice : ObservableObject
{
    private readonly Action _changed;

    public MoveChoice(OrganizeRow row, Action changed, string? result = null)
    {
        Result = result;
        Row = row;
        _changed = changed;
        Selected = Available;
    }

    public OrganizeRow Row { get; }
    public bool Available => Row.Move is not null;
    public string? Result { get; }
    public string Destination => Result ?? (Row.Move is { } move
        ? Path.GetRelativePath(Path.GetDirectoryName(move.File.Path)!, move.Destination) : "Left alone");
    public string Note => Row.Problem is { } reason ? SkipReasonText.Format(reason) : Row.Note;

    public override string ToString() => $"{Row.Name}, {Destination}, {Note}";

    [ObservableProperty]
    public partial bool Selected { get; set; }

    partial void OnSelectedChanged(bool value) => _changed();
}

public sealed partial class OrganizeViewModel(IOrganizePlanner planner, Func<string?> pick,
    IFileMover mover, Func<Confirmation, bool> confirm) : ObservableObject
{
    private const string Month = "Month modified";

    [ObservableProperty]
    public partial string Folder { get; private set; } = planner.Downloads;

    public IReadOnlyList<string> SortOptions { get; } = ["Type", Month];

    [ObservableProperty]
    public partial string SortBy { get; set; } = "Type";

    [ObservableProperty]
    public partial string Status { get; private set; } = "Preview the files in this folder. Subfolders stay in place.";

    [ObservableProperty]
    public partial IReadOnlyList<MoveChoice> Rows { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    public partial bool IsScanning { get; private set; }

    public bool Idle => !IsScanning;
    public int SelectedCount => Rows.Count(r => r.Available && r.Selected);
    public string Summary => Rows.Count == 0 || Rows[0].Result is not null ? "" : $"{SelectedCount:N0} selected   ·   {Rows.Count - SelectedCount:N0} left alone";

    public Func<bool> OtherActionRunning { get; set; } = () => false;

    [ObservableProperty]
    public partial string? LastRun { get; private set; }

    public bool CanMove => Idle && !OtherActionRunning() && SelectedCount > 0;
    public bool CanUndo => Idle && !OtherActionRunning() && LastRun is not null;

    internal void Changed()
    {
        OnPropertyChanged(nameof(Summary));
        MoveCommand.NotifyCanExecuteChanged();
        UndoCommand.NotifyCanExecuteChanged();
    }

    // A preview made with the other order must not be approved by mistake.
    partial void OnSortByChanged(string value)
    {
        Rows = [];
        Status = "Preview to review the proposed moves.";
        Changed();
    }

    partial void OnIsScanningChanged(bool value) => Changed();

    [RelayCommand(CanExecute = nameof(CanMove))]
    private async Task MoveAsync(CancellationToken token)
    {
        if (!CanMove)
        {
            return;
        }

        var selected = Rows.Where(r => r.Available && r.Selected).Select(r => r.Row.Move!).ToArray();
        if (!confirm(new($"Move {selected.Length:N0} selected files?", Folder
            + Environment.NewLine + "You can undo this run from History. Existing files stay in place.", "Move files")))
        {
            return;
        }

        IsScanning = true;
        Status = "Moving selected files…";
        try
        {
            var run = await mover.MoveAsync(selected, token);
            LastRun = run.Outcomes.Any(o => o.Succeeded) ? run.Id : null;
            ShowResults(run.Outcomes, "Moved", token.IsCancellationRequested, selected.Length,
                selected.ToDictionary(m => m.File.Path, m => m.Destination));
        }
        catch (Exception)
        {
            Rows = [];
            Status = "Moving stopped. Check History before trying again.";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private async Task UndoAsync(CancellationToken token)
    {
        if (!CanUndo || !confirm(new("Undo this move?", Folder + Environment.NewLine
            + "Only unchanged files with a free original name will move back.", "Undo move")))
        {
            return;
        }

        IsScanning = true;
        Status = "Restoring files…";
        try
        {
            var outcomes = await mover.UndoAsync(LastRun!, token);
            ShowResults(outcomes, "Restored", token.IsCancellationRequested, outcomes.Count);
            if (!token.IsCancellationRequested && outcomes.All(o => o.Succeeded))
            {
                LastRun = null;
            }
        }
        catch (Exception)
        {
            Status = "Could not finish undo. Check History and try again.";
        }
        finally
        {
            IsScanning = false;
        }
    }

    internal void UndoFromHistory(PastRun run)
    {
        if (!Idle || OtherActionRunning() || !run.CanUndo)
        {
            return;
        }

        Rows = [];
        LastRun = run.RunId;
        Folder = run.Source ?? planner.Downloads;
        Status = $"Organize run from {run.When:g}. Choose Undo to restore these files.";
        Changed();
        UndoCommand.Execute(null);
    }

    private void ShowResults(IReadOnlyList<FileOutcome> outcomes, string action, bool stopped, int total,
        Dictionary<string, string>? destinations = null)
    {
        var done = outcomes.Count(o => o.Succeeded);
        Status = (stopped ? "Stopped. " : "") + $"{action} {done:N0} · Skipped or unconfirmed {total - done:N0}";
        Rows = outcomes.Select(o => new MoveChoice(new(Path.GetFileName(o.Path), null,
            o.Succeeded ? action : "", o.Problem), Changed, o.Succeeded && destinations is not null ? destinations[o.Path] : o.Path)).ToArray();
    }

    [RelayCommand]
    private void Choose(string target)
    {
        if (!Idle)
        {
            return;
        }

        var folder = target switch { "Downloads" => planner.Downloads, "Desktop" => planner.Desktop, _ => pick() };
        if (folder is not null)
        {
            Rows = [];
            LastRun = null;
            Folder = folder;
            Status = "Preview to review the proposed moves.";
            Changed();
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        PreviewCommand.Cancel();
        MoveCommand.Cancel();
        UndoCommand.Cancel();
    }

    [RelayCommand]
    private async Task PreviewAsync(CancellationToken token)
    {
        if (!Idle)
        {
            return;
        }

        IsScanning = true;
        Rows = [];
        LastRun = null;
        Changed();
        Status = "Checking files and available names…";
        try
        {
            var plan = await planner.PreviewAsync(Folder, SortBy == Month ? OrganizeBy.Month : OrganizeBy.Type, token);
            token.ThrowIfCancellationRequested();
            Rows = plan.Rows.Select(r => new MoveChoice(r, Changed)).ToArray();
            Status = plan.Problem is { } problem ? SkipReasonText.Format(problem) + " Choose another folder."
                : SelectedCount == 0 ? "No files to move." : "Untick any files you want to leave here.";
        }
        catch (OperationCanceledException)
        {
            Status = "Preview cancelled. No files changed.";
        }
        catch (Exception)
        {
            Status = "Could not preview this folder. Choose another folder or try again.";
        }
        finally
        {
            IsScanning = false;
            Changed();
        }
    }
}

using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public sealed partial class OrganizeViewModel(IOrganizePlanner planner, Func<string?> pick,
    IFileMover mover, Func<Confirmation, bool> confirm) : ObservableObject
{
    private const string Month = "Month modified";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial string Folder { get; private set; } = planner.Downloads;

    public IReadOnlyList<string> SortOptions { get; } = ["Type", Month];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Intro))]
    public partial string SortBy { get; set; } = "Type";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStatus))]
    public partial string Status { get; private set; } = "";

    /// <summary>The previewed files in the planner's order, or the outcome of each file after a run.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<MoveChoice> Rows { get; private set; } = [];

    /// <summary>Everything in the list, in order: folders, the files of opened folders, or the results.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ListLine> Lines { get; private set; } = [];

    /// <summary>The chosen line. It stays chosen when a folder opens or closes.</summary>
    [ObservableProperty]
    public partial object? SelectedLine { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    public partial bool IsScanning { get; private set; }

    // The folders, the line for what stays, or the results. Opened ones add their files to Lines.
    private IReadOnlyList<FoldingLine> _groups = [];

    public bool Idle => !IsScanning;
    public int SelectedCount => Rows.Count(r => r.Available && r.Selected);

    public string Title => "Organize " + (Path.GetFileName(Path.TrimEndingDirectorySeparator(Folder)) is { Length: > 0 } name ? name : Folder);

    public string Intro => SortBy == Month
        ? "Files go into folders by the month they were last changed, such as 2025-03."
        : "Files go into folders by type, such as Documents, Images and Videos.";

    public string Summary => SelectedCount switch
    {
        0 => "Nothing selected.",
        1 => "1 file will move. You can undo this later.",
        var count => $"{count:N0} files will move. You can undo this later.",
    };

    /// <summary>What another page is doing that stops moving, worded to follow "Available when", or null.</summary>
    public Func<string?> BlockedBy { get; set; } = () => null;

    public string? BlockedReason => BlockedBy() is { } task ? $"Available when {task}." : null;

    [ObservableProperty]
    public partial string? LastRun { get; private set; }

    // What the page shows. The folders stay in view behind the confirmation.
    public bool HasPreview => Rows.Any(r => r.Available);
    public bool PreviewIsMain => Idle && !HasPreview;
    public bool CanReview => Idle && HasPreview;
    public bool ShowUndo => Idle && !HasPreview && LastRun is not null;
    public bool ShowList => Idle && Lines.Count > 0;
    public bool ShowIntro => Idle && Lines.Count == 0 && LastRun is null;
    public bool ShowStatus => Status.Length > 0 && !CanReview;
    public string PreviewText => Lines.Count == 0 ? "Preview" : "Preview again";
    public string PreviewNote => ShowUndo ? "Undo puts back files that have not changed." : "Preview moves nothing.";

    public bool CanMove => Idle && BlockedBy() is null && SelectedCount > 0;
    public bool CanUndo => Idle && BlockedBy() is null && LastRun is not null;

    private void SelectionChanged()
    {
        OnPropertyChanged(nameof(Summary));
        MoveCommand.NotifyCanExecuteChanged();
    }

    internal void BlockedChanged()
    {
        OnPropertyChanged(nameof(BlockedReason));
        MoveCommand.NotifyCanExecuteChanged();
        UndoCommand.NotifyCanExecuteChanged();
    }

    private void ViewChanged()
    {
        foreach (var name in new[] { nameof(HasPreview), nameof(PreviewIsMain), nameof(CanReview), nameof(ShowUndo), nameof(ShowList),
            nameof(ShowIntro), nameof(ShowStatus), nameof(PreviewText), nameof(PreviewNote) })
        {
            OnPropertyChanged(name);
        }

        SelectionChanged();
        BlockedChanged();
    }

    private void Clear()
    {
        SelectedLine = null;
        Show([], []);
    }

    private void Show(IReadOnlyList<MoveChoice> rows, IReadOnlyList<FoldingLine> groups)
    {
        Rows = rows;
        _groups = groups;
        BuildLines(null);
    }

    private void ShowPlan(IReadOnlyList<OrganizeRow> plan)
    {
        MoveChoice[] rows = [.. plan.Select(r => new MoveChoice(r))];
        var groups = new List<FoldingLine>(rows.Where(r => r.Available)
            .GroupBy(r => Path.GetDirectoryName(r.Destination)!, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new MoveGroup(g.Key, [.. g], SelectionChanged, BuildLines)));
        MoveChoice[] staying = [.. rows.Where(r => !r.Available)];
        if (staying.Length > 0)
        {
            groups.Add(new StayFold(staying, BuildLines));
        }

        Show(rows, groups);
    }

    // One flat list, so a folder with 100,000 files still scrolls smoothly.
    private void BuildLines(ListLine? changed)
    {
        var lines = new List<ListLine>();
        foreach (var group in _groups)
        {
            lines.Add(group);
            if (group.IsOpen)
            {
                lines.AddRange(group switch
                {
                    MoveGroup folder => folder.Files,
                    StayFold fold => fold.Items.Select(i => new StayLine(i)),
                    ResultLine result => result.Group.Paths.Select(p => new PathLine(p)),
                    _ => Enumerable.Empty<ListLine>(),
                });
            }
        }

        // A list drops its selection when its lines are replaced.
        var selected = changed is not null && SelectedLine is not null && !lines.Contains(SelectedLine) ? changed : SelectedLine;
        Lines = lines;
        SelectedLine = selected;
        ViewChanged();
    }

    // A preview made with the other order must not be approved by mistake.
    partial void OnSortByChanged(string value)
    {
        // Results of a finished run hold for any order.
        if (_groups.Any(g => g is ResultLine))
        {
            return;
        }

        Status = "";
        Clear();
    }

    partial void OnLastRunChanged(string? value) => ViewChanged();

    partial void OnIsScanningChanged(bool value) => ViewChanged();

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
            ShowMoved(run.Outcomes, selected, token.IsCancellationRequested);
        }
        catch (Exception)
        {
            Clear();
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
            ShowRestored(outcomes, token.IsCancellationRequested);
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
        if (!Idle || BlockedBy() is not null || !run.CanUndo)
        {
            return;
        }

        Clear();
        LastRun = run.RunId;
        Folder = run.Source ?? planner.Downloads;
        Status = $"Organize run from {run.When:g}. Choose Undo to restore these files.";
        UndoCommand.Execute(null);
    }

    private void ShowMoved(IReadOnlyList<FileOutcome> outcomes, PlannedMove[] planned, bool stopped)
    {
        var destinations = planned.ToDictionary(m => m.File.Path, m => m.Destination);
        var results = Group(outcomes, "Moved {0}", o => destinations[o.Path]);
        foreach (var outcome in outcomes)
        {
            destinations.Remove(outcome.Path);
        }

        // After a cancel, files without an outcome were never reached. Otherwise nobody knows, so say that.
        if (destinations.Count > 0)
        {
            results.Add(new($"{destinations.Count:N0} " + (stopped ? "not moved: You stopped before these files." : CleanLog.NotConfirmed),
                [.. destinations.Keys]));
        }

        ShowResults(outcomes, "Moved", stopped, planned.Length, results);
    }

    private void ShowRestored(IReadOnlyList<FileOutcome> outcomes, bool stopped) =>
        ShowResults(outcomes, "Restored", stopped, outcomes.Count, Group(outcomes, "Restored {0} from here", o => o.Path));

    private static List<ResultGroup> Group(IReadOnlyList<FileOutcome> outcomes, string done, Func<FileOutcome, string> path)
    {
        var results = new List<ResultGroup>();
        string[] moved = [.. outcomes.Where(o => o.Succeeded).Select(path)];
        if (moved.Length > 0)
        {
            results.Add(new(string.Format(CultureInfo.CurrentCulture, done, moved.Length == 1 ? "1 file" : $"{moved.Length:N0} files"), moved));
        }

        foreach (var reason in outcomes.Where(o => !o.Succeeded).GroupBy(o => o.Problem!.Value))
        {
            string[] paths = [.. reason.Select(o => o.Path)];
            results.Add(new($"{paths.Length:N0} " + (reason.Key == SkipReason.Unconfirmed ? CleanLog.NotConfirmed
                : "skipped: " + SkipReasonText.Format(reason.Key)), paths));
        }

        return results;
    }

    private void ShowResults(IReadOnlyList<FileOutcome> outcomes, string action, bool stopped, int total, List<ResultGroup> results)
    {
        var done = outcomes.Count(o => o.Succeeded);
        Status = (stopped ? "Stopped. " : "") + $"{action} {done:N0} · Skipped or unconfirmed {total - done:N0}";
        SelectedLine = null;
        Show([.. outcomes.Select(o => new MoveChoice(new(Path.GetFileName(o.Path), null, o.Succeeded ? action : "", o.Problem), o.Path))],
            [.. results.Select(r => new ResultLine(r, BuildLines))]);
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
            LastRun = null;
            Folder = folder;
            Status = "";
            Clear();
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
        LastRun = null;
        Clear();
        Status = "Checking files and available names…";
        try
        {
            var plan = await planner.PreviewAsync(Folder, SortBy == Month ? OrganizeBy.Month : OrganizeBy.Type, token);
            token.ThrowIfCancellationRequested();
            ShowPlan(plan.Rows);
            Status = plan.Problem is { } problem ? SkipReasonText.Format(problem) + " Choose another folder."
                : SelectedCount == 0 ? "No files to move." : "";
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
        }
    }
}

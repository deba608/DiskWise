using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public enum CleanState
{
    NotChecked,
    Checking,
    Found,
    NothingFound,
    Cleaning,
    Cleaned,
}

public sealed partial class CleanViewModel : ObservableObject
{
    private readonly ICleanupAnalyzer _analyzer;
    private readonly IFileRemover _remover;
    private readonly IExclusions _store;
    private readonly Func<string?> _pick;
    private readonly Func<Confirmation, bool> _confirm;
    private bool _settingsReady;

    public CleanViewModel(ICleanupAnalyzer analyzer, IFileRemover remover, IExclusions store,
        Func<string?> pick, Func<Confirmation, bool> confirm, IRunHistory? history = null)
    {
        _analyzer = analyzer;
        _remover = remover;
        _store = store;
        _pick = pick;
        _confirm = confirm;
        _history = history;
    }

    private readonly IRunHistory? _history;
    private IReadOnlyList<ResultLine> _results = [];
    private CleanBin? _bin;
    private CleanFold? _fold;

    [ObservableProperty]
    public partial string ExclusionNotice { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStatus))]
    public partial string Status { get; private set; } = "";

    /// <summary>The groups found by the last check, without the Recycle Bin.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CleanRow> Rows { get; private set; } = [];

    /// <summary>Everything in the list, in order: headings, groups, the files of opened groups, or the results.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ListLine> Lines { get; private set; } = [];

    /// <summary>The chosen line. It stays chosen when a group opens or closes.</summary>
    [ObservableProperty]
    public partial object? SelectedLine { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExcludedText))]
    public partial IReadOnlyList<string> Excluded { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<ResultGroup> Results { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(CleanCommand), nameof(EmptyBinCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>Where the page is, for screens that only summarize it.</summary>
    [ObservableProperty]
    public partial CleanState State { get; private set; }

    /// <summary>When the last check or clean finished.</summary>
    public DateTime? StateTime { get; private set; }

    // Emptying the Recycle Bin is a separate action, so it is not part of these totals.
    public long DefaultBytes => Rows.Where(r => r.Group.Rule.SelectedByDefault).Sum(r => r.Group.Bytes);
    public long OtherBytes => Rows.Where(r => !r.Group.Rule.SelectedByDefault).Sum(r => r.Group.Bytes);
    public bool HasSkips => Rows.Any(r => r.HasSkips || r.WaitsForApp);

    public bool Idle => !IsScanning;

    /// <summary>What another page is doing that stops cleaning, worded to follow "Available when", or null.</summary>
    public Func<string?> BlockedBy { get; set; } = () => null;

    public string? BlockedReason => BlockedBy() is { } task ? $"Available when {task}." : null;

    /// <summary>Asks the window to open Settings, the only place that edits excluded folders.</summary>
    public event Action? SettingsRequested;

    public string ExcludedText => Excluded.Count == 0 ? "Excluded folders" : $"Excluded folders ({Excluded.Count:N0})";

    // What the page shows. The groups stay in view behind the confirmation.
    public bool IsBusy => State is CleanState.Checking or CleanState.Cleaning;
    public bool ShowList => !IsBusy && Lines.Count > 0;
    public bool ShowIntro => !IsBusy && Lines.Count == 0;
    public bool ShowStatus => Status.Length > 0 && State != CleanState.Found;
    public bool CanReview => State == CleanState.Found;
    public bool CheckIsMain => !IsBusy && !CanReview;
    public string CheckText => Lines.Count == 0 ? "Check for files" : "Check again";
    public string CheckedText => State is CleanState.Found or CleanState.NothingFound ? $"Checked at {StateTime:t}" : "";

    private IEnumerable<CleanupGroup> Selected => Rows.Where(r => r.Selected && r.Available).Select(r => r.Group);

    public string Summary => Selected.Any() ? SizeText.Format(Selected.Sum(g => g.Bytes)) + " selected." : "Nothing selected.";

    /// <summary>What cleaning the ticked groups would do.</summary>
    public string Effect
    {
        get
        {
            var permanent = Selected.Where(g => g.Rule.Action == "permanent").ToArray();
            var recycle = Selected.Where(g => g.Rule.Action != "permanent").ToArray();
            return (permanent.Length, recycle.Length) switch
            {
                (0, 0) => "",
                (_, 0) => "Permanent, cannot be undone.",
                (0, _) => "Goes to the Recycle Bin.",
                _ => $"{SizeText.Format(permanent.Sum(g => g.Bytes))} permanent, "
                    + $"{SizeText.Format(recycle.Sum(g => g.Bytes))} to the Recycle Bin.",
            };
        }
    }

    private static string Quantity(long count, string noun) => count == 1 ? $"1 {noun}" : $"{count:N0} {noun}s";

    private void Refresh()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(Effect));
        BlockedChanged();
    }

    internal void BlockedChanged()
    {
        OnPropertyChanged(nameof(BlockedReason));
        CleanCommand.NotifyCanExecuteChanged();
        EmptyBinCommand.NotifyCanExecuteChanged();
    }

    partial void OnStateChanged(CleanState value) => ViewChanged();

    private void ViewChanged()
    {
        foreach (var name in new[] { nameof(IsBusy), nameof(ShowList), nameof(ShowIntro), nameof(ShowStatus),
            nameof(CanReview), nameof(CheckIsMain), nameof(CheckText), nameof(CheckedText) })
        {
            OnPropertyChanged(name);
        }
    }

    // One flat list, so a group with 100,000 files still scrolls smoothly.
    private void BuildLines(ListLine? changed)
    {
        var lines = new List<ListLine>();
        foreach (var result in _results)
        {
            lines.Add(result);
            if (result.IsOpen)
            {
                lines.AddRange(result.Group.Paths.Select(p => new PathLine(p)));
            }
        }

        foreach (var permanent in new[] { true, false })
        {
            var rows = Rows.Where(r => r.IsPermanent == permanent && (r.Available || r.WaitsForApp)).ToArray();
            if (rows.Length > 0)
            {
                lines.Add(new CleanHeading(permanent ? "Deleted permanently" : "Moved to the Recycle Bin", permanent));
            }

            foreach (var row in rows)
            {
                lines.Add(row);
                if (row.IsOpen)
                {
                    if (row.Group.Note is { } note)
                    {
                        lines.Add(new CleanNote(note));
                    }

                    lines.AddRange(row.Group.Items.Select(i => new CleanFile(i)));
                }
            }
        }

        var showBin = _bin is { } bin && (bin.Available || bin.Group.Note is not null);
        if (showBin)
        {
            lines.Add(new CleanHeading("Recycle Bin"));
            lines.Add(_bin!);
        }

        if (_fold is not null)
        {
            lines.Add(_fold);
            if (_fold.IsOpen)
            {
                lines.AddRange(Rows.Where(IsEmpty));
                if (_bin is not null && !showBin)
                {
                    lines.Add(_bin);
                }
            }
        }

        // A list drops its selection when its lines are replaced.
        var selected = changed is not null && SelectedLine is not null && !lines.Contains(SelectedLine) ? changed : SelectedLine;
        Lines = lines;
        SelectedLine = selected;
        ViewChanged();
    }

    private static bool IsEmpty(CleanRow row) => !row.Available && !row.WaitsForApp;

    private void ShowGroups(IReadOnlyList<CleanupGroup> groups)
    {
        Rows = [.. groups.Where(g => g.Rule.KnownFolder != "RecycleBin")
            .Select(g => new CleanRow(g, Refresh, BuildLines) { Selected = g.Count > 0 && g.Rule.SelectedByDefault })];
        _bin = groups.FirstOrDefault(g => g.Rule.KnownFolder == "RecycleBin") is { } found
            ? new CleanBin(found, () =>
            {
                if (EmptyBinCommand.CanExecute(null))
                {
                    EmptyBinCommand.Execute(null);
                }
            })
            : null;
        var empty = Rows.Count(IsEmpty) + (_bin is { Available: false, Group.Note: null } ? 1 : 0);
        _fold = empty == 0 ? null : new CleanFold(empty, Rows.Count(r => IsEmpty(r) && r.HasSkips), BuildLines);
        BuildLines(null);
        Refresh();
    }

    private void ShowResults(IReadOnlyList<ResultGroup> results)
    {
        Results = results;
        _results = [.. results.Select(r => new ResultLine(r, BuildLines))];
        BuildLines(null);
    }

    private void Reset()
    {
        SelectedLine = null;
        Rows = [];
        _bin = null;
        _fold = null;
        ShowResults([]);
        Refresh();
        State = CleanState.NotChecked;
    }

    public void LoadSettings()
    {
        try
        {
            Excluded = _store.Load();
            _settingsReady = true;
            ExclusionNotice = "";
        }
        catch (Exception)
        {
            SettingsUnreadable();
        }
    }

    private void SettingsUnreadable()
    {
        _settingsReady = false;
        Reset();
        Status = ExclusionNotice = "Could not read excluded folders. Check your DiskWise settings and try again.";
    }

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task CheckAsync(CancellationToken token)
    {
        Reset();
        LoadSettings();
        if (!_settingsReady)
        {
            return;
        }

        IsScanning = true;
        try
        {
            State = CleanState.Checking;
            Status = "Checking files…";
            var progress = new Progress<string>(name =>
            {
                if (IsScanning && CheckCommand.IsRunning)
                {
                    Status = "Checking " + name + "…";
                }
            });
            var groups = await _analyzer.AnalyzeAsync(Excluded, progress, token);
            token.ThrowIfCancellationRequested();
            ShowGroups(groups);
            StateTime = DateTime.Now;
            State = DefaultBytes + OtherBytes > 0 || Rows.Any(r => r.Available) ? CleanState.Found : CleanState.NothingFound;
            Status = State == CleanState.Found ? "Review the groups before cleaning." : "No matching files found.";
            if (HasSkips)
            {
                Status += " Some locations were skipped.";
            }
        }
        catch (OperationCanceledException)
        {
            State = CleanState.NotChecked;
            Status = "Check cancelled. No files changed.";
        }
        catch (Exception)
        {
            State = CleanState.NotChecked;
            Status = "Could not check files. Try again.";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    [RelayCommand]
    private void Cancel()
    {
        CheckCommand.Cancel();
        CleanCommand.Cancel();
        EmptyBinCommand.Cancel();
    }

    [RelayCommand]
    private void Add()
    {
        if (!_settingsReady)
        {
            LoadSettings();
        }

        if (Idle && _pick() is { } path)
        {
            Save(Excluded.Append(path).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        }
    }

    [RelayCommand]
    private void Remove(string path) => Save(Excluded.Where(p => p != path).ToArray());

    private void Save(string[] folders)
    {
        if (!Idle || !_settingsReady)
        {
            return;
        }

        try
        {
            _store.Save(folders);
            Excluded = folders;
            Reset();
            Status = ExclusionNotice = "Excluded folders saved. Check again to update the list.";
        }
        catch (Exception)
        {
            Status = ExclusionNotice = "Could not save excluded folders. Check the folder and try again.";
            Reset();
        }
    }

    private bool CanClean => Idle && Selected.Any() && BlockedReason is null;

    private bool CanEmptyBin => Idle && _bin is { Available: true } && BlockedReason is null;

    private static Confirmation Question(CleanupGroup[] groups)
    {
        if (groups[0].Bin is { } bin)
        {
            return new($"Permanently delete all {Quantity(bin.Count, "item")} in the Recycle Bin?",
                $"This empties the entire bin on all drives ({SizeText.Format(bin.Bytes)}). This cannot be undone.",
                "Empty Recycle Bin", Permanent: true);
        }

        var permanent = groups.Where(g => g.Rule.Action == "permanent").Sum(g => g.Count);
        var recycle = groups.Sum(g => g.Count) - permanent;
        var lines = new List<string>();
        if (permanent > 0)
        {
            lines.Add($"Permanently delete {Quantity(permanent, "file")}. Empty subfolders left by these files will also be removed. This cannot be undone.");
        }

        if (recycle > 0)
        {
            lines.Add($"Move {Quantity(recycle, "file")} to the Recycle Bin. Space is freed only when you empty it.");
        }

        return new($"Clean {SizeText.Format(groups.Sum(g => g.Bytes))} of selected files?",
            string.Join(Environment.NewLine, lines), permanent == 0 ? "Move to Recycle Bin"
                : recycle == 0 ? "Permanently delete" : "Permanently delete and recycle", permanent > 0);
    }

    // The plan was made with the folders excluded at that time.
    private bool ExclusionsUnchanged()
    {
        try
        {
            if (_store.Load().SequenceEqual(Excluded) && _settingsReady)
            {
                return true;
            }
        }
        catch (Exception)
        {
            SettingsUnreadable();
            return false;
        }

        Reset();
        Status = "Excluded folders changed. Check again.";
        return false;
    }

    private const string BinNotConfirmed = "The Recycle Bin was not confirmed empty. Check it in Windows.";

    [RelayCommand(CanExecute = nameof(CanEmptyBin))]
    private async Task EmptyBinAsync(CancellationToken token)
    {
        if (!CanEmptyBin || _bin?.Group is not { Bin: { } bin } group)
        {
            return;
        }

        IsScanning = true;
        long deleted = 0;
        ResultGroup result;
        try
        {
            if (!ExclusionsUnchanged() || !_confirm(Question([group])))
            {
                return;
            }

            State = CleanState.Cleaning;
            Status = "Emptying the Recycle Bin…";
            var problem = await _remover.EmptyBinAsync(bin, token);
            deleted = problem is null ? bin.Count : 0;
            result = new(problem switch
            {
                null => $"Emptied the Recycle Bin: {Quantity(bin.Count, "item")}",
                // Windows may have deleted some or all of it before the problem.
                SkipReason.Unconfirmed or SkipReason.Failed => BinNotConfirmed,
                { } reason => "The Recycle Bin was not emptied. " + SkipReasonText.Format(reason),
            }, []);
            Status = Totals(deleted, 0, bin.Count - deleted, problem is null ? bin.Bytes : 0);
        }
        catch (Exception)
        {
            result = new(BinNotConfirmed, []);
            Status = "Cleaning stopped. Check the results and scan again.";
        }
        finally
        {
            IsScanning = false;
        }

        await FinishAsync(deleted, 0, bin.Count - deleted, [result]);
    }

    private static string Totals(long deleted, long recycled, long skipped, long bytes) =>
        $"Permanently deleted {deleted:N0} · Recycled {recycled:N0} · Skipped or unconfirmed "
        + $"{skipped:N0} · Estimated space freed {SizeText.Format(bytes)}";

    private async Task FinishAsync(long deleted, long recycled, long skipped, IReadOnlyList<ResultGroup> results)
    {
        Reset();
        ShowResults(results);
        if (deleted + recycled > 0)
        {
            StateTime = DateTime.Now;
            State = CleanState.Cleaned;
        }

        if (_history is not null)
        {
            try
            {
                await _history.RecordCleanAsync(deleted, recycled, skipped);
            }
            catch (Exception)
            {
                Status += " Could not save this run to History.";
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanClean))]
    private async Task CleanAsync(CancellationToken token)
    {
        if (!CanClean)
        {
            return;
        }

        var groups = Selected.ToArray();
        IsScanning = true;
        var log = new CleanLog();
        long deleted = 0, recycled = 0, bytes = 0;
        try
        {
            if (!ExclusionsUnchanged())
            {
                return;
            }

            if (!_confirm(Question(groups)))
            {
                return;
            }

            State = CleanState.Cleaning;
            foreach (var group in groups)
            {
                if (token.IsCancellationRequested)
                {
                    break;
                }

                Status = "Cleaning " + group.Rule.Name + "…";
                var removed = new Dictionary<CleanupFolder, List<string>>();
                foreach (var batch in group.Items.GroupBy(i => i.Folder).SelectMany(g => g.Chunk(64)))
                {
                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    if (_analyzer.IsRunning(group.Rule))
                    {
                        log.Leave(group.Items, "skipped: The browser is open.");
                        break;
                    }

                    var files = batch.Select(i => i.File).ToArray();
                    var permanent = group.Rule.Action == "permanent";
                    var outcomes = permanent
                        ? await _remover.DeletePermanentlyAsync(files, batch[0].Folder!, token)
                        : await _remover.RecycleAsync(files, null, token);
                    foreach (var outcome in outcomes)
                    {
                        if (outcome.Problem is { } reason)
                        {
                            log.Problem(outcome.Path, reason);
                        }
                        else if (permanent)
                        {
                            if (batch[0].Folder is { } scope)
                            {
                                if (!removed.TryGetValue(scope, out var paths))
                                {
                                    removed[scope] = paths = [];
                                }

                                paths.Add(outcome.Path);
                            }

                            deleted++;
                            bytes += files.First(f => f.Path == outcome.Path).Identity.Size;
                            log.Deleted(outcome.Path);
                        }
                        else
                        {
                            recycled++;
                            log.Recycled(outcome.Path);
                        }
                    }

                    Status = $"Processed {log.Count:N0} items…";
                }

                foreach (var (scope, paths) in removed)
                {
                    var folders = await _remover.RemoveEmptiedFoldersAsync(scope, paths, token);
                    foreach (var folder in folders)
                    {
                        log.Folder(folder.Path, folder.Problem);
                    }
                }
            }

            log.Leave(groups.SelectMany(g => g.Items), token.IsCancellationRequested
                ? "not processed: You stopped before these files."
                : CleanLog.NotConfirmed);
            Status = (token.IsCancellationRequested ? "Stopped. " : "")
                + Totals(deleted, recycled, groups.Sum(g => g.Count) - deleted - recycled, bytes);
        }
        catch (Exception)
        {
            // The result of the last files is unknown, so they are not reported as untouched.
            log.Leave(groups.SelectMany(g => g.Items), "not confirmed: Cleaning stopped early. Check these files.");
            Status = "Cleaning stopped. Check the results and scan again.";
        }
        finally
        {
            IsScanning = false;
        }

        await FinishAsync(deleted, recycled, groups.Sum(g => g.Count) - deleted - recycled, log.ToGroups());
    }
}

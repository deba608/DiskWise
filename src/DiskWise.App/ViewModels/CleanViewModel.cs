using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public sealed partial class CleanRow(CleanupGroup group, Action changed) : ObservableObject
{
    public CleanupGroup Group => group;
    public bool HasFiles => group.Items.Count > 0;
    public bool Available => group.Count > 0;
    public string Size => SizeText.Format(group.Bytes);
    public string Count => group.Count == 1 ? "1 item" : $"{group.Count:N0} items";
    public string Risk => group.Rule.Risk == "low" ? "Low risk" : "Review";
    public string ActionText => group.Rule.Action == "permanent" ? "Permanent" : "Recycle";
    public string Details => group.Rule.Explanation + (group.Note is null ? "" : " " + group.Note);

    public override string ToString() => $"{Group.Rule.Name}, {Count}, {Size}, {Risk}, {ActionText}. {Details}";

    [ObservableProperty]
    public partial bool Selected { get; set; }

    partial void OnSelectedChanged(bool value) => changed();
}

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

    [ObservableProperty]
    public partial string ExclusionNotice { get; private set; } = "";

    [ObservableProperty]
    public partial string Status { get; private set; } = "Check for files first. You can review each group before cleaning.";

    [ObservableProperty]
    public partial IReadOnlyList<CleanRow> Rows { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<string> Excluded { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<string> Results { get; private set; } = [];

    [ObservableProperty]
    public partial CleanRow? Detail { get; set; }

    [ObservableProperty]
    public partial int Tab { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(CleanCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>Where the page is, for screens that only summarize it.</summary>
    [ObservableProperty]
    public partial CleanState State { get; private set; }

    /// <summary>When the last check or clean finished.</summary>
    public DateTime? StateTime { get; private set; }

    // Emptying the Recycle Bin is a separate action, so it is not part of these totals.
    public long DefaultBytes => Rows.Where(r => r.Group.Bin is null && r.Group.Rule.SelectedByDefault).Sum(r => r.Group.Bytes);
    public long OtherBytes => Rows.Where(r => r.Group.Bin is null && !r.Group.Rule.SelectedByDefault).Sum(r => r.Group.Bytes);
    public bool HasSkips => Rows.Any(r => r.Group.Note is not null);

    public bool Idle => !IsScanning;
    public Func<bool> OtherActionRunning { get; set; } = () => false;
    private IEnumerable<CleanupGroup> Selected => Rows.Where(r => r.Selected && r.Available).Select(r => r.Group);
    private bool MixedBin => Selected.Any(g => g.Bin is not null) && Selected.Count() > 1;
    public string Summary => MixedBin ? "Select the Recycle Bin separately."
        : $"Selected  {Quantity(Selected.Sum(g => g.Count), "item")}   ·   {SizeText.Format(Selected.Sum(g => g.Bytes))}";

    private static string Quantity(long count, string noun) => count == 1 ? $"1 {noun}" : $"{count:N0} {noun}s";

    private void Refresh()
    {
        OnPropertyChanged(nameof(Summary));
        CleanCommand.NotifyCanExecuteChanged();
    }

    private void Reset()
    {
        Detail = null;
        Rows = [];
        Results = [];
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
            _settingsReady = false;
            Reset();
            Status = ExclusionNotice = "Could not read excluded folders. Check your DiskWise settings and try again.";
        }
    }

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task CheckAsync(CancellationToken token)
    {
        Reset();
        Tab = 0;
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
            Rows = groups.Select(g => new CleanRow(g, Refresh)
            {
                Selected = g.Count > 0 && g.Rule.SelectedByDefault,
            }).ToArray();
            Refresh();
            StateTime = DateTime.Now;
            State = DefaultBytes + OtherBytes > 0 ? CleanState.Found : CleanState.NothingFound;
            Status = groups.Any(g => g.Count > 0) ? "Review the groups before cleaning." : "No matching files found.";
            if (groups.Any(g => g.Note is not null))
            {
                Status += " Some locations were skipped. See the notes below.";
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
    private void View(CleanRow row)
    {
        Detail = row;
        Tab = 1;
    }

    [RelayCommand]
    private void Cancel()
    {
        CheckCommand.Cancel();
        CleanCommand.Cancel();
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

    private bool CanClean => Idle && Selected.Any() && !MixedBin && !OtherActionRunning();

    private static Confirmation Question(CleanupGroup[] groups)
    {
        if (groups[0].Bin is { } bin)
        {
            return new($"Permanently delete all {Quantity(bin.Count, "item")} in the Recycle Bin?",
                $"This empties the entire bin on all drives ({SizeText.Format(bin.Bytes)}). This cannot be undone.",
                "Empty Recycle Bin");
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
                : recycle == 0 ? "Permanently delete" : "Permanently delete and recycle");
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
        var log = new List<string>();
        long deleted = 0, recycled = 0, bytes = 0;
        try
        {
            if (!_store.Load().SequenceEqual(Excluded) || !_settingsReady)
            {
                Reset();
                Status = "Excluded folders changed. Check again.";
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
                if (group.Bin is { } bin)
                {
                    var problem = await _remover.EmptyBinAsync(bin, token);
                    if (problem is null)
                    {
                        deleted += bin.Count;
                        bytes += bin.Bytes;
                        log.Add("Emptied the Recycle Bin.");
                    }
                    else
                    {
                        log.Add("Recycle Bin — " + SkipReasonText.Format(problem.Value));
                    }

                    continue;
                }

                var removed = new Dictionary<CleanupFolder, List<string>>();
                foreach (var batch in group.Items.GroupBy(i => i.Folder).SelectMany(g => g.Chunk(64)))
                {
                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    if (_analyzer.IsRunning(group.Rule))
                    {
                        log.Add(group.Rule.Name + " — Skipped remaining files because the browser is open.");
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
                            log.Add(SkipReasonText.Format(reason) + " — " + outcome.Path);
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
                            log.Add("Permanently deleted — " + outcome.Path);
                        }
                        else
                        {
                            recycled++;
                            log.Add("Moved to Recycle Bin — " + outcome.Path);
                        }
                    }

                    Status = $"Processed {log.Count:N0} items…";
                }

                foreach (var (scope, paths) in removed)
                {
                    var folders = await _remover.RemoveEmptiedFoldersAsync(scope, paths, token);
                    foreach (var folder in folders)
                    {
                        log.Add((folder.Problem is { } reason ? SkipReasonText.Format(reason) : "Removed empty folder")
                            + " — " + folder.Path);
                    }
                }
            }

            Status = (token.IsCancellationRequested ? "Stopped. " : "")
                + $"Permanently deleted {deleted:N0} · Recycled {recycled:N0} · Skipped or unconfirmed "
                + $"{groups.Sum(g => g.Count) - deleted - recycled:N0} · Estimated space freed {SizeText.Format(bytes)}";
        }
        catch (Exception)
        {
            Status = "Cleaning stopped. Check the results and scan again.";
        }
        finally
        {
            IsScanning = false;
        }

        Reset();
        if (deleted + recycled > 0)
        {
            StateTime = DateTime.Now;
            State = CleanState.Cleaned;
        }

        Results = log.Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
        Tab = 3;
        if (_history is not null)
        {
            try
            {
                await _history.RecordCleanAsync(deleted, recycled, groups.Sum(g => g.Count) - deleted - recycled);
            }
            catch (Exception)
            {
                Status += " Could not save this run to History.";
            }
        }
    }
}

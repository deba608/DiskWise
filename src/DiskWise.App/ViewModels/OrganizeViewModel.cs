using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

public sealed partial class MoveChoice : ObservableObject
{
    private readonly Action _changed;

    public MoveChoice(OrganizeRow row, Action changed)
    {
        Row = row;
        _changed = changed;
        Selected = Available;
    }

    public OrganizeRow Row { get; }
    public bool Available => Row.Move is not null;
    public string Destination => Row.Move is { } move
        ? Path.GetRelativePath(Path.GetDirectoryName(move.File.Path)!, move.Destination) : "Left alone";
    public string Note => Row.Problem is { } reason ? SkipReasonText.Format(reason) : Row.Note;

    [ObservableProperty]
    public partial bool Selected { get; set; }

    partial void OnSelectedChanged(bool value) => _changed();
}

public sealed partial class OrganizeViewModel(IOrganizePlanner planner, Func<string?> pick) : ObservableObject
{
    [ObservableProperty]
    public partial string Folder { get; private set; } = planner.Downloads;

    [ObservableProperty]
    public partial string Status { get; private set; } = "Preview the files in this folder. Subfolders stay in place.";

    [ObservableProperty]
    public partial IReadOnlyList<MoveChoice> Rows { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    public partial bool IsScanning { get; private set; }

    public bool Idle => !IsScanning;
    public int SelectedCount => Rows.Count(r => r.Available && r.Selected);
    public string Summary => $"{SelectedCount:N0} selected   ·   {Rows.Count - SelectedCount:N0} left alone";

    private void Changed() => OnPropertyChanged(nameof(Summary));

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
            Folder = folder;
            Status = "Preview to review the proposed moves.";
            Changed();
        }
    }

    [RelayCommand]
    private void Cancel() => PreviewCommand.Cancel();

    [RelayCommand]
    private async Task PreviewAsync(CancellationToken token)
    {
        if (!Idle)
        {
            return;
        }

        IsScanning = true;
        Rows = [];
        Changed();
        Status = "Checking files and available names…";
        try
        {
            var plan = await planner.PreviewAsync(Folder, token);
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

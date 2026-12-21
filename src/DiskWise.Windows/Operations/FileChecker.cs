using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class FileChecker : IFileChecker
{
    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();

    public Task<IReadOnlyList<FileCheck>> CheckAsync(
        IReadOnlyList<string> paths, CleanupFolder? folder, CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var checks = new List<FileCheck>(paths.Count);
            foreach (var path in paths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                checks.Add(Check(path, folder));
            }

            return (IReadOnlyList<FileCheck>)checks;
        },
        cancellationToken);

    private FileCheck Check(string path, CleanupFolder? folder)
    {
        var problem = CheckedFile.TryOpen(path, null, folder, _locations, out var file);
        using (file)
        {
            return new(path, file is null ? null : new PlannedFile(file.Path, file.Identity), problem);
        }
    }
}

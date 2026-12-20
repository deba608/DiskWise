using System.Threading.Channels;
using DiskWise.Core.Scanning;

namespace DiskWise.Windows.Scanning;

/// <summary>Scans a folder tree with a few workers that share one list of folders to read.</summary>
public sealed class FolderScanner : IFolderScanner
{
    public const int DefaultWorkers = 4;
    private const int BiggestFileCount = 500;

    private readonly Func<string, CancellationToken, FolderListing> _list;
    private readonly int _workers;

    public FolderScanner()
        : this(FolderLister.List)
    {
    }

    public FolderScanner(Func<string, CancellationToken, FolderListing> list, int workers = DefaultWorkers)
    {
        _list = list;
        _workers = workers;
    }

    public Task<ScanResult> ScanAsync(
        string path, IProgress<ScanProgress>? progress, CancellationToken cancellationToken) =>
        Task.Run(() => new Scan(_list, progress, cancellationToken).RunAsync(Path.GetFullPath(path), _workers), cancellationToken);

    private sealed class Scan(
        Func<string, CancellationToken, FolderListing> list,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        private const int ProgressIntervalMs = 100;

        private readonly Channel<FolderNode> _waiting = Channel.CreateUnbounded<FolderNode>();
        private readonly FileIdSet _counted = new();

        private long _unfinished = 1;
        private long _files;
        private long _folders;
        private long _allocated;
        private long _unreadable;
        private long _onlineOnlyFiles;
        private long _onlineOnlyFolders;
        private long _skippedLinks;
        private long _lastReport;
        private volatile bool _approximate;

        public async Task<ScanResult> RunAsync(string path, int workers)
        {
            var root = new FolderNode(path, null);
            var statistics = new FileStatistics(BiggestFileCount);

            if (IsLink(path))
            {
                _skippedLinks = 1;
            }
            else
            {
                _waiting.Writer.TryWrite(root);
                var results = await Task.WhenAll(Enumerable.Range(0, workers).Select(_ => Task.Run(WorkAsync)));
                cancellationToken.ThrowIfCancellationRequested();

                foreach (var result in results)
                {
                    statistics.Combine(result);
                }

                root.AddUpTotals();
            }

            progress?.Report(new ScanProgress(_files, _folders, _allocated, path));
            return new ScanResult(
                root,
                statistics.BiggestFiles(),
                statistics.FileTypes(),
                _unreadable,
                _onlineOnlyFiles,
                _onlineOnlyFolders,
                _skippedLinks,
                _approximate);
        }

        private static bool IsLink(string path)
        {
            try
            {
                return new DirectoryInfo(path).LinkTarget is not null;
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                // The scan reports the folder as unreadable.
                return false;
            }
        }

        private async Task<FileStatistics> WorkAsync()
        {
            var statistics = new FileStatistics(BiggestFileCount);
            try
            {
                await foreach (var folder in _waiting.Reader.ReadAllAsync(cancellationToken))
                {
                    Read(folder, statistics);

                    if (Interlocked.Decrement(ref _unfinished) == 0)
                    {
                        _waiting.Writer.TryComplete();
                    }
                }
            }
            catch (Exception problem)
            {
                // Without this the other workers would wait forever for folders that never come.
                _waiting.Writer.TryComplete(problem);
                throw;
            }

            return statistics;
        }

        private void Read(FolderNode folder, FileStatistics statistics)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = folder.Path;
            var listing = list(path, cancellationToken);
            var children = new List<FolderNode>();
            var own = default(FolderTotals);

            foreach (var entry in listing.Entries)
            {
                if (entry.IsLink)
                {
                    Interlocked.Increment(ref _skippedLinks);
                }
                else if (!entry.IsFolder)
                {
                    own += CountFile(folder, entry, statistics);
                }
                else if (entry.IsOnlineOnly)
                {
                    // Opening it could make the cloud app download its contents.
                    Interlocked.Increment(ref _onlineOnlyFolders);
                }
                else
                {
                    children.Add(new FolderNode(entry.Name, folder));
                }
            }

            // A folder deleted during the scan uses no space. A missing start folder is a problem to report.
            var isReadable = listing.Status == ListingStatus.Complete
                || (listing.Status == ListingStatus.Missing && folder.Parent is not null);
            if (!isReadable)
            {
                Interlocked.Increment(ref _unreadable);
            }

            if (listing.IsApproximate)
            {
                _approximate = true;
            }

            folder.SetContents(children, own, isReadable);

            Interlocked.Add(ref _unfinished, children.Count);
            foreach (var child in children)
            {
                _waiting.Writer.TryWrite(child);
            }

            Interlocked.Add(ref _files, own.Files);
            Interlocked.Add(ref _allocated, own.AllocatedSize);
            Interlocked.Increment(ref _folders);
            ReportProgress(path);
        }

        private FolderTotals CountFile(FolderNode folder, in FolderEntry file, FileStatistics statistics)
        {
            // One file can have several names. Its space is counted at the first name found.
            if (file.Id is { } id && !_counted.Add(id))
            {
                return default;
            }

            if (file.IsOnlineOnly)
            {
                Interlocked.Increment(ref _onlineOnlyFiles);
            }

            statistics.Add(folder, file);
            return new FolderTotals(file.AllocatedSize, file.LogicalSize, 1);
        }

        private void ReportProgress(string path)
        {
            var now = Environment.TickCount64;
            var last = Interlocked.Read(ref _lastReport);
            if (progress is not null
                && now - last >= ProgressIntervalMs
                && Interlocked.CompareExchange(ref _lastReport, now, last) == last)
            {
                progress.Report(new ScanProgress(
                    Interlocked.Read(ref _files), Interlocked.Read(ref _folders), Interlocked.Read(ref _allocated), path));
            }
        }
    }
}

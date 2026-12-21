using DiskWise.Core.Scanning;

namespace DiskWise.Windows.Scanning;

public sealed class FolderFileReader : IFolderFiles
{
    public Task<FolderFiles> ListAsync(string path, CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var listing = FolderLister.List(path, cancellationToken);
            return new FolderFiles(
                [.. listing.Entries.Where(e => !e.IsFolder && !e.IsLink)],
                listing.Status == ListingStatus.Complete);
        },
        cancellationToken);
}

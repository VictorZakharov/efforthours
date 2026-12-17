using System.Buffers;
using System.Formats.Tar;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EffortHours.Analysis;

namespace EffortHours.Change;

public sealed partial class GitArchiveSnapshot
{
    /// <summary>Entries above this size are verified against their Git blob and read lazily rather than retained.</summary>
    internal const int DeferredEntryBytes = RepositoryAnalysisConcurrency.MaximumBufferedFileBytes;

    public const int MaximumFiles = 100_000;

    /// <summary>
    /// Reads a streamed <c>git archive --format=tar</c>. Retained bytes (small entries, link targets, and any large
    /// entry whose archived bytes differ from its blob) are bounded by <paramref name="maximumRetainedBytes"/>; large
    /// entries whose archived bytes hash to their inventory blob are not retained and are read from Git on demand.
    /// </summary>
    internal static async Task<GitArchiveSnapshot> ReadAsync(Stream archive, string repositoryPath,
        IReadOnlyList<ChangeSnapshotFile> inventory, long maximumRetainedBytes, RepositoryAnalysisArtifactCache? cache,
        CancellationToken cancellationToken)
    {
        Dictionary<string, ChangeSnapshotFile> blobs = inventory
            .Where(file => !file.IsLink && !file.IsSubmodule)
            .ToDictionary(file => file.Path, StringComparer.Ordinal);
        // Without committed attributes (global/system/info attributes are disabled or rejected) archive conversion is
        // the identity, so a large entry never needs a fallback buffer.
        bool attributes = inventory.Any(file => Path.GetFileName(file.Path) == ".gitattributes");
        Dictionary<string, Entry> files = new(StringComparer.Ordinal);
        HashSet<string> portable = new(StringComparer.OrdinalIgnoreCase);
        long retained = 0;
        await using TarReader reader = new(archive, leaveOpen: true);
        while (await reader.GetNextEntryAsync(copyData: false, cancellationToken).ConfigureAwait(false) is { } entry)
        {
            if (entry.EntryType is TarEntryType.Directory or TarEntryType.GlobalExtendedAttributes) continue;
            RequireSafePath(entry.Name);
            if (files.Count >= MaximumFiles || !portable.Add(entry.Name))
                throw new InvalidDataException("Archive file-count limit or portable path uniqueness was violated.");
            Entry file;
            if (entry.EntryType == TarEntryType.SymbolicLink)
            {
                // A link is its target text, as Git stores it; it is never resolved or followed.
                byte[] target = Encoding.UTF8.GetBytes(entry.LinkName);
                file = new(target, target.LongLength, SnapshotMeasurementIdentity.Hash(target), true, null);
            }
            else if (entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile)
            {
                file = entry.Length > DeferredEntryBytes && blobs.TryGetValue(entry.Name, out ChangeSnapshotFile? blob)
                    ? await ReadLargeAsync(entry, blob, attributes, maximumRetainedBytes - retained, cancellationToken)
                        .ConfigureAwait(false)
                    : await ReadRetainedAsync(entry, maximumRetainedBytes - retained, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                throw new InvalidDataException("Archive hard links, devices, and other special entries are unsupported.");
            }

            if (file.Content is not null) retained += file.Length;
            files.Add(entry.Name, file);
        }

        if (files.Count == 0) throw new InvalidDataException("Selected archive is empty.");
        return new(files, cache, null, repositoryPath, inventory.Count(file => file.IsSubmodule));
    }

    private static async Task<Entry> ReadRetainedAsync(TarEntry entry, long remaining, CancellationToken cancellationToken)
    {
        if (entry.Length > remaining) throw RetainedBoundExceeded();
        byte[] content = new byte[entry.Length];
        if (entry.DataStream is { } data) await data.ReadExactlyAsync(content, cancellationToken).ConfigureAwait(false);
        return new(content, content.LongLength, SnapshotMeasurementIdentity.Hash(content), false, null);
    }

    private static async Task<Entry> ReadLargeAsync(TarEntry entry, ChangeSnapshotFile blob, bool attributes, long remaining,
        CancellationToken cancellationToken)
    {
        HashAlgorithmName objectFormat = blob.ObjectId.Length == 64 ? HashAlgorithmName.SHA256 : HashAlgorithmName.SHA1;
        using IncrementalHash blobHash = IncrementalHash.CreateHash(objectFormat);
        using IncrementalHash contentHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        blobHash.AppendData(Encoding.ASCII.GetBytes("blob " + entry.Length.ToString(CultureInfo.InvariantCulture) + "\0"));
        // Only a snapshot with committed attributes can convert content; keep a fallback copy while it fits.
        byte[]? fallback = attributes && entry.Length <= remaining ? new byte[entry.Length] : null;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(81_920);
        long offset = 0;
        try
        {
            Stream data = entry.DataStream ?? Stream.Null;
            int read;
            while ((read = await data.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                blobHash.AppendData(buffer, 0, read);
                contentHash.AppendData(buffer, 0, read);
                if (fallback is not null) buffer.AsSpan(0, read).CopyTo(fallback.AsSpan((int)offset));
                offset += read;
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }

        if (offset != entry.Length) throw new InvalidDataException("Archive entry length does not match its header.");
        string contentId = "sha256:" + Convert.ToHexStringLower(contentHash.GetHashAndReset());
        if (string.Equals(Convert.ToHexStringLower(blobHash.GetHashAndReset()), blob.ObjectId, StringComparison.OrdinalIgnoreCase))
            return new(null, entry.Length, contentId, false, blob.ObjectId);
        return fallback is not null
            ? new(fallback, entry.Length, contentId, false, null)
            : throw (attributes ? RetainedBoundExceeded()
                : new InvalidDataException("An archive entry differs from its Git blob without any committed attributes."));
    }

    private static InvalidDataException RetainedBoundExceeded() => new(
        "Archive content that must stay in memory exceeds the retained-bytes bound; large blob-identical entries are " +
        "streamed from Git, but small files, link targets, and attribute-converted content are retained. Raise the " +
        "bound (for example --archive-mib) or exclude unneeded content.");
}

public sealed partial class GitClient
{
    /// <summary>Default bound on archived bytes retained in memory for one snapshot.</summary>
    public const long DefaultMaximumRetainedArchiveBytes = 256L * 1024 * 1024;

    public async Task<GitArchiveSnapshot> OpenArchiveAsync(string repositoryPath, string objectId,
        RepositoryAnalysisArtifactCache? artifactCache = null, long maximumBytes = DefaultMaximumRetainedArchiveBytes,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ChangeSnapshotFile> inventory = await ReadSnapshotInventoryAsync(repositoryPath, objectId,
            SnapshotKey(repositoryPath, objectId), cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<string> arguments = await ArchiveArgumentsAsync(repositoryPath, objectId, cancellationToken).ConfigureAwait(false);
        return await ExternalCommand.RunBinaryStreamingAsync("git", repositoryPath, arguments,
            (stream, token) => GitArchiveSnapshot.ReadAsync(stream, repositoryPath, inventory, maximumBytes, artifactCache, token),
            cancellationToken).ConfigureAwait(false);
    }
}

using System.Text;
using EffortHours.Analysis;

namespace EffortHours.Change;

/// <summary>One archived file: its length, content ID, and whether it is a symbolic link entry.</summary>
public sealed record GitArchiveFile(long Length, string ContentId, bool IsLink = false);

/// <summary>Read-only archive projection. No archive entry is written to a target tree.</summary>
/// <remarks>
/// Symbolic links are admitted as link entries whose bytes are the link target text, exactly as Git stores them.
/// They report <see cref="FileAttributes.ReparsePoint"/>, so the scanner excludes them as filesystem links and
/// never follows them; nothing is resolved outside the snapshot. Large entries proven identical to their Git blob
/// are read lazily from the object store instead of being retained in memory.
/// </remarks>
public sealed partial class GitArchiveSnapshot : IRepositoryFileSystem, IRepositoryAnalysisArtifactCacheProvider
{
    private readonly IReadOnlyDictionary<string, Entry> _files;
    private readonly IReadOnlyDictionary<string, GitArchiveFile> _public;
    private readonly Dictionary<string, string[]> _directories;
    private readonly Lazy<string> _inputDigest;
    private readonly string? _repositoryPath;

    public GitArchiveSnapshot(IReadOnlyDictionary<string, byte[]> files,
        RepositoryAnalysisArtifactCache? artifactCache = null, IEnumerable<string>? contextOnlyPaths = null)
        : this(files.ToDictionary(p => p.Key, p => new Entry(p.Value, p.Value.LongLength,
            SnapshotMeasurementIdentity.Hash(p.Value), false, null), StringComparer.Ordinal),
            artifactCache, contextOnlyPaths, repositoryPath: null, skippedSubmoduleCount: 0)
    {
    }

    // Content IDs are pure functions of the immutable bytes, so projections reuse the parent's hashes.
    private GitArchiveSnapshot(IReadOnlyDictionary<string, Entry> files, RepositoryAnalysisArtifactCache? artifactCache,
        IEnumerable<string>? contextOnlyPaths, string? repositoryPath, int skippedSubmoduleCount)
    {
        _files = files;
        _public = files.ToDictionary(p => p.Key, p => new GitArchiveFile(p.Value.Length, p.Value.ContentId, p.Value.IsLink),
            StringComparer.Ordinal);
        _repositoryPath = repositoryPath;
        SkippedSubmoduleCount = skippedSubmoduleCount;
        ContextOnlyPaths = (contextOnlyPaths ?? []).ToHashSet(StringComparer.Ordinal);
        if (ContextOnlyPaths.Any(path => !files.ContainsKey(path)))
            throw new InvalidDataException("Context-only paths must be files of the selected snapshot.");
        if (files.Values.Any(entry => entry.Content is null && (entry.BlobObjectId is null || repositoryPath is null)))
            throw new InvalidDataException("Deferred archive entries require a verified blob and repository.");
        RootPath = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "efforthours-archive", "snapshot"));
        AnalysisArtifactCache = artifactCache;
        _inputDigest = new(ComputeInputDigest);
        Dictionary<string, SortedSet<string>> directories = new(StringComparer.Ordinal) { [""] = new(StringComparer.Ordinal) };
        foreach (string path in files.Keys)
        {
            RequireSafePath(path);
            string parent = "";
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string child = parent.Length == 0 ? segments[i] : parent + "/" + segments[i];
                directories[parent].Add(child);
                if (i < segments.Length - 1) directories.TryAdd(child, new(StringComparer.Ordinal));
                parent = child;
            }
        }
        _directories = directories.ToDictionary(p => p.Key, p => p.Value.ToArray(), StringComparer.Ordinal);
    }

    public string RootPath { get; }
    public IReadOnlyDictionary<string, GitArchiveFile> Files => _public;
    public RepositoryAnalysisArtifactCache? AnalysisArtifactCache { get; }
    /// <summary>Selected files admitted only as analyzer context (for example an ancestor Unreal descriptor); never valued.</summary>
    public IReadOnlySet<string> ContextOnlyPaths { get; }

    /// <summary>Symbolic link entries: kept as their target text and excluded by the scanner as filesystem links.</summary>
    public int LinkCount => _files.Values.Count(entry => entry.IsLink);

    /// <summary>Submodules (gitlinks) in the selected tree. Their contents are not part of the archive and are skipped.</summary>
    public int SkippedSubmoduleCount { get; }

    /// <summary>Large entries read lazily from Git instead of being retained in memory.</summary>
    public int DeferredFileCount => _files.Values.Count(entry => entry.Content is null);

    /// <summary>Archived bytes retained in memory.</summary>
    public long RetainedBytes => _files.Values.Where(entry => entry.Content is not null).Sum(entry => entry.Length);

    // Without context-only paths or links the digest is unchanged from earlier producers.
    public string InputDigest => _inputDigest.Value;

    public GitArchiveSnapshot Select(IEnumerable<string> paths, IEnumerable<string>? contextOnlyPaths = null) =>
        Project(paths, AnalysisArtifactCache, contextOnlyPaths);

    /// <summary>Projects the selected paths with another artifact cache, reusing this snapshot's content IDs.</summary>
    public GitArchiveSnapshot WithArtifactCache(IEnumerable<string> paths, RepositoryAnalysisArtifactCache? artifactCache) =>
        Project(paths, artifactCache, null);

    public GitArchiveSnapshot WithArtifactCache(RepositoryAnalysisArtifactCache? artifactCache) =>
        new(_files, artifactCache, ContextOnlyPaths, _repositoryPath, SkippedSubmoduleCount);

    private GitArchiveSnapshot Project(IEnumerable<string> paths, RepositoryAnalysisArtifactCache? artifactCache,
        IEnumerable<string>? contextOnlyPaths)
    {
        string[] selected = [.. paths.Distinct(StringComparer.Ordinal)];
        return new(selected.ToDictionary(p => p, p => _files[p], StringComparer.Ordinal), artifactCache,
            contextOnlyPaths, _repositoryPath, SkippedSubmoduleCount);
    }

    private string ComputeInputDigest()
    {
        string files = SnapshotMeasurementIdentity.Digest(_files.OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => new { Path = p.Key, Digest = p.Value.ContentId }));
        string[] links = [.. _files.Where(p => p.Value.IsLink).Select(p => p.Key).Order(StringComparer.Ordinal)];
        if (ContextOnlyPaths.Count == 0 && links.Length == 0) return files;
        if (links.Length == 0)
        {
            return SnapshotMeasurementIdentity.Digest(new
            {
                Files = files,
                ContextOnly = ContextOnlyPaths.Order(StringComparer.Ordinal),
            });
        }

        return SnapshotMeasurementIdentity.Digest(new
        {
            Files = files,
            ContextOnly = ContextOnlyPaths.Order(StringComparer.Ordinal),
            Links = links,
        });
    }

    public string GetFullPath(string path) => Path.GetFullPath(path);
    public bool DirectoryExists(string path) => _directories.ContainsKey(Relative(path));
    public bool FileExists(string path) => _files.ContainsKey(Relative(path));
    public FileAttributes GetAttributes(string path)
    {
        string relative = Relative(path);
        if (_directories.ContainsKey(relative)) return FileAttributes.Directory;
        return _files.TryGetValue(relative, out Entry? entry) && entry.IsLink ? FileAttributes.ReparsePoint : FileAttributes.Normal;
    }
    public string[] GetFileSystemEntries(string directoryPath) => [.. _directories[Relative(directoryPath)].Select(p => Path.Combine(RootPath, p.Replace('/', Path.DirectorySeparatorChar)))];
    public RepositoryFileMetadata GetFileMetadata(string path)
    {
        string relative = Relative(path);
        return _files.TryGetValue(relative, out Entry? entry)
            ? new(entry.Length, 0, true, entry.ContentId) : new(0, 0, false);
    }
    public Stream OpenRead(string path, int bufferSize)
    {
        Entry entry = _files[Relative(path)];
        return entry.Content is { } content
            ? new MemoryStream(content, writable: false)
            : new GitBlobStream(_repositoryPath!, entry.BlobObjectId!, entry.Length);
    }
    public async ValueTask<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Entry entry = _files[Relative(path)];
        if (entry.Content is { } content) return [.. content];
        byte[] bytes = await ExternalCommand.RunBinaryAsync("git", _repositoryPath!, ["cat-file", "blob", entry.BlobObjectId!],
            cancellationToken).ConfigureAwait(false);
        return bytes.LongLength == entry.Length ? bytes
            : throw new IOException("Git returned a deferred archive blob of unexpected length.");
    }

    /// <summary>Reads one archived file by its repository-relative path.</summary>
    public ValueTask<byte[]> ReadFileAsync(string relativePath, CancellationToken cancellationToken = default) =>
        ReadAllBytesAsync(Path.Combine(RootPath, relativePath.Replace('/', Path.DirectorySeparatorChar)), cancellationToken);

    public async ValueTask<string[]> ReadAllLinesAsync(string path, CancellationToken cancellationToken = default)
    {
        byte[] content = await ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        using StreamReader reader = new(new MemoryStream(content, writable: false), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        List<string> lines = [];
        while (reader.ReadLine() is { } line) lines.Add(line);
        return [.. lines];
    }

    private string Relative(string path)
    {
        string relative = Path.GetRelativePath(RootPath, Path.GetFullPath(path)).Replace('\\', '/');
        if (relative == ".") return "";
        RequireSafePath(relative);
        return relative;
    }

    public static void RequireSafePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 1024 || path.Contains('\\') || path.Contains(':') ||
            path.StartsWith('/') || path.Any(char.IsControl) || path.Split('/').Any(p => p is "" or "." or ".."))
            throw new InvalidDataException("Snapshot paths/selectors must be safe repository-relative paths.");
    }

    /// <summary>Retained archive content, or a deferred entry read from its verified Git blob.</summary>
    private sealed record Entry(byte[]? Content, long Length, string ContentId, bool IsLink, string? BlobObjectId);
}

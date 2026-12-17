using EffortHours.Change;

namespace EffortHours.Tests;

internal static class ArchiveBytes
{
    // Test-only copy of every archive entry, read through the snapshot's own file system view.
    public static IReadOnlyDictionary<string, byte[]> Of(GitArchiveSnapshot snapshot, IEnumerable<string>? paths = null) =>
        (paths ?? snapshot.Files.Keys).ToDictionary(path => path, path =>
        {
            using Stream stream = snapshot.OpenRead(Path.Combine(snapshot.RootPath, path), 4096);
            using MemoryStream copy = new();
            stream.CopyTo(copy);
            return copy.ToArray();
        }, StringComparer.Ordinal);
}

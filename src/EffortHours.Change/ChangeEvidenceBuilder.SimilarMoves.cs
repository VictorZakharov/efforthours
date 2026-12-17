using System.Text;
using EffortHours.Contracts.V1;

namespace EffortHours.Change;

internal static partial class ChangeEvidenceBuilder
{
    internal const string MoveLineageFromTag = "move-lineage:from:";
    internal const string MoveLineageToTag = "move-lineage:to:";
    internal const string MoveLineageRetainedBytesTag = "move-lineage:retained-bytes:";
    private const int MaximumSimilarMoveBytes = 1024 * 1024;
    private const int MaximumSimilarMoveComparisons = 4096;

    /// <summary>
    /// Pairs a removed and an added maintained text path that share a file name when at least half of their
    /// bytes are retained trimmed lines (Git's default rename threshold). Both paths stay represented: their edits
    /// are real. The pairing only records lineage, so capability marginals can treat the retained bytes as moved
    /// rather than created in one scope and deleted in another. Bounded: same-name candidates only, at most
    /// 1 MiB per blob, a 2x size ratio, and 4,096 comparisons; anything else stays unpaired.
    /// </summary>
    private static async Task<IReadOnlyList<SimilarMove>> PairSimilarMovesAsync(
        IReadOnlyList<PathCandidate> removed,
        IReadOnlyList<PathCandidate> added,
        IChangeSnapshot baseSnapshot,
        IChangeSnapshot headSnapshot,
        CancellationToken cancellationToken)
    {
        if (removed.Count == 0 || added.Count == 0 ||
            !SupportsSourceReads(baseSnapshot) || !SupportsSourceReads(headSnapshot))
        {
            return [];
        }

        ILookup<string, PathCandidate> addedByName = added
            .Where(candidate => Eligible(candidate.Head))
            .ToLookup(candidate => Path.GetFileName(candidate.Path), StringComparer.Ordinal);
        List<(PathCandidate Removed, PathCandidate Added, long Retained, decimal Similarity)> scored = [];
        Dictionary<string, Dictionary<string, int>?> headLines = new(StringComparer.Ordinal);
        int comparisons = 0;
        foreach (PathCandidate source in removed.Where(candidate => Eligible(candidate.Base)))
        {
            PathCandidate[] targets = [.. addedByName[Path.GetFileName(source.Path)]
                .Where(target => Math.Max(source.Base!.Length, target.Head!.Length) <=
                    2 * Math.Max(1L, Math.Min(source.Base.Length, target.Head.Length)))];
            if (targets.Length == 0)
            {
                continue;
            }

            Dictionary<string, int>? sourceLines = null;
            foreach (PathCandidate target in targets)
            {
                if (++comparisons > MaximumSimilarMoveComparisons)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                sourceLines ??= LineCounts(await baseSnapshot.ReadAllBytesAsync(source.Path, cancellationToken)
                    .ConfigureAwait(false));
                if (!headLines.TryGetValue(target.Path, out Dictionary<string, int>? targetLines))
                {
                    targetLines = LineCounts(await headSnapshot.ReadAllBytesAsync(target.Path, cancellationToken)
                        .ConfigureAwait(false));
                    headLines[target.Path] = targetLines;
                }

                if (sourceLines is null || targetLines is null)
                {
                    continue;
                }

                long retained = 0;
                foreach ((string line, int count) in sourceLines)
                {
                    if (targetLines.TryGetValue(line, out int other))
                    {
                        retained += (long)Math.Min(count, other) * (Encoding.UTF8.GetByteCount(line) + 1);
                    }
                }

                decimal similarity = 2m * retained / (source.Base!.Length + target.Head!.Length);
                if (similarity >= 0.5m)
                {
                    scored.Add((source, target, Math.Min(retained, Math.Min(source.Base.Length, target.Head.Length)),
                        similarity));
                }
            }
        }

        HashSet<string> pairedRemoved = new(StringComparer.Ordinal);
        HashSet<string> pairedAdded = new(StringComparer.Ordinal);
        List<SimilarMove> moves = [];
        foreach ((PathCandidate source, PathCandidate target, long retained, _) in scored
            .OrderByDescending(entry => entry.Similarity)
            .ThenBy(entry => entry.Removed.Path, StringComparer.Ordinal)
            .ThenBy(entry => entry.Added.Path, StringComparer.Ordinal))
        {
            if (!pairedRemoved.Contains(source.Path) && !pairedAdded.Contains(target.Path))
            {
                pairedRemoved.Add(source.Path);
                pairedAdded.Add(target.Path);
                moves.Add(new SimilarMove(source, target, retained));
            }
        }

        return moves;
    }

    private static bool Eligible(ChangeSnapshotFile? file) =>
        file is { IsLink: false, IsSubmodule: false } && file.Length is > 0 and <= MaximumSimilarMoveBytes;

    /// <summary>Trimmed nonblank line counts of strict UTF-8 text without nulls; null when the content is not text.</summary>
    private static Dictionary<string, int>? LineCounts(byte[] content)
    {
        if (Array.IndexOf(content, (byte)0) >= 0)
        {
            return null;
        }

        string text;
        try
        {
            text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }

        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length > 0)
            {
                counts[line] = counts.GetValueOrDefault(line) + 1;
            }
        }

        return counts;
    }

    private static IEnumerable<string> SimilarMoveTags(
        ChangeSelection selection,
        PathCandidate candidate,
        IReadOnlyList<SimilarMove> moves)
    {
        foreach (SimilarMove move in moves)
        {
            if (ReferenceEquals(move.Added, candidate))
            {
                yield return MoveLineageFromTag + PathEvidenceId(selection, move.Removed);
                yield return MoveLineageRetainedBytesTag + move.RetainedBytes.ToString(
                    System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (ReferenceEquals(move.Removed, candidate))
            {
                yield return MoveLineageToTag + PathEvidenceId(selection, move.Added);
                yield return MoveLineageRetainedBytesTag + move.RetainedBytes.ToString(
                    System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }

    private sealed record SimilarMove(PathCandidate Removed, PathCandidate Added, long RetainedBytes);
}

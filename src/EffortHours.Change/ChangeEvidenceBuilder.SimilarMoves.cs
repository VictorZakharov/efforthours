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
    private const int MaximumRenameTokens = 4;
    private const int MinimumRenameTokenLength = 3;

    /// <summary>
    /// Pairs a removed and an added maintained text path when at least half of their bytes are retained trimmed
    /// lines (Git's default rename threshold). Candidates share a file name, or match after a rename token the
    /// change applies to many paths (for example a project renamed from <c>Old.App</c> to <c>New.App</c>, which
    /// renames folders, project files, and type-named files and rewrites the name inside them); such a token is
    /// also applied to the removed text before comparison. Both paths stay represented: their edits are real. The
    /// pairing only records lineage, so capability marginals can treat the retained bytes as moved rather than
    /// created in one scope and deleted in another. Bounded: at most 1 MiB per blob, a 2x size ratio, four rename
    /// tokens, and 4,096 comparisons; anything else stays unpaired.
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

        PathCandidate[] sources = [.. removed.Where(candidate => Eligible(candidate.Base))];
        PathCandidate[] eligibleAdded = [.. added.Where(candidate => Eligible(candidate.Head))];
        ILookup<string, PathCandidate> addedByName = eligibleAdded
            .ToLookup(candidate => Path.GetFileName(candidate.Path), StringComparer.Ordinal);
        Dictionary<string, PathCandidate> addedByPath = eligibleAdded
            .ToDictionary(candidate => candidate.Path, StringComparer.Ordinal);
        (string Old, string New)[] tokens = RenameTokens(sources, addedByName);
        List<(PathCandidate Removed, PathCandidate Added, long Retained, decimal Similarity)> scored = [];
        Dictionary<string, Dictionary<string, int>?> headLines = new(StringComparer.Ordinal);
        int comparisons = 0;
        foreach (PathCandidate source in sources)
        {
            (PathCandidate Target, (string Old, string New)? Token)[] targets = [.. Targets(
                    source, addedByName, addedByPath, tokens)
                .Where(entry => Math.Max(source.Base!.Length, entry.Target.Head!.Length) <=
                    2 * Math.Max(1L, Math.Min(source.Base.Length, entry.Target.Head.Length)))];
            if (targets.Length == 0)
            {
                continue;
            }

            byte[]? sourceBytes = null;
            Dictionary<string, Dictionary<string, int>?> sourceLines = new(StringComparer.Ordinal);
            foreach ((PathCandidate target, (string Old, string New)? token) in targets)
            {
                if (++comparisons > MaximumSimilarMoveComparisons)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                sourceBytes ??= await baseSnapshot.ReadAllBytesAsync(source.Path, cancellationToken)
                    .ConfigureAwait(false);
                string tokenKey = token is { } used ? used.Old + "\0" + used.New : "";
                if (!sourceLines.TryGetValue(tokenKey, out Dictionary<string, int>? lines))
                {
                    lines = LineCounts(sourceBytes, token);
                    sourceLines[tokenKey] = lines;
                }

                if (!headLines.TryGetValue(target.Path, out Dictionary<string, int>? targetLines))
                {
                    targetLines = LineCounts(await headSnapshot.ReadAllBytesAsync(target.Path, cancellationToken)
                        .ConfigureAwait(false), null);
                    headLines[target.Path] = targetLines;
                }

                if (lines is null || targetLines is null)
                {
                    continue;
                }

                // Compared as trimmed lines, so indentation and line endings neither count as retained nor as
                // changed; the retained share is then applied to the real file size.
                long retained = 0;
                foreach ((string line, int count) in lines)
                {
                    if (targetLines.TryGetValue(line, out int other))
                    {
                        retained += (long)Math.Min(count, other) * LineBytes(line);
                    }
                }

                long sourceTotal = lines.Sum(entry => entry.Value * LineBytes(entry.Key));
                long targetTotal = targetLines.Sum(entry => entry.Value * LineBytes(entry.Key));
                if (sourceTotal == 0 || targetTotal == 0)
                {
                    continue;
                }

                decimal similarity = 2m * retained / (sourceTotal + targetTotal);
                if (similarity >= 0.5m)
                {
                    long retainedBytes = (long)Math.Round(
                        (decimal)retained / targetTotal * target.Head!.Length,
                        MidpointRounding.ToZero);
                    scored.Add((source, target, Math.Min(retainedBytes, Math.Min(source.Base!.Length,
                        target.Head.Length)), similarity));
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

    /// <summary>Same-name added paths, then added paths equal to the removed path under a rename token.</summary>
    private static IEnumerable<(PathCandidate Target, (string Old, string New)? Token)> Targets(
        PathCandidate source,
        ILookup<string, PathCandidate> addedByName,
        Dictionary<string, PathCandidate> addedByPath,
        (string Old, string New)[] tokens)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach ((string old, string replacement) in tokens)
        {
            string renamed = source.Path.Replace(old, replacement, StringComparison.Ordinal);
            if (!string.Equals(renamed, source.Path, StringComparison.Ordinal) &&
                addedByPath.TryGetValue(renamed, out PathCandidate? target) && seen.Add(target.Path))
            {
                yield return (target, (old, replacement));
            }
        }

        foreach (PathCandidate target in addedByName[Path.GetFileName(source.Path)])
        {
            if (seen.Add(target.Path))
            {
                yield return (target, null);
            }
        }
    }

    /// <summary>
    /// Identifier tokens that same-name path pairs rename (the differing middle of the two paths, widened to whole
    /// identifier runs), kept when at least two pairs agree and the token is a name rather than a directory move.
    /// </summary>
    private static (string Old, string New)[] RenameTokens(
        IReadOnlyList<PathCandidate> sources,
        ILookup<string, PathCandidate> addedByName)
    {
        Dictionary<(string Old, string New), int> support = [];
        int inspected = 0;
        foreach (PathCandidate source in sources)
        {
            foreach (PathCandidate target in addedByName[Path.GetFileName(source.Path)])
            {
                if (++inspected > MaximumSimilarMoveComparisons)
                {
                    return Ranked(support);
                }

                if (RenameToken(source.Path, target.Path) is { } token)
                {
                    support[token] = support.GetValueOrDefault(token) + 1;
                }
            }
        }

        return Ranked(support);

        static (string Old, string New)[] Ranked(Dictionary<(string Old, string New), int> support) =>
        [
            .. support.Where(entry => entry.Value >= 2)
                .OrderByDescending(entry => entry.Value)
                .ThenBy(entry => entry.Key.Old, StringComparer.Ordinal)
                .ThenBy(entry => entry.Key.New, StringComparer.Ordinal)
                .Take(MaximumRenameTokens)
                .Select(entry => entry.Key),
        ];
    }

    private static (string Old, string New)? RenameToken(string from, string to)
    {
        int prefix = 0;
        int shortest = Math.Min(from.Length, to.Length);
        while (prefix < shortest && from[prefix] == to[prefix])
        {
            prefix++;
        }

        int suffix = 0;
        while (suffix < shortest - prefix && from[^(suffix + 1)] == to[^(suffix + 1)])
        {
            suffix++;
        }

        while (prefix > 0 && char.IsLetterOrDigit(from[prefix - 1]))
        {
            prefix--;
        }

        while (suffix > 0 && char.IsLetterOrDigit(from[^suffix]))
        {
            suffix--;
        }

        string old = from[prefix..^suffix];
        string replacement = to[prefix..^suffix];
        return old.Length >= MinimumRenameTokenLength && replacement.Length > 0 &&
            !old.Contains('/') && !replacement.Contains('/') &&
            old.All(char.IsLetterOrDigit) && replacement.All(char.IsLetterOrDigit)
            ? (old, replacement) : null;
    }

    private static long LineBytes(string line) => Encoding.UTF8.GetByteCount(line) + 1L;

    private static bool Eligible(ChangeSnapshotFile? file) =>
        file is { IsLink: false, IsSubmodule: false } && file.Length is > 0 and <= MaximumSimilarMoveBytes;

    /// <summary>
    /// Trimmed nonblank line counts of strict UTF-8 text without nulls, after applying an optional rename token;
    /// null when the content is not text.
    /// </summary>
    private static Dictionary<string, int>? LineCounts(byte[] content, (string Old, string New)? token)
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

        if (token is { } rename)
        {
            text = text.Replace(rename.Old, rename.New, StringComparison.Ordinal);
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

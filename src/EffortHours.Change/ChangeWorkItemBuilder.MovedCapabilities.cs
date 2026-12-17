using EffortHours.Contracts.V1;

namespace EffortHours.Change;

internal static partial class ChangeWorkItemBuilder
{
    /// <summary>
    /// Exact moves transfer existing capability evidence between scopes rather than creating or removing it.
    /// When exact-moved bytes leave a capability's scope and land in another scope's capability of the same
    /// category (for example a Rust module moved into a new workspace crate), the source's expected decrease and
    /// the target's expected increase are paired and that transferred amount is neither added nor removed again.
    /// Each side can transfer at most the moved bytes' share of its own changed bytes, so genuinely new or deleted
    /// content in the same scope keeps its marginal. Only the unpaired remainder (for example per-scope setup and
    /// diminishing-tier restarts) stays represented. Returns the expected hours to remove from each capability's
    /// base-to-head difference.
    /// </summary>
    private static Dictionary<string, decimal> MovedCapabilityTransfers(
        ChangeEvidence changeEvidence,
        Dictionary<string, Capability> baseCapabilities,
        Dictionary<string, Capability> headCapabilities)
    {
        Dictionary<string, decimal> transfers = new(StringComparer.Ordinal);
        (string From, string To, long Bytes)[] moves = [.. Moves(changeEvidence)];
        if (moves.Length == 0)
        {
            return transfers;
        }

        Dictionary<string, decimal> differences = baseCapabilities.Keys
            .Union(headCapabilities.Keys, StringComparer.Ordinal)
            .ToDictionary(
                id => id,
                id => (headCapabilities.GetValueOrDefault(id)?.Hours.Expected ?? 0m) -
                    (baseCapabilities.GetValueOrDefault(id)?.Hours.Expected ?? 0m),
                StringComparer.Ordinal);
        Capability[] shrinking = [.. baseCapabilities.Values.Where(capability => differences[capability.Id] < 0m)];
        Capability[] growing = [.. headCapabilities.Values.Where(capability => differences[capability.Id] > 0m)];
        Dictionary<string, string> parents = new(StringComparer.Ordinal);
        Dictionary<string, long> movedBytes = new(StringComparer.Ordinal);
        foreach ((string from, string to, long bytes) in moves)
        {
            foreach (Capability source in ScopeOwners(shrinking, from))
            {
                foreach (Capability target in ScopeOwners(growing, to)
                    .Where(target => target.Category == source.Category &&
                        !string.Equals(target.Id, source.Id, StringComparison.Ordinal)))
                {
                    Union(parents, source.Id, target.Id);
                    movedBytes[source.Id] = movedBytes.GetValueOrDefault(source.Id) + bytes;
                    movedBytes[target.Id] = movedBytes.GetValueOrDefault(target.Id) + bytes;
                }
            }
        }

        foreach (IGrouping<string, string> group in parents.Keys
            .GroupBy(id => Find(parents, id), StringComparer.Ordinal))
        {
            (string Id, decimal Cap, bool Growth)[] members = [.. group
                .Order(StringComparer.Ordinal)
                .Select(id =>
                {
                    bool growth = differences[id] > 0m;
                    Capability capability = growth ? headCapabilities[id] : baseCapabilities[id];
                    long moved = movedBytes[id];
                    long other = OtherChangedBytes(changeEvidence, capability, growth ? growing : shrinking, growth);
                    return (id, Math.Abs(differences[id]) * moved / (moved + other), growth);
                })];
            decimal growthCap = members.Where(member => member.Growth).Sum(member => member.Cap);
            decimal shrinkageCap = members.Where(member => !member.Growth).Sum(member => member.Cap);
            decimal transferred = Math.Min(growthCap, shrinkageCap);
            if (transferred <= 0m)
            {
                continue;
            }

            foreach ((string id, decimal cap, bool growth) in members)
            {
                transfers[id] = transferred * cap / (growth ? growthCap : shrinkageCap);
            }
        }

        return transfers;
    }

    /// <summary>
    /// Exact moves carry all their bytes; similar-content moves recorded by the evidence builder carry only their
    /// retained bytes (their edits remain represented changes).
    /// </summary>
    private static IEnumerable<(string From, string To, long Bytes)> Moves(ChangeEvidence changeEvidence)
    {
        Dictionary<string, ChangePathEvidence> byId = changeEvidence.Paths.ToDictionary(
            path => path.Id, StringComparer.Ordinal);
        foreach (ChangePathEvidence path in changeEvidence.Paths)
        {
            if (path.Status == ChangePathStatus.Moved &&
                path.Classification == ChangePathClassification.ExactMove &&
                path.PreviousPath is not null)
            {
                yield return (path.PreviousPath, path.Path, Math.Max(1L, path.HeadBytes ?? path.BaseBytes ?? 1L));
            }
            else if (path.Status == ChangePathStatus.Added &&
                LineageTag(path, ChangeEvidenceBuilder.MoveLineageFromTag) is { } sourceId &&
                byId.TryGetValue(sourceId, out ChangePathEvidence? source) &&
                source.Status == ChangePathStatus.Removed && RetainedBytes(path) > 0)
            {
                yield return (source.Path, path.Path, RetainedBytes(path));
            }
        }
    }

    private static string? LineageTag(ChangePathEvidence path, string prefix) => path.Tags
        .FirstOrDefault(tag => tag.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];

    private static long RetainedBytes(ChangePathEvidence path) =>
        long.TryParse(
            LineageTag(path, ChangeEvidenceBuilder.MoveLineageRetainedBytesTag),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long bytes) ? bytes : 0L;

    /// <summary>
    /// The capabilities of a candidate set that own the path: those whose own evidence covers it, and the deepest
    /// whose scope directory contains it. A scope that names a file, such as a .NET project file, owns that file's
    /// directory.
    /// </summary>
    private static IEnumerable<Capability> ScopeOwners(IReadOnlyList<Capability> candidates, string path)
    {
        Capability[] owners = [.. candidates.Where(capability => OwnsPath(ScopeDirectory(capability), path))];
        int depth = owners.Length == 0 ? -1 : owners.Max(capability => ScopeDepth(ScopeDirectory(capability)));
        return candidates.Where(capability => capability.Paths.Contains(path) ||
            (OwnsPath(ScopeDirectory(capability), path) && ScopeDepth(ScopeDirectory(capability)) == depth));
    }

    private static string ScopeDirectory(Capability capability) =>
        capability.Paths.Contains(capability.Scope) && capability.Scope.LastIndexOf('/') is var slash
            ? slash < 0 ? "." : capability.Scope[..slash]
            : capability.Scope;

    private static bool OwnsPath(string scope, string path) =>
        scope is "." or "" || path.StartsWith(scope.TrimEnd('/') + "/", StringComparison.Ordinal);

    private static int ScopeDepth(string scope) =>
        scope is "." or "" ? 0 : scope.Count(character => character == '/') + 1;

    /// <summary>
    /// Represented bytes added (for growth) or removed (for shrinkage) inside the capability's owned scope, other
    /// than exact moves. Modified paths contribute only their net size change in the matching direction.
    /// </summary>
    private static long OtherChangedBytes(
        ChangeEvidence changeEvidence,
        Capability capability,
        IReadOnlyList<Capability> peers,
        bool growth)
    {
        long total = 0;
        foreach (ChangePathEvidence path in changeEvidence.Paths.Where(path => path.Represented))
        {
            if (!ScopeOwners(peers, path.Path).Any(owner =>
                string.Equals(owner.Id, capability.Id, StringComparison.Ordinal)))
            {
                continue;
            }

            // Retained bytes of a similar-content move are already counted as moved, not as new or deleted.
            long retained = RetainedBytes(path);
            long baseBytes = Math.Max(0L, (path.BaseBytes ?? 0L) - retained);
            long headBytes = Math.Max(0L, (path.HeadBytes ?? 0L) - retained);
            total += (path.Status, growth) switch
            {
                (ChangePathStatus.Added, true) => headBytes,
                (ChangePathStatus.Removed, false) => baseBytes,
                (ChangePathStatus.Modified, true) => Math.Max(0L, headBytes - baseBytes),
                (ChangePathStatus.Modified, false) => Math.Max(0L, baseBytes - headBytes),
                _ => 0L,
            };
        }

        return total;
    }

    /// <summary>Scales a positive marginal range down by the expected hours transferred in by exact moves.</summary>
    private static EffortRange? WithoutTransferredGrowth(EffortRange marginal, decimal transferred)
    {
        if (transferred <= 0m)
        {
            return marginal;
        }

        decimal retained = marginal.Expected - transferred;
        if (retained < 0.01m)
        {
            return null;
        }

        decimal factor = retained / marginal.Expected;
        return new EffortRange
        {
            Low = Math.Round(marginal.Low * factor, 2, MidpointRounding.AwayFromZero),
            Expected = Math.Round(retained, 2, MidpointRounding.AwayFromZero),
            High = Math.Round(marginal.High * factor, 2, MidpointRounding.AwayFromZero),
        };
    }

    private static void Union(Dictionary<string, string> parents, string left, string right)
    {
        parents.TryAdd(left, left);
        parents.TryAdd(right, right);
        string leftRoot = Find(parents, left);
        string rightRoot = Find(parents, right);
        if (string.Equals(leftRoot, rightRoot, StringComparison.Ordinal))
        {
            return;
        }

        // Deterministic: the ordinal-smaller root wins.
        if (string.CompareOrdinal(leftRoot, rightRoot) < 0)
        {
            parents[rightRoot] = leftRoot;
        }
        else
        {
            parents[leftRoot] = rightRoot;
        }
    }

    private static string Find(Dictionary<string, string> parents, string id)
    {
        string root = id;
        while (!string.Equals(parents[root], root, StringComparison.Ordinal))
        {
            root = parents[root];
        }

        while (!string.Equals(parents[id], root, StringComparison.Ordinal))
        {
            (parents[id], id) = (root, parents[id]);
        }

        return root;
    }
}

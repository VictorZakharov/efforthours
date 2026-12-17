using EffortHours.Contracts.V1;

namespace EffortHours.Change;

internal static class SnapshotPortfolioAreaPlanning
{
    public static string Digest(IReadOnlyList<ChangeSnapshotFile> inventory, IEnumerable<string> selectedPaths)
    {
        HashSet<string> paths = selectedPaths.ToHashSet(StringComparer.Ordinal);
        return SnapshotMeasurementIdentity.Digest(inventory.Where(f => paths.Contains(f.Path)).OrderBy(f => f.Path, StringComparer.Ordinal)
            .Select(f => new { f.Path, f.ObjectId, f.Mode }));
    }

    public static IReadOnlyList<SnapshotAreaPlan> Plan(IReadOnlyList<ChangeSnapshotFile> inventory,
        SnapshotProjectDefinition project, SnapshotProjectResult? previous, bool attributeSensitive, SnapshotAreaSelectors selectors, CancellationToken token)
    {
        GitArchiveSnapshot pathsOnly;
        try
        {
            // Links are archived as unfollowed link entries; submodule contents are not archived.
            pathsOnly = new(inventory.Where(f => !f.IsSubmodule)
                .ToDictionary(f => f.Path, _ => Array.Empty<byte>(), StringComparer.Ordinal));
        }
        catch (InvalidDataException e) { throw new SnapshotPlanningException("invalid-archive", e.Message, inner: e); }
        IReadOnlyList<SnapshotAreaInput> inputs = SnapshotAreaPartition.Partition(pathsOnly, project.Areas, cancellationToken: token, selectors: selectors);
        SnapshotPeriodResult? prior = previous?.Periods.LastOrDefault(p => p.WholeReceiptId is not null);
        return [.. inputs.Select(area => new SnapshotAreaPlan(area.Id,
            !attributeSensitive && prior?.Areas.FirstOrDefault(a => a.Id == area.Id)?.InventoryDigest == Digest(inventory, area.Snapshot.Files.Keys)
                ? "unchanged-input-receipt-expected" : attributeSensitive ? "archive-attributes-require-verification" : "changed-or-unmeasured-input"))];
    }
}

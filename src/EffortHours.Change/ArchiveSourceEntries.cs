using System.Globalization;
using EffortHours.Contracts.V1;

namespace EffortHours.Change;

/// <summary>Discloses archive source entries that are admitted but never valued: symbolic links and skipped submodules.</summary>
public static class ArchiveSourceEntries
{
    public const string DiagnosticCode = "FB5109";

    /// <summary>Returns the evidence with an informational disclosure when the archive held links or submodules.</summary>
    public static RepositoryEvidence Disclose(GitArchiveSnapshot archive, RepositoryEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(evidence);
        if (Summary(archive) is not { } summary) return evidence;
        return evidence with
        {
            Diagnostics = [.. evidence.Diagnostics.Append(new Diagnostic
            {
                Code = DiagnosticCode,
                Severity = DiagnosticSeverity.Information,
                Message = string.Create(CultureInfo.InvariantCulture,
                    $"The archive snapshot kept {summary.LinkCount} symbolic link(s) as unfollowed link entries " +
                    $"(their target text only; excluded from valuation as filesystem links) and skipped " +
                    $"{summary.SkippedSubmoduleCount} submodule(s), whose contents are not part of the selected tree."),
            })],
        };
    }

    /// <summary>The whole-snapshot link and submodule counts, or null when there are none.</summary>
    public static SnapshotSourceEntrySummary? Summary(GitArchiveSnapshot archive) =>
        archive.LinkCount == 0 && archive.SkippedSubmoduleCount == 0 ? null : new()
        {
            LinkCount = archive.LinkCount,
            SkippedSubmoduleCount = archive.SkippedSubmoduleCount,
        };
}

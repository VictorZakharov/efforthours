using System.Text.RegularExpressions;
using EffortHours.Contracts;
using EffortHours.Contracts.V1;

namespace EffortHours.Change;

public static partial class SnapshotPortfolioValidation
{
    public static void RequireId(string value)
    {
        if (value.Length is < 1 or > 80 || !MyRegex().IsMatch(value))
            throw new InvalidDataException("Public IDs require 1 to 80 lowercase letters, digits, dots, or hyphens.");
    }

    public static void Validate(SnapshotPortfolioManifest manifest)
    {
        if (manifest.SchemaVersion != ContractVersions.V1 || manifest.ProtocolVersion != SnapshotPortfolioVersions.Manifest ||
            manifest.SnapshotPolicy != SnapshotPortfolioVersions.Snapshot || manifest.BaselineConvention != "january-1-zero" ||
            manifest.Year is < 1970 or > 9998 || !Enum.IsDefined(manifest.Profile) ||
            manifest.CalendarPolicy is not (null or SnapshotPortfolioVersions.Daily))
            throw new InvalidDataException("Unsupported snapshot portfolio version, year, profile, or policy.");
        if (manifest.Timezone != "UTC" && !TimeZoneInfo.TryConvertIanaIdToWindowsId(manifest.Timezone, out _))
            throw new InvalidDataException("Timezone must be an IANA ID or UTC.");
        _ = TimeZoneInfo.FindSystemTimeZoneById(manifest.Timezone);
        if (manifest.Projects.Count is < 1 or > 256 || manifest.Projects.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count() != manifest.Projects.Count)
            throw new InvalidDataException("Manifest requires 1 to 256 uniquely identified projects.");
        foreach (SnapshotProjectDefinition project in manifest.Projects)
        {
            RequireId(project.Id);
            if (string.IsNullOrWhiteSpace(project.Ref) || project.Ref.StartsWith('-') || project.Ref.Any(char.IsControl))
                throw new InvalidDataException("Each project requires an explicit safe Git ref.");
            if (project.AreaMeasurementMode is not (null or "every-snapshot" or "latest-only" or "revision-bound"))
                throw new SnapshotPlanningException("invalid-area-definition", "Unsupported area measurement mode.");
            try { SnapshotAreaPartition.ValidateDefinitions(project.Areas); }
            catch (InvalidDataException e) { throw new SnapshotPlanningException("invalid-area-definition", e.Message, inner: e); }
            if (project.AreaMeasurementMode == "revision-bound")
            {
                if (project.AreaRevisions is not { Count: > 0 and <= 13 } ||
                    project.AreaRevisions.Select(r => r.CommitObjectId).Distinct(StringComparer.Ordinal).Count() != project.AreaRevisions.Count)
                    throw new SnapshotPlanningException("invalid-area-definition", "Revision-bound areas require 1 to 13 unique immutable commit definitions.");
                foreach (SnapshotAreaRevision revision in project.AreaRevisions)
                {
                    RequireObject(revision.CommitObjectId);
                    SnapshotAreaPartition.ValidateDefinitions(revision.Areas);
                }
            }
            else if (project.AreaRevisions is not null) throw new SnapshotPlanningException("invalid-area-definition", "Area revisions require revision-bound mode.");
            if (project.VendorManifest is not null) _ = ReviewedVendorManifestValidation.ComputeDigest(project.VendorManifest);
            IReadOnlyList<string> exclusionErrors = RepositoryPathExclusion.Validate(project.Exclude);
            if (exclusionErrors.Count > 0) throw new InvalidDataException($"Project '{project.Id}': {exclusionErrors[0]}");
        }
    }

    public static void Validate(SnapshotMeasurementReceipt receipt)
    {
        if (receipt.SchemaVersion != ContractVersions.V1 || receipt.ProtocolVersion != SnapshotPortfolioVersions.Receipt ||
            receipt.Maturity != "experimental-uncalibrated" || receipt.Id != ReceiptId(receipt) ||
            string.IsNullOrWhiteSpace(receipt.ProducerVersion) || receipt.SelectedFileCount < 1 || receipt.ContextFileCount < 0)
            throw new InvalidDataException("Measurement receipt is incomplete, corrupt, or unsupported.");
        RequireDigest(receipt.InputDigest);
        RequireDigest(receipt.EvidenceDigest);
        if (receipt.DirectoryIds.Distinct(StringComparer.Ordinal).Count() != receipt.DirectoryIds.Count ||
            receipt.MaintainedBodies.Select(b => b.Digest).Distinct(StringComparer.Ordinal).Count() != receipt.MaintainedBodies.Count)
            throw new InvalidDataException("Receipt content/folder fingerprints are duplicated.");
        foreach (string directory in receipt.DirectoryIds) RequireDigest(directory);
        foreach (SnapshotBodyFingerprint body in receipt.MaintainedBodies)
        {
            RequireDigest(body.Digest);
            if (body.Bytes < 0) throw new InvalidDataException("Negative body bytes.");
        }
        Validate(receipt.Measurement);
        if (receipt.Exclusion is { } exclusion)
        {
            RepositoryPathExclusion? declared;
            try { declared = RepositoryPathExclusion.Create(exclusion.Exclude); }
            catch (InvalidDataException e) { throw new InvalidDataException("Receipt exclusion globs are invalid.", e); }
            if (exclusion.Policy != RepositoryPathExclusion.Policy || declared?.Digest != exclusion.Digest ||
                !declared.Globs.SequenceEqual(exclusion.Exclude, StringComparer.Ordinal) ||
                exclusion.Digest != receipt.Measurement.ExclusionDigest || exclusion.ExcludedFileCount < 0 || exclusion.ExcludedBytes < 0)
                throw new InvalidDataException("Receipt exclusion summary does not match its measurement identity.");
        }
        if (receipt.SourceEntries is { } entries && (entries.LinkCount < 0 || entries.SkippedSubmoduleCount < 0 ||
            entries.LinkCount + entries.SkippedSubmoduleCount == 0))
            throw new InvalidDataException("Receipt source-entry summary must record at least one link or submodule.");
        RequireRange(receipt.Hours);
        if (receipt.Categories.Select(c => c.Category).Distinct().Count() != receipt.Categories.Count)
            throw new InvalidDataException("Receipt category totals are duplicated.");
        foreach (CategoryEstimate category in receipt.Categories) RequireRange(category.Hours);
        if (receipt.Categories.Sum(c => c.Hours.Low) != receipt.Hours.Low ||
            receipt.Categories.Sum(c => c.Hours.Expected) != receipt.Hours.Expected ||
            receipt.Categories.Sum(c => c.Hours.High) != receipt.Hours.High)
            throw new InvalidDataException("Receipt categories do not reconcile to whole measurement.");
    }

    public static void Validate(MeasurementIdentity measurement)
    {
        if (measurement.Contract != SnapshotPortfolioVersions.Receipt || measurement.Normalization != "repository-evidence/1.0.0" ||
            measurement.InventoryPolicy != "archive-relative-inventory/1.0.0" || measurement.IgnorePolicy != "git-and-efforthours-ignore/1.0.0" ||
            measurement.SnapshotPolicy != SnapshotPortfolioVersions.Snapshot || measurement.AreaPolicy != SnapshotPortfolioVersions.Areas ||
            measurement.AnalysisOptions != "default-static/1.0.0" || !Enum.IsDefined(measurement.Profile))
            throw new InvalidDataException("Unsupported measurement semantics.");
        RequireDigest(measurement.ModelDigest);
        RequireDigest(measurement.ImplementationDigest);
        if (measurement.OwnershipDigest is not null) RequireDigest(measurement.OwnershipDigest);
        if (measurement.ExclusionDigest is not null) RequireDigest(measurement.ExclusionDigest);
    }

    public static void Validate(SnapshotPortfolioReport report)
    {
        if (report.SchemaVersion != ContractVersions.V1 || report.ProtocolVersion != SnapshotPortfolioVersions.Report ||
            report.Status != "complete" || report.CategoryMapping != SnapshotPortfolioVersions.Categories ||
            report.SemanticDigest != ReportDigest(report) || report.Projects.Count is < 1 or > 256 ||
            report.CalendarPolicy is not (null or SnapshotPortfolioVersions.Daily))
            throw new InvalidDataException("Portfolio result is incomplete, corrupt, or unsupported.");
        RequireDigest(report.MeasurementEpoch);
        RequireDigest(report.ManifestDigest);
        if (report.Year is < 1970 or > 9998) throw new InvalidDataException("Invalid portfolio year.");
        TimeZoneInfo timezone = TimeZoneInfo.FindSystemTimeZoneById(report.Timezone);
        bool daily = report.CalendarPolicy == SnapshotPortfolioVersions.Daily;
        IReadOnlyList<SnapshotPeriodResult> calendar = SnapshotPortfolioSelection.Select(report.Year, timezone, report.AsOf,
            daily ? [new("", "", DateTimeOffset.MinValue)] : [], report.CalendarPolicy);
        Dictionary<string, SnapshotMeasurementReceipt> receipts = new(StringComparer.Ordinal);
        foreach (SnapshotMeasurementReceipt receipt in report.Receipts)
        {
            Validate(receipt);
            // Ownership and exclusion are per-project admission inputs, not measurement epochs.
            if (SnapshotMeasurementIdentity.Digest(receipt.Measurement with { OwnershipDigest = null, ExclusionDigest = null }) != report.MeasurementEpoch)
                throw new InvalidDataException("Mixed measurement epochs require a separately versioned consumer contract.");
            if (!receipts.TryAdd(receipt.Id, receipt)) throw new InvalidDataException("Duplicate receipt IDs.");
        }
        if (report.Projects.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count() != report.Projects.Count)
            throw new InvalidDataException("Duplicate public project IDs.");
        foreach (SnapshotProjectResult project in report.Projects)
        {
            RequireId(project.Id);
            if (project.HeadObjectId is null || project.FirstAvailableCommitAt is null || project.ShallowHistory || project.PlanningIssue is not null)
                throw new InvalidDataException("Complete projects require full immutable first-parent provenance.");
            RequireObject(project.HeadObjectId);
            RequireDigest(project.AreasDigest);
            if (project.Periods.Count != calendar.Count || !project.Periods.Select(p => p.Id).SequenceEqual(calendar.Select(p => p.Id)))
                throw new InvalidDataException("Portfolio requires its complete versioned calendar and opening baseline.");
            if (!daily && (project.MonthlyEndpoints is not null || project.Periods.Any(p => p.ExpectedChangeCentihours is not null ||
                p.ActiveCommitDateCount is not null || p.BenchmarkHours is not null)))
                throw new InvalidDataException("Daily fields require the daily calendar policy.");
            if (project.AreaMeasurementMode is not (null or "every-snapshot" or "latest-only" or "revision-bound")) throw new InvalidDataException("Unsupported area measurement mode.");
            string? latestId = project.Periods.LastOrDefault(p => p.WholeReceiptId is not null)?.Id;
            foreach (SnapshotPeriodResult period in project.Periods)
            {
                if (period.PlanningIssue is not null || period.PlanningAreaId is not null) throw new InvalidDataException("Complete periods cannot carry planning failures.");
                SnapshotPeriodResult? expectedPeriod = calendar.FirstOrDefault(p => p.Id == period.Id);
                if (expectedPeriod is null || expectedPeriod.Cutoff != period.Cutoff ||
                    expectedPeriod.Status == "future" && period.Status != "future" ||
                    expectedPeriod.Status == "baseline-zero" && period.Status != "baseline-zero")
                    throw new InvalidDataException("Portfolio calendar/cutoff identity is invalid.");
                if (period.Status is "future")
                {
                    if (period.Hours is not null || period.CommitObjectId is not null || period.Areas.Count != 0)
                        throw new InvalidDataException("Future periods must have null effort and no measurements.");
                    continue;
                }
                if (period.Status is "baseline-zero" or "assumed-zero")
                {
                    if (period.Hours != SnapshotPortfolioSelection.Zero || period.WholeReceiptId is not null || period.Areas.Count != 0)
                        throw new InvalidDataException("Explicit zero periods cannot contain measurements.");
                    continue;
                }
                if (period.Status is not ("complete" or "partial") || period.CommitObjectId is null || period.TreeObjectId is null ||
                    period.CommitAt is null || period.CommitAt >= period.Cutoff || period.WholeReceiptId is null ||
                    !receipts.TryGetValue(period.WholeReceiptId, out SnapshotMeasurementReceipt? whole) || period.Hours != whole.Hours ||
                    (whole.Exclusion is null) != (whole.Measurement.ExclusionDigest is null))
                    throw new InvalidDataException("Snapshot provenance or whole-project receipt is invalid.");
                if (daily && period.Status != expectedPeriod.Status)
                    throw new InvalidDataException("Daily measurement status must match its closed or provisional cutoff.");
                RequireObject(period.CommitObjectId);
                RequireObject(period.TreeObjectId);
                if (report.RateCard is null && period.TotalCost is not null || report.RateCard is not null &&
                    (period.TotalCost is null || period.TotalCost.Low != decimal.Round(whole.Hours.Low * report.RateCard.HourlyRate, 2) ||
                     period.TotalCost.Expected != decimal.Round(whole.Hours.Expected * report.RateCard.HourlyRate, 2) ||
                     period.TotalCost.High != decimal.Round(whole.Hours.High * report.RateCard.HourlyRate, 2) ||
                     period.TotalCost.Currency != report.RateCard.Currency))
                    throw new InvalidDataException("Pricing must be an independent exact projection of EHE.");
                if (!daily && project.AreaMeasurementMode == "revision-bound")
                {
                    if (period.AreaDefinitionDigest is null) throw new InvalidDataException("Revision-bound periods require their reviewed definition digest.");
                    RequireDigest(period.AreaDefinitionDigest);
                    if (period.Id == latestId && period.AreaDefinitionDigest != project.AreasDigest)
                        throw new InvalidDataException("Latest revision must use the current reviewed project definition.");
                }
                else if (period.AreaDefinitionDigest is not null) throw new InvalidDataException("Unexpected revision-bound area definition.");
                bool requested = !daily && (project.AreaMeasurementMode != "latest-only" || period.Id == latestId);
                if ((daily || project.AreaMeasurementMode == "latest-only") && period.AreaDisposition != (requested ? "measured" : "not-requested"))
                    throw new InvalidDataException("Latest-only area request disposition is invalid.");
                if (!daily && project.AreaMeasurementMode != "latest-only" && period.AreaDisposition is not null)
                    throw new InvalidDataException("Unexpected latest-only area disposition.");
                if (!requested)
                {
                    if (period.Areas.Count != 0 || period.AreaPlans.Count != 0) throw new InvalidDataException("Historical areas were not requested.");
                    continue;
                }
                if (period.Areas.Count == 0 || period.Areas.Select(a => a.Id).Distinct(StringComparer.Ordinal).Count() != period.Areas.Count ||
                    period.Areas.Sum(a => a.AllocatedExpectedHours) != whole.Hours.Expected ||
                    period.Areas.Sum(a => a.OwnedFileCount) != whole.SelectedFileCount)
                    throw new InvalidDataException("Area coverage/allocation does not reconcile.");
                foreach (SnapshotAreaResult area in period.Areas)
                {
                    RequireId(area.Id);
                    if (!receipts.TryGetValue(area.ReceiptId, out SnapshotMeasurementReceipt? standalone) ||
                        area.StandaloneExpectedHours != standalone.Hours.Expected || area.InputDigest != standalone.InputDigest ||
                        area.OwnedFileCount != standalone.SelectedFileCount || area.ContextFileCount != standalone.ContextFileCount ||
                        area.AllocatedExpectedHours < 0 || SnapshotMeasurementIdentity.Digest(standalone.Measurement) != SnapshotMeasurementIdentity.Digest(whole.Measurement))
                        throw new InvalidDataException("Standalone area receipt or compatibility is invalid.");
                }
                IReadOnlyList<decimal> expected = SnapshotAreaPartition.Allocate(whole.Hours.Expected,
                    [.. period.Areas.Select(a => a.StandaloneExpectedHours)]);
                if (!expected.SequenceEqual(period.Areas.Select(a => a.AllocatedExpectedHours)))
                    throw new InvalidDataException("Area allocations differ from deterministic largest remainders.");
            }
            if (daily) SnapshotDailyCalendar.Validate(report, project);
        }
    }

    public static string ReceiptId(SnapshotMeasurementReceipt receipt) => SnapshotMeasurementIdentity.Digest(receipt with { Id = "" });
    public static string ReportDigest(SnapshotPortfolioReport report) => SnapshotMeasurementIdentity.Digest(report with
    {
        SemanticDigest = "",
        Telemetry = new(),
        Projects = [.. report.Projects.Select(p => p with
        {
            MonthlyEndpoints = p.MonthlyEndpoints is null ? null : [.. p.MonthlyEndpoints.Select(NormalizePeriod)],
            Periods = [.. p.Periods.Select(NormalizePeriod)],
        })],
    });

    private static SnapshotPeriodResult NormalizePeriod(SnapshotPeriodResult period) => period with
    {
        CacheDisposition = "not-requested",
        PreviousExpectedHours = null,
        Areas = [.. period.Areas.Select(a => a with { PreviousExpectedHours = null, ReviewStatus = "reviewed-boundary" })],
    };

    private static void RequireRange(EffortRange range)
    {
        if (range.Low < 0 || range.Expected < range.Low || range.High < range.Expected ||
            new[] { range.Low, range.Expected, range.High }.Any(h => h != decimal.Round(h, 2)))
            throw new InvalidDataException("Effort ranges must be ordered nonnegative cent-hours.");
    }
    private static void RequireDigest(string value)
    {
        if (!MyRegex1().IsMatch(value))
            throw new InvalidDataException("Invalid SHA-256 identity.");
    }
    private static void RequireObject(string value)
    {
        if (value.Length is not (40 or 64) || value.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidDataException("Invalid immutable Git object identity.");
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9.-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex MyRegex();
    [GeneratedRegex("^sha256:[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex MyRegex1();
}

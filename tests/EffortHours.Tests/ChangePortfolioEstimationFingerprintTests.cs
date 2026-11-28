using EffortHours.Change;
using EffortHours.Contracts;
using EffortHours.Contracts.V1;
using EffortHours.Estimation;

namespace EffortHours.Tests;

public sealed partial class ChangePortfolioCommandTests
{
    private static string FingerprintContext(ChangePortfolioEstimationFingerprint fingerprint) =>
        ChangePortfolioResultCacheKeys.ForContext(fingerprint, "repository", "owner/repository", null,
            null, null, null);

    [Fact]
    public async Task ResultCacheSurvivesABuildOnlyChangeWithColdIdenticalOutput()
    {
        // A later producer build recomputes its fingerprint from its own constants and
        // embedded digests. With no estimation component changed it is equal by value,
        // whatever its producer version or Change/CLI orchestration source.
        ChangePortfolioEstimationFingerprint earlierBuild = ChangePortfolioEstimationFingerprint.Current;
        ChangePortfolioEstimationFingerprint laterBuild = earlierBuild with { };
        MemoryResultCache earlier = new(FingerprintContext(earlierBuild));
        await new ChangeEstimator().EstimatePortfolioCandidatesWithStatisticsAsync(CachePlans(3),
            EstimationProfile.Implementation, new ChangePortfolioExecutionTelemetry(), earlier, null);
        MemoryResultCache later = earlier.WithContext(FingerprintContext(laterBuild));
        CountingEstimator estimator = new();
        ChangePortfolioResultCacheCounters counters = new();

        ChangePortfolioEstimateBatch warm = await new ChangeEstimator(estimator)
            .EstimatePortfolioCandidatesWithStatisticsAsync(CachePlans(3), EstimationProfile.Implementation,
                new ChangePortfolioExecutionTelemetry(), later, counters);
        IReadOnlyList<ChangeEstimateReport> cold = await new ChangeEstimator()
            .EstimatePortfolioCandidatesAsync(CachePlans(3), EstimationProfile.Implementation);

        Assert.Equal(earlier.Context, later.Context);
        Assert.Equal((3, 3), (counters.CommitRequests, counters.CommitHits));
        Assert.Equal(0, estimator.InvocationCount);
        Assert.Equal(0, warm.Statistics.SnapshotAnalysisRequests);
        Assert.Equal(ContractJson.Serialize(cold), ContractJson.Serialize(warm.Reports));
    }

    [Fact]
    public async Task ResultCacheMissesWhenTheEstimatorVersionChanges()
    {
        ChangePortfolioEstimationFingerprint current = ChangePortfolioEstimationFingerprint.Current;
        MemoryResultCache earlier = new(FingerprintContext(current));
        await new ChangeEstimator().EstimatePortfolioCandidatesWithStatisticsAsync(CachePlans(3),
            EstimationProfile.Implementation, new ChangePortfolioExecutionTelemetry(), earlier, null);
        MemoryResultCache later = earlier.WithContext(FingerprintContext(
            current with { ChangeEstimatorVersion = "change-seed/99.0.0+seed-rules/0.4.0" }));
        CountingEstimator estimator = new();
        ChangePortfolioResultCacheCounters counters = new();

        ChangePortfolioEstimateBatch recomputed = await new ChangeEstimator(estimator)
            .EstimatePortfolioCandidatesWithStatisticsAsync(CachePlans(3), EstimationProfile.Implementation,
                new ChangePortfolioExecutionTelemetry(), later, counters);
        IReadOnlyList<ChangeEstimateReport> cold = await new ChangeEstimator()
            .EstimatePortfolioCandidatesAsync(CachePlans(3), EstimationProfile.Implementation);

        Assert.NotEqual(earlier.Context, later.Context);
        Assert.Equal((3, 0), (counters.CommitRequests, counters.CommitHits));
        Assert.True(estimator.InvocationCount > 0);
        Assert.Equal(3, later.Writes);
        Assert.Equal(ContractJson.Serialize(cold), ContractJson.Serialize(recomputed.Reports));
    }

    [Fact]
    public void EstimationFingerprintBindsEveryComponentButNoProducerBuild()
    {
        ChangePortfolioEstimationFingerprint current = ChangePortfolioEstimationFingerprint.Current;
        string context = FingerprintContext(current);
        string Context(string repository = "repository", string? scopeRepository = "owner/repository",
            string? gitHub = null, string? scopeProfile = null, string? admission = null, string? scope = null) =>
            ChangePortfolioResultCacheKeys.ForContext(current, repository, scopeRepository, gitHub, scopeProfile,
                admission, scope);
        string[] variants =
        [
            FingerprintContext(current with { ChangeEstimatorVersion = "changed" }),
            FingerprintContext(current with { WorkItemEstimatorVersion = "changed" }),
            FingerprintContext(current with { ReconcilerVersion = "changed" }),
            FingerprintContext(current with { FinalDeltaPolicy = "changed" }),
            FingerprintContext(current with { SeedRulesVersion = "changed" }),
            FingerprintContext(current with { ModelDigest = "changed" }),
            FingerprintContext(current with { AnalysisImplementationDigest = "changed" }),
            FingerprintContext(current with { ContractVersion = "changed" }),
            FingerprintContext(current with { ResultContractShapeDigest = "changed" }),
            FingerprintContext(current with { Runtime = "changed" }),
            Context(repository: "other"),
            Context(scopeRepository: "owner/other"),
            Context(gitHub: "owner/gh"),
            Context(scopeProfile: "sha256:scope"),
            Context(admission: "sha256:admission"),
            Context(scope: "engineering"),
        ];

        Assert.Equal(context, Context());
        Assert.All(variants, variant => Assert.NotEqual(context, variant));
        Assert.Equal(variants.Length, variants.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(ChangeEstimator.Version, current.ChangeEstimatorVersion);
        Assert.Equal(ChangePortfolioReconciler.Version, current.ReconcilerVersion);
        Assert.Equal(ChangePortfolioFinalDelta.Policy, current.FinalDeltaPolicy);
        Assert.Equal(SeedEstimator.Version, current.SeedRulesVersion);
        Assert.Matches("^sha256:[0-9a-f]{64}$", current.AnalysisImplementationDigest);
        Assert.NotEqual(SnapshotMeasurementIdentity.ImplementationDigest, current.AnalysisImplementationDigest);
        Assert.Matches("^sha256:[0-9a-f]{64}$", current.ResultContractShapeDigest);
        Assert.DoesNotContain(SnapshotMeasurementIdentity.ProducerVersion, ContractJson.Serialize(current),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ResultContractShapeDigestTracksTheCachedContractGraph()
    {
        static string Shape(Type type) => ChangePortfolioEstimationFingerprint.ContractShape.Digest(type);

        Assert.Equal(Shape(typeof(ChangePortfolioCachedResult)), Shape(typeof(ChangePortfolioCachedResult)));
        Assert.NotEqual(Shape(typeof(ChangePortfolioCachedResult)), Shape(typeof(ChangeEstimateReport)));
        Assert.NotEqual(Shape(typeof(ShapeBefore)), Shape(typeof(ShapeAdded)));
        Assert.NotEqual(Shape(typeof(ShapeBefore)), Shape(typeof(ShapeNestedChange)));
    }

    private sealed record ShapeLeaf
    {
        public decimal Hours { get; init; }
    }

    private sealed record ShapeOtherLeaf
    {
        public decimal? Hours { get; init; }
    }

    private sealed record ShapeBefore
    {
        public required IReadOnlyList<ShapeLeaf> Items { get; init; }
    }

    private sealed record ShapeAdded
    {
        public required IReadOnlyList<ShapeLeaf> Items { get; init; }

        public string? Added { get; init; }
    }

    private sealed record ShapeNestedChange
    {
        public required IReadOnlyList<ShapeOtherLeaf> Items { get; init; }
    }
}

using EffortHours.Change;
using EffortHours.Cli;
using EffortHours.Contracts.V1;

namespace EffortHours.EndToEndTests;

public sealed class ChangePortfolioRepositoryCheckpointStoreTests
{
    private const string InputDigest = "sha256:1111111111111111111111111111111111111111111111111111111111111111";

    [Fact]
    public async Task CheckpointsSurviveABuildOnlyChangeAndMissOnEstimationChanges()
    {
        string directory = Path.Combine(Path.GetTempPath(), "eh-repository-checkpoint-" + Guid.NewGuid().ToString("N"));
        try
        {
            ChangePortfolioEstimationFingerprint current = ChangePortfolioEstimationFingerprint.Current;
            await new ChangePortfolioRepositoryCheckpointStore(directory).WriteAsync("repository", InputDigest,
                EstimationProfile.Implementation, [], [], Scope(), CancellationToken.None);

            // A later build recomputes an equal fingerprint unless an estimation component changed.
            ChangePortfolioRepositoryCheckpointLoad? laterBuild = await Load(directory, current.ComputeDigest());
            ChangePortfolioRepositoryCheckpointLoad?[] changed =
            [
                await Load(directory, (current with { AnalysisImplementationDigest = "changed" }).ComputeDigest()),
                await Load(directory, (current with { ChangeEstimatorVersion = "change-seed/99.0.0" }).ComputeDigest()),
                await Load(directory, (current with { ModelDigest = "changed" }).ComputeDigest()),
                await Load(directory, (current with { ResultContractShapeDigest = "changed" }).ComputeDigest()),
            ];

            Assert.NotNull(laterBuild);
            Assert.Equal("repository", laterBuild.Scope.RepositoryId);
            Assert.All(changed, Assert.Null);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task CheckpointsWithoutAFingerprintMiss()
    {
        string directory = Path.Combine(Path.GetTempPath(), "eh-repository-checkpoint-" + Guid.NewGuid().ToString("N"));
        try
        {
            ChangePortfolioRepositoryCheckpointStore store = new(directory);
            await store.WriteAsync("repository", InputDigest, EstimationProfile.Implementation, [], [], Scope(),
                CancellationToken.None);
            string path = Directory.EnumerateFiles(directory, "*.json").Single();
            string json = await File.ReadAllTextAsync(path);
            string fingerprint = ChangePortfolioEstimationFingerprint.Current.ComputeDigest();
            Assert.Contains(fingerprint, json, StringComparison.Ordinal);

            // A checkpoint from an earlier protocol, written before the fingerprint existed.
            await File.WriteAllTextAsync(path, json
                .Replace(ChangePortfolioComparisonPolicies.RepositoryEvidenceCheckpointV3,
                    ChangePortfolioComparisonPolicies.RepositoryEvidenceCheckpointV2, StringComparison.Ordinal)
                .Replace(fingerprint, "", StringComparison.Ordinal));

            Assert.Null(await store.TryLoadAsync("repository", InputDigest, EstimationProfile.Implementation,
                CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static Task<ChangePortfolioRepositoryCheckpointLoad?> Load(string directory, string fingerprint) =>
        new ChangePortfolioRepositoryCheckpointStore(directory, fingerprint).TryLoadAsync(
            "repository", InputDigest, EstimationProfile.Implementation, CancellationToken.None);

    private static GitAuthorPeriodManifestRepositoryScope Scope() => new()
    {
        RepositoryId = "repository",
        HeadCount = 1,
        CandidateCount = 0,
        SelectedChangeCount = 0,
        SharedContributorChangeCount = 0,
        ProjectedSnapshotRequests = 0,
        SelectionChunkCount = 0,
        AnalysisChunkCount = 0,
        ChargedCandidateLedgerBytes = 0,
        MaximumCandidateLedgerBytes = ChangeAuthorPeriodManifestLimits.MaximumCandidateLedgerBytesPerRepository,
        Contributors =
        [
            new GitAuthorPeriodManifestScopeContributor
            {
                ContributorId = "contributor",
                SelectedChangeCount = 0,
            },
        ],
    };
}

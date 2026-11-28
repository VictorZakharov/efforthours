using EffortHours.Change;
using EffortHours.Contracts.V1;

namespace EffortHours.Cli;

internal sealed partial class ChangePortfolioCommand
{
    // The semantic estimation fingerprint replaces the producer build, so upgrades
    // that change no estimation component keep cached per-commit results.
    private static string ResultCacheContext(
        ChangeAuthorPeriodManifestRepository repository,
        ChangePathAdmission? pathAdmission,
        string? scopeProfileDigest,
        ChangePortfolioCommandOptions options) =>
        ChangePortfolioResultCacheKeys.ForContext(
            ChangePortfolioEstimationFingerprint.Current,
            repository.Id,
            repository.ScopeRepository,
            repository.GitHubRepository,
            scopeProfileDigest,
            pathAdmission?.ProfileDigest,
            options.Scope);

    private static async Task TrimResultCacheAsync(
        ChangePortfolioResultCacheStore? results,
        TextWriter standardError,
        CancellationToken cancellationToken)
    {
        if (results is null)
            return;
        string retained;
        try
        {
            ChangePortfolioResultCacheTrim trim = results.Trim(cancellationToken);
            retained = $"entries={trim.Entries}, bytes={trim.Bytes}, evicted={trim.Evicted}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            retained = "trim=failed";
        }

        await standardError.WriteLineAsync(
            $"eh: portfolio result-cache hits={results.Hits}, " +
            $"other-producer-hits={results.OtherProducerHits}, misses={results.Misses}, " +
            $"writes={results.Writes}, write-failures={results.WriteFailures}, " +
            $"rejected={results.Rejected}; {retained}").ConfigureAwait(false);
    }
}

using EffortHours.Change;
using EffortHours.Contracts.V1;

namespace EffortHours.Cli;

internal sealed partial class ChangePortfolioCommand
{
    /// <summary>
    /// Applies a pull-request manifest row's reviewed <c>exclude</c> globs as path admission, with the same
    /// <c>repository-path-exclusion/1.0.0</c> semantics as author-period manifest repositories. Excluded paths never
    /// enter the base, head, final delta, or estimate. A head that admits no file fails rather than estimating zero.
    /// Rows without <c>exclude</c> keep the plan unchanged, so their digests and reports are unchanged.
    /// </summary>
    private static async Task<(GitChangePlan Plan, ChangePortfolioPathExclusion? Disclosure)> ApplyManifestExclusionAsync(
        ChangePortfolioManifestItem item,
        GitChangePlan plan,
        CancellationToken cancellationToken)
    {
        ChangePathAdmission? admission = ChangePathAdmission.WithExclusion(plan.PathAdmission, item.Exclude);
        if (admission?.Exclusion is not { } exclusion)
        {
            return (plan, null);
        }

        int excluded = 0;
        int admitted = 0;
        await using (IChangeSnapshot head = await plan.OpenHeadAsync(cancellationToken).ConfigureAwait(false))
        {
            foreach (ChangeSnapshotFile file in head.Files)
            {
                if (exclusion.Excludes(file.Path)) excluded++;
                else admitted++;
            }
        }

        if (admitted == 0)
        {
            throw new InvalidOperationException(
                $"Path exclusion admits no file at the head of manifest item '{item.Id}'; narrow 'exclude' rather " +
                "than estimating zero.");
        }

        return (plan with { PathAdmission = admission }, new ChangePortfolioPathExclusion
        {
            Digest = exclusion.Digest,
            ExcludedHeadFileCount = excluded,
        });
    }
}

using EffortHours.Contracts.V1;

namespace EffortHours.Estimation;

/// <summary>
/// seed-rules/0.5.0 scope setup scaling: a scope's fixed setup and design base follows the setup it actually adds,
/// so a minimal manifest around existing code is not charged as a whole new project.
/// </summary>
internal sealed partial class SeedCapabilityBuilder
{
    /// <summary>Setup signals at which an additional scope carries the full fixed setup base.</summary>
    internal const decimal FullSetupSignals = 4m;

    /// <summary>Boundary families plus reference edges at which an additional scope carries the full design base.</summary>
    internal const decimal FullDesignSignals = 2m;

    // Manifest and build-configuration measurements that represent setup a scope adds beyond its identity:
    // dependency selection, features, build scripts, generators, plugins, profiles, scripts, and declared values.
    private static readonly string[] SetupSignalMeasurements =
    [
        "dependencies", "packages", "framework-references", "features", "build-scripts", "crate-types",
        "plugins", "annotation-processors", "code-generators", "maven-profiles", "scripts", "configurations",
        "compile-definitions", "configuration-variants", "generation-boundaries", "autoload-files", "bin-entries",
        "external-repositories", "path-repositories", "embed-directives", "cgo-files", "code-generation-directives",
        "build-constraints", "local-replacements", "unresolved-values", "unresolved-msbuild-values",
        "workspace-members", "workspace-declarations",
    ];

    private Dictionary<string, SeedEstimationScope>? _primaryScopes;

    /// <summary>
    /// The first scope of each ecosystem (shallowest directory, production before test, then identity) keeps the full
    /// fixed base: every ecosystem in a repository needs one complete project setup and structural design.
    /// </summary>
    private SeedEstimationScope PrimaryScope(string ecosystem)
    {
        _primaryScopes ??= _index.Scopes
            .GroupBy(item => item.Ecosystem, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(item => Depth(item.Directory))
                .ThenBy(item => item.IsTest)
                .ThenBy(item => item.Id, StringComparer.Ordinal)
                .First(), StringComparer.Ordinal);
        return _primaryScopes[ecosystem];
    }

    private bool IsPrimaryScope(SeedEstimationScope scope) => ReferenceEquals(PrimaryScope(scope.Ecosystem), scope);

    /// <summary>Setup the scope adds: manifest content, build configuration, extra targets, and its reference wiring.</summary>
    private decimal SetupSignals(SeedEstimationScope scope, decimal targetFrameworks, decimal configurationOptions)
    {
        IEnumerable<EvidenceFact> facts = _index.FactsOfKind(EvidenceKinds.BuildConfiguration)
            .Where(fact => fact.Scope == scope.Scope &&
                (SeedEvidenceIndex.TagValue(fact, "ecosystem:") ?? scope.Ecosystem) == scope.Ecosystem)
            .Prepend(scope.Fact);
        decimal signals = 0m;
        decimal targets = 0m;
        foreach (EvidenceFact fact in facts)
        {
            foreach (string name in SetupSignalMeasurements)
            {
                signals += SeedEvidenceIndex.Measurement(fact, name);
            }

            if (fact.Kind == EvidenceKinds.BuildConfiguration)
            {
                targets = decimal.Max(targets, SeedEvidenceIndex.Measurement(fact, "targets"));
            }
        }

        // A build system the ecosystem's primary scope does not use is a whole new toolchain setup.
        if (!IsPrimaryScope(scope) && !BuildSystems(scope).IsSubsetOf(BuildSystems(PrimaryScope(scope.Ecosystem))))
        {
            signals += FullSetupSignals;
        }

        decimal references = _index.FactsOfKind(EvidenceKinds.ProjectReference).Count(fact => fact.Scope == scope.Scope);
        return signals + decimal.Max(0m, targets - 1m) + decimal.Max(0m, targetFrameworks - 1m) +
            configurationOptions + references;
    }

    private static HashSet<string> BuildSystems(SeedEstimationScope scope) =>
        [.. scope.Fact.Tags.Where(tag => tag.StartsWith("build-system:", StringComparison.Ordinal) &&
            tag is not ("build-system:not-invoked" or "build-system:not-declared"))];

    /// <summary>Fraction of the fixed project-setup base this scope carries, from 0 (identity-only manifest) to 1.</summary>
    private decimal SetupScale(SeedEstimationScope scope, decimal signals) =>
        !scaleScopeSetup || IsPrimaryScope(scope) ? 1m : decimal.Min(1m, signals / FullSetupSignals);

    /// <summary>Fraction of the fixed design base this production scope carries, from its real boundaries and wiring.</summary>
    private decimal DesignScale(SeedEstimationScope scope, decimal boundaryFamilies, decimal referenceEdges) =>
        !scaleScopeSetup || IsPrimaryScope(scope)
            ? 1m
            : decimal.Min(1m, (boundaryFamilies + referenceEdges) / FullDesignSignals);

    private static int Depth(string directory) =>
        directory is "" or "." ? 0 : directory.Count(character => character == '/') + 1;
}

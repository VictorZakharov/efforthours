using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using EffortHours.Contracts.V1;
using EffortHours.Estimation;

namespace EffortHours.Change;

/// <summary>
/// The semantic identity of everything inside one build that can change a cached
/// per-commit estimate or final-delta outcome. It replaces the exact CLI build in
/// result-cache contexts and is bound by repository-evidence checkpoints, so a release that leaves every component unchanged keeps
/// earlier results valid, while any change to a component misses. The producer
/// version and Change/CLI orchestration source are deliberately absent; Change-side
/// estimation semantics are bound by the declared estimator, reconciler, and
/// final-delta versions, which must change whenever their output changes.
/// </summary>
public sealed record ChangePortfolioEstimationFingerprint
{
    public const string Protocol = "portfolio-estimation-fingerprint/1.0.0";

    /// <summary>Change estimator version, which also names the seed-rule version.</summary>
    public required string ChangeEstimatorVersion { get; init; }

    public required string WorkItemEstimatorVersion { get; init; }

    public required string ReconcilerVersion { get; init; }

    public required string FinalDeltaPolicy { get; init; }

    public required string SeedRulesVersion { get; init; }

    /// <summary>Digest of the complete embedded seed-rule model.</summary>
    public required string ModelDigest { get; init; }

    /// <summary>Build-time digest of every source, resource, project, and lock file of
    /// the scanner, ecosystem analyzers, analysis pipeline, and seed estimator, plus
    /// shared build/package configuration. Any edit there misses, even without a
    /// version bump.</summary>
    public required string AnalysisImplementationDigest { get; init; }

    public required string ContractVersion { get; init; }

    /// <summary>Structural digest of the cached result types, so a contract shape
    /// change can never deserialize an old entry into a different report.</summary>
    public required string ResultContractShapeDigest { get; init; }

    /// <summary>Runtime and platform family; framework updates can change parsing,
    /// globalization, or numeric behavior.</summary>
    public required string Runtime { get; init; }

    public static ChangePortfolioEstimationFingerprint Current { get; } = new()
    {
        ChangeEstimatorVersion = ChangeEstimator.Version,
        WorkItemEstimatorVersion = ChangeWorkItemBuilder.EstimatorVersion,
        ReconcilerVersion = ChangePortfolioReconciler.Version,
        FinalDeltaPolicy = ChangePortfolioFinalDelta.Policy,
        SeedRulesVersion = SeedEstimator.Version,
        ModelDigest = SnapshotMeasurementIdentity.Digest(SeedRuleCatalog.ReadJson()),
        AnalysisImplementationDigest = ReadAnalysisImplementationDigest(),
        ContractVersion = ContractVersions.V1,
        ResultContractShapeDigest = ContractShape.Digest(typeof(ChangePortfolioCachedResult)),
        Runtime = RuntimeInformation.FrameworkDescription + "/" + PlatformFamily(),
    };

    public string ComputeDigest() => SnapshotMeasurementIdentity.Digest(new
    {
        Protocol,
        ChangeEstimatorVersion,
        WorkItemEstimatorVersion,
        ReconcilerVersion,
        FinalDeltaPolicy,
        SeedRulesVersion,
        ModelDigest,
        AnalysisImplementationDigest,
        ContractVersion,
        ResultContractShapeDigest,
        Runtime,
    });

    private static string ReadAnalysisImplementationDigest()
    {
        using Stream stream = typeof(ChangePortfolioEstimationFingerprint).Assembly.GetManifestResourceStream(
            "EffortHours.Change.AnalysisImplementation.txt")
            ?? throw new InvalidOperationException("The build has no analysis implementation fingerprint.");
        using StreamReader reader = new(stream, Encoding.UTF8);
        string[] hashes = reader.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (hashes.Length == 0)
            throw new InvalidOperationException("The analysis implementation fingerprint is empty.");
        Array.Sort(hashes, StringComparer.Ordinal);
        return SnapshotMeasurementIdentity.Hash(Encoding.UTF8.GetBytes(string.Join('\n', hashes)));
    }

    private static string PlatformFamily() =>
        OperatingSystem.IsWindows() ? "windows" :
        OperatingSystem.IsMacOS() ? "macos" :
        OperatingSystem.IsLinux() ? "linux" : "other";

    /// <summary>Canonical text of a contract type graph: property order, names,
    /// types, nullability, and serialization attributes; enum names and values.</summary>
    internal static class ContractShape
    {
        public static string Digest(Type root)
        {
            StringBuilder text = new();
            HashSet<Type> visited = [];
            Queue<Type> pending = new([root]);
            NullabilityInfoContext nullability = new();
            while (pending.TryDequeue(out Type? type))
            {
                if (!visited.Add(type))
                    continue;
                text.Append("type ").Append(type.FullName).Append('\n');
                if (type.IsEnum)
                {
                    foreach (string name in Enum.GetNames(type))
                    {
                        text.Append("  ").Append(name).Append('=')
                            .Append(Convert.ToInt64(Enum.Parse(type, name), System.Globalization.CultureInfo.InvariantCulture))
                            .Append('\n');
                    }

                    AppendAttributes(text, type.GetCustomAttributesData());
                    continue;
                }

                if (IsLeaf(type))
                    continue;
                foreach (Type argument in type.GetGenericArguments())
                    pending.Enqueue(argument);
                if (IsCollection(type))
                    continue;
                AppendAttributes(text, type.GetCustomAttributesData());
                foreach (PropertyInfo property in type
                    .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .OrderBy(property => property.MetadataToken))
                {
                    NullabilityInfo info = nullability.Create(property);
                    text.Append("  ").Append(property.Name).Append(':').Append(TypeName(property.PropertyType))
                        .Append(info.ReadState == NullabilityState.Nullable ? "?" : "")
                        .Append(property.SetMethod is null ? " get" : " set").Append('\n');
                    AppendAttributes(text, property.GetCustomAttributesData());
                    pending.Enqueue(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType);
                }
            }

            return SnapshotMeasurementIdentity.Hash(Encoding.UTF8.GetBytes(text.ToString()));
        }

        private static bool IsLeaf(Type type) =>
            type.IsPrimitive || type == typeof(string) || type == typeof(decimal) ||
            type == typeof(DateTimeOffset) || type == typeof(DateTime) || type == typeof(TimeSpan) ||
            type == typeof(DateOnly) || type == typeof(Guid) || type == typeof(object) ||
            type.Namespace?.StartsWith("System.Text.Json", StringComparison.Ordinal) == true;

        private static bool IsCollection(Type type) =>
            type.IsArray || (type.IsGenericType && type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true);

        private static string TypeName(Type type) => type.IsGenericType
            ? type.GetGenericTypeDefinition().FullName + "[" + string.Join(',', type.GetGenericArguments().Select(TypeName)) + "]"
            : type.FullName ?? type.Name;

        private static void AppendAttributes(StringBuilder text, IEnumerable<CustomAttributeData> attributes)
        {
            foreach (string attribute in attributes
                .Where(attribute => attribute.AttributeType.Namespace?.StartsWith("System.Runtime.CompilerServices", StringComparison.Ordinal) != true)
                .Select(attribute => attribute.AttributeType.FullName + "(" +
                    string.Join(',', attribute.ConstructorArguments.Select(argument => argument.ToString())) + ";" +
                    string.Join(',', attribute.NamedArguments.Select(argument => argument.ToString())) + ")")
                .Order(StringComparer.Ordinal))
            {
                text.Append("    @").Append(attribute).Append('\n');
            }
        }
    }
}

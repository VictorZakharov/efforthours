using EffortHours.Change;
using EffortHours.Contracts.V1;

namespace EffortHours.Tests;

/// <summary>
/// A whole-project rename (folder, project file, type-named files, and namespaces renamed together) costs the
/// rename, not the codebase again.
/// </summary>
public sealed class DotNetProjectRenameChangeTests
{
    private static readonly string[] Types = ["Ledger", "Invoice", "Customer", "Payment", "Report"];

    [Fact]
    public async Task RenamedProjectIsPairedAndNotRechargedAsNewCode()
    {
        ChangeEstimateReport renamed = await EstimateAsync(Project("Acme"), Project("Contoso"));
        ChangeEstimateReport written = await EstimateAsync(State(), Project("Contoso"));

        decimal renamedCapabilities = CapabilityHours(renamed);
        Assert.True(renamedCapabilities < 0.5m && renamedCapabilities < CapabilityHours(written) * 0.05m,
            $"Renamed capabilities {renamedCapabilities} h should be near zero; writing them is " +
            $"{CapabilityHours(written)} h.");
        Assert.True(renamed.TotalEffort.Expected < written.TotalEffort.Expected * 0.5m);
        string[] paired = [.. renamed.Evidence.Paths
            .Where(path => path.Tags.Any(tag => tag.StartsWith("move-lineage:from:", StringComparison.Ordinal)))
            .Select(path => path.Path)];
        Assert.Contains("src/Contoso.Billing/Contoso.Billing.csproj", paired);
        Assert.Contains("src/Contoso.Billing/ContosoBillingService.cs", paired);
        Assert.Contains(renamed.WorkItems, item => item.Reason.Contains("Moved files transferred",
            StringComparison.Ordinal));
        Assert.DoesNotContain(renamed.WorkItems, item =>
            item.Id.StartsWith("change-item:capability-removal:", StringComparison.Ordinal) &&
            item.Hours.Expected >= 0.5m);
        Assert.Empty(EffortHours.Contracts.ContractValidation.Validate(renamed));
    }

    [Fact]
    public async Task RenameWithRealNewLogicKeepsTheNewLogic()
    {
        ChangeEstimateReport renamed = await EstimateAsync(Project("Acme"), Project("Contoso"));
        ChangeEstimateReport grown = await EstimateAsync(Project("Acme"), Project("Contoso", extra: true));

        Assert.True(grown.TotalEffort.Expected > renamed.TotalEffort.Expected + 1m,
            "Genuinely new logic in the renamed project must stay represented.");
    }

    private static decimal CapabilityHours(ChangeEstimateReport report) => report.WorkItems
        .Where(item => item.Id.StartsWith("change-item:capability-", StringComparison.Ordinal))
        .Sum(item => item.Hours.Expected);

    private static ChangeState Project(string brand, bool extra = false)
    {
        string root = $"src/{brand}.Billing";
        List<(string, string)> files =
        [
            ($"{root}/{brand}.Billing.csproj",
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n" +
                $"    <RootNamespace>{brand}.Billing</RootNamespace>\n    <Nullable>enable</Nullable>\n" +
                "  </PropertyGroup>\n  <ItemGroup>\n    <PackageReference Include=\"Serilog\" Version=\"4.0.0\" />\n" +
                "  </ItemGroup>\n</Project>\n"),
            ($"{root}/{brand}BillingService.cs",
                $"namespace {brand}.Billing;\n\n/// <summary>Coordinates {brand} billing.</summary>\n" +
                $"public sealed class {brand}BillingService\n{{\n" +
                "    private readonly List<InvoiceStore> _stores = [];\n\n" +
                "    public void Register(InvoiceStore store) => _stores.Add(store);\n\n" +
                "    public decimal Outstanding() => _stores.Sum(store => store.Total());\n}\n"),
        ];
        files.AddRange(Types.Select(type => ($"{root}/{type}Store.cs", Store(brand, type))));
        if (extra)
        {
            files.Add(($"{root}/Reconciler.cs",
                $"namespace {brand}.Billing;\n\npublic static class Reconciler\n{{\n" +
                "    public static IReadOnlyList<string> Mismatches(IReadOnlyDictionary<string, decimal> ledger,\n" +
                "        IReadOnlyDictionary<string, decimal> bank)\n    {\n        List<string> result = [];\n" +
                "        foreach ((string key, decimal amount) in ledger)\n        {\n" +
                "            if (!bank.TryGetValue(key, out decimal other) || other != amount)\n            {\n" +
                "                result.Add(key);\n            }\n        }\n\n" +
                "        result.AddRange(bank.Keys.Where(key => !ledger.ContainsKey(key)));\n" +
                "        return result;\n    }\n}\n"));
        }

        return State([.. files]);
    }

    private static string Store(string brand, string type) =>
        $"namespace {brand}.Billing;\n\n/// <summary>Keeps {type.ToLowerInvariant()} amounts.</summary>\n" +
        $"public sealed class {type}Store\n{{\n" +
        "    private readonly Dictionary<string, decimal> _amounts = new(StringComparer.Ordinal);\n\n" +
        "    public void Record(string key, decimal amount)\n    {\n" +
        "        ArgumentException.ThrowIfNullOrWhiteSpace(key);\n" +
        "        if (amount < 0m)\n        {\n            throw new ArgumentOutOfRangeException(nameof(amount));\n        }\n\n" +
        "        _amounts[key] = _amounts.GetValueOrDefault(key) + amount;\n    }\n\n" +
        "    public decimal Total() => _amounts.Values.Sum();\n\n" +
        "    public bool Contains(string key) => _amounts.ContainsKey(key);\n}\n";

    private static Task<ChangeEstimateReport> EstimateAsync(ChangeState before, ChangeState after) =>
        new ChangeEstimator().EstimateAsync(
            new ChangeEstimateInput
            {
                RepositoryName = "in-memory-dotnet-project-rename",
                Selection = new ChangeSelection
                {
                    Kind = ChangeSelectionKind.BaseHead,
                    Base = Reference("base", before.ObjectId),
                    Head = Reference("head", after.ObjectId),
                },
                OpenBaseAsync = before.OpenAsync,
                OpenHeadAsync = after.OpenAsync,
            },
            EstimationProfile.Implementation);

    private static ChangeSnapshotReference Reference(string selector, string objectId) => new()
    {
        Selector = selector,
        ObjectId = objectId,
        Kind = ChangeSnapshotKind.GitTree,
    };

    private static ChangeState State(params (string Path, string Content)[] files)
    {
        (string, string)[] all = [("README.md", "# Billing\n"), .. files];
        InMemoryChangeSnapshot snapshot = new(all);
        return new ChangeState(snapshot.ObjectId, InMemoryChangeSnapshot.Factory(all));
    }

    private sealed record ChangeState(string ObjectId, Func<CancellationToken, Task<IChangeSnapshot>> OpenAsync);
}

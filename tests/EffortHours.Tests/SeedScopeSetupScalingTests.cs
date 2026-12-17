using EffortHours.Contracts;
using EffortHours.Contracts.V1;
using EffortHours.Core;
using EffortHours.Estimation;

namespace EffortHours.Tests;

/// <summary>seed-rules/0.5.0: per-scope setup and design follow the setup a scope adds, not a flat amount per scope.</summary>
public sealed class SeedScopeSetupScalingTests
{
    private static readonly string[] Names = ["terrain", "units", "combat", "economy"];

    [Fact]
    public async Task MinimalWorkspaceCratesAroundExistingCodeAddNoSetupOrDesignItems()
    {
        EstimateReport one = await EstimateAsync(OneCrate());
        EstimateReport split = await EstimateAsync(Workspace(realSetup: false));

        foreach (string name in Names)
        {
            Assert.DoesNotContain(split.WorkItems, item => item.Scope == $"crates/{name}" &&
                item.Category is EffortCategory.RepositoryAndSolutionSetup or EffortCategory.ArchitectureAndTechnicalDesign);
        }

        Assert.Contains(split.WorkItems, item => item.Title.StartsWith("Set up '.'", StringComparison.Ordinal));
        Assert.Contains(split.WorkItems, item => item.Title.StartsWith("Design the technical structure of '.'",
            StringComparison.Ordinal));
        Assert.True(Hours(split, EffortCategory.RepositoryAndSolutionSetup) <=
            Hours(one, EffortCategory.RepositoryAndSolutionSetup) + 2m,
            "Thin crates add only workspace coordination, not a project setup each.");
        Assert.True(Hours(split, EffortCategory.ArchitectureAndTechnicalDesign) <=
            Hours(one, EffortCategory.ArchitectureAndTechnicalDesign) + 1m,
            "Only the root's new reference edges add design; thin crates add no design base.");
        Assert.Empty(ContractValidation.Validate(split));
    }

    [Fact]
    public async Task WorkspaceCratesWithRealSetupKeepTheirFullSetupBase()
    {
        EstimateReport thin = await EstimateAsync(Workspace(realSetup: false));
        EstimateReport real = await EstimateAsync(Workspace(realSetup: true));

        foreach (string name in Names)
        {
            WorkItem setup = Assert.Single(real.WorkItems, item => item.Scope == $"crates/{name}" &&
                item.Category == EffortCategory.RepositoryAndSolutionSetup);
            Assert.True(setup.Hours.Expected >= 1m, $"Crate '{name}' declares real setup and must carry the full base.");
        }

        Assert.True(Hours(real, EffortCategory.RepositoryAndSolutionSetup) >=
            Hours(thin, EffortCategory.RepositoryAndSolutionSetup) + 4m);
    }

    [Fact]
    public async Task SingleScopeRepositoryKeepsTheFullFixedBase()
    {
        EstimateReport one = await EstimateAsync(OneCrate());

        WorkItem setup = Assert.Single(one.WorkItems, item => item.Category == EffortCategory.RepositoryAndSolutionSetup);
        WorkItem design = Assert.Single(one.WorkItems, item => item.Category == EffortCategory.ArchitectureAndTechnicalDesign);
        Assert.Equal(1.00m, setup.Hours.Expected);
        Assert.Equal(1.50m, design.Hours.Expected);
    }

    [Fact]
    public async Task DotNetProjectsScaleByPackagesAndReferencesAcrossEcosystems()
    {
        const string sdk = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework>" +
            "</PropertyGroup>";
        EstimateReport report = await EstimateAsync(
            ("App/App.csproj", sdk + "<ItemGroup><ProjectReference Include=\"../Core/Core.csproj\" />" +
                "<PackageReference Include=\"Serilog\" Version=\"4.0.0\" /></ItemGroup></Project>\n"),
            ("App/Program.cs", "public static class Program { public static int Main() => Core.Value.Get(); }\n"),
            ("Core/Core.csproj", sdk + "</Project>\n"),
            ("Core/Value.cs", "namespace Core; public static class Value { public static int Get() => 1; }\n"),
            ("Data/Data.csproj", sdk + "<ItemGroup><PackageReference Include=\"Dapper\" Version=\"2.1.0\" />" +
                "<PackageReference Include=\"Npgsql\" Version=\"9.0.0\" /><PackageReference Include=\"Polly\" " +
                "Version=\"8.0.0\" /><PackageReference Include=\"Serilog\" Version=\"4.0.0\" /></ItemGroup></Project>\n"),
            ("Data/Store.cs", "namespace Data; public sealed class Store { public int Count { get; set; } }\n"));

        Assert.DoesNotContain(report.WorkItems, item => item.Scope == "Core/Core.csproj" &&
            item.Category == EffortCategory.RepositoryAndSolutionSetup);
        Assert.Contains(report.WorkItems, item => item.Scope == "Data/Data.csproj" &&
            item.Category == EffortCategory.RepositoryAndSolutionSetup && item.Hours.Expected >= 1m);
        Assert.Contains(report.WorkItems, item => item.Scope == "App/App.csproj" &&
            item.Category == EffortCategory.RepositoryAndSolutionSetup);
    }

    private static decimal Hours(EstimateReport report, EffortCategory category) =>
        report.Categories.Where(item => item.Category == category).Sum(item => item.Hours.Expected);

    private static string Module(string name)
    {
        string type = char.ToUpperInvariant(name[0]) + name[1..];
        return $"/// A {name} store.\npub struct {type}Store {{ items: Vec<u64>, limit: u64 }}\n\n" +
            $"impl {type}Store {{\n    pub fn new(limit: u64) -> Self {{ Self {{ items: Vec::new(), limit }} }}\n" +
            "    pub fn insert(&mut self, value: u64) -> Result<(), String> {\n" +
            "        if value > self.limit { return Err(String::from(\"over\")); }\n        self.items.push(value);\n" +
            "        Ok(())\n    }\n    pub fn total(&self) -> u64 { self.items.iter().sum() }\n}\n";
    }

    private static (string, string)[] OneCrate() =>
    [
        ("Cargo.toml", "[package]\nname = \"game\"\nversion = \"0.1.0\"\nedition = \"2021\"\n"),
        ("src/main.rs", "fn main() {\n    println!(\"game\");\n}\n"),
        ("src/lib.rs", string.Concat(Names.Select(name => $"pub mod {name};\n"))),
        .. Names.Select(name => ($"src/{name}.rs", Module(name))),
    ];

    private static (string, string)[] Workspace(bool realSetup)
    {
        List<(string, string)> files =
        [
            ("Cargo.toml", "[workspace]\nmembers = [\"crates/*\"]\nresolver = \"2\"\n\n[package]\nname = \"game\"\n" +
                "version = \"0.1.0\"\nedition = \"2021\"\n\n[dependencies]\n" +
                string.Concat(Names.Select(name => $"{name} = {{ path = \"crates/{name}\" }}\n"))),
            ("src/main.rs", "fn main() {\n    println!(\"game\");\n}\n"),
            ("src/lib.rs", string.Concat(Names.Select(name => $"pub use {name} as {name};\n"))),
        ];
        foreach (string name in Names)
        {
            string manifest = $"[package]\nname = \"{name}\"\nversion = \"0.1.0\"\nedition = \"2021\"\n";
            if (realSetup)
            {
                manifest += "build = \"build.rs\"\n\n[features]\ndefault = [\"fast\"]\nfast = []\nserde = [\"dep:serde\"]\n\n" +
                    "[dependencies]\nserde = { version = \"1\", optional = true }\nrand = \"0.8\"\n";
                files.Add(($"crates/{name}/build.rs", "fn main() {\n    println!(\"cargo:rerun-if-changed=build.rs\");\n}\n"));
            }

            files.Add(($"crates/{name}/Cargo.toml", manifest));
            files.Add(($"crates/{name}/src/lib.rs", $"mod {name};\npub use {name}::*;\n"));
            files.Add(($"crates/{name}/src/{name}.rs", Module(name)));
        }

        return [.. files];
    }

    [Fact]
    public async Task FrozenReproductionKeepsTheFlatPerScopeBaseOfSeedRules040()
    {
        RepositoryEvidence evidence = await ScanAsync(Workspace(realSetup: false));
        EstimateReport frozen = SeedEstimator.CreateFrozenReproduction()
            .Estimate(evidence, EstimationProfile.Implementation);
        EstimateReport current = new SeedEstimator().Estimate(evidence, EstimationProfile.Implementation);

        Assert.Equal(SeedEstimator.FrozenReproductionVersion, frozen.EstimatorVersion);
        Assert.Equal(SeedEstimator.Version, current.EstimatorVersion);
        foreach (string name in Names)
        {
            Assert.Contains(frozen.WorkItems, item => item.Scope == $"crates/{name}" &&
                item.Category == EffortCategory.RepositoryAndSolutionSetup);
        }

        Assert.True(frozen.TotalEffort.Expected > current.TotalEffort.Expected);
        Assert.Empty(ContractValidation.Validate(frozen));
    }

    private static async Task<RepositoryEvidence> ScanAsync(params (string Path, string Content)[] files)
    {
        InMemoryRepository repository = new();
        foreach ((string path, string content) in files) repository.WriteText(path, content);
        return await new RepositoryAnalysisPipeline(repository).ScanAsync(repository.RootPath);
    }

    private static async Task<EstimateReport> EstimateAsync(params (string Path, string Content)[] files) =>
        new SeedEstimator().Estimate(await ScanAsync(files), EstimationProfile.Implementation);
}

using System.Text;
using EffortHours.Change;
using EffortHours.Cli;
using EffortHours.Contracts;
using EffortHours.Contracts.V1;

namespace EffortHours.Tests;

public sealed partial class ChangePortfolioCommandTests
{
    private const string OwnBefore = "namespace Demo; public sealed class Own { public int A() => 1; }\n";
    private const string OwnAfter =
        "namespace Demo;\npublic sealed class Own\n{\n    public int A() => 1;\n    public int B(int x) => x > 0 ? x : -x;\n}\n";

    [Fact]
    public async Task ManifestExclusionPricesTheWholePullRequestWithoutExcludedFiles()
    {
        SnapshotState initial = State(("Demo.csproj", ProjectFile), ("Own.cs", OwnBefore));
        GitChangePlan withAssets = Plan(41, initial, State(
            ("Demo.csproj", ProjectFile),
            ("Own.cs", OwnAfter),
            ("Web/Pkg/game.js", GeneratedLookingScript(120)),
            ("Web/Pkg/game.d.ts", "export function start(): void;\n"),
            ("Audio/theme.ogg", "OggS music payload\n")));
        GitChangePlan ownOnly = Plan(42, initial, State(("Demo.csproj", ProjectFile), ("Own.cs", OwnAfter)));

        ChangePortfolioReport plain = await RunManifestAsync(withAssets, exclude: null);
        ChangePortfolioReport excluded = await RunManifestAsync(withAssets, ["Web/Pkg/**", "Audio/**"]);
        ChangePortfolioReport reordered = await RunManifestAsync(withAssets, ["Audio/**", "Web/Pkg/**"]);
        ChangePortfolioReport own = await RunManifestAsync(ownOnly, exclude: null);

        Assert.True(plain.TotalEffort.Expected > excluded.TotalEffort.Expected);
        Assert.Equal(own.TotalEffort, excluded.TotalEffort);
        Assert.Equal(ContractJson.Serialize(own.Categories), ContractJson.Serialize(excluded.Categories));
        ChangePortfolioItemEstimate item = Assert.Single(excluded.Items);
        Assert.Null(Assert.Single(plain.Items).PathExclusion);
        Assert.Equal(RepositoryPathExclusion.Policy, item.PathExclusion!.Policy);
        Assert.Equal(RepositoryPathExclusion.Create(["Web/Pkg/**", "Audio/**"])!.Digest, item.PathExclusion.Digest);
        Assert.Equal(3, item.PathExclusion.ExcludedHeadFileCount);
        Assert.Equal(ContractJson.Serialize(excluded), ContractJson.Serialize(reordered));
        Assert.NotEqual(Assert.Single(plain.Items).EvidenceDigest, item.EvidenceDigest);
        Assert.NotEqual(Assert.Single(own.Items).EvidenceDigest, item.EvidenceDigest);
        string json = ContractJson.Serialize(excluded);
        Assert.DoesNotContain("Web/Pkg", json, StringComparison.Ordinal);
        Assert.Empty(ContractValidation.Validate(excluded));
        SchemaValidationResult schema = ContractSchemaValidator.Validate(SchemaNames.ChangePortfolioReport, json);
        Assert.True(schema.IsValid, string.Join(Environment.NewLine, schema.Errors));
    }

    [Fact]
    public async Task ManifestExclusionThatAdmitsNothingFailsInsteadOfEstimatingZero()
    {
        SnapshotState initial = State(("Demo.csproj", ProjectFile), ("Own.cs", OwnBefore));
        GitChangePlan plan = Plan(43, initial, State(("Demo.csproj", ProjectFile), ("Own.cs", OwnAfter)));
        StringWriter stderr = new();

        int exitCode = await ManifestCommand(plan, ["Demo.csproj", "*.cs"])
            .ExecuteAsync(["--manifest", "portfolio.json", "--no-rate"], new StringWriter(), stderr, CancellationToken.None);

        Assert.Equal(CliExitCodes.InvalidInput, exitCode);
        Assert.Contains("admits no file", stderr.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ManifestExclusionUsesTheReviewedGlobValidation()
    {
        ChangePortfolioManifest manifest = new()
        {
            Items =
            [
                new ChangePortfolioManifestItem
                {
                    Id = "row",
                    RepositoryId = "game",
                    GitHubRepository = "example/game",
                    PullRequest = "7",
                    Exclude = ["Web/Pkg/**", "../outside/**", "**"],
                },
            ],
        };

        IReadOnlyList<string> errors = ContractValidation.Validate(manifest);

        Assert.Contains(errors, error => error.StartsWith("Manifest item 'row' exclude:", StringComparison.Ordinal) &&
            error.Contains("safe repository-relative", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("every repository path", StringComparison.Ordinal));
        ChangePortfolioManifest valid = manifest with
        {
            Items = [manifest.Items[0] with { Exclude = ["Web/Pkg/**", "Audio/*.ogg"] }],
        };
        Assert.Empty(ContractValidation.Validate(valid));
        Assert.True(ContractSchemaValidator.Validate(SchemaNames.ChangePortfolioManifest, ContractJson.Serialize(valid)).IsValid);
        Assert.False(ContractSchemaValidator.Validate(SchemaNames.ChangePortfolioManifest,
            ContractJson.Serialize(manifest with { Items = [manifest.Items[0] with { Exclude = [] }] })).IsValid);
    }

    private static async Task<ChangePortfolioReport> RunManifestAsync(GitChangePlan plan, IReadOnlyList<string>? exclude)
    {
        StringWriter stdout = new();
        StringWriter stderr = new();
        int exitCode = await ManifestCommand(plan, exclude)
            .ExecuteAsync(["--manifest", "portfolio.json", "--no-rate"], stdout, stderr, CancellationToken.None);
        Assert.True(exitCode == 0, stderr.ToString());
        return ContractJson.Deserialize<ChangePortfolioReport>(stdout.ToString());
    }

    private static ChangePortfolioCommand ManifestCommand(GitChangePlan plan, IReadOnlyList<string>? exclude)
    {
        ResolvedChangePortfolioManifestItem[] manifest =
        [
            new(new ChangePortfolioManifestItem
            {
                Id = "whole-pr",
                RepositoryId = "game",
                RepositoryPath = "virtual-repository",
                PullRequest = plan.Selection.PullRequest!.Input,
                GitHubRepository = "example/game",
                Exclude = exclude,
            }, "virtual-repository"),
        ];
        return new ChangePortfolioCommand(
            new ChangeEstimator(),
            (_, _, _, _) => Task.FromResult(plan),
            (_, _, _) => throw new InvalidOperationException("Author planner was not expected."),
            (_, _) => Task.FromResult<IReadOnlyList<ResolvedChangePortfolioManifestItem>>(manifest));
    }

    private static string GeneratedLookingScript(int functions)
    {
        StringBuilder script = new();
        for (int index = 0; index < functions; index++)
        {
            script.Append("export function f").Append(index).Append("(value) {\n  if (value > ").Append(index)
                .Append(") { return value * ").Append(index + 1).Append("; }\n  return value;\n}\n");
        }

        return script.ToString();
    }
}

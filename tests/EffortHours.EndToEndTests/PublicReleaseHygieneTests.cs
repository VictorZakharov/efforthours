using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace EffortHours.EndToEndTests;

public sealed partial class PublicReleaseHygieneTests
{
    [Fact]
    public void PackageMetadataIdentifiesAnExperimentalPublicPreview()
    {
        string root = FindRepositoryRoot();
        XDocument shared = XDocument.Load(Path.Combine(root, "Directory.Build.props"));
        XDocument cli = XDocument.Load(
            Path.Combine(root, "src", "EffortHours.Cli", "EffortHours.Cli.csproj"));

        Assert.Equal("MIT", Property(shared, "PackageLicenseExpression"));
        Assert.Equal(
            "https://github.com/VictorZakharov/efforthours",
            Property(shared, "PackageProjectUrl"));
        Assert.Equal(
            "https://github.com/VictorZakharov/efforthours.git",
            Property(shared, "RepositoryUrl"));
        Assert.Equal("git", Property(shared, "RepositoryType"));
        Assert.Equal("EffortHours.Tool", Property(cli, "PackageId"));
        Assert.Equal("eh", Property(cli, "ToolCommandName"));
        Assert.Equal("PACKAGE_README.md", Property(cli, "PackageReadmeFile"));
        string version = Property(cli, "Version");
        string releaseNotes = Property(cli, "PackageReleaseNotes");
        Assert.Contains('-', version);
        Assert.StartsWith($"{version}: ", releaseNotes, StringComparison.Ordinal);
        Assert.Contains(
            "uncalibrated",
            releaseNotes,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            $"https://github.com/VictorZakharov/efforthours/blob/v{version}/CHANGELOG.md",
            releaseNotes,
            StringComparison.Ordinal);

        string readme = File.ReadAllText(Path.Combine(root, "README.md"));
        Assert.Contains(
            $"EffortHours.Tool --version {version}",
            readme,
            StringComparison.Ordinal);
        string packageReadme = File.ReadAllText(Path.Combine(root, "PACKAGE_README.md"));
        Assert.Contains(
            $"EffortHours.Tool --version {version}",
            packageReadme,
            StringComparison.Ordinal);
        string changelog = File.ReadAllText(Path.Combine(root, "CHANGELOG.md"));
        Assert.Contains($"## {version} - ", changelog, StringComparison.Ordinal);
    }

    [Fact]
    public void PackageReadmePresentsEveryAnalyzerFamilyAsAScannableMatrix()
    {
        string root = FindRepositoryRoot();
        string readme = File.ReadAllText(Path.Combine(root, "PACKAGE_README.md"));
        Assert.Contains("eh docs show getting-started", readme, StringComparison.Ordinal);
        Assert.Contains("eh docs show benchmarks", readme, StringComparison.Ordinal);
        Assert.DoesNotContain("#one-million-line-performance-checkpoints", readme, StringComparison.Ordinal);
        Assert.Contains("change-seed/0.23.0", readme, StringComparison.Ordinal);

        Assert.Contains("## Supported analyzers", readme, StringComparison.Ordinal);
        Assert.Contains("### Shared static-analysis boundary", readme, StringComparison.Ordinal);
        Assert.Contains("### Ecosystem-specific boundaries", readme, StringComparison.Ordinal);

        string[] familyRows = [.. readme.Split('\n').Where(line => line.StartsWith("| **", StringComparison.Ordinal))];
        Assert.Equal(15, familyRows.Length);

        foreach (string family in new[]
                 {
                     ".NET",
                     "JavaScript/TypeScript + frontend",
                     "SQL",
                     "Python + Jupyter",
                     "GDScript/Godot",
                     "Go",
                     "Java",
                     "Kotlin/JVM",
                     "Shell + PowerShell",
                     "Terraform/HCL",
                     "PHP/Composer",
                     "Rust/Cargo",
                     "Docker/Compose",
                     "C/C++",
                     "Unreal Engine",
                 })
        {
            Assert.Contains($"| **{family}** |", readme, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void RepositoryReadmeStaysScannableAndLinksDetailedReferences()
    {
        string root = FindRepositoryRoot();
        string readme = File.ReadAllText(Path.Combine(root, "README.md"));

        Assert.Contains("## Quick start", readme, StringComparison.Ordinal);
        Assert.Contains("## Recent highlights", readme, StringComparison.Ordinal);
        Assert.Contains("## Main workflows", readme, StringComparison.Ordinal);
        Assert.Contains("### Use EffortHours from Codex", readme, StringComparison.Ordinal);
        Assert.Contains("## What the model counts", readme, StringComparison.Ordinal);
        Assert.Contains("## Supported analyzers", readme, StringComparison.Ordinal);
        Assert.Contains("### Performance and scale", readme, StringComparison.Ordinal);
        Assert.Contains("## How Change EHE works", readme, StringComparison.Ordinal);
        Assert.Contains("## Maturity and important limits", readme, StringComparison.Ordinal);
        Assert.Contains("docs/BENCHMARKS.md", readme, StringComparison.Ordinal);
        Assert.Contains("docs/CODEX_INTEGRATION.md", readme, StringComparison.Ordinal);
        Assert.Contains("eh change today", readme, StringComparison.Ordinal);
        Assert.Contains("eh agent codex [--install|--check]", readme, StringComparison.Ordinal);
        Assert.Contains("in under 15 seconds", readme, StringComparison.Ordinal);
        Assert.DoesNotContain("| .NET / C# | 1,000,001 |", readme, StringComparison.Ordinal);
        Assert.Contains("<details>", readme, StringComparison.Ordinal);
        Assert.DoesNotContain("The current static analyzers support:", readme, StringComparison.Ordinal);
        Assert.DoesNotContain("For `.sql`, formatting comparison", readme, StringComparison.Ordinal);
        Assert.True(
            readme.Split('\n').Length < 400,
            "The customer-facing README should stay scannable; move deep reference material into docs/.");
    }

    [Fact]
    public void WorkflowsPinActionsAndKeepNuGetPublishingManual()
    {
        string root = FindRepositoryRoot();
        string workflowDirectory = Path.Combine(root, ".github", "workflows");
        string notices = File.ReadAllText(Path.Combine(root, "THIRD-PARTY-NOTICES.md"));
        string[] workflows = Directory.GetFiles(workflowDirectory, "*.yml");
        Assert.NotEmpty(workflows);

        int actionCount = 0;
        foreach (string workflowPath in workflows)
        {
            string workflow = File.ReadAllText(workflowPath);
            foreach (Match match in ActionReference().Matches(workflow))
            {
                actionCount++;
                string action = match.Groups["action"].Value;
                string reference = match.Groups["reference"].Value;
                Assert.Matches("^[0-9a-f]{40}$", reference);
                Assert.Contains(action, notices, StringComparison.OrdinalIgnoreCase);
            }
        }

        Assert.True(actionCount >= 5, "Expected pinned actions in public workflows.");

        string ci = File.ReadAllText(Path.Combine(workflowDirectory, "ci.yml"));
        Assert.Contains("ubuntu-latest", ci, StringComparison.Ordinal);
        Assert.Contains("windows-latest", ci, StringComparison.Ordinal);
        Assert.Contains("macos-latest", ci, StringComparison.Ordinal);

        string preview = File.ReadAllText(
            Path.Combine(workflowDirectory, "nuget-preview.yml"));
        Assert.Contains("workflow_dispatch:", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("\n  push:\n", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("inputs.publish", preview, StringComparison.Ordinal);
        Assert.Contains("environment: nuget.org", preview, StringComparison.Ordinal);
        Assert.Contains("checks: read", preview, StringComparison.Ordinal);
        Assert.Contains("pull-requests: read", preview, StringComparison.Ordinal);
        Assert.Contains("id-token: write", preview, StringComparison.Ordinal);
        Assert.Contains("refs/tags/v", preview, StringComparison.Ordinal);
        Assert.Contains("NuGet/login@", preview, StringComparison.Ordinal);
        Assert.Contains("eng/verify-tested-merge.ps1", preview, StringComparison.Ordinal);
        Assert.Contains("$provenance.Count -ne $requiredKeys.Count", preview, StringComparison.Ordinal);
        Assert.Contains("Provenance output is missing required key", preview, StringComparison.Ordinal);
        Assert.Contains("Verify merged pull request", preview, StringComparison.Ordinal);
        Assert.Contains("Verify aggregate validation gate", preview, StringComparison.Ordinal);
        Assert.Contains("Verify approved package digest", preview, StringComparison.Ordinal);
        Assert.Contains("fetch-depth: 0", preview, StringComparison.Ordinal);
        Assert.Contains("Pack preview artifact", preview, StringComparison.Ordinal);
        Assert.Contains("--locked-mode", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("dotnet format", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("dotnet test", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("dotnet build", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("--force-evaluate", preview, StringComparison.Ordinal);
        string[] packedModels = PackedSeedModels(root);
        Assert.NotEmpty(packedModels);
        string[] requiredModels = [.. RequiredSeedModel().Matches(preview).Select(match => match.Value)];
        Assert.Equal(packedModels, requiredModels);
        Assert.Contains("Package is missing required entry", preview, StringComparison.Ordinal);
        Assert.Contains("efforthours.deps.json", preview, StringComparison.Ordinal);
        Assert.Contains("efforthours.runtimeconfig.json", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("secrets.", preview, StringComparison.Ordinal);
        Assert.DoesNotContain("--skip-duplicate", preview, StringComparison.Ordinal);
    }

    [Fact]
    public void CiReusesValidatedTreesForMarkdownOnlyPullRequestsAndCleanMerges()
    {
        string root = FindRepositoryRoot();
        string ci = File.ReadAllText(Path.Combine(root, ".github", "workflows", "ci.yml"));
        const string fullCiCondition =
            "if: needs.pull-request-history.outputs.full_ci == 'true'";

        Assert.Contains("pull-requests: read", ci, StringComparison.Ordinal);
        Assert.Contains(
            "git diff --quiet --no-renames \"$BASE_SHA...$HEAD_SHA\"",
            ci,
            StringComparison.Ordinal);
        Assert.Contains(":(exclude,icase,glob)**/*.md", ci, StringComparison.Ordinal);
        Assert.DoesNotContain("paths-ignore:", ci, StringComparison.Ordinal);
        Assert.Equal(18, ci.Split(fullCiCondition, StringSplitOptions.None).Length - 1);
        Assert.Equal(
            2,
            ci.Split(
                "if: needs.pull-request-history.outputs.full_ci != 'true'",
                StringSplitOptions.None).Length - 1);
        Assert.Contains("name: Pack preview artifact", ci, StringComparison.Ordinal);
        Assert.Contains("eng/run-e2e-shard.ps1", ci, StringComparison.Ordinal);
        Assert.Contains("eng/select-ci-sdk.ps1", ci, StringComparison.Ordinal);
        Assert.Contains("steps.sdk.outputs.available != 'true'", ci, StringComparison.Ordinal);
        XElement runner = Assert.IsType<XElement>(XDocument.Load(Path.Combine(root, "eng", "e2e-shard.runsettings")).Root?.Element("xUnit"));
        Assert.Equal("6", runner.Element("MaxParallelThreads")?.Value);
        Assert.Equal("conservative", runner.Element("ParallelAlgorithm")?.Value);
        Assert.Contains("-p:RunAnalyzers=false", ci, StringComparison.Ordinal);
        Assert.DoesNotContain("RunAnalyzers=false", ci.Split("  end-to-end:", StringSplitOptions.None)[0], StringComparison.Ordinal);
        Assert.Contains("eng/wait-e2e-shards.ps1", ci, StringComparison.Ordinal);
        Assert.Contains("      - end-to-end", ci, StringComparison.Ordinal);
        Assert.Contains("${{ github.run_attempt }}", ci, StringComparison.Ordinal);
        Assert.Contains("eng/verify-tested-merge.ps1", ci, StringComparison.Ordinal);
        Assert.Contains("provenance_status", ci, StringComparison.Ordinal);
        Assert.Contains(
            "cancel-in-progress: ${{ github.event_name == 'pull_request' }}",
            ci,
            StringComparison.Ordinal);
        Assert.Contains(
            "Merged tree is identical to its GitHub-verified required-check PR head",
            ci,
            StringComparison.Ordinal);
        Assert.Contains(
            "GitHub did not identify exactly one matching merged main PR",
            ci,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RuntimeDependencyNoticesMatchAuditedLicensePins()
    {
        string root = FindRepositoryRoot();
        XDocument packages = XDocument.Load(Path.Combine(root, "Directory.Packages.props"));
        string notices = File.ReadAllText(Path.Combine(root, "THIRD-PARTY-NOTICES.md"));

        Assert.Equal("8.0.5", PackageVersion(packages, "JsonSchema.Net"));
        Assert.Contains("| JsonSchema.Net | 8.0.5 | MIT |", notices, StringComparison.Ordinal);
        Assert.Equal("1.9.4", PackageVersion(packages, "Acornima"));
        Assert.Contains("| Acornima | 1.9.4 | BSD-3-Clause |", notices, StringComparison.Ordinal);
        Assert.Equal("1.9.4", PackageVersion(packages, "Acornima.Extras"));
        Assert.Contains("| Acornima.Extras | 1.9.4 | BSD-3-Clause |", notices, StringComparison.Ordinal);
    }

    [Fact]
    public void PublicProjectDocumentsAndPrivateDataIgnoresArePresent()
    {
        string root = FindRepositoryRoot();
        foreach (string name in new[]
                 {
                     "LICENSE",
                     "PACKAGE_README.md",
                     "CODE_OF_CONDUCT.md",
                     "CONTRIBUTING.md",
                     "GOVERNANCE.md",
                     "SECURITY.md",
                     "THIRD-PARTY-NOTICES.md",
                     "CHANGELOG.md",
                 })
        {
            Assert.True(File.Exists(Path.Combine(root, name)), $"Missing public document '{name}'.");
        }

        Assert.True(File.Exists(Path.Combine(root, "docs", "README.md")));
        Assert.True(File.Exists(Path.Combine(root, "docs", "RELEASING.md")));

        string ignore = File.ReadAllText(Path.Combine(root, ".gitignore"));
        Assert.Contains("artifacts/", ignore, StringComparison.Ordinal);
        Assert.Contains(".efforthours-private/", ignore, StringComparison.Ordinal);
        Assert.Contains("calibration/private/", ignore, StringComparison.Ordinal);

        string releasing = File.ReadAllText(Path.Combine(root, "docs", "RELEASING.md"));
        Assert.Contains("explicit", releasing, StringComparison.Ordinal);
        Assert.Contains("maintainer decision", releasing, StringComparison.Ordinal);
        Assert.Contains("Trusted Publishing", releasing, StringComparison.Ordinal);
        Assert.Contains("cannot be deleted", releasing, StringComparison.Ordinal);
    }

    [Fact]
    public void RelativeMarkdownLinksResolveWithinTheRepository()
    {
        string root = FindRepositoryRoot();
        string[] excludedPrefixes =
        [
            ".packages/",
            "artifacts/",
            "bin/",
            "obj/",
        ];

        foreach (string path in Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories))
        {
            string repositoryPath = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (excludedPrefixes.Any(prefix =>
                repositoryPath.StartsWith(prefix, StringComparison.Ordinal) ||
                repositoryPath.Contains($"/{prefix}", StringComparison.Ordinal)))
            {
                continue;
            }

            string markdown = File.ReadAllText(path);
            foreach (Match match in MarkdownLink().Matches(markdown))
            {
                string target = match.Groups["target"].Value.Trim('<', '>');
                int fragment = target.IndexOf('#', StringComparison.Ordinal);
                if (fragment >= 0)
                {
                    target = target[..fragment];
                }

                if (string.IsNullOrWhiteSpace(target) ||
                    Uri.TryCreate(target, UriKind.Absolute, out _))
                {
                    continue;
                }

                string resolved = Path.GetFullPath(Path.Combine(
                    Path.GetDirectoryName(path)!,
                    Uri.UnescapeDataString(target).Replace('/', Path.DirectorySeparatorChar)));
                Assert.True(
                    File.Exists(resolved) || Directory.Exists(resolved),
                    $"Broken relative Markdown link '{target}' in '{repositoryPath}'.");
            }
        }
    }

    private static string[] PackedSeedModels(string root) =>
    [
        .. XDocument.Load(Path.Combine(root, "src", "EffortHours.Cli", "EffortHours.Cli.csproj"))
            .Descendants()
            .Where(element => element.Name.LocalName == "None" &&
                (string?)element.Attribute("Pack") == "true" &&
                (string?)element.Attribute("PackagePath") == "models/seed-rules/")
            .Select(element => "models/seed-rules/" +
                Path.GetFileName((string)element.Attribute("Include")!))
            .Order(StringComparer.Ordinal),
    ];

    private static string Property(XDocument document, string name) =>
        document.Descendants(name).Single().Value.Trim();

    private static string PackageVersion(XDocument document, string name) =>
        document.Descendants("PackageVersion")
            .Single(element => string.Equals(
                (string?)element.Attribute("Include"),
                name,
                StringComparison.Ordinal))
            .Attribute("Version")?.Value
        ?? throw new InvalidOperationException($"Package '{name}' has no central version.");

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EffortHours.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the EffortHours repository root.");
    }

    [GeneratedRegex(
        @"^\s*uses:\s*(?<action>[^@\s]+)@(?<reference>[^\s#]+)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex ActionReference();

    [GeneratedRegex(
        @"\[[^\]]+\]\((?<target>[^)]+)\)",
        RegexOptions.CultureInvariant)]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(
        @"models/seed-rules/[0-9.]+\.json",
        RegexOptions.CultureInvariant)]
    private static partial Regex RequiredSeedModel();
}

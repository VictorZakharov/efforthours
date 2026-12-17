using System.Text;
using EffortHours.Analysis;
using EffortHours.Change;
using EffortHours.Contracts;
using EffortHours.Contracts.V1;
using EffortHours.Core;

namespace EffortHours.EndToEndTests;

public sealed partial class SnapshotPortfolioCliTests
{
    private const long OneMiB = 1024 * 1024;

    [Fact]
    public async Task RevisionArchiveKeepsLinksAsUnfollowedEntriesAndSkipsSubmodules()
    {
        using GitFixture repository = await SnapshotFixtureAsync();
        string head = await repository.GitAsync("rev-parse", "HEAD");
        repository.WriteText("link-target.tmp", "../outside-secret");
        string link = await repository.GitAsync("hash-object", "-w", "link-target.tmp");
        File.Delete(Path.Combine(repository.RootPath, "link-target.tmp"));
        await repository.GitAsync("update-index", "--add", "--cacheinfo", "120000," + link + ",src/escape");
        await repository.GitAsync("update-index", "--add", "--cacheinfo", "160000," + head + ",vendor/component");
        await repository.GitAsync("-c", "core.hooksPath=", "commit", "--quiet", "-m", "synthetic link and gitlink");
        string revision = await repository.GitAsync("rev-parse", "HEAD");

        GitArchiveSnapshot archive = await new GitClient().OpenArchiveAsync(repository.RootPath, revision);
        Assert.Equal(1, archive.LinkCount);
        Assert.Equal(1, archive.SkippedSubmoduleCount);
        Assert.True(archive.Files["src/escape"].IsLink);
        Assert.DoesNotContain("vendor/component", archive.Files.Keys);
        Assert.True(archive.GetAttributes(Path.Combine(archive.RootPath, "src", "escape")).HasFlag(FileAttributes.ReparsePoint));
        Assert.Equal("../outside-secret", Encoding.UTF8.GetString(await archive.ReadFileAsync("src/escape")));
        RepositoryEvidence evidence = await new RepositoryAnalysisPipeline(archive).ScanAsync(archive.RootPath);
        string scanned = ContractJson.Serialize(evidence);
        Assert.Contains("filesystem-link", scanned, StringComparison.Ordinal);
        Assert.DoesNotContain("outside-secret", scanned, StringComparison.Ordinal);

        ProcessResult estimated = await RunCliAsync("estimate", repository.RootPath, "--revision", revision, "--no-rate");
        Assert.True(estimated.ExitCode == 0, estimated.StandardError);
        EstimateReport report = ContractJson.Deserialize<EstimateReport>(estimated.StandardOutput);
        Assert.Contains(report.Diagnostics, d => d.Code == ArchiveSourceEntries.DiagnosticCode);
        Assert.DoesNotContain("outside-secret", estimated.StandardOutput, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RevisionArchiveStreamsLargeBlobIdenticalEntriesBeyondTheRetainedBound()
    {
        using GitFixture repository = await SnapshotFixtureAsync();
        byte[] large = new byte[3 * OneMiB + 17];
        new Random(1793).NextBytes(large);
        string path = Path.Combine(repository.RootPath, "assets", "map.bin");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, large);
        string head = await SnapshotCommitAtAsync(repository, "large asset", "2026-02-15T12:00:00Z");

        GitArchiveSnapshot bounded = await new GitClient().OpenArchiveAsync(repository.RootPath, head, maximumBytes: OneMiB);
        Assert.Equal(1, bounded.DeferredFileCount);
        Assert.True(bounded.RetainedBytes < OneMiB);
        Assert.Equal(large.LongLength, bounded.Files["assets/map.bin"].Length);
        Assert.Equal(large, await bounded.ReadFileAsync("assets/map.bin"));
        GitArchiveSnapshot whole = await new GitClient().OpenArchiveAsync(repository.RootPath, head);
        Assert.Equal(whole.InputDigest, bounded.InputDigest);
        RepositoryEvidence streamed = await new RepositoryAnalysisPipeline(bounded).ScanAsync(bounded.RootPath);
        RepositoryEvidence retained = await new RepositoryAnalysisPipeline(whole).ScanAsync(whole.RootPath);
        Assert.Equal(ContractJson.Serialize(retained), ContractJson.Serialize(streamed));
    }

    [Fact]
    public async Task RevisionArchiveRetainsAttributeConvertedContentWithinTheBoundOnly()
    {
        using GitFixture repository = await SnapshotFixtureAsync();
        repository.WriteText(".gitattributes", "*.txt text eol=crlf\n");
        repository.WriteText("data/table.txt", string.Concat(Enumerable.Repeat("row of converted text\n", 120_000)));
        string head = await SnapshotCommitAtAsync(repository, "converted text", "2026-02-15T12:00:00Z");

        GitArchiveSnapshot archive = await new GitClient().OpenArchiveAsync(repository.RootPath, head);
        Assert.Equal(0, archive.DeferredFileCount);
        Assert.StartsWith("row of converted text\r\n", Encoding.UTF8.GetString(await archive.ReadFileAsync("data/table.txt")),
            StringComparison.Ordinal);
        InvalidDataException bounded = await Assert.ThrowsAsync<InvalidDataException>(() =>
            new GitClient().OpenArchiveAsync(repository.RootPath, head, maximumBytes: OneMiB));
        Assert.Contains("--archive-mib", bounded.Message, StringComparison.Ordinal);
    }
}

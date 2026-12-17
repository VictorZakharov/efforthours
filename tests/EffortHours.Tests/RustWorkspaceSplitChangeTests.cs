using EffortHours.Change;
using EffortHours.Contracts.V1;

namespace EffortHours.Tests;

/// <summary>Moving code into new workspace crates must not charge the moved code again as new and removed logic.</summary>
public sealed class RustWorkspaceSplitChangeTests
{
    private static readonly string[] Names = ["terrain", "units", "combat", "economy"];

    [Fact]
    public async Task ExactMovesIntoNewCratesDoNotRechargeMovedLogic()
    {
        ChangeEstimateReport split = await EstimateAsync(OneCrate(), Workspace(edit: false));
        ChangeEstimateReport added = await EstimateAsync(OneCrate(withModules: false), Workspace(edit: false));

        decimal moved = Production(split);
        Assert.True(moved < Production(added) * 0.25m,
            $"Moved production logic {moved} h should be far below newly written logic {Production(added)} h.");
        Assert.Contains(split.WorkItems, item => item.Reason.Contains("Moved files transferred",
            StringComparison.Ordinal));
        Assert.Empty(EffortHours.Contracts.ContractValidation.Validate(split));
    }

    [Fact]
    public async Task EditedMovesKeepOnlyTheirEditsAndLineage()
    {
        ChangeEstimateReport split = await EstimateAsync(OneCrate(), Workspace(edit: true));
        ChangeEstimateReport added = await EstimateAsync(OneCrate(withModules: false), Workspace(edit: true));

        Assert.True(Production(split) < Production(added) * 0.35m,
            $"Edited moves {Production(split)} h should be far below newly written logic {Production(added)} h.");
        Assert.Contains(split.Evidence.Paths, path => path.Tags.Any(tag =>
            tag.StartsWith("move-lineage:from:", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task RealDeletionAndRealNewLogicAreStillRepresented()
    {
        ChangeEstimateReport split = await EstimateAsync(OneCrate(), Workspace(edit: false));
        ChangeEstimateReport deleted = await EstimateAsync(OneCrate(), Workspace(edit: false, dropLast: true));
        ChangeEstimateReport grown = await EstimateAsync(OneCrate(), Workspace(edit: false, extra: true));

        Assert.DoesNotContain(split.WorkItems, item => item.Id.StartsWith("change-item:capability-removal:", StringComparison.Ordinal));
        Assert.Contains(deleted.WorkItems, item => item.Category == EffortCategory.ProductionImplementation &&
            item.Id.StartsWith("change-item:capability-removal:", StringComparison.Ordinal));
        Assert.True(Production(grown) > Production(split) + 0.5m,
            "Genuinely new logic added in a moved-to crate must stay represented.");
    }

    private static decimal Production(ChangeEstimateReport report) => report.Categories
        .Where(item => item.Category == EffortCategory.ProductionImplementation).Sum(item => item.Hours.Expected);

    private static string Module(string name, bool edit)
    {
        string type = char.ToUpperInvariant(name[0]) + name[1..];
        return $"//! The {name} module.\n" +
            (edit ? "use std::collections::BTreeMap as HashMap;\n" : "use std::collections::HashMap;\n") +
            $"\n/// A {name} store.\npub struct {type}Store {{ items: HashMap<String, u64>, limit: u64 }}\n\n" +
            $"impl {type}Store {{\n" +
            "    /// Creates a store.\n    pub fn new(limit: u64) -> Self { Self { items: HashMap::new(), limit } }\n" +
            "    /// Inserts a value, rejecting values over the limit.\n" +
            "    pub fn insert(&mut self, key: &str, value: u64) -> Result<(), String> {\n" +
            "        if value > self.limit { return Err(format!(\"{} over limit\", key)); }\n" +
            "        self.items.insert(key.to_string(), value);\n        Ok(())\n    }\n" +
            "    /// Sums all values.\n    pub fn total(&self) -> u64 { self.items.values().sum() }\n" +
            "    /// Finds the largest entry.\n" +
            "    pub fn largest(&self) -> Option<(&String, &u64)> { self.items.iter().max_by_key(|(_, v)| **v) }\n}\n\n" +
            "#[cfg(test)]\nmod tests {\n    use super::*;\n    #[test]\n" +
            $"    fn inserts_and_sums() {{ let mut s = {type}Store::new(10); s.insert(\"a\", 3).unwrap(); " +
            "s.insert(\"b\", 4).unwrap(); assert_eq!(s.total(), 7); }\n    #[test]\n" +
            $"    fn rejects_over_limit() {{ let mut s = {type}Store::new(1); assert!(s.insert(\"a\", 3).is_err()); }}\n}}\n";
    }

    private static ChangeState OneCrate(bool withModules = true)
    {
        List<(string, string)> files =
        [
            ("Cargo.toml", "[package]\nname = \"game\"\nversion = \"0.1.0\"\nedition = \"2021\"\n\n[dependencies]\n"),
            ("src/main.rs", "fn main() {\n    println!(\"game\");\n}\n"),
        ];
        if (withModules)
        {
            files.Add(("src/lib.rs", string.Concat(Names.Select(name => $"pub mod {name};\n"))));
            files.AddRange(Names.Select(name => ($"src/{name}.rs", Module(name, edit: false))));
        }

        return State([.. files]);
    }

    private static ChangeState Workspace(bool edit, bool dropLast = false, bool extra = false)
    {
        string[] kept = dropLast ? Names[..^1] : Names;
        List<(string, string)> files =
        [
            ("Cargo.toml", "[workspace]\nmembers = [\"crates/*\"]\nresolver = \"2\"\n\n[package]\nname = \"game\"\n" +
                "version = \"0.1.0\"\nedition = \"2021\"\n\n[dependencies]\n" +
                string.Concat(kept.Select(name => $"{name} = {{ path = \"crates/{name}\" }}\n"))),
            ("src/main.rs", "fn main() {\n    println!(\"game\");\n}\n"),
            ("src/lib.rs", string.Concat(kept.Select(name => $"pub use {name} as {name};\n"))),
        ];
        foreach (string name in kept)
        {
            files.Add(($"crates/{name}/Cargo.toml",
                $"[package]\nname = \"{name}\"\nversion = \"0.1.0\"\nedition = \"2021\"\n"));
            files.Add(($"crates/{name}/src/lib.rs", $"mod {name};\npub use {name}::*;\n"));
            files.Add(($"crates/{name}/src/{name}.rs", Module(name, edit)));
        }

        if (extra)
        {
            files.Add(("crates/combat/src/damage.rs",
                "/// Resolves damage.\npub fn resolve(attack: u64, armour: u64, critical: bool) -> u64 {\n" +
                "    let base = attack.saturating_sub(armour / 2);\n    if critical { base * 2 } else if base == 0 { 1 } else { base }\n}\n" +
                "/// Splits damage across targets.\npub fn split(total: u64, targets: u64) -> Vec<u64> {\n" +
                "    if targets == 0 { return Vec::new(); }\n    let share = total / targets;\n" +
                "    let mut parts = vec![share; targets as usize];\n    parts[0] += total % targets;\n    parts\n}\n"));
        }

        return State([.. files]);
    }

    private static Task<ChangeEstimateReport> EstimateAsync(ChangeState before, ChangeState after) =>
        new ChangeEstimator().EstimateAsync(
            new ChangeEstimateInput
            {
                RepositoryName = "in-memory-rust-workspace-split",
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
        InMemoryChangeSnapshot snapshot = new(files);
        return new ChangeState(snapshot.ObjectId, InMemoryChangeSnapshot.Factory(files));
    }

    private sealed record ChangeState(string ObjectId, Func<CancellationToken, Task<IChangeSnapshot>> OpenAsync);
}

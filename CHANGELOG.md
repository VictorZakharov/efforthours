# Changelog

Significant user-visible EffortHours changes are recorded here. The project follows
Semantic Versioning once a package version has been released; prerelease versions
may still change public contracts with explicit documentation.

## Unreleased

## 0.10.0-alpha.48 - 2026-12-17

- Release fix: the NuGet release workflow required the packaged seed model
  `models/seed-rules/0.4.0.json`, but the package now ships
  `models/seed-rules/0.5.0.json`, so tag `v0.10.0-alpha.47` stopped at payload
  inspection and nothing was published. The workflow now requires the model the
  CLI project packs, names any missing entry, and a release-hygiene test checks
  that the two agree. This release carries the changes listed under alpha.47.

- Dependencies: the JavaScript/TypeScript parser Acornima and Acornima.Extras
  move from 1.9.2 to 1.9.4; estimates of JavaScript repositories are unchanged.
  Test-only packages Microsoft.NET.Test.Sdk (18.13.0) and
  xunit.runner.visualstudio (4.0.2) are also updated.

## 0.10.0-alpha.47 - 2026-12-17 (skipped, not published)

- PR manifest items (`eh change portfolio --manifest`) accept the reviewed
  `exclude: [globs]` list (`repository-path-exclusion/1.0.0`) with the same
  validation and semantics as author-period manifests, so a whole PR can be
  priced without its generated output or media. Exclusion is admission for the
  item's base, head, and final delta, binds the item's evidence digest, and is
  disclosed per item as `pathExclusion` (policy, digest, excluded head-file
  count) and in Markdown; globs never appear in reports, and an exclusion that
  admits no head file fails instead of estimating zero. On a synthetic PR with a
  one-file C# edit plus a generated JavaScript bundle and an audio asset, the
  estimate falls from 27.25/59.75/111.75 to 1.00/2.00/4.00 hours, equal to the
  own-code-only PR.

- Fix: archive snapshots (`eh estimate --revision` and snapshot portfolios)
  no longer fail on symbolic links or submodules, and no longer hit a fixed
  256-MB Git output cap. Links are kept as unfollowed entries holding only their
  target text and are excluded from valuation as filesystem links; submodules
  are skipped. Both are disclosed (diagnostic `FB5109`; receipt `sourceEntries`
  counts, which bind the measurement key). The archive is streamed: large files
  whose archived bytes match their Git blob are read from Git on demand instead
  of being held in memory, and `--archive-mib` now bounds only retained content
  (small files, link targets, attribute-converted text). A 300-MB revision with
  large binary assets now estimates in about 2.4 seconds at an 82-MiB peak
  working set, equal to the working-tree estimate; a revision with a link and a
  submodule now estimates instead of exiting with an internal error. Snapshot
  plans no longer report `unsupported-source-entry` for links or submodules.

- Fix: Change `change-seed/0.23.0` no longer charges code moved between
  capabilities of one category twice. Splitting modules of one Rust crate into
  new workspace crates was charged as new internal logic and tests in every new
  crate plus removal at the source, although no logic was written or deleted.
  Moved bytes now pair the source shrink with the target growth within byte-share
  bounds, and content-similar moves carry `move-lineage:*` tags so only their
  retained bytes transfer. Similar moves are found by file name or by a rename
  token learned from the change (a whole project renamed from `Old.App` to
  `New.App`, including its project file, type-named files, and namespaces), and
  .NET project-file scopes own their project directory. On a synthetic four-module
  workspace split the estimate falls from 17.75/32.80/61.25 to 14.03/23.81/43.28
  hours (24.5/45.1/82.5 to 16.28/28.11/50.71 when each moved file also gets a
  one-line edit). Renaming the EffortHours product and all its projects (commit
  `33652fb`, 176 renames and 16 renamed project/solution files) falls from
  545.25/1,017.75/1,863.25 to 26.93/47.81/92.41 hours; a synthetic .NET project
  rename falls from 21.60 to 6.42 expected hours, below the 17.00 hours of writing
  it. Per-scope setup and design follow the repository seed rule below.
  Estimates remain experimental and uncalibrated.

- Repository estimator `seed-rules/0.5.0` (Change `change-seed/0.23.0+seed-rules/0.5.0`)
  no longer charges a flat setup and design base for every project or package
  scope. Each ecosystem's first scope keeps the full base; every additional scope
  carries a share from the setup it adds (dependencies, features, build scripts,
  plugins, profiles, scripts, extra targets or frameworks, a new build system,
  reference wiring) and, for design, from its semantic boundaries and reference
  edges. A scope that adds none gets no setup or design item. All 0.4.0 priors
  are unchanged. A Rust crate split into four identity-only workspace crates
  falls from 30.00/56.75/101.75 to 24.00/46.75/84.75 hours (one crate:
  13.50/25.50/46.50, unchanged); when each new crate declares a build script,
  features, and dependencies, it is 27.25/52.25/93.50 and that setup is still
  charged. Only the 18 multi-scope mutation fixtures of 231 change, and on the 15
  development calibration records the expected total moves 39,644.25 ->
  39,513.25 hours (WAPE 0.2287 -> 0.2269, bias -0.0227 -> -0.0259, coverage
  unchanged). Successor mutation suites `rust-0.2.0` and `php-0.2.0` replace the
  seven relations that required the flat per-package charge. Research candidates
  defined on 0.4.0 keep their identity: the maintainer calibration tool reproduces
  exact `seed-rules/0.4.0` reports for them. Estimates remain experimental and
  uncalibrated.

## 0.10.0-alpha.46 - 2026-11-28

- `eh change portfolio` per-commit and final-delta result caches
  (`portfolio-result-cache/1.1.0`) now bind a semantic estimation fingerprint
  (`portfolio-estimation-fingerprint/1.0.0`) instead of the exact CLI build:
  estimator, reconciler, final-delta, and seed-rule versions; the seed-model
  digest; a build-time digest of every scanner, analyzer, pipeline, and seed
  estimator file; the cached contract shape; and the .NET runtime. A release that
  changes none of them reuses every cached result, so warm calendar refreshes
  survive orchestration-, CLI-, and reporting-only upgrades; any analyzer, model,
  or estimator change still misses. Warm output and semantic digests stay
  identical to a cold run, and reports still record the current producer.
  Entries record their producer as lineage, and stderr adds
  `other-producer-hits`. Existing caches miss once under the new protocol.
  Estimates remain experimental and uncalibrated.

- Fix: repository-evidence checkpoints (`repository-evidence-checkpoint/1.2.0`)
  now bind the same estimation fingerprint. They previously bound only the
  change estimator version, so a rerun with unchanged pinned heads could reuse
  whole-repository evidence computed before an analyzer fix (for example the
  alpha.45 Unreal descriptor BOM fix). Earlier checkpoints miss once; repository
  input digests and report semantics are unchanged, and the comparison report
  schema accepts the new protocol name in its execution section.

## 0.10.0-alpha.45 - 2026-11-28

- Add reviewed per-project path exclusion. Snapshot portfolio manifests
  (`eh estimate portfolio`) and author-period manifests (`eh change portfolio`,
  including `--bucket independent-day`) accept `exclude: [globs]` with the
  area-selector glob semantics (`repository-path-exclusion/1.0.0`). Excluded
  files are dropped at admission, so whole-snapshot, area, daily, change, and
  day estimates agree and never value them; area ownership stays exhaustive over
  the admitted set and Unreal `.uproject` context keeps working when package
  folders are excluded. Exclusion binds measurement identity
  (`exclusionDigest`), manifest/checkpoint/admission digests, and caches; whole
  snapshot receipts record the globs plus excluded file count and bytes. Unsafe
  globs (absolute, `..`, empty, match-everything) are rejected, and a snapshot
  or pinned head that would admit nothing fails (`excluded-all-files`) instead
  of estimating zero. Projects without `exclude` keep their previous receipts,
  keys, and digests apart from the usual implementation-fingerprint change, so
  existing portfolios still need `--upgrade rebuild` under a new producer.
  Estimates remain experimental and uncalibrated.

- Unreal analyzer `0.1.2` reads `.uproject`/`.uplugin` descriptors that start
  with a UTF-8 byte-order mark, as the Unreal editor writes them. They were
  previously reported as `FB8302` and contributed no plugin or module counts.
  Descriptors without a BOM are unaffected.

## 0.10.0-alpha.44 - 2026-11-24

- Fix Unreal area measurements in `eh estimate portfolio`. Areas that own
  `.uasset`/`.umap` packages but not the project's `.uproject`/`.uplugin` had
  their packages treated as unowned, so Blueprint-only areas received only fixed
  overhead (no implementation value) and allocated shares were skewed toward
  non-Unreal areas. Area partitions now carry ancestor descriptors as context-only
  files (new `RepositoryScanOptions.ContextOnlyPaths`, scanner tag
  `scope:context-only`); Unreal analyzer `0.1.1` resolves ownership through them
  without adding a second entry point. Whole-snapshot estimates are unchanged.
  Unreal area receipts change, and the measurement implementation fingerprint
  changes as usual, so existing portfolios need `--upgrade rebuild`. Non-Unreal
  area input digests, evidence, and estimates are unchanged. Estimates remain
  experimental and uncalibrated.

- Checkpointed `eh change portfolio` comparison and `eh calendar` runs now keep a
  durable per-commit result cache (`portfolio-result-cache/1.0.0`) beside the
  repository-evidence checkpoints. When a repository's checkpoint misses because
  the window moved or new commits arrived, previously analyzed commits and
  unchanged repository-day final deltas are served from exact, content-addressed
  entries and only new work is analyzed. Keys bind the CLI build, estimator
  version, profile, repository scope/admission, and each commit's full selection;
  final-delta keys also bind every group member's report, attribution, and replay
  evidence. Entries are gzip-compressed, revalidated on read, and evicted least
  recently used beyond 131,072 entries or 2 GiB. Output, reconciliation, and
  semantic digests are identical to a cold run; estimates are unchanged.

- `eh estimate portfolio` is much faster with unchanged estimates. Checkpoint saves
  no longer re-enumerate every checkpoint file: the directory is measured once and
  later entry/artifact writes and evictions adjust the retained-byte total. Each
  project now shares one analysis-artifact cache across all of its selected
  snapshots and areas, persisted artifacts are bound to the measurement identity
  instead of the whole snapshot path set and configuration bytes, the per-project
  artifact store evicts least-recently-used entries, persisted artifact reads and
  parsing no longer hold the cache or store lock, persisted hits are no longer
  rewritten, and area projections reuse the parent archive's content hashes. On a
  private 19-project portfolio (183 estimates) a fresh rebuild fell from 2,470 s to
  90 s on a shared desktop (55 s when artifacts are already on disk), and a
  same-producer `--import-receipts` run over a 77,902-file checkpoint finished in
  14 s with zero estimates instead of spending minutes in the import phase. All
  183 receipts are identical apart from producer identity. The build fingerprint
  changes, so existing native series need the usual `--upgrade rebuild` under the
  new producer.

## 0.10.0-alpha.43 - 2026-11-23

- Add a bounded static Unreal Engine analyzer (`0.1.0`). `.uproject`/`.uplugin`
  descriptors own `.uasset`/`.umap` packages; asset kinds come from paths and
  conventional name prefixes. Blueprint, widget, animation, Control Rig, AI,
  material, Niagara/effect, and sound graphs are valued through the unchanged
  generic source rule from size-inferred structure, using the binary length or the
  Git LFS pointer's declared size, so checkout-free archives and LFS-smudged
  directories give identical estimates. Widget/HUD classes and levels reuse the UI
  rule and each project adds one entry point. Package bodies are never parsed,
  loaded, or executed; imported media and level actor placement are not valued.
- Size-inferred structure uses neutral complexity, a confidence penalty, and an
  explicit uncalibrated-inference uncertainty reason. `seed-rules/0.4.0` priors are
  unchanged.
- Advance the common scanner to `0.2.17` (`unreal` ecosystem and descriptor
  manifests) and Change to `change-seed/0.22.0`, because Unreal graph growth now
  feeds the existing source-expansion budget. Non-Unreal results are unchanged.
  Estimates remain experimental and uncalibrated.
- Workspace repository discovery skips a `.git` file whose `gitdir:` target is
  missing regardless of Git's error wording, which changed in newer Git releases.

## 0.10.0-alpha.42 - 2026-10-07

- Bundle complete installed-version documentation and runnable synthetic
  historical-refresh inputs, expected receipts and example adapter. Add offline
  `eh docs` / `eh --docs`, topic listing and Markdown reading, plus explicit
  export into a new directory without overwriting existing files. Required CLI
  guidance points to offline topics instead of checkout or GitHub documents.
- Give `check-refresh` distinct native exits: 0 for ready receipts, 3 for blocked
  receipts, and 1 for invalid input or expected operational failures. Document
  PowerShell exit propagation, preserved usage/cancellation exits and exact
  receipt verification; file existence never authorizes a refresh.
- Add the complete offline historical-refresh integration contract, synthetic
  end-to-end fixtures and a tested in-memory conditional note adapter. Document
  separate analytics proposals, permissions, locks, uncertainty and interruption
  recovery without adding a live entry writer or changing EHE values.
- EHE values, fixed-eight allocation, conserved rounding and rates are unchanged.
  EHE remains experimental and uncalibrated; original workdays require external
  evidence and actual time-entry writes remain external to EH.

## 0.10.0-alpha.41 - 2026-10-07

- Add offline `eh change check-refresh` for exact planned dates/IDs, fresh complete
  snapshots and independent note/EHE permission observations. Detect concurrent
  field edits, missing/extra selections, already-current notes and locked/invoiced
  restrictions. Blocked checks emit a receipt and exit nonzero; successful checks
  still require separate confirmation and an external atomic conditional write.
- Advance historical-note plan policy to 1.1.0. Explain blank retained dates as
  unresolved daily attribution, distinguish explicit managed zero-labor verdicts
  from retained-history zeros, block ambiguous matching, and preserve factual notes
  and complete original records with before/planned-note snapshot hashes.
- Preserve exact alpha.39 and alpha.40 saved-plan annotation formats under policy
  1.0.0. Document the private external-record association/provenance workflow;
  missing workdays are not inferred from Git timestamps, logged hours or merge dates.
- Expand actual conflicting multi-commit rebase endpoint/provenance checks and
  composed review/plan/preflight regressions. Record explicit public five-day and
  annual two-repository cold/warm coverage, attribution completeness and reuse;
  warm live inventory freshness remains unchanged, with no speedup claim.
- Retry transient Windows snapshot checkpoint/publication replacement failures
  within a fixed cancellable bound. Preserve the previous complete file and
  staged bytes during atomic rename retries; permanent denial still fails and
  temporary files are cleaned up without changing permissions.
- Estimator priors, retained/allocated EHE values, fixed-eight midpoint contributions,
  conserved two-decimal rounding and rates are unchanged. EHE remains experimental
  and uncalibrated; original workdays and intermediate history stay unresolved
  without external evidence. Actual time-entry writes remain external to EH.

## 0.10.0-alpha.40 - 2026-10-07

- Choose the smaller complete historical authored-account or restricted repository
  PR inventory without PR-date pruning. Stream account pages within existing bounds;
  fall back only for unavailable repository connections and skip deleted authors.
- Process historical headers, metadata-cache reuse, misses and atomic saves together
  in four bounded pipelines. Completed metadata survives interruption; same-scope
  resume fetches unfinished or stale evidence while revalidating live coverage.
- Separate historical inventory, headers, metadata and selection timing/request counts,
  disclose completion and reusable-cache progress, and preserve the interrupted phase
  with manual resume guidance and no partial EHE aggregate or automatic retry.
- Include source attribution completeness in every offline historical-note proposal,
  preserving unresolved original dates/history, independent permissions and snapshots.
  Estimation priors, reconciliation totals and pricing rules are unchanged.
  EHE remains experimental and uncalibrated; discarded original workdays and
  intermediate history remain unresolved.

## 0.10.0-alpha.39 - 2026-10-06

- Connect externally declared workdays to offline review and refresh plans. Require
  exact dated implementation anchors, preserve retained attribution and unresolved
  replay/history evidence, and label external date allocations explicitly.
- Add optional `equal-declared-day-entries/1.0.0`: round the period EHE/8 once,
  conserve its two-decimal contributions across declared dates and entries, and
  require complete contributing-entry selection for numeric refresh proposals.
- Page large historical PR inventories with minimal metadata and bounded pipe reads.
  Filter authors without PR-date pruning; retain complete immutable heads and live
  metadata-cache validation instead of buffering full REST populations.
- Distinguish adapter size/request/ledger failures from acquisition/deadline failures
  and give same-scope resume guidance without implying shorter dates preserve coverage.
- Expose report-level attribution completeness and consequential replay warnings.
  Missing event dates/baselines block unsafe work-record allocations; zero retained
  cells never establish zero integration labor.
- Add offline `eh change plan-refresh` for private, reviewable historical-note/EHE
  proposals. Preserve original records, make annotations idempotent, and independently
  enforce note/EHE permissions and locked/invoiced states. No actual entry writes.
- Source EHE priors, joint totals and rates are unchanged. EHE remains experimental
  and uncalibrated; discarded history and original workdays stay unresolved.

## 0.10.0-alpha.38 - 2026-10-06

- Protect canonical original implementation effort before allocating replay events.
  Preserve the joint aggregate, expose the original reservation and remaining-budget
  novel cap, and warn explicitly when event dates or replay baselines are unavailable.
- Normalize replay period and event offsets to UTC while preserving local timezone
  buckets, DST boundaries and exclusive ends. Equivalent inputs share semantic identity.
- Record privacy-safe provider API, outcome, exit/HTTP status and timeout ownership.
  Preserve root request context while cancelling siblings and distinguish accepted
  capability fallback from incomplete discovery; failures still emit no aggregate.
- Full-range joint totals and category ranges remain conserved; estimator priors
  and rates are unchanged. EHE remains experimental and uncalibrated. Declared
  allocations do not establish actual workdays or integration labor.

## 0.10.0-alpha.37 - 2026-10-06

- Compose immutable replay range reviews with joint calendar-day portfolios. Keep
  original member dates, allocate only the supported novel delta within the
  deduplicated member budget, and expose the standalone estimate plus any cap.
  Missing replay/date remains unresolved; conflict replay provenance stays declared.
- Admit up to the existing 512-head overall envelope within one repository, with
  bounded reachability membership storage and 32-ref/32-tip acquisition batches.
  Completed fetch batches remain reusable after failure; no heads are truncated.

- Add offline immutable replay range review for multi-commit and squashed rewrites.
  Separate original, inherited upstream, replay, retained feature and novel delta
  with canonical lineage, explicit replay/date provenance and unresolved missing
  objects. Comparisons are non-additive; portfolio totals and priors are unchanged.
- Restrict explicit historical PR inventories to requested repositories and reuse
  complete live head/base/count metadata. Bound pagination, cancel and drain failed
  sibling reads, and report selected-head limits as scope failures.
- Deduplicate identical Change warnings by content so cold and cached runs retain
  the same evidence digest; distinct references and locations remain. Effort is unchanged.
- Label cumulative parallel phase work in JSON, Markdown and stderr. Record actual
  public cold/warm and annual/multi-repository checkpoints with explicit limits.

- Add offline `eh change review-days` with digest-bound external implementation,
  meeting, PTO and mixed records. Preserve blank-date, missing-record and
  repository-scope discrepancies as unresolved; never save unavailable values as
  zero. Optional `equal-matched-entries/1.0.0` uses fixed-eight reference hours and
  two-decimal contributions conserving the rounded matched daily multiplier.
- Keep declared rewrite pair attribution when exact disjoint-head cherry-picks
  repeat either member. Expose the joint retained-budget allocation basis and
  warn that its remainder is not causal conflict-resolution labor. Advance the
  portfolio identity to 0.6.5; numerical priors and rates are unchanged.
- Extend cold/warm PR discovery verification to a synthetic 16-repository annual
  population. Make acquisition deadline/byte remedies aware of single-repository
  restrictions and preserve phase/counter/evidence diagnostics on failure.
- EHE remains experimental and uncalibrated. These policies do not recover lost
  history, actual workdays or labor; downstream time-entry writes remain external.

## 0.10.0-alpha.36 - 2026-10-06

- Batch historical PR commit metadata and reuse complete unchanged head/base/count
  evidence under bounded private sidecars. Refresh live inventories and preserve
  earlier author dates despite later merge/rewrite dates; incomplete or changed
  evidence still fails closed.
- Expose historical PR request-plan/cache counts and sanitized last-request context.
  Label cumulative overlapping request time separately from wall-clock spans;
  deadline failures identify the provider subphase and give scope-aware guidance.
- Verify native retained-chain/squash reconciliation and offline engineering parity.
  Existing explicit rewrite-event and external workday policies remain the only
  supported declarations of lost event/workday attribution. Estimator priors and
  rates remain unchanged; EHE remains experimental and uncalibrated.

## 0.10.0-alpha.35 - 2026-10-05

- Bound native historical discovery with explicit repository restrictions, a
  discovery/acquisition deadline, an observed cache-growth budget, two concurrent
  historical fetches, and privacy-safe acquisition progress. Incomplete coverage
  never publishes an aggregate; older author dates are not pruned by later commit
  or PR dates, and completed immutable objects survive interrupted acquisition.
  Coincident default/PR tips are coalesced by exact object identity.
- Add explicit `eh change allocate-days` with digest-bound external workday
  declarations and policy `equal-declared-days/1.0.0`. The separate allocated view
  conserves every source EHE category/range and reference capacity while original
  workdays remain unresolved. Logged hours do not weight EHE; inputs/time entries
  are never mutated. EHE remains experimental and uncalibrated.
- Add `eh examples rebase` covering bounded retained-history queries, existing
  declared immutable rewrite pairs, and external workday allocation.

### Added

- Discover explained common CLI workflows with `eh examples` or `eh --examples`,
  plus `all` and topic filters; guidance includes input and side-effect boundaries.
- Show the installed informational version in top-level help.

### Fixed

- Reject an unavailable source timezone as an input error during declared workday
  allocation and show the local-date timezone in allocated Markdown reports.

### Maintenance

- Update the pinned CI dependency-cache action to `actions/cache` 6.1.0 and
  retain its MIT notice. Estimates and release publishing dependencies are unchanged.

### Boundary

- Source estimator priors and rates remain unchanged. EHE remains experimental
  and uncalibrated; declared workdays do not recover lost history or actual labor,
  and bounded acquisition is not a general performance guarantee.

## 0.10.0-alpha.34 - 2026-10-05

### Added

- Accept explicit immutable single-commit rewrite pairs and old/new upstream bases
  in author-period manifests. Preserve the original contribution and attribute only
  the retained joint remainder to a declared event, with timestamp lineage,
  unresolved-date warnings and zero-cost out-of-window support evidence.
- Apply the versioned engineering scope profile to offline author-period manifests,
  including endpoint analysis and digest-bound comparison checkpoints.

### Fixed

- Return valid complete zero reports for empty explicit manifest selections,
  including calendar-day and independent-day comparisons. Missing evidence still
  produces a valid incomplete report with its preserved root failure.
- Select native historical default-branch history from the managed immutable Git
  cache after one head probe instead of repeatedly paging complete provider history.
  Preserve author-date selection without unsafe committer-date pruning, bound
  acquisition scope, and retain observed counters and safe repository context on
  provider failure. Initial source acquisition can include inactive repositories.
- EHE remains experimental and uncalibrated. These allocation/discovery changes
  establish neither actual labor nor general field performance or accuracy.

## 0.10.0-alpha.33 - 2026-10-05

### Fixed

- Reduce repeated complete-context analysis on large Git histories with bounded
  current-file reuse for common inspection, C#, JavaScript/TypeScript, SQL, and
  external frontend assets. Replace obsolete file versions, discard completed
  classification samples, and keep exact content/context invalidation.
- Avoid unchanged-file length lookups and redundant full path masks. Reconstruct
  capability evidence once per shared partition list instead of repeatedly
  enumerating the same population. Preserve complete normalization, seed hours,
  ownership/duplicate rules, final-effect proofs, and existing schemas.
- Allow consecutive changes to share the existing bounded worker pipeline while
  retaining ordered reuse for proven small C#/TypeScript/SQL edits with unchanged
  common and local analyzer facts under the same immutable context. Reuse exact
  seed stock and snapshot-owned capability catalogs; overlap reconciliation after
  evidence is ready. Preserve full
  analysis for every unproven edit.

### Performance boundary

- Frozen synthetic comparisons against alpha.29: 2,221 C# changes take 43.0
  seconds versus 23.0 seconds; 128 mixed-language changes take 30.5 seconds versus
  6.2 seconds. Both retain identical semantic output to the completed full-analysis
  reference. These are narrow checkpoints, not private-repository latency guarantees.
- Estimates remain experimental and uncalibrated. No seed rates, admission policy
  or precision claims change; a same-input developer retest remains necessary.

## 0.10.0-alpha.32 - 2026-10-03

### Fixed

- Require explicit qualified Rust synchronization evidence instead of treating
  `std::sync`, shared ownership alone, or unqualified atomic-looking names as a
  background-work surface. Preserve ordinary source/fallback work and existing
  qualified locks, atomics, channels, and thread spawning.
- Advance Rust analyzer to 0.1.1 and Change/portfolio identities to 0.21.3/0.6.3.
  Record the frozen-input overlap follow-up and remaining calibration boundary;
  seed rates and schemas remain unchanged.
- Bind .NET Change source budgets to exact analyzer-owned files rather than all
  changed paths. Unbound positive stock capabilities warn instead of borrowing
  unrelated evidence; unexplained maintained artifacts retain ordinary fallback.
- Exclude analyzer-recognized tests from broad production source Change binding,
  including conflicts with path-based source classification. Preserve seed hours,
  complete context, final-effect proof, independent-day invariance, and allocation.
- Advance Change/portfolio identities to 0.21.2/0.6.2 and .NET analyzer to 0.3.6.
  Record an anonymized frozen-input budget review with remaining specialized
  overlaps and unvalidated supporting-work priors explicitly unresolved.

## 0.10.0-alpha.31 - 2026-10-03

### Fixed

- Continue the alpha.30 daily discrepancy correction with bounded exact raw-effect
  graph proof for retained forks/first-parent merges and non-monotonic dates,
  alternate selected boundary anchors, and raw-safe rewrite suppression.
- Report privacy-safe endpoint rejection codes/input/path digests and exact
  category stock-to-Change expected-hour budget bridges. Preserve independent-day
  invariance, immutable receipt reuse, selection policies, and numerical priors.
- Advance source identities to Change 0.21.1 and portfolio 0.6.1. Estimates remain
  experimental and uncalibrated; private consumer totals require an immutable rerun.

### Fixed

- Shard process tests across bounded platform workers, retaining all required
  check names and exact current-head once-only coverage before packaging.
  Verify coverage within the first platform shard to avoid additional runner
  queues, bound concurrent shard collections at six, and cache locked NuGet
  dependencies separately by validation graph. Reuse an installed SDK accepted
  by `global.json`, retaining setup as the fallback when no compatible SDK exists.
- Split the serial Change CLI end-to-end test collection into independent
  selector, portfolio, calendar, snapshot portfolio, and daily snapshot groups.
  Existing test cases, platform coverage, runner concurrency limits, and release
  validation gates remain intact.

## 0.10.0-alpha.30 - 2026-10-03

### Added

- Native historical `change period --since ... --until ...` discovers retained
  authored open, closed, and merged PR heads with unpruned default history,
  engineering scope, joint normalization, explicit daily evidence states, and
  checkpoint reuse. Blank retained dates are not certified as no-labor days.
- Portfolio `change-portfolio/0.5.0` counts exact retained rewrites on disjoint
  heads and proven squash/commit compositions once, preserving isolated rows,
  ordered immutable composition lineage, and genuine follow-up work. Source
  estimator priors and admission remain unchanged; work-log allocation is deferred.

### Fixed

- Change `change-seed/0.21.0` retains complete admitted repository normalization
  context so narrow Git projections cannot restart capability marginal tiers.
- Portfolio `change-portfolio/0.6.0` re-estimates exact selected final endpoints,
  excluding discarded intermediate expansion while retaining conservative
  uncertainty for unproven selections. Independent-day policy advances to 1.1.0;
  checkpoints bind grouping policy and preserve endpoint receipts. Joint cold/warm
  semantic identity excludes operational cache diagnostics. Priors and frozen
  admission records remain unchanged; estimates remain experimental/uncalibrated.

## 0.10.0-alpha.29 - 2026-10-02

### Fixed

- Parallel report validation now serializes access to shared JSON-schema
  reference caches, preventing collection corruption during simultaneous checks.
- Daily Change calendars now normalize each local day independently, preserving
  daily values when the selected range expands. Low-level joint allocation remains
  available; HTML/text/JSON identify the calculation and retain daily lineage.
- Existing broad production/test capabilities retain supported positive normalized
  growth beyond the eight-hour modification cap, without adding both budgets or
  rewarding display partitions and duplicate copies. Source model is experimental
  `change-seed/0.20.0`; repository priors and admission boundaries remain unchanged.

### Added

- Calendar `--date-field committer|author`, defaulting to committer and available
  interactively, and low-level `--bucket independent-day` batch mode.

### Compatibility

- Daily reports identify `independent-local-day-change/1.0.0`; source Change uses
  `change-seed/0.20.0` and portfolios use `change-portfolio/0.4.0`. Existing joint
  modes remain available. Replacement stock and signed snapshot deltas remain
  separate measurements. Conservative snapshot implementation fingerprints may
  require an explicit epoch rebuild; preserve older receipt provenance.

## 0.10.0-alpha.28 - 2026-10-02

### Fixed

- Daily replacement-calendar benchmark hours now count distinct local dates in
  the configured year reachable from each day's selected snapshot, excluding
  prior-year dates and branch work not yet merged into that snapshot. Baseline
  and assumed-zero capacity stay zero; idle days reuse compact commit inventories.
  Repository stock, signed deltas, and exact monthly reconciliation are unchanged.

### Added

- `eh calendar` creates a teammate's offline daily Change EHE graph in one command,
  with interactive defaults (last complete month), unattended flags, local workspace
  or explicit project/provider selection, acquisition/analysis progress, durable
  evidence reuse, HTML project/unit toggles and day details, text/JSON output, and
  explicit eight-hour reference denominators. Estimator priors remain unchanged.

### Compatibility

- The conservative snapshot implementation fingerprint changes. Rebuild older
  receipts explicitly under the corrected producer using the documented epoch
  migration; preserve original receipts and never relabel their identities.

## 0.10.0-alpha.27 - 2026-10-02

### Added

- Whole-only daily replacement snapshot batches with signed centihour stock
  changes, exact monthly endpoint reconciliation, native receipt/checkpoint
  reuse, frozen monthly-to-daily reproduction, and separate active-date benchmark
  operands. Monthly output and saved measurements remain unchanged.

## 0.10.0-alpha.26 - 2026-10-01

### Fixed

- Support mixed public/closed-source snapshot studies without emitting private
  locators, and classify expected adapter validation failures as invalid input.
- Add explicit latest-only and exact revision-bound area requests for evolving
  repositories, preserving historical whole receipts and exact latest allocations.
- Separate whole snapshot reuse from area definitions, complete explicitly
  acquired managed-cache history, and expose distinct privacy-safe planning failures.
- Compile area selectors once and reuse immutable path-only preflight plans with
  bounded stderr progress and operational counters. Document deliberate legacy
  consumer rebuild/migration without relabeling historical provenance.

## 0.10.0-alpha.25 - 2026-10-01

### Added

- Native monthly whole-codebase snapshot portfolios with reviewed standalone
  areas, exact allocations, read-only preflight, durable portable receipts,
  explicit semantic upgrades, pinned reproduction, and atomic resumable output.
- Local immutable Git archive inputs, bounded persistent .NET/JavaScript analysis
  artifacts, reviewed vendor ownership per project, and shared-source review
  proposals that preserve source until ownership is reviewed.
- Versioned category grouping and a numerical dashboard adapter that validates
  authored studies and folders before publishing links and documentation tables.
  Repository EHE remains experimental and uncalibrated.

## 0.10.0-alpha.24 - 2026-10-01

### Added

- Bounded static GDScript source and conventional test analysis for repository
  estimates and Change EHE, with deepest `project.godot` ownership, standalone
  scripts, and mixed-language repositories. The shared tokenizer recognizes
  declarations, signals, annotations, lifecycle methods, and decisions without
  running Godot or target code. Safe formatting and ordinary-comment changes can
  contribute zero; indentation depth, documentation, literals, and unproven edits
  remain represented.

### Changed

- Exclude Godot's generated `.godot` and legacy `.import` caches and normalize
  exact production copies within their owning scope. Current source reports use
  `change-seed/0.19.0+seed-rules/0.4.0`; numerical priors and schemas are unchanged.
- Repository and GDScript Change EHE remain experimental and uncalibrated. Godot
  scenes, resources, shaders, and runtime behavior have no dedicated valuation;
  GDScript remains outside the limited Stage A Change admission.

## 0.10.0-alpha.23 - 2026-09-18

### Fixed

- Email-only native contributor reports resolve PR accounts from provider-linked
  commit identities and validated ID-based noreply addresses, preserving exact Git
  aliases while avoiding repository-by-repository PR discovery when possible.
  Complete fallback filters PR authors by resolved logins. Unresolved/conflicting
  identity now emits an actionable incomplete report instead of silently omitting
  open-PR work. Provider diagnostics include identity disposition and candidate
  repository count.

### Added

- `--provider-login <login|@me>` explicitly selects the PR account for single-user
  today/period reports with `--include-open-prs`, separately from Git email aliases.

## 0.10.0-alpha.22 - 2026-09-17

### Fixed

- Native GitHub discovery preserves successful default-head batches when another
  repository requires REST pagination, with at most four concurrent batch calls.
- Single explicit usernames use account-wide open-PR discovery just like `@me`,
  independently of the authenticated viewer. Provider-linked author emails let
  other usernames match local Git identities without borrowing viewer emails.
- Provider metadata reuse now covers all contributor forms and preserves original
  freshness deadlines. Reports include privacy-safe cache and fallback reasons.

## 0.10.0-alpha.21 - 2026-09-16

### Changed

- Updated the .NET test SDK, coverage, and test-platform packages to 18.10.0.
  Reviewed new Angular/Vitest alerts for non-executed frozen calibration fixtures,
  retained their exact historical bytes, and extended the lineage guardrail.

### Added

- Added an explicit, versioned `--vendor-manifest` for repository scan, estimate,
  explain, and review inputs. Exact path/hash decisions exclude reviewed copied
  bodies outside conventional vendor directories while retaining owned adapters
  and integration, with bounded validation, cache isolation, and evidence lineage.

### Fixed

- JavaScript test recognition now requires known framework bindings or conventional
  test-file globals and respects shadowing. Production regex `.test` and ordinary
  object methods no longer invent test cases, test effort, or represented coverage.
  Supported aliases, namespace calls, modifiers, and parameterized declarations
  retain static recognition; TypeScript fallback limitations remain explicit.
- Restored account-wide open-PR discovery for native `@me` reports by supplying
  the GraphQL endpoint, avoiding the unintended per-repository REST fallback.
- Managed Git caches now remember bounded verified commit hints for fetch
  negotiation, reusing common history when selected heads advance without
  creating refs, checkouts, or `FETCH_HEAD`. Invalid hints retain complete normal
  acquisition, and report selection and EHE rules remain unchanged.

## 0.10.0-alpha.20 - 2026-09-04

### Added

- Added native `eh change period` reports for this/last week and this/last month,
  with optional local-calendar daily rows and capacity-weighted overall
  multipliers, plus reproducible `eh change compare-team` active-human samples
  and explicit contributor inclusions in one shared portfolio calculation.

### Fixed

- Allowed isolated contributor normalization in comparison-report JSON schema
  validation and made concurrent managed-cache acquisition wait cancellably for
  the completed entry instead of failing after a fixed lock timeout.

## 0.10.0-alpha.19 - 2026-09-02

### Added

- Added one shared checkout-free repository input to `scan`, `estimate`,
  `explain`, `review packet`, and `review query`, including selected-source
  queries over immutable Git objects. `--revision` defaults to `HEAD`, explicit
  `--fetch-missing` authorizes narrow provider resolution/acquisition, and warm
  reruns use the existing private bare cache offline.

### Fixed

- Closed the command-surface gap where Change selectors supported `--repo` but
  whole-repository and host-review queries still required a local checkout.
  For byte-equivalent trees, remote repository analysis now preserves checked-out
  content-evidence and estimate parity apart from explicit acquisition provenance,
  including the virtual version-control-metadata exclusion, without creating a
  checkout, ref, `FETCH_HEAD`, index, or worktree.

## 0.10.0-alpha.18 - 2026-09-01

### Added

- Added checkout-free `--repo <owner/name>` execution for commit, range,
  base/head, PR, repeated-PR, direct author-period, and both PR and author-period
  manifests. Full GitHub PR URLs infer their repository. Explicit
  `--fetch-missing` resolves only selected immutable identities and populates a
  private per-repository locked bare cache; complete warm reruns use no provider
  or network access.

### Changed

- Closed the remaining estimation-quality and exploratory improvement backlog as
  not planned and moved the engineering roadmap to maintenance mode. This scope
  decision does not calibrate the estimator or change its experimental status.
- Updated the Acornima JavaScript/JSX parser to 1.8.0, retaining its
  BSD-3-Clause redistribution boundary and adding regression coverage for strict
  rejection of invalid `super` property access outside class methods.
- Author-period manifest repositories now require exactly one execution locator:
  `repositoryPath` or `gitHubRepository`. Both locators remain outside the
  semantic manifest digest and report output. Read-only preflight can use a warm
  managed cache but never resolves or acquires provider data.

### Fixed

- Checkout-free managed acquisition creates no checkout, user ref, `FETCH_HEAD`,
  index, or worktree and reports managed-cache fetch versus offline reuse
  provenance. Concurrent first use is serialized and initialized atomically.

## 0.10.0-alpha.17 - 2026-08-24

### Added

- Added the versioned `efforthours-codex/1.0.0` companion skill and
  `eh agent codex [--install|--check]`. Printing and checking are read-only;
  only explicit install atomically creates or updates the user skill, and check
  distinguishes current, missing, and stale content independently from estimator
  releases.
- Added `efforthours-agent-action/1.0` to incomplete today failures. Safe
  provider/cache codes and suggested actions now appear in JSON, Markdown, and
  one compact stderr record; only GitHub CLI configuration denial permits one
  exact-command permission retry.

### Changed

- Batched up to 12 default-branch interval queries per provider process and moved
  canonical `@me` open-PR inventory to one complete account-level connection.
  Pagination, count, response, branch, or 100-commit uncertainty falls back to
  the prior complete per-repository paths, preserving exact selected objects.
- Added a private freshness-bounded owner/repository/verified-identity metadata
  cache while retaining a live fully paginated repository inventory as candidate
  authority. Today telemetry now separates authentication, owner inventory,
  candidate, default-head, open-PR, and provider-startup work and records provider
  processes/startup plus metadata-cache hits outside semantic digests.

### Fixed

- Preserve actionable distinctions for missing/unauthenticated/permission-denied
  GitHub CLI, inaccessible owners, rate limits, network failure, malformed
  provider responses, and managed-cache denial without serializing raw provider
  stderr or sensitive paths.
- Refreshed the NuGet README performance link and current Change estimator identity.

## 0.10.0-alpha.16 - 2026-08-24

### Added

- Added canonical `eh change today` orchestration that runs outside source
  checkouts, discovers matching owner/default and user-authored open-PR work via
  authenticated GitHub, creates or reuses active repositories in a private bare
  cache, applies the versioned native `engineering` scope, performs exact bounded
  preflight internally, and atomically writes one validated daily JSON or Markdown
  report. `eh change scope show engineering` exposes the effective scope contract.

### Changed

- Today reports now bind the effective scope into semantic and repository
  checkpoint identities, distinguish identity-selected/admitted/scope-empty
  commits, report acquired bytes/objects and checkpoint versus in-run reuse, and
  always include end-to-end and phase timings. One-bucket Markdown omits trend
  charts/statistics and reports EHE/X low, expected, and high directly.
- Today discovery no longer accepts or scans `--workspace`; inactive repositories
  and open PRs with no matching work are counts only and cause no acquisition.

### Fixed

- Scope/provider/acquisition failures now preserve a privacy-safe root diagnostic
  in a nonzero incomplete report without publishing EHE or X. Complete zero-work
  days may contain no active repository shards and serialize as zero EHE/X.

## 0.10.0-alpha.15 - 2026-08-21

### Changed

- Raised the v1 author-period envelope from 64 repositories and 128 pinned heads
  to 256 repositories and 512 pinned heads. The per-repository ledger, at-most-two
  repository execution, cache, queue, checkpoint, rendered-output, and emergency
  selected-change bounds remain unchanged.

### Fixed

- Made bounded `--workspace` discovery ignore malformed `.git` markers and keep
  looking for valid descendant checkouts. Dubious-ownership and other failures
  opening repositories remain fail-closed and actionable so an incomplete
  catalog cannot be reported as complete.

## 0.10.0-alpha.14 - 2026-08-21

### Added

- Added a one-command GitHub-assisted today-to-date author portfolio. Explicit
  `--owner`, `--workspace`, `--author "@me"`, `--today`, and
  `--capacity-hours` inputs resolve mapped default and relevant open-PR heads,
  optionally acquire only missing immutable objects, build the existing v1
  manifest and partial daily bucket in memory, and emit versioned JSON or concise
  Markdown to stdout. Reports preserve exact EHE/capacity arithmetic, complete
  zero-work days, privacy-safe discovery coverage, and workflow timing without
  copying aliases or local paths.

### Fixed

- Give maintained Java or Kotlin source outside every declared JVM subproject a
  repository-level fallback owner. Narrow Change scopes no longer fail with an
  empty project-owner sequence while deeper declared projects retain precedence.

### Changed

- Reuse immutable .NET project, solution, and central-package evidence across
  portfolio snapshots only when analyzer-versioned descriptor object IDs and the
  complete repository path-set identity match; path additions/removals invalidate
  project-reference resolution, and providers without immutable identity retain
  exact cold analysis. On the prepared structural-edit checkpoint this removes
  92.9% of Git blob requests, lowers median allocation 25.4%, peak working set
  14.3%, managed CPU 11.2%, and wall time 8.9% with unchanged estimate semantics.
  This is bounded work elimination, not a general core-scaling claim.

## 0.10.0-alpha.13 - 2026-08-21

### Added

- Added `eh change portfolio --author-period-manifest <manifest> --preflight`.
  Its versioned JSON or Markdown scope report validates pinned local heads,
  measures exact identity candidates and selected changes without constructing
  snapshots or estimating EHE, projects snapshot/chunk volume, reports declared
  ledger/checkpoint/output bounds, and gives an agent-readable normal,
  checkpointed-summary, empty-selection, or blocking-resource recommendation.
  It never recommends adding independently reconciled interval fragments.
- Added `--normalization isolated` for time-bucketed author-period comparisons.
  It emits membership-stable, non-additive contributor series from canonical
  matched items while retaining the jointly reconciled portfolio as the only
  authoritative total. Trend Markdown now charts each contributor as well as the
  portfolio and labels the exact series order and numeric fallback.

### Fixed

- Replaced the ordinary 10,000-candidate author-period rejection with a
  deterministic 128-MiB charged ledger per repository, logical 1,024-candidate
  selection accounting, and fixed cache/queue/concurrency/output/checkpoint
  budgets. The
  100,000-candidate per-repository and 640,000-change manifest counts are now
  last-resort circuit breakers, not calendar or presentation limits. Commit
  metadata remains streamed so out-of-window lifetime matches consume no ledger
  budget; failures name the exhausted resource and never truncate. Comparison
  reports now record candidates, selected changes, projected snapshots, chunks,
  actual snapshot-analysis requests, ledger charge, observed peak working set,
  declared pipeline/concurrency bounds, checkpoint bytes, and exact rendered
  bytes. Checkpoint protocol
  `repository-evidence-checkpoint/1.1.0` binds the measured repository scope.
- Replaced repeated full-row scans in portfolio contract validation with bounded
  hash indexes. Large globally reconciled summaries retain identical validation
  semantics without quadratic item-lineage lookup work.
- Made generated calendar capacity IDs explicit (`yyyy-MM` for months and
  `week-yyyy-MM-dd` for Monday-start weeks) and report the exact missing and
  unexpected public capacity cells. `eh schema show` now accepts either a bare
  schema stem or its full `.schema.json` filename.
- Made trend interpretation explicitly limit coverage to manifest repositories
  and objects reachable from pinned local heads, and documented that output-name
  changes also change the default `<output>.eh-checkpoint` reuse directory.

### Documentation

- Recorded the alpha.12 annual field ceiling of 1,515 selected changes / 3,030
  snapshot requests at about 190.85 seconds and a roughly 2.1 GiB working-set
  plateau as a non-gating observation for issue #182, not a performance claim.

## 0.10.0-alpha.12 - 2026-08-20

### Added

- Added one-command calendar-month, calendar-week, and custom time-bucketed
  author-period comparisons across multiple contributors and up to 64
  repositories. Versioned JSON, self-contained trend Markdown, and generic
  anonymized engineering-findings Markdown now share one jointly reconciled
  portfolio, with optional caller-supplied reference capacity, exact weighted
  totals, Mermaid plus numeric fallback charts, trend statistics, reuse/resource
  observations, privacy-safe immutable lineage, digest-bound repository
  checkpoints, selective invalidation, and resumable incomplete failure reports
  that never publish partial aggregate EHE or trends.

### Fixed

- Prevented closed-month author-period portfolios from waiting indefinitely when
  concurrent snapshot analyses form overlapping first-parent lineages. Optional
  snapshot and C# evidence reuse now consumes completed parent evidence only,
  while each direct base/head pair retains deterministic parent-first reuse and
  chronologically adjacent selected rows wait for their earlier head to complete.
- Rebound reused snapshot evidence to each row's exact changed/context/
  representative counts, so equal canonical path sets still share analysis while
  row diagnostics and item evidence digests no longer depend on worker scheduling.
- Preserved the first producer or analyzer exception from the bounded portfolio
  pipeline instead of replacing it with a secondary cancellation or closed-channel
  error, and disposed every prepared snapshot pair on failure.
- Kept high-cardinality logical-capability partitions nonnegative and range-ordered
  while conserving their exact low, expected, and high totals when cent rounding
  exhausts a component total before the final part.

### Documentation

- Documented the 64-repository author-period manifest envelope and the rule that
  comparison repository evidence shards remain one portfolio rather than
  caller-joined reports.

## 0.10.0-alpha.11 - 2026-08-20

### Changed

- Reused exact repository evidence across adjacent first-parent snapshots when a
  changed scope is unchanged or a single maintained C# file has a proven
  analyzer-neutral, same-size numeric-literal edit. The bounded lineage cache
  falls back to full analysis for every structural or ambiguous edit. On the
  prepared 512-change checkpoint, the non-gating `change/1.11.0` median is 6.279
  seconds versus 11.399 before the change (`1.82x` faster), with 49.8% lower
  managed allocation, 19.5% lower sampled peak working set, and unchanged
  estimate semantics. This is a fixture-specific work-elimination result, not a
  general field-latency or core-scaling claim.
- Made author-period full-tree inventory reads storage-aware and process-wide:
  packed or small loose-object stores use one recursive Git traversal, while
  large loose-object stores use at most four deterministic shards per tree and
  eight readers across the process. Git I/O and managed analysis now have
  separate bounded schedulers so snapshot discovery can overlap parsing and
  estimation without treating object-store wait as CPU occupancy. Added the
  non-gating `change/1.10.0` checkpoint with best-effort child-process CPU,
  elapsed, wait, output-byte, maximum-command, and active-reader diagnostics;
  estimate semantics are unchanged and general core scaling is not yet established.
- Enabled server garbage collection for the CLI and Change benchmark. On the
  prepared 512-change/1,024-snapshot checkpoint, the repeated 12-worker median is
  33.6% faster than workstation GC while sampled peak working set is 23.9%
  higher. The server-GC curve improves from 16.744 seconds at one admitted worker
  to 11.399 at eight (`1.47x`) before plateauing, with an unchanged semantic
  digest and no relaxation of repository, cache, queue, or buffered-read bounds.

### Fixed

- Made Git child-process CPU telemetry best-effort after process exit so Unix
  hosts that reap the child before telemetry collection retain correct analysis
  instead of failing end-to-end execution.

## 0.10.0-alpha.10 - 2026-08-19

### Changed

- Reduced author-period snapshot analysis by applying the exact immutable Git
  changed/context/representative scope at every repository size, reusing complete
  common scanned-file facts, and avoiding redundant clean-C# analyzer passes.
  Added bounded deterministic full-tree partitioning for large Git trees and
  buffered object reads. The non-gating `change/1.9.0` checkpoint records a 59.8%
  one-worker wall-time reduction and 83.5% lower allocation on the prepared
  CPU-heavy fixture, plus a 22.3% wall-time reduction on the 31,034-file fixture,
  with unchanged semantic digests; it does not claim a private-field 10x result.

## 0.10.0-alpha.9 - 2026-08-18

### Added

- Added explicit `--fetch-missing` support for single and portfolio PR selectors.
  It acquires objects through only the selected provider base and PR head refs,
  never updates local refs, `FETCH_HEAD`, the index, or the worktree, and remains
  disabled by default.
- Added additive PR comparison provenance and verification fields for the provider
  base tip, merge-base policy, object-acquisition mode, provider changed-file
  count, analyzed and represented path counts, and count-match status. JSON and
  Markdown warn on provider/local path-count drift without exposing source or
  machine paths.

### Changed

- Pipelined author-period repository, snapshot, file-inspection, semantic-analysis,
  and thread-safe estimation work through bounded producer/consumer queues. Added
  single-flight immutable file and snapshot analysis, process-wide CPU and read
  limits, and deterministic concurrency telemetry without changing estimate
  semantics.
- Reduced repeated C# syntax traversal and seed-evidence scope resolution. Prepared
  checkpoints improved by 2.2% to 62.8% depending on workload, but 12 workers
  currently provide only 1.34x speedup over one worker on the core-scaling fixture;
  near-linear physical-core scaling is not claimed.

### Fixed

- Compare pull requests from the unique merge base of the provider base tip and PR
  head so unrelated base-branch drift cannot appear as PR modifications or
  removals.
- Serialize concurrent first use and disposal of standalone Git object readers so
  parallel snapshot analysis cannot leak `git cat-file` processes or leave Windows
  fixture repositories locked.

## 0.10.0-alpha.8 - 2026-08-17

### Fixed

- Preserve selected empty one-parent commits in repository-level author-period
  batch diffs as valid zero-path transitions instead of rejecting them as omitted
  Git objects.

## 0.10.0-alpha.7 - 2026-08-17

### Added

- Added deterministic author-period reuse diagnostics for unique snapshot,
  inventory, analysis-artifact, Git-blob, and lazy object-metadata objects;
  revisit misses; byte traffic; batched incremental inventories; evictions; and
  fixed retention bounds. The explicit `change/1.6.0` benchmark now compares a
  combined manifest with the same isolated contributor manifests and corrects the
  older repository/head-explosion timing baseline. The `change/1.7.0` protocol
  adds lazy-metadata and structural-inventory counters; its same-input published-
  alpha.6 checkpoint records a 31.531-to-10.490-second improvement on a 31,010-
  file, 256-change fixture without treating wall time as a CI gate or claiming
  that the private 219-second workload has already improved 10x.

### Changed

- Updated the Roslyn C# parser to 5.9.0 and the test toolchain to Microsoft.NET.Test.Sdk
  18.9.0 plus xunit.runner.visualstudio 4.0.0, regenerating every affected central
  transitive lock. JsonSchema.Net remains at the final MIT-declared 8.0.5 binary;
  Dependabot now suppresses incompatible major-version proposals until their binary
  license is reviewed explicitly.
- Reuse immutable common-scanner, C#, and JavaScript per-file analysis across
  contributor and head scopes within one repository invocation. Snapshot
  inventories retain persistent content indexes, canonical Merkle digests, and
  available first-parent diffs. Up to 10,000 structurally shared inventories
  across 16 root lineages replace the former 16 complete inventory states, while
  the bounded, deterministic key-ranked 8,192-artifact cache lowers repeated
  parsing and allocation.
- Load eligible first-parent commit deltas and changed-blob sizes in two bounded
  repository-level Git batches instead of starting `diff-tree` and `ls-tree` for
  every selected change. Large .NET and JavaScript scopes analyze at most four
  independent files concurrently and restore canonical order before aggregation.
- Enumerate full Git trees by path, mode, and object identity without eagerly
  loading every blob length. Resolve admitted lengths through one lazy bounded
  `cat-file --batch-check` reader per repository and reuse identical-tree analysis
  by canonical inventory digest plus exact scope.
- Clarified that normalized contributor values are allocations from joint
  repository reconciliation and may depend on manifest membership even when
  contributor commit matches are exclusive; isolated row sums remain explicit.

### Fixed

- Replaced repository-controlled ignore-rule regex construction with a bounded
  deterministic glob matcher so pathological or repeated ignore files cannot
  trigger the observed fatal symbolic-regex path. Invalid or oversized rules emit
  privacy-safe digest diagnostics.
- Preserve actionable privacy-safe Git ownership and repository-format categories
  during manifest validation instead of masking every failure as an unreadable
  repository.
- Reuse immutable full-tree path/object indexes during Change evidence construction
  instead of rebuilding dictionaries and intersections for every portfolio row.

## 0.10.0-alpha.6 - 2026-08-17

### Fixed

- Fixed tagged NuGet release provenance so PowerShell callers capture the verified
  merge, tested PR head, tree, and required-check commit before package creation.
  The public `v0.10.0-alpha.5` tag remains immutable after its workflow stopped
  before packing or publishing; no alpha.5 NuGet package or GitHub prerelease was
  created, and alpha.6 supersedes that unused package version.

## 0.10.0-alpha.5 - 2026-08-17

### Added

- Added privacy-safe author-period progress and cancellation diagnostics with
  phase, processed/remaining units, cache reuse, elapsed time, current working
  set, and highest observed working set. Added the explicit non-gating
  `change/1.5.0` closed-month benchmark
  shape with large nested project context, combined-versus-independent timings,
  reuse counters, and deterministic safety checks.
- Added `uncertainty-support-evaluator/1.0.0`, its v1 schema, and the offline
  `calibration uncertainty-support-evaluate` command. It aggregates four
  predeclared label-independent support/OOD signals to reviewed development
  targets and measures repository-held-out coverage, sharpness, miss, monotonicity,
  correlations, buckets, and folds without fitting a model. The complete
  15-repository result rejects all four as direct interval-width drivers because
  they reduce coverage, increase miss, and order residuals non-monotonically or
  contrary to their hypotheses; the signals remain diagnostics and estimates are
  unchanged.
- Added `uncertainty-support-profiler/1.0.0`, its development population and v1
  schemas, and the offline `calibration uncertainty-support` command. It excludes
  complete repository families from hierarchical sample support and bucketed OOD
  references, accepts no reviewed corpus or hours, caches repeated profiles, and
  reports bounded deterministic lineage without changing estimates. The first
  15-repository run covers 11,161 work items: 8,322 use exact structural support,
  2,839 use a broader sufficient fallback, and none falls back globally.
- Added `uncertainty-feature-evaluation/1.0.0`, its v1 schema, and the
  development-only `calibration uncertainty-evaluate` command. It aggregates
  reviewed targets, measures fixed scalar-feature buckets with repository-held-out
  q80 folds and sparse fallback, reports coverage/sharpness/miss, correlations,
  slices, and complete audit rows, and rejects validation/test corpora without
  fitting a model. The first 15-repository checkpoint finds no current scalar
  feature that improves coverage, normalized width, and interval miss together.
  The maintainer candidate projector also accepts an explicit artifact output path
  for reproducible batch measurement.
- Added the label-independent `repository-uncertainty-features/1.0.0` contract,
  `symmetric-planning-interval/1.0.0` policy, v1 report schema, and offline
  `calibration uncertainty-features` projector. It fixes the operational `0.80`
  reviewed-expected coverage target without making a probability claim, requires
  symmetric primary intervals subject only to the zero-hour floor, separates
  directional contingencies, distinguishes material access gaps from harmless
  non-execution limits, and freezes monotonic width constraints before any
  successor fit. It changes no shipped estimate or seed prior.
- Added the offline `calibration diagnose` command and v1 residual-diagnostic
  schema. It ranks repository, category, and matched-target residuals; preserves
  incomplete and unmatched mappings; reports interval miss direction, symmetry,
  raw and normalized width correlation, and cancellation; expands oversized
  reviewed targets through compact evidence-bound candidate leaves; and proves
  low/expected/high reconciliation at `0.0001`-hour report precision. It changes
  no shipped estimate, candidate decision, or holdout boundary.
- Added `repository-uncertainty-structural-features/1.0.0`, its separately frozen
  evaluation policy, v1 schemas, and the offline structural projector/evaluator.
  Fourteen parser-backed .NET and JavaScript callable-size, decision-complexity,
  nesting, coverage, and ambiguity fields were measured across all 2,030
  development targets. Every conditioned interval lost coverage and increased
  miss, so the fields remain diagnostic-only and estimates are unchanged.
- Added `repository-uncertainty-graph-features/1.0.0`, its separately frozen
  evaluation policy, v1 schemas, and the offline graph projector/evaluator. The
  14 .NET and JavaScript fan-in/fan-out, cycle, and public-interface fields retain
  repository, node, edge, and work-item lineage. The 15-repository development
  run selected none: 12 variants regressed coverage and miss, while both cycle
  variants were baseline no-ops with insufficient positive support.
- Added development-only `manual-qa-coding-ratio/0.1.0` and its disclosed
  30/40/50-percent policy over eligible expected coding effort. In the anonymized
  real-case diagnostic it moved expected EHE from `161.50` to `218.10` hours
  against a separate `240.00`-hour assessment, reducing absolute midpoint error
  by `72.1%`; the inherited high bound worsened, so the candidate remains an
  unvalidated correction and `seed-rules/0.4.0` remains shipped.
- Added 15 immutable candidate-blind manual-QA packets, the blank 955-decision
  plan, and `manual-qa-development-review-compiler/1.0.0`. A local unpublished
  preflight showed that exhaustive formal completeness did not provide reliable
  numerical judgment, so the micro-labeling path stopped before any completed
  plan or replacement corpus was published. The packets and compiler remain
  optional diagnostics without changing labels or estimates.
- Added `repository-total-materiality/1.0.0` and a six-case aggregate assessment
  boundary that makes credible repository totals primary and uses granular
  residuals only to diagnose material misses. The frozen
  `repository-total-assessment-cohort/1.0.0` and corrected
  `repository-total-source-review/1.1.0` span expected assessments from 155 to
  1,600 hours with case-specific symmetric half-widths from 22.6% to 33.3%; the
  seed/candidate total-first comparison remains future work.

### Changed

- Removed the 128-selected-change calculation ceiling from author-period
  portfolios. Exact matches now fill the existing 32-repository by 10,000-candidate
  safety envelope, so a 1,700-change month remains one calculation while PR
  manifests retain their separate 128-row input bound. Large-tree analysis prunes
  unrelated nested context, reconciliation constructs overlap components in
  linear space, first-parent reuse spans the full default identity ledger, and at
  most two repositories run concurrently as a bounded memory-for-latency tradeoff.
  Readable sibling repositories are regression-covered; sandbox or process access
  failures remain sanitized rather than being mistaken for containment policy.
- Advanced the Change identities to `change-seed/0.18.2` and
  `change-portfolio/0.2.2` without changing estimator priors or admission status.
- Added development-only `logical-capability/0.3.0` repository-candidate
  normalization and marginality guardrails. The new identity passes all 16
  numerical gates, all five development-computable operational gates, and the
  unchanged public mutation suite at `339/339`. Its frozen three-platform
  checkpoint also passes all seven measured gates and all 12 total operational
  gates, records the exact raw/resource artifacts, and freezes the sole challenger,
  resource budgets, and validation-selection rule. Its later strict-blind
  validation improves expected WAPE by 58.75% but fails six frozen gates, so the
  challenger is retired without test disclosure; no candidate is admitted or
  shipped, and `seed-rules/0.4.0` remains the product estimator and fallback.
- Removed redundant post-merge and NuGet-release validation when GitHub identifies
  the merge and its tree is identical to the already-gated PR head. CI falls back
  to the exact merged `main` commit when provenance is missing or parallel changes
  alter the tree; tagged publication verifies the aggregate CI package gate,
  builds and smoke-tests one package, records its SHA-256 digest, and publishes
  those same approved bytes without a dry run or another formatting, unit-test, or
  end-to-end suite. The author-period repository-reuse smoke fixture now uses its
  documented eight-file CI shape; the 1,025-file disk-backed comparison remains an
  explicitly invoked benchmark instead of an implicit runner-speed gate.

## 0.10.0-alpha.4 - 2026-08-15

### Added

- Added the v1 multi-repository, multi-head author-period manifest and the
  `--author-period-manifest` portfolio selector. It preflights local repositories
  and pinned objects, unions shared reachable history per repository, records
  contributor matches and head reachability without multiplying effort, and keeps
  execution-only aliases and local paths out of reports.
- Added deterministic contributor, repository, and head/workstream aggregation to
  manifest author-period reports. Exact contributor-match and head-reachability
  groups preserve shared work once, retain zero rows, reconcile low/expected/high
  totals and signed adjustments, and render consistently in full/compact JSON and
  Markdown without assigning personal labor shares.
- Added repository-scoped portfolio execution reuse and diagnostics. One manifest
  invocation now keeps one bounded Git object reader, immutable-inventory cache,
  blob cache, and 16-entry snapshot-analysis LRU per active repository; processes
  repositories sequentially; reports privacy-safe deterministic reuse counters;
  and writes nine non-semantic phase timings to stderr. A focused `change/1.2.0`
  comparison produced byte-equivalent rows in 1.189 seconds combined versus 1.639
  seconds across three isolated estimates.
- Added the public-safe `change/1.3.0` two-repository, eight-head author-period
  regression and benchmark matrix. Its controlled checkpoint preserved exact
  report bytes, privacy, zero/shared rows, and unchanged repositories while
  reducing 24 isolated invocations to one, snapshot analyses from 36 to 8, Git
  readers from 16 to 2, and measured wall time from 12.360 to 2.878 seconds.
  Ordinary CI gates deterministic behavior and reuse counts, not machine-dependent
  time or memory observations.
- Added live stderr phase starts and completion timings to direct and manifest
  author-period portfolios. Added the non-gating `change/1.4.0` 1/2/3-process
  shared-object-database matrix and read-only caller-source fixture support. The
  pinned public monorepository checkpoint produced six byte-equivalent reports;
  three concurrent workers completed in 3.516 seconds with a 146.13-MiB maximum
  per-worker peak, versus 3.184 seconds and 145.32 MiB isolated. CI gates only
  deterministic equivalence, bounded coordination, and unchanged/offline inputs.

## 0.10.0-alpha.3 - 2026-08-14

### Added

- Added a maintainer-only, digest-pinned repository-candidate projector and
  operational-preflight runner with bounded saved-artifact inputs, cancellation,
  visible out-of-policy seed fallback, tamper rejection, and stdout/stderr tests.
- Added a maintainer-only public-repository reproducer that verifies pinned
  commit/tree/blob/license identities, repairs codeload transformations only from
  exact pinned Git blobs, keeps all source/evidence/estimates under ignored
  `artifacts/`, and never analyzes validation or test families.
- Published `efforthours-public-readiness/0.2.0`: 15 strict-blind development
  capability packets, source-custody status for 18 unanalyzed/unlabeled holdouts,
  and a first balanced three-family development teacher corpus with diagnostic
  evaluation. The three-record expected bias is `-0.4052`; no model is admitted or
  changed.
- Froze `efforthours-public-readiness/0.1.0`, a source-only 33-family sampling
  cohort spanning the complete .NET, JavaScript/TypeScript, and mixed
  development/validation/test matrix. The plan pins Git trees, license checksums,
  product shapes, and source-size bands before candidate totals; it includes no
  estimates, labels, metrics, or model-admission claim.

### Changed

- Advanced the Change estimator identity to `change-seed/0.18.1` and bounded
  large Git author-period portfolios with identity-first candidate selection,
  indexed and incrementally reused snapshot inventories, adjacent-snapshot
  evidence reuse, and changed-scope static analysis above 1,024 files. The
  optimized path preserves full immutable inventories and final-delta semantics;
  it changes no Change priors or admission decision.
- Recorded and regression-locked narrow `not_used` dispositions for five
  advisory-affected dependency declarations in immutable, non-executed synthetic
  calibration fixtures. No fixture, source digest, estimate, mutation report,
  analyzer behavior, or EffortHours runtime dependency changed.
- Defined `canonical-json-document/1.0.0`: canonical JSON now uses LF for
  indentation and its single document terminator on every operating system,
  while explicit files remain UTF-8 without a byte-order mark. Schemas, values,
  IDs, estimate semantics, and the retired v0.2 decision are unchanged.
- Recorded `efforthours-public-readiness/0.6.0`: exact candidate
  `logical-capability/0.1.0` passes four development operational gates but fails
  the material specification-comprehension category's frozen absolute-bias limit
  at `-0.2505`. The candidate is retired; no holdout was opened and no model was
  frozen or admitted.
- Advanced repository authoring to `calibration-authoring/0.2.0` and Change
  authoring to `change-calibration-authoring/0.3.0`. Strict-blind packets now hide
  candidate explanations, source work-item IDs/partition counts, and
  professionalization-gap IDs; repository packets group repeated candidate
  partitions into one capability summary.
- Advanced the .NET analyzer to `0.3.4` by normalizing Roslyn missing/blank symbol
  names to absent values, keeping malformed public templates schema-valid without
  changing represented facts or estimator priors.
- Froze `repository-model-admission/1.0.0` before candidate fitting, including a
  33-family ecosystem/partition matrix, blind validation and sealed one-time test
  boundaries, point and category accuracy gates, explicit range-sharpness gates,
  qualitative/safety/explanation checks, resource limits, and deterministic seed
  fallback. No repository model is admitted by this policy-only change.
- Consolidated the living product, roadmap, reporting, pricing, calibration,
  host-review, and Change-portfolio documentation; removed completed milestone
  playbooks whose durable decisions now live in those contracts; and reduced
  `AGENTS.md` to current operating guidance instead of release history.

## 0.10.0-alpha.2 - 2026-08-13

### Added

- Added fresh-process million-line benchmark shapes for unique HTML/CSS/SCSS
  frontend assets and SQL schema migrations, including target-integrity and
  offline-safety checks in the process-level suite.

### Changed

- Rewrote the GitHub README as a customer-facing guide with a quick start, main
  workflows, model principles, status, safety boundary, compact Change semantics,
  support and performance tables, and links to deep reference documentation.
- Reworked the NuGet package README into a scannable support matrix for all 13
  analyzer families, with shared and ecosystem-specific boundaries.
- Added the recorded per-language/analyzer-shape one-million-line analysis times,
  throughput, peak working set, hardware, and measurement caveats to the GitHub
  README.
- Updated the package summary and release references for the documentation-only
  alpha. Analyzer behavior, model identities, and admission status are unchanged.

## 0.10.0-alpha.1 - 2026-08-12

### Added

- C/C++ analyzer `0.1.0` adds offline, digest-verified bounded analysis for C99,
  C11, C17, C23 and C++11 through C++23 source, headers, and modules. It records
  token-backed declarations, public symbols, templates/concepts, concurrency,
  FFI, tests, qualified semantics, static CMake/Make/Meson/Visual C++ ownership,
  and explicit preprocessor/build uncertainty without invoking native tooling or
  emitting source excerpts.
- Common scanner `0.2.13` admits maintained C/C++ source/header/module forms, and
  Change `0.18.0` adds conservative C/C++ formatting normalization and analyzer-
  backed category routing without changing existing priors or the Stage A
  admission boundary.
- A standalone public C/C++ mutation suite adds 21 project-authored states and 71
  passing relations for formatting, exact-copy/generated/vendored exclusion, header
  fan-out, C and modern C++ structure, conditional non-stacking, qualified
  semantics, tests, build systems, FFI, concurrency, and namesake rejection.
- Fresh-process million-line C and C++ benchmark modes complete in 8.197 and
  9.716 seconds with 127.65 and 128.84 MiB sampled peaks respectively, while
  preserving target metadata and all offline safety signals.
- Python analyzer `0.2.0` adds safe Jupyter `.ipynb` analysis through bounded,
  digest-verified JSON and the existing Python tokenizer. It represents maintained
  Python cells, Markdown, qualified data analysis, visualization, integrations,
  and tests while excluding outputs, execution state, widgets, attachments,
  embedded payloads, magics, shell escapes, unsupported-language cells,
  checkpoints, and generated notebooks. It launches no Jupyter process or kernel
  and emits no source excerpts or payload values.
- A standalone public Jupyter mutation suite adds 14 project-authored states and
  52 passing relations for serialization/output invariance, duplicate/generated/
  checkpoint exclusion, mixed-syntax bounds, semantic/category directionality,
  and category isolation.
- Scanner benchmark mode `jupyter-notebook-static` records a fresh-process
  million-line checkpoint with target metadata unchanged and no target execution,
  dependency installation, or network access.
- Docker analyzer `0.1.0` adds offline, digest-verified bounded analysis for
  Dockerfile variants, filename-qualified Docker Compose YAML, `.dockerignore`,
  literal repository-local Compose-to-Dockerfile references, build/runtime
  instructions, service topology, health, environment/storage/network boundaries,
  and security/deploy structure. It invokes no Docker/Compose/BuildKit/runtime,
  loads no dynamic values, and emits no configured values or source excerpts.
- A standalone public Docker mutation suite adds 13 project-authored states and
  38 passing relations for filename qualification, formatting, exact-copy,
  build/runtime/topology directionality, dynamic YAML bounds, and category
  isolation.
- Scanner benchmark mode `docker-compose-static` records a fresh-process
  million-line Dockerfile/Compose checkpoint with target metadata unchanged and no
  target execution, dependency installation, or network access.
- Rust analyzer `0.1.0` adds offline, digest-verified bounded analysis for Cargo
  packages and virtual workspaces, dependencies, features, build scripts, local
  edges, explicit and conventional targets, maintained `.rs` source, tests,
  benchmarks, and examples. It records token-backed declarations, public APIs,
  generics, lifetimes, async/concurrency, unsafe/error paths, FFI, and import-
  qualified semantics without invoking Cargo, rustc, build scripts, procedural
  macros, generators, tests, examples, or benchmarks, and emits no source excerpts.
- A standalone public Rust mutation suite adds 14 project-authored states and 62
  passing relations for formatting, exact-copy and conventional-exclusion
  behavior, workspace ownership, semantic/category directionality, FFI/build
  uncertainty, tests, and crate-namesake rejection.
- Scanner benchmark mode `rust-cargo-static` records a fresh-process million-line
  checkpoint with target metadata unchanged and no target execution, dependency
  installation, or network access.
- PHP analyzer `0.1.0` adds offline, digest-verified bounded analysis for Composer
  packages, dependencies, autoload mappings, scripts, binary entry points, literal
  repository-local path repositories, maintained `.php` source and tests, and PHP/
  Blade templates. It records token-backed declarations, public APIs, attributes,
  branches, exceptions, and import-qualified framework semantics without invoking
  PHP, Composer, autoloaders, package scripts, framework bootstraps, containers,
  routes, reflection, dependency resolution, or tests, and emits no source excerpts.
- A standalone public PHP mutation suite adds 14 project-authored states and 59
  passing relations for formatting, exact-copy and conventional-exclusion
  behavior, package ownership, semantic/category directionality, templates, tests,
  and framework-namesake rejection.
- Scanner benchmark mode `php-composer-static` records a fresh-process million-line
  checkpoint with target metadata unchanged and no target execution, dependency
  installation, or network access.
- Terraform/HCL analyzer `0.1.0` adds offline, digest-verified bounded analysis
  for maintained `.tf`, `.tfvars`, Terraform tests, CLI configuration, and
  relevant HCL. It records resources, data sources, modules, interfaces, locals,
  providers, backends, lifecycle/dependency/expression structure, tests,
  security-sensitive configuration, documentation, and delivery evidence while
  resolving repository-local module ownership only. It never runs Terraform,
  loads providers/schemas, fetches modules, contacts backends, evaluates plans,
  interpolation, or policy, or emits configured values/source excerpts.
- A standalone public Terraform mutation suite adds 14 project-authored states
  and 48 passing relations for formatting, exact-copy, state/cache/lock/generated
  exclusion, semantic/category directionality, repeated-resource marginality,
  local/external modules, and generic-HCL conservatism.
- Scanner benchmark mode `terraform-hcl-static` records a fresh-process million-
  line checkpoint with target metadata unchanged and no target execution,
  dependency installation, or network access.
- Scripting analyzer `0.1.0` adds offline, digest-verified token analysis for
  maintained POSIX-family Shell/Bash and PowerShell product scripts, reusable
  modules, tests, and build/CI/delivery/infrastructure automation. It records
  bounded command structure, file/network/process boundaries, security surfaces,
  validation, and dynamic uncertainty without starting a shell, resolving
  commands/modules, sourcing content, evaluating expansions, or emitting source
  values/excerpts.
- A standalone public scripting mutation suite adds 13 project-authored states
  and 46 passing relations for formatting, exact-copy/generated/copied-launcher
  invariance, category directionality/isolation, and remote-command namesake
  rejection.
- Scanner benchmark modes `shell-static` and `powershell-static` record fresh-
  process million-line checkpoints with target metadata unchanged and no target
  execution, dependency installation, or network access.
- Kotlin analyzer `0.1.0` adds offline, digest-verified analysis for maintained
  `.kt` and non-Gradle `.kts` files; shared Maven/Gradle JVM project ownership;
  package/type/function/public-API/nullability/coroutine structure; Kotlin tests;
  and import-qualified server, Android/Compose, data, integration, security,
  validation, and background-work evidence. It never invokes a JVM, Kotlin
  compiler, Gradle, Android tooling, KSP, kapt, or tests and emits no source
  excerpts.
- A standalone public Kotlin mutation suite adds 14 project-authored states and 63
  passing relations for formatting, exact-copy and generated invariance,
  semantic/category directionality, build/coroutine/Android evidence, and
  framework-namesake rejection.
- Scanner benchmark mode `kotlin-static` records a fresh-process million-line
  Kotlin checkpoint with target metadata unchanged and no target execution,
  dependency installation, or network access.
- Java analyzer `0.1.0` adds offline, digest-verified analysis for maintained
  `.java` files; static Maven POM/reactor and conservative Gradle multi-project
  discovery; package/module/type/method/public-API/concurrency structure; JUnit/
  TestNG tests; and import-qualified Spring/Jakarta, data, integration, security,
  messaging, scheduling, validation, and CLI evidence. It never invokes a JVM,
  Maven, Gradle, wrappers, compilers, annotation processors, or tests and emits no
  source excerpts.
- A standalone public Java mutation suite adds 13 project-authored states and 56
  passing relations for formatting, exact-copy and generated invariance,
  semantic/category directionality, static build/concurrency evidence, and
  framework-namesake rejection.
- Scanner benchmark mode `java-static` records a fresh-process million-line Java
  checkpoint with target metadata unchanged and no target execution, dependency
  installation, or network access.
- Go analyzer `0.1.0` adds offline, digest-verified analysis for `go.mod`,
  `go.work`, and maintained `.go` files; module/workspace/package ownership; local
  replacements and references; token-backed structure and concurrency; tests;
  and conservative import-qualified API, CLI, data, integration, security,
  validation, and background-work evidence. It never invokes the Go toolchain or
  emits source excerpts.
- A standalone public Go mutation suite adds 13 project-authored states and 56
  passing relations for formatting, exact-copy and generated invariance,
  semantic/category directionality, build/concurrency evidence, and framework-
  namesake rejection.
- Scanner benchmark mode `go-static` records a fresh-process million-line Go
  checkpoint with target metadata unchanged and no target execution, dependency
  installation, or network access.
- Python analyzer `0.1.0` adds offline, digest-verified analysis for `.py` and
  `.pyi` files; static package metadata; token- and indentation-backed source
  structure; tests; local package edges; and conservative import-qualified API,
  CLI, persistence, integration, security, validation, and background-work
  evidence. It never invokes Python, imports modules, installs dependencies,
  executes `setup.py`, or emits source excerpts.
- Public synthetic mutation suite `0.8.0` adds 11 Python states for formatting,
  exact-copy and generated invariance, semantic directionality, category
  isolation, and framework-namesake rejection. All 339 relations pass across 88
  cases; the earlier 77 candidate reports remain frozen.
- Language evidence now distinguishes semantically analyzed source from
  inventory-only maintained languages and reports the active analysis depth.

- Experimental Change portfolios add repeated local-repository PR selection, a
  versioned cross-repository PR manifest, and bounded author-period commit
  selection with explicit identity, timezone, date-field, merge, co-author, and
  interval policies. Reports separate isolated and normalized EHE, expose immutable
  base contexts and signed duplicate/overlap/revert/shared-context adjustments,
  and allocate normalized expected effort exactly without producing employee
  rankings or treating identity/time as effort signals.

- SQL analyzer `0.1.0` adds offline bounded evidence for `.sql` schemas,
  migrations, indexes, constraints, stored programs, queries, test fixtures,
  deployment scripts, and explicit cross-database boundaries. Dialect and parser
  confidence are separate; PostgreSQL, SQL Server, MySQL/MariaDB, and SQLite
  signals are conservative, and EffortHours never connects to or executes a
  database.
- Public synthetic mutation suite `0.6.0` adds 11 SQL states for formatting,
  exact-copy, generated-dump, unknown-syntax, semantic, test, delivery,
  cross-database, and bounded seed-volume behavior. All 247 relations pass across
  67 cases; the 56 earlier candidate reports remain frozen.
- JavaScript analyzer `0.5.0` adds bounded semantic HTML/template and CSS, SCSS,
  Sass, and Less evidence, plus conservative static Angular `@Component`
  metadata when a named `Component` import from `@angular/core` is present, with
  inline and repository-relative external asset ownership. It does not execute
  TypeScript/configuration, render, compile frameworks, run preprocessors, or
  emit source excerpts.
- Public synthetic mutation suite `0.5.0` adds standalone frontend formatting,
  exact-copy, semantic-behavior, and Angular component cases. All 192 relations
  pass across 56 cases, and all 51 prior cases retain identical numeric ranges.
- Change estimation can represent exact, balanced, EffortHours-specific
  `<custom-code>` regions inside otherwise generated UTF-8 files while continuing
  to exclude the generated body. Additions, modifications, and removals are
  supported for source-readable snapshots; malformed, oversized, and bodyless
  cases fail closed.

### Changed

- Runtime schema validation is pinned to JsonSchema.Net `8.0.5`, the final binary
  release that declares the MIT license. The centrally pinned dependency, lock
  files, packaged notices, and release hygiene checks now preserve that audited
  redistribution boundary.
- The manual NuGet preview workflow restores in locked mode and verifies the
  currently bundled `seed-rules/0.4.0` model before it can upload or publish a
  package.
- Pull-request CI runs platform-independent formatting once on Linux while
  cross-platform build/unit and process-level end-to-end matrices execute in
  parallel. End-to-end lanes use locked, project-scoped rebuilds, and preview
  package compilation is removed from the post-test critical path while final
  artifact promotion still waits for every required gate.
- Common scanner `0.2.12` classifies `.ipynb` as Jupyter in the Python ecosystem
  and excludes `.ipynb_checkpoints` by default. The unchanged experimental
  `seed-rules/0.4.0` consumes projection-normalized notebook semantics rather than
  physical JSON or output volume; no fitted notebook rate or calibration claim
  was added.
- Change source identity advances to
  `change-seed/0.17.0+seed-rules/0.4.0` for bounded Jupyter serialization/output
  normalization and analyzer-backed code, documentation, data, visualization,
  integration, and test routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; Jupyter is not included in that admission.
- Common scanner `0.2.11` classifies strict Dockerfile variants,
  filename-qualified Compose YAML, and `.dockerignore`. The unchanged
  experimental `seed-rules/0.4.0` container-deployment prior consumes bounded
  semantic units instead of raw Docker line volume; no fitted Docker rate or
  calibration claim was added.
- Change source identity advances to
  `change-seed/0.16.0+seed-rules/0.4.0` for conservative Dockerfile, Compose, and
  `.dockerignore` normalization plus packaging/deployment routing. The admitted
  Stage A boundary remains `change-seed/0.6.0`; Docker and Compose are not included
  in that admission.
- Common scanner `0.2.10` classifies Cargo manifests and maintained Rust source,
  tests, benchmarks, build scripts, and configuration while excluding conventional
  target/vendor/generated bodies, lock mechanics, and exact duplicates from
  semantic effort. The unchanged experimental `seed-rules/0.4.0` language-neutral
  backbone and existing specialized priors consume bounded Rust evidence; no
  fitted Rust rate or calibration claim was added.
- Change source identity advances to
  `change-seed/0.15.0+seed-rules/0.4.0` for conservative Rust-aware formatting and
  analyzer-backed semantic/category routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; Rust and Cargo are not included in that admission.
- Common scanner `0.2.9` classifies Composer manifests and maintained PHP source,
  templates, and tests while excluding conventional vendor/cache/generated bodies
  and exact duplicates from semantic effort. The unchanged experimental
  `seed-rules/0.4.0` language-neutral backbone and existing specialized priors
  consume bounded PHP evidence; no fitted PHP rate or calibration claim was added.
- Change source identity advances to
  `change-seed/0.14.0+seed-rules/0.4.0` for conservative PHP-aware formatting and
  analyzer-backed semantic/category routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; PHP and Composer are not included in that admission.
- Common scanner `0.2.8` classifies maintained Terraform/HCL source, values,
  tests, CLI configuration, and inventory-only Terraform JSON while excluding
  state, plans, `.terraform/` caches, lock mechanics, generated/vendor bodies,
  and exact duplicates from semantic effort. The unchanged experimental
  `seed-rules/0.4.0` maps bounded Terraform semantic units through existing
  infrastructure and quality priors; no fitted Terraform rate or calibration
  claim was added.
- Change source identity advances to
  `change-seed/0.13.0+seed-rules/0.4.0` for conservative HCL-aware formatting and
  Terraform semantic/category routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; Terraform and HCL are not included in that admission.
- Common scanner `0.2.7` classifies maintained Shell and PowerShell sources,
  modules, tests, build, CI, delivery, and infrastructure roles while excluding
  conventional completions and copied launchers/installers. The unchanged
  experimental `seed-rules/0.4.0` language-neutral backbone and existing
  specialized priors consume scripting evidence; no fitted scripting rate or
  calibration claim was added.
- Change source identity advances to
  `change-seed/0.12.0+seed-rules/0.4.0` for conservative Shell/PowerShell
  formatting and analyzer-backed semantic/category routing. The admitted Stage A
  boundary remains `change-seed/0.6.0`; Shell and PowerShell are not included in
  that admission.
- Common scanner `0.2.6` classifies Kotlin source, scripts, tests, and Gradle Kotlin
  DSL configuration. The unchanged experimental `seed-rules/0.4.0`
  `polyglot-source-backbone` and existing specialized priors consume Kotlin
  evidence; no fitted Kotlin-specific rate or calibration claim was added.
- Change source identity advances to
  `change-seed/0.11.0+seed-rules/0.4.0` for Kotlin-aware formatting,
  documentation-comment/literal/operator preservation, semantic-newline handling,
  and semantic-category routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; Kotlin is not included in that admission.
- Common scanner `0.2.5` classifies Java sources/tests plus Maven and Gradle build
  artifacts. The unchanged experimental `seed-rules/0.4.0`
  `polyglot-source-backbone` and existing specialized priors consume Java evidence;
  no fitted Java-specific rate or calibration claim was added.
- Change source identity advances to
  `change-seed/0.10.0+seed-rules/0.4.0` for Java-aware formatting, documentation-
  comment/literal/operator preservation, and semantic-category routing. The
  admitted Stage A boundary remains `change-seed/0.6.0`; Java is not included in
  that admission.
- Common scanner `0.2.4` classifies Go modules, workspaces, lockfiles, and
  `_test.go` files. The unchanged experimental `seed-rules/0.4.0`
  `polyglot-source-backbone` and existing specialized priors now consume Go
  evidence; no fitted Go-specific rate or calibration claim was added.
- Change source identity advances to
  `change-seed/0.9.0+seed-rules/0.4.0` for Go-aware formatting, implicit-semicolon,
  compiler-directive, cgo, and semantic-category routing. The admitted Stage A
  boundary remains `change-seed/0.6.0`; Go is not included in that admission.
- The bundled repository model advances to experimental `seed-rules/0.4.0` with
  one language-neutral source backbone for Python. Its transparent rates reuse
  analogous `0.3.0` construction priors with wider uncertainty; all existing
  rules remain unchanged and no fitted calibration was added.
- Change source identity advances to
  `change-seed/0.8.0+seed-rules/0.4.0` for indentation-aware Python formatting
  normalization and evidence routing. The admitted Stage A boundary remains
  `change-seed/0.6.0`; neither SQL nor Python is included in that admission.
- Existing `seed-rules/0.3.0` data, integration, testing, and packaging priors now
  consume supported SQL evidence without a fitted SQL-specific rate. Repeated seed
  rows, exact copies, dumps, and formatting do not inflate any range point.
- Change source identity advances to
  `change-seed/0.7.0+seed-rules/0.3.0` for token-aware SQL formatting and semantic
  role routing. Existing Change priors and frozen reports are unchanged; SQL was
  not part of the earlier 0.6.0 Stage A admission.
- The bundled repository model advances to experimental `seed-rules/0.3.0`.
  UI asset line volume is no longer priced; bounded template structure/binding,
  stylesheet structure, responsive, design-token, animation, and theme units
  replace it. Every non-UI numerical prior remains unchanged. The composite
  source Change identity advances to `change-seed/0.4.0+seed-rules/0.3.0`
  without changing Change rules or frozen reports.
- The source Change estimator advances to experimental `change-seed/0.4.0` without
  changing repository priors, public schemas, calibration labels, or frozen
  reports. Represented, unchanged, formatting-only, and ambiguous customization
  outcomes carry explicit trace tags; represented and ambiguous paths add
  diagnostics.
- Change path normalization now preserves vendored, minified, binary, lockfile,
  build-output, and exact-copy precedence even when the repository scanner omits
  those files from emitted evidence.
- The root README now leads with installation, first-use workflows, interpretation,
  privacy, supported ecosystems, and limitations instead of milestone history.

## 0.9.0-alpha.3 - 2026-08-10

### Changed

- Change estimation advances to experimental `change-seed/0.3.0`. Repeated
  repository work-item partitions for one existing or modified capability now
  share a bounded evidence-derived logical marginal budget instead of contributing
  their summed repository prior. Distinct added capabilities remain additive.
- Logical modification and fallback budgets use capped edit-region bands per path
  rather than growing linearly with diff fragmentation. A capability newly
  detected on a modified artifact receives a meaningful modification floor.
- Separate five-family development/validation diagnostics record the correction
  without rewriting frozen alpha.2 reports or consulting the withheld test
  comparison. The teacher-only results remain weak supervision, not calibration or
  an accuracy claim.

## 0.9.0-alpha.2 - 2026-08-10

### Changed

- Change estimation advances to experimental `change-seed/0.2.0`. Existing
  capability modifications now require changed normalized non-file evidence,
  repeated category/path evidence shares one diminishing marginal budget, and
  final-delta comprehension, validation, and review are emitted once.
- Modified artifacts use 30% of the corresponding new-artifact edit-region rates;
  scope membership alone no longer assigns specialized UI or other boundary work.

### Fixed

- Passing a Change estimate to repository calibration authoring now points to
  `eh calibration change-scaffold` instead of printing unrelated repository-schema
  failures.

## 0.9.0-alpha.1 - 2026-08-09

### Added

- The product identity is EffortHours, distributed as
  `EffortHours.Tool` with the `eh` command. Projects, namespaces, schema URNs,
  repository metadata, cache/ignore conventions, and calibration identities were
  renamed together for the `0.9.0-alpha.1` candidate.
- Public-alpha governance, contribution templates, cross-platform CI, and release
  instructions.
- A manually dispatched NuGet preview workflow with local installation checks and
  short-lived OIDC credentials.
- Repository, commit, range, and single-pull-request Equivalent Human Effort
  estimation for .NET and JavaScript/TypeScript repositories.
- Versioned evidence, estimate, Change, calibration, reporting, and rate-card
  contracts with checked-in schemas.
- Preliminary public repository and synthetic Change calibration corpora, mutation
  guardrails, and blind independent-review handoffs.
- Provider-neutral `host-review/1.0.0` packets, digest-bound capability/evidence/
  scope/selected-source queries, adjustment ledgers, and non-applying validation.
  The local baseline remains complete and offline; no provider is embedded or
  selected.
- Sanitized `host-review-measurement/1.0.0` session records and
  `host-review-comparison-metrics/1.0.0` compact/broader-source benchmarks. The
  first three-repository public diagnostic reports payload and agreement evidence,
  explicitly withholds unavailable token/time/cost ratios, and selects no default
  review budget.
- Static, digest-verified LCOV and Cobertura coverage parsing with privacy-safe
  project/package scope mapping. Measured coverage is distinct from and takes
  precedence over a conflicting same-scope declared threshold; the public mutation
  baseline now has 51 cases and 170 passing relations.

### Changed

- Product, architecture, benchmark, calibration, and milestone records now live
  under an indexed `docs/` directory; standard GitHub community files remain at
  the repository root, and the release suite verifies relative Markdown links.
- `.NET` analyzer `0.3.2` no longer treats generic process-command execute calls as
  persistence without data context.
- JavaScript analyzer `0.4.1` no longer treats framework-neutral state/effect calls
  as UI or development benchmark hashbangs as product entry points. Checked-in
  frozen-corpus reevaluations disclose the resulting target-mapping changes; the
  `seed-rules/0.2.1` priors remain unchanged and uncalibrated.
- The CLI now handles the first Ctrl+C cooperatively, emits its cancellation
  diagnostic only on stderr, and returns exit code 130; a second Ctrl+C retains
  immediate termination.
- Change-EHE safeguards now include category-isolated migration, integration, CI,
  container-delivery, and simplification mutations plus pre-start and in-flight
  cancellation, without changing `change-seed/0.1.0`.
- Scanner benchmarks now support mixed generated trees and caller-supplied
  repositories, sample peak working set, distinguish explicit warm-cache passes,
  and verify a before/after target-tree metadata digest.
- The documented performance checkpoint now includes million-line .NET,
  JavaScript/TypeScript, and mixed measurements plus three exact MIT releases and
  the EffortHours development tree; no regression threshold is claimed from the
  single-workstation results.

### Known limitations

- `seed-rules/0.2.1` and `change-seed/0.1.0` are experimental and uncalibrated.
- No checked-in corpus has completed genuinely independent correction.
- Multiple pull requests and contributor-period portfolios are not implemented.
- TypeScript and TSX analysis is token-backed rather than compiler-backed.
- Measured coverage formats other than LCOV and Cobertura are inventoried but not
  parsed, and checked-in reports can be stale because EffortHours does not rerun
  tests on the default path.

No version in this file is a public release until a matching immutable Git tag and
package/release record exist.

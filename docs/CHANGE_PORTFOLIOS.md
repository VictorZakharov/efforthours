# Change portfolio reconciliation

Optional [declared replay ranges](REPLAY_RANGE_ATTRIBUTION.md) compose canonical
immutable replay review with conserved joint daily allocation and explicit caps.
Source priors and the legacy single-commit policy remain unchanged.

## Current boundary

`change-portfolio/0.6.5` composes canonical Change estimates selected as repeated
pull requests, a versioned multi-repository PR manifest, a bounded direct
author-period, or a versioned multi-repository/multi-head author-period manifest.
It remains experimental and has no empirical production validation.

The result is **repository-attributed Change EHE**: counterfactual replacement
effort represented by selected immutable changes after portfolio normalization.
It is not actual labor, a timesheet, proof of sole authorship, individual
productivity, a performance grade, or compensation advice.

Portfolio reconciliation changes no source Change prior, frozen report, label, or
model-admission decision. Every source item retains the model status and size/
ecosystem boundary of its canonical Change estimate.

## Selectors

The teammate convenience command `eh calendar` composes the same author-period
manifest and comparison engine in memory, with interactive defaults or unattended
flags and offline HTML/text output. It defaults to the last complete local month,
local Git email selection, and eight reference hours per calendar day. Its explicit
complete-day reporting envelope does not truncate the underlying selection.
Only this convenience path (like the native provider period path) accepts a
completely selected no-match interval as zero; existing low-level manifest no-match
behavior is unchanged. Exact project cells use the existing repository-group/day
allocation and conserve every low/expected/high portfolio cell. The contract is in
[CALENDAR_REPORTS.md](CALENDAR_REPORTS.md).

One command accepts exactly one selector family:

```text
eh change portfolio <repository> --pr <number-or-url> --pr <number-or-url>
eh change portfolio --repo <owner/name> --pr <number> --pr <number> [--fetch-missing]
eh change portfolio --pr <github-pr-url> --pr <github-pr-url> [--fetch-missing]
eh change portfolio --manifest <portfolio.json>
eh change portfolio --author-period-manifest <manifest.json>
eh change portfolio --author-period-manifest <manifest.json> --preflight
eh change today --owner <owner> --author "@me" --timezone <zone> \
  --scope engineering --capacity-hours <hours> [--include-open-prs]
eh change period --owner <owner> --author <identity> --period <named-period> \
  --timezone <zone> --scope engineering --capacity-hours-per-day <hours>
eh change compare-team --owner <owner> --contributors-from <owner/repository> \
  --sample <count> --sample-seed <seed> --period <named-period> \
  --timezone <zone> --scope engineering --capacity-hours-per-day <hours>
eh change portfolio <repository> --author <alias> [--author <alias> ...]
  --since <instant> --until <instant>
eh change portfolio --repo <owner/name> --author <alias> [--author <alias> ...]
  --since <instant> --until <instant> [--fetch-missing]
```

The manifest form can also produce one time-bucketed, multi-contributor comparison
without rerunning or adding independently rounded reports:

```text
eh change portfolio --author-period-manifest <manifest.json> \
  --bucket calendar-month \
  --capacity-manifest <capacity.json> \
  --format markdown \
  --output <trend.md>
```

`--preflight` is a read-only selection-only mode. It validates the manifest and
pinned local or already-cached objects, performs the exact repository-scoped identity/time
selection, and stops before diff construction, snapshot loading, static analysis,
reconciliation, or EHE estimation. Its versioned JSON or Markdown report exposes
public repository/contributor IDs, exact counts (or an explicit lower bound when
a resource stops measurement), projected snapshot requests, deterministic
selection and analysis chunk counts, ledger charge, and fixed checkpoint/output/
queue/concurrency bounds. It recommends one normal run, one checkpointed time-
bucketed summary run, no analysis for an empty selection, or a stop on a named resource.
It never recommends splitting an interval into independently reconciled reports.
For example:

```text
eh change portfolio --author-period-manifest manifest.json --preflight \
  --format markdown --no-rate --output scope.md
```

Preflight does not predict wall time: repository tree, diff, and analyzer shape
can still dominate after selection. Its recommendation is a deterministic scope,
reviewability, and declared-resource decision rather than a machine-specific ETA.

`--bucket calendar-month`, `--bucket calendar-week`, and `--bucket calendar-day`
derive a gap-free partition
in the manifest timezone. `--bucket-manifest` instead accepts a versioned caller-
supplied partition whose first and last instants must equal the overall manifest
interval and whose buckets may neither overlap nor leave gaps. Every selected
commit follows the existing since-inclusive/until-exclusive timestamp policy and
is assigned to exactly one bucket. Buckets are an alternative decomposition of
the one jointly reconciled portfolio; they are not independent estimates and
never multiply EHE.

Derived calendar-month bucket IDs are `yyyy-MM`, for example `2026-07`. Derived
calendar-week IDs are `week-yyyy-MM-dd`, using the Monday start date in the
manifest timezone. Calendar-day IDs are `day-yyyy-MM-dd`. Custom bucket IDs are
copied exactly from the bucket manifest.
Capacity input must use those exact IDs. A mismatch identifies the missing and
unexpected public contributor/bucket cells rather than reporting only a generic
matrix error.

An optional `change-portfolio-capacity-manifest` supplies exactly one positive
reference-capacity value for every requested contributor/bucket cell plus a
caller-stated calendar policy. Capacity is a denominator only. It does not change
EHE and is not attendance, actual labor, productivity, authorship, compensation,
or a schedule prediction. The portfolio denominator is the exact sum of the
contributor denominators. Full-period ratios divide full-period EHE by full-period
capacity; they never average bucket ratios.

Low-level manifest comparison output requires an explicit `--output` path. JSON uses the versioned
`change-portfolio-comparison-report` contract. Markdown can select `--report-view
trend` for a publishable multi-period report or `--report-view findings` for a
generic, anonymized engineering run report. Both views come from the same
structured calculation. `--generated-at` permits a frozen generation instant for
reproducible artifacts.

The explicit `change today` selector is a bounded one-command composition of
GitHub discovery, EffortHours-managed bare-cache acquisition, native engineering
path admission, exact internal preflight, immutable selection, one partial daily
bucket, and one inline capacity cell. It requires `--owner`, at least one
`--author` (normally `@me`), a named timezone, `--scope engineering`, and positive
`--capacity-hours`; `--workspace` is rejected. The exact interval is local midnight
inclusive to one frozen `asOf` exclusive. A complete no-match day may contain zero
active repositories and remains zero EHE/X. Scope, provider, acquisition,
preflight, or repository failure exits nonzero with an incomplete artifact and
never publishes a partial aggregate.

The native `change period` selector applies the same provider, scope, acquisition,
preflight, estimation, reconciliation, privacy, and failure boundaries to
`this-week`, `last-week`, `this-month`, or `last-month`. Weeks start on Monday and
months start on day one in the named timezone. Current periods end at the frozen
`asOf`; prior periods end at their exact local-calendar boundary. `--breakdown
total` emits one period bucket. `--breakdown day` emits one bucket for every local
calendar day, including a full caller-supplied `--capacity-hours-per-day`
denominator for a partial current day. The full-period multiplier always divides
total expected EHE by total capacity and never averages daily ratios. A complete
no-match named period is a valid zero; incomplete discovery or execution never is.

`change compare-team` selects mapped active human contributors from the requested
owner/reference repository's default-branch commits in the same frozen interval.
Provider-typed bots, service-account login patterns, unmapped commit authors, and
excluded merges are ineligible. A required seed ranks the canonical population
deterministically; repeatable `--include-author` values are resolved and
de-duplicated before the requested random sample is taken. The report records only
public generated contributor IDs, selection mode, seed, requested sample size,
eligible population count, and an input digest—not provider logins, emails, the
reference repository, or aliases. Team and single native reports use isolated,
membership-stable contributor series; those rows may overlap and remain
non-additive to the jointly reconciled portfolio total.

`--normalization joint|isolated` chooses the contributor comparison view without
changing the source portfolio. `joint` is the default: its mutually exclusive
contributor-match-set series reconcile additively to the jointly normalized
portfolio, but allocations can change when manifest membership changes.
`isolated` instead emits one membership-stable canonical series for every
requested contributor. A shared commit appears in every contributor series that
matched it, so isolated contributor series can overlap, are deliberately
non-additive, and must never be summed into the authoritative jointly reconciled
portfolio total.

Comparison mode enables atomic repository-evidence checkpoints by default at
`<output>.eh-checkpoint`; `--checkpoint` selects another execution-only directory
and `--no-checkpoint` disables persistence. Each entry binds one repository's
pinned heads, the shared selection/contributor policy, profile, estimator
version, and semantic estimation fingerprint (below). A rerun reuses an exact hit without replanning or reanalysis. Changing
one pinned head invalidates only that repository's evidence; bucket/capacity/view
changes reuse immutable repository evidence and deterministically recalculate the
cheap presentation cells.

A repository-evidence miss no longer discards earlier analysis. Protocol
`portfolio-result-cache/1.1.0` stores, under the checkpoint directory's `results/`
folder, one gzip-compressed content-addressed entry per immutable commit estimate
and per repository-day final-delta outcome. A commit key binds the semantic
estimation fingerprint (below), estimator version, profile, repository identity
and scope/admission digests, the
full selection (base/head object IDs, commit, parent), and plan components and
diagnostics; it deliberately excludes the selection window, contributors, and
pinned heads, so moving a window or adding commits analyzes only commits not seen
before. A final-delta key additionally binds every group member's selector,
complete report bytes, attribution, and replay evidence, so any membership or
attribution change recomputes that day. Only the endpoint search and its estimate
are cached; cheaper proof checks always rerun. Hits are revalidated against their
key and contract rules; corrupt, foreign, or invalid entries are misses, and write
failures never fail a run. After each comparison, least recently used entries
beyond 131,072 entries or 2 GiB of compressed bytes are evicted. Reconciliation,
normalization, and every semantic digest are unchanged, so warm and cold runs give
identical semantic output; stderr reports per-repository commit and final-delta
hits plus store totals. `--no-checkpoint` disables this cache too.

Keys bind `portfolio-estimation-fingerprint/1.0.0` instead of the exact producer
build, so an upgrade that changes no estimation component keeps every entry. The
fingerprint is the change estimator, work-item, reconciler, final-delta, and
seed-rule versions; the embedded seed-model digest; a build-time digest of every
file of the scanner (`EffortHours.Analysis`), all ecosystem analyzers, the
analysis pipeline (`EffortHours.Core`), and the seed estimator
(`EffortHours.Estimation`) plus the Change/Contracts lock and project files,
`Directory.Build.props`, and `global.json`; the contract version and a
structural digest of the cached result types; and the .NET runtime description
and platform family. Any analyzer or scanner edit misses even without a version
bump. Change-side estimation, reconciliation, and final-delta code is bound only
by its declared versions, so any change to Change estimate output must bump `ChangeEstimator.Version` (or
the reconciler/final-delta version it affects). CLI, reporting, selection,
provider, and other orchestration-only changes keep entries valid. Entries
(`portfolio-result-cache-entry/1.1.0`) record the producer that computed them as
lineage only; stderr's `other-producer-hits` counts results served from an earlier
producer. Reports still name the current producer, and the snapshot
`eh estimate portfolio` checkpoint keeps its stricter whole-implementation
fingerprint because its receipts record that fingerprint as measurement identity.

Checkpoint protocol `repository-evidence-checkpoint/1.1.0` additionally binds the
privacy-safe measured repository scope. Protocol
`repository-evidence-checkpoint/1.2.0` also binds the same
`portfolio-estimation-fingerprint/1.0.0` digest as the result cache; earlier
checkpoints bound only the estimator version, so with unchanged pinned heads they
could reuse evidence across an analyzer fix such as Unreal analyzer `0.1.2`.
Checkpoints written by earlier protocols or another fingerprint are misses, while
an upgrade that changes no estimation component still reuses them. The repository
input digest and every report digest are unchanged; only the execution section's
checkpoint protocol names `1.2.0`. Each file is limited to 512 MiB, and
comparison execution records exact checkpoint bytes read and written. Versioned
comparison resources also record candidates, deterministic ledger charge,
selected changes, projected snapshot requests, selection/analysis chunks, and
actual snapshot-analysis requests, observed peak working set, declared queue/
concurrency bounds, and exact rendered bytes against the fixed 512-MiB output
bound. These operational fields do not change EHE or bucket semantics.

Because the default checkpoint name is derived from the exact output path,
changing the output filename also selects a different checkpoint directory. Use
an explicit stable `--checkpoint` path when several output filenames should reuse
the same immutable repository evidence.

Repository shards fail independently. Completed evidence is retained for resume,
the first substantive exception is sanitized and recorded with repository, phase,
optional bucket, digest, and true last-progress timestamp, and remaining
repositories continue. Any failure produces a nonzero exit plus an explicitly
`incomplete` JSON or Markdown artifact at the requested path. Incomplete artifacts
contain no source portfolio, additive series, aggregate EHE, or trend, so a failed
cell can never masquerade as zero or a complete comparison.

Repeated PR selectors use the optional `gh pr view` boundary only under explicit
`--fetch-missing` to resolve a number/URL, immutable provider base-tip/head object
IDs, provider changed-file count, and execution-only acquisition coordinates.
Objects and immutable resolution metadata must already exist in the selected local
database or private managed bare cache by default, where Git resolves the unique
merge base as the reviewed PR comparison base. Invocation-wide `--fetch-missing`
permits repeated PR, PR-manifest, direct-author, and author-manifest provider
selectors to acquire only their required immutable objects. A warm no-flag run is
offline.

A versioned manifest can select PRs from multiple local or provider-identified
repositories and assigns explicit caller repository and row IDs. Each row supplies
`repositoryPath` or `gitHubRepository`. Both are execution-only; relative paths
resolve from the manifest directory and neither locator is copied into the report.
Repository IDs and resolved Git roots map one-to-one so caller labels
cannot combine unrelated repositories or bypass same-repository overlap.

The separate `change-author-period-manifest` v1 contract supplies the input and
privacy boundary for the multi-repository, multi-head author-period selector:

```text
eh change portfolio --author-period-manifest <manifest.json> [options]
```

The executable exposes that spelling together with the complete loader and
repository-scoped union planner. Profile, output, and optional pricing remain
invocation-wide.

The manifest contains one shared interval, timezone, date field, merge policy,
and co-author policy; stable contributor IDs with execution-only aliases; and
stable repository/head IDs with exactly one execution-only local path or GitHub
repository identity and pinned immutable objects. Profile and optional pricing remain invocation-wide CLI options, so they
cannot vary by contributor, repository, or head. A representative public-safe
shape is:

```json
{
  "schemaVersion": "1.0.0",
  "selection": {
    "sinceInclusive": "2026-08-03T00:00:00-04:00",
    "untilExclusive": "2026-08-10T00:00:00-04:00",
    "timeZone": "America/Toronto",
    "dateField": "author",
    "mergePolicy": "exclude",
    "coauthorPolicy": "include",
    "intervalSemantics": "since-inclusive-until-exclusive"
  },
  "contributors": [
    {
      "id": "contributor-a",
      "aliases": ["Contributor A", "contributor-a@example.invalid"]
    }
  ],
  "repositories": [
    {
      "id": "repository-a",
      "gitHubRepository": "example/repository-a",
      "heads": [
        {
          "id": "default",
          "objectId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        }
      ]
    }
  ]
}
```

Public IDs use only letters, digits, `.`, `_`, and `-`, start with a letter or
digit, and are limited to 128 characters. The v1 execution budgets are 256
repositories and 512 distinct heads overall (up to 512 in one repository), 64 contributors, 16
aliases per contributor, and 128 aliases overall. Head reachability uses one
bounded 512-bit propagation walk with a separate deterministic 128-MiB retained
membership ledger (128 bytes plus two bytes per object-ID character and eight
bytes per shared head-ID reference per selected result). Its one-million-commit
walk and 100,000-node frontier bounds remain enforced. Managed acquisition batches
at most 32 refs and 32 negotiation tips per fetch; verified completed heads seed
later negotiation batches without writing refs, and completed batches remain
reusable after failure. No heads are truncated. Each repository has a
deterministic 128-MiB charged exact-candidate ledger and reports its scope in
logical 1,024-candidate chunks. Git may stream more lifetime identity-prefiltered metadata,
but out-of-window matches do not consume the ledger. A 100,000-candidate
per-repository count and the report contract's 640,000 selected-change envelope
remain final circuit breakers after the byte, cache, queue, checkpoint, and output
bounds; neither is an ordinary calendar or presentation limit. An
immutable head object may appear only once within one repository; equal object-ID
text in different repositories remains repository-scoped. The CLI reads at most
one MiB of strict UTF-8 manifest JSON.

Charge policy `author-period-candidate-ledger-charge/1.0.0` uses a conservative
512-byte entry charge, 32 bytes per retained string plus two bytes per character,
32 bytes per retained identity/collection, and eight bytes per collection
reference. It accounts deterministically for commit IDs, parent IDs, author and
committer identities, and parsed co-author identities. This is reproducible
retained-state accounting, not sampled CLR heap usage; the process remains
separately bounded by the fixed caches, queues, and concurrency ceilings.

The comparison report describes each repository session as an internal evidence
shard under `repository-evidence-shards/1.0.0`, but those shards remain one logical
portfolio. All candidates are globally composed before one reconciliation and
bucket allocation. Callers must not partition contributors or heads, join output
files, or add rounded totals. Inputs above 256 repositories remain outside the v1
envelope rather than silently changing semantic boundaries.

Semantic validation rejects duplicate IDs, aliases assigned to several
contributors, empty alias/head sets, repeated repository-local head objects,
non-canonical text, invalid object IDs, unsupported versions, reversed intervals,
over-budget input, and repositories with zero or two execution locators. The
execution adapter resolves relative paths or the private managed-cache entry,
enforces a one-to-one repository-ID/root mapping, verifies every pinned commit,
and rejects missing or unsafe inputs before analysis. Network acquisition requires
`--fetch-missing`; it must not execute target code or write into a target repository.

Canonical non-comparison manifest execution preflights every repository and pinned
commit before Change analysis. Comparison mode instead validates one internal
repository shard at a time so an earlier success can be checkpointed and a later
failure isolated without discarding completed evidence. In both modes, each
repository's pinned heads are passed together into Git's identity-prefiltered walk,
which forms a repository-scoped reachable union and returns each commit object
once. EffortHours streams those records, applies the exact structured identity and
selected timestamp policy record by record, and retains only in-window matches.
A separate topological walk propagates a compact head bitset through shared history
and stops once all selected commits have their complete head reachability. Its
frontier is bounded independently from the charged identity ledger, and the
walk has one-million-visited-commit and 100,000-frontier-entry hard stops.
Contributor, alias, repository, and head input order is canonicalized before
report construction.

The canonical semantic manifest digest sorts repositories, heads, contributors,
and aliases before hashing, so equivalent array reorderings retain one identity.
It binds identity aliases, stable IDs, immutable objects, and shared policy while
deliberately excluding local paths and provider repository identities, so
relocating the same object databases does not change report identity. Only the digest crosses into the
report. A manifest-based report selection keeps the digest, shared policy,
contributor IDs, repository IDs, head IDs, and immutable object IDs. Per-item
attribution can retain contributor match kind and reachable head IDs; raw aliases
and local paths are excluded. The existing direct single-repository `--author`
report remains backward compatible and continues to retain its explicitly
supplied aliases.

Author-period selection streams exact in-window identity candidates into a
deterministically charged 128-MiB ledger per repository and records deterministic
logical 1,024-candidate chunk counts. Git may traverse a larger reachable graph and stream more
lifetime identity-prefiltered records without their consuming retained bytes.
Every exact match inside the requested interval is retained, including a
high-commit closed month; calculation is not split or rejected merely to shorten
the detailed ledger. A budget failure reports a lower-bound in-window count, the
observed charge, the exhausted byte or emergency-count resource, and privacy-safe
direct/co-author counts by requested contributor. It never emits raw aliases or a
truncated result. Successful selection reports the retained total, byte charge,
chunk count, and the same public contributor breakdown.
The exact selector provides:

- exact case-insensitive aliases matching author name, email, or
  `Name <email>`;
- inclusive `--since` and exclusive `--until` instants;
- an explicit timezone for offset-free values, with skipped or ambiguous daylight-
  saving times rejected;
- explicit author-versus-committer date selection;
- merge exclusion by default or explicit first-parent valuation;
- explicit inclusion or exclusion of valid `Co-authored-by` trailers; and
- a pinned reachable-history head.

Identity and time select rows only. They do not enter an effort rule or multiplier.
Git returns only structurally extracted co-author values; commit messages are not
retained in contracts or reports.

### Explicit GitHub-assisted today workflow

Broad provider behavior remains outside estimation rules, but the concrete
today-to-date workflow now justifies one explicit orchestration adapter. As
defined in [`AUTHOR_PERIOD_SCAFFOLDING.md`](AUTHOR_PERIOD_SCAFFOLDING.md), it
resolves current owner default heads and current user-authored open PRs through
fully paginated commit metadata, materializes active repositories only in the
private EffortHours bare cache, applies the effective versioned engineering scope
inside the snapshot/diff pipeline, and builds the unchanged v1 manifest in memory.

`@me` combines the active provider login, authorized verified emails, and explicit
supplemental aliases; it does not read local repositories. Exact Git author/
coauthor/date/merge selection remains authoritative. Reports retain only a
privacy-safe source classification, discovery/scope counts, digests, immutable
objects, and completeness; provider activity never becomes an effort signal.
Ordinary manifest estimation remains host-independent and offline.

## Reconciliation policy

Exact retained rewrites on disjoint pinned heads and bounded, connected retained
commit compositions equivalent to a standalone squash now have the additional
proofs in [HISTORICAL_CHANGE_REPORTS.md](HISTORICAL_CHANGE_REPORTS.md). Proven
standalone representations retain isolated estimates and immutable lineage but
receive zero normalized allocation. Shared-head reintroductions, genuinely new
follow-up work, and unproven similarity retain ordinary normalization. Explicit
native historical ranges include authored merged/closed/open PR history and use
joint contributor allocations; original erased workdays remain unknown.

Every row is first estimated independently through the canonical Change engine
with pricing disabled. The portfolio reconciler then:

1. groups rows by caller-visible repository identity;
2. exposes every immutable base context used by those rows;
3. proves and re-estimates selected author-period final effects when an exact
   immutable endpoint contains all and only those effects; otherwise keeps
   disjoint connected components additive;
4. suppresses exact represented PR patch identities inside one repository,
   including cherry-picked equivalents, but never across repositories;
5. maps non-shared category hours through each work item's cited path evidence and
   in the unproven fallback normalizes each path/category with a maximum while
   preserving independent code, test, and documentation paths;
6. follows selected author commits chronologically, excludes an exact object chain
   that returns a path to its initial state in the fallback, and preserves later
   reintroduction; proven endpoints also exclude discarded partial expansion;
7. represents shared specification, setup, design, validation, and review context
   once inside an overlapping connected component, not globally; and
8. applies an optional rate only after normalized EHE is complete.

Opposing PR effects are not replayed in caller order. They remain represented once
with ordering uncertainty. Interleaved author commits that do not form one exact
object chain remain represented with attribution uncertainty. This is
deterministic structural normalization, not a causal-credit model.

Every row retains its isolated low/expected/high estimate. Repository groups and
the portfolio expose normalized totals, named signed adjustments, and an expected-
hour allocation per row. Deterministic largest-remainder rounding makes allocations
sum exactly to normalized expected EHE. Allocations are audit values, not
reconstructed work hours.

Manifest author-period reports add two exclusive match-set ledgers:

- the contributor ledger groups an item by the exact set of requested contributor
  IDs that matched it; and
- each repository's head ledger groups an item by the exact set of pinned heads
  from which it is reachable.

A singleton group is emitted for every requested contributor and head even when
it is a zero row. A repository summary is likewise emitted for every requested
repository. Exact multi-contributor and multi-head sets become shared groups, so a
direct-author match for one contributor plus a co-author match for another remains
one item and one additive EHE row. The report does not copy the full value into
several contributor totals, infer a percentage split, or treat a singleton match
as proof of sole authorship.

Both ledgers expose low/expected/high normalized effort and reconcile independently
to the same repository and portfolio totals. Expected group effort sums the
existing exact per-item allocation. Low and high use the same expected weights and
deterministic largest-remainder arithmetic inside the repository; only an
expected-zero/high-positive bound uses isolated high as a fallback weight. Every
group retains item IDs, signed isolated-to-normalized delta, repository-group
identity, influencing adjustment IDs, and uncertainty. Contributor and head views
are alternative decompositions and must not be added together.

The default joint contributor values are allocations from the jointly reconciled
repository portfolio, not membership-invariant personal estimates. Adding an
otherwise exclusive contributor can change those normalized allocations when the
new rows change path/category overlap or shared repository context. A zero shared-
contributor-group count means only that no commit matched several requested
identities; it does not mean repository reconciliation was independent. Each
group's `isolatedEffort` remains the stable sum of its canonical row estimates,
while `normalizedEffort`, `reconciliationDelta`, and `adjustmentIds` expose the
context-dependent allocation explicitly.

Comparison mode can project those canonical row estimates with `--normalization
isolated`. It emits one `contributor-isolated` series per requested contributor,
including deterministic zero rows. Its total and buckets sum `isolatedEffort` for
every canonical item that matched that contributor. This makes a contributor's
series invariant when unrelated contributors are added, but a shared item appears
in every matching contributor series. These series therefore do not reconcile to
the portfolio and have `additiveToPortfolio: false`. Joint repository
reconciliation remains the only portfolio total in both modes.

Non-additive summary rows expose direct-author/co-author counts, shared-match
counts, head reachability, uniquely reachable counts, and heads with no unique
selected commit. An entirely empty, complete manifest selection returns a valid zero portfolio
and zero daily cells with the current estimator identity and baseline, without
snapshot analysis. Missing objects and failed discovery remain incomplete and
never become zero estimates. Declared rewrite support rows are charged and
counted as selected evidence rows even when their period allocation is zero.

## Contracts and output

The v1 schema catalog includes:

- `change-author-period-manifest`;
- `change-portfolio-bucket-manifest`;
- `change-portfolio-capacity-manifest`;
- `change-portfolio-comparison-report`;
- `change-portfolio-manifest`;
- `change-portfolio-preflight-report`; and
- `change-portfolio-report`.

Contracts keep selection, immutable base contexts, source Change identity,
observed patch/evidence digests, isolated estimates, normalized categories,
attribution metadata, signed adjustments, exact allocations, aggregate match-set
ledgers, diagnostics, verification, and pricing separate.

The portfolio report schema adds optional manifest-safe author-period selection,
contributor-match, head-reachability, and aggregation members. Existing PR and
direct author-period documents omit them and retain their prior serialization;
saved `change-portfolio/0.1.0` manifest reports without aggregation remain valid.

JSON and Markdown output omit source excerpts and local repository paths. Markdown
shows every selected row, repository group, adjustment, uncertainty, and safety
warning in a visible ledger.

Preflight JSON and Markdown are selection-only operational reports and contain no
EHE. Their 2,000-row threshold is review guidance only: above it, the recommended
time-bucketed Markdown summary may omit per-change detail rows, but the underlying
source portfolio still calculates and globally reconciles every selected change.
The full JSON contract remains available when downstream processing requires the
detailed ledger, subject to the declared rendered-output bound.

The comparison contract embeds the canonical source portfolio and adds canonical
bucket definitions, the selected contributor-normalization view, the one
authoritative portfolio series, optional capacity ratios, and trend statistics.
Portfolio validation uses bounded canonical item-ID indexes, so item-lineage
checks remain linear in row count rather than rescanning a large source ledger.
In joint mode, a requested contributor's additive series contains only its
exclusive exact-match group; multi-contributor matches stay in separate shared
series and are counted once. In isolated mode, each requested contributor gets a
membership-stable, non-additive canonical series and shared items may appear in
several series. The renderer never invents personal percentages. Trend statistics
use expected capacity ratios, OLS over bucket ordinal, and a fixed three-bucket
capacity-weighted rolling ratio.
Ratios are rounded deterministically to six decimal places and trend coefficients
to their documented fixed precision after exact EHE/capacity aggregation.

The trend Markdown includes the immutable input snapshot, partial-period notes,
portfolio and per-contributor Mermaid lines plus a labeled numeric fallback,
overall and contributor tables, a comparison matrix, shared-credit semantics,
calculation validation, and interpretation limits. Those limits explicitly state
that coverage includes only manifest repositories and objects reachable from the
pinned local heads; omitted repositories and unavailable work are invisible. The
findings Markdown includes version/environment boundaries, repository
outcomes, preserved structured failures when available, phase/progress and
resource observations, reuse/data-volume counters, a sanitized command shape,
checkpoint dispositions, repository wall-time baselines, confirmed invariants,
and data-handling notes. It reports only structured facts and does not guess a
cause the analyzer did not establish.

## Verification boundary

Storage-independent fixtures cover:

- disjoint additivity and selector-order independence;
- exact duplicate/cherry-pick suppression and zero duplicate allocation;
- overlapping paths and unresolved order;
- mechanically split sequential edits;
- implementation, tests, and documentation delivered in separate rows;
- shared test/documentation paths without erasing independent implementation;
- exact add/revert chains and later reintroduction;
- standalone deletion remaining represented;
- cross-repository patches remaining additive;
- exact allocation reconciliation and deterministic output;
- direct/co-author multi-match commits represented once in a shared contributor
  group;
- zero contributor/repository/head rows and no-unique-work head diagnostics;
- contributor-group and repository head-group low/expected/high reconciliation;
- author/committer date, interval, alias, co-authorship, merge, and interleaving
  policy; and
- manifest/report schema and customer-safety wording.

The process-level suite verifies offline direct and manifest author-period
commands on temporary Git repositories, immutable selected objects, deterministic
stdout, exact allocation, live phase progress, no source/host paths, and unchanged
worktrees. Separate physical PR acquisition coverage freezes default no-fetch
failure, narrow explicit acquisition, exact-object verification, and unchanged
refs, `FETCH_HEAD`, index, and worktree state.

The first multi-repository author-period release freezes the following regression
matrix. The focused `change/1.3.0` process test covers the composed path; smaller
storage-independent tests retain precise policy and failure boundaries.

| Case | Frozen coverage |
| --- | --- |
| Fully overlapping heads | `AuthorPeriodManifestBenchmarkFreezesRegressionAndReuseMatrix` |
| Shared ancestry plus unique commits | `OneTopologicalWalkMapsSharedAndUniqueCommitsToEveryHead` and the process matrix |
| Default/open-head overlap | `AuthorPeriodManifestBenchmarkFreezesRegressionAndReuseMatrix` |
| Equal object-ID text in two repositories | `PortfolioCandidateBatchScopesEqualObjectsAndBoundsRepositoryConcurrency` and the process matrix |
| Direct-author plus co-author multi-match | `OneCommitRetainsEveryContributorMatchWithoutMultiplication` and the process matrix |
| Zero contributor/repository/head rows | `MatchSetGroupsKeepSharedEffortOnceAndPreserveZeroRows` and the process matrix |
| Offset and daylight-saving boundaries | `OffsetFreeDaylightSavingGapsAndAmbiguitiesRequireExplicitOffsets` |
| Merge inclusion/exclusion parity | `CommitterDateMergeAndCoauthorPoliciesAreExplicit` |
| Repository/head/contributor/alias reorder invariance | `DigestIsInvariantToContributorRepositoryHeadAndAliasOrder` and the process matrix |
| Exact disjoint manual baseline at all range points | `MatchSetGroupsKeepSharedEffortOnceAndPreserveZeroRows` and the process matrix |
| No local paths, raw aliases, or source excerpts | `ReportSelectionContainsStableIdsAndObjectsButNoPathsOrAliases` and the process matrix |
| High-commit closed month | `DefaultBudgetRetainsMoreThanTenThousandExactCandidatesInChunks`, `MoreThanTenThousandChangesReconcileAndRenderOneDeterministicSummary`, and the explicit v1.5.0 benchmark mode |
| Lifetime identity matches outside interval do not consume the ledger | `OutOfWindowLifetimeMatchesDoNotConsumeTheCandidateLimit` |
| Exact resource failure and privacy-safe contributor breakdown | `EmergencyCircuitBreakerReportsObservedCountAndPublicContributorBreakdown` and `CandidateLedgerStopsAtTheDeclaredByteBudgetWithoutTruncation` |
| Agent-readable selection scope without EHE analysis | `ManifestPreflightMeasuresSelectionWithoutSnapshotAnalysis` and `AuthorManifestPreflightRecommendsOneCheckpointedSummaryWithoutAnalyzing` |
| Stable isolated contributor series and non-additive shared matches | `IsolatedContributorSeriesStayStableAcrossManifestMembership` |
| Sibling repository paths | `AuthorPeriodManifestAcceptsSiblingRepositoryFromManifestInsideWorktree` |
| Missing object, cancellation, input limits, and safety caps | `AuthorPeriodManifestPreflightFailuresDoNotLeakPathsOrAliases`, `PortfolioCandidateCancellationDisposesRepositorySessionBeforeOpeningSnapshots`, `CancelledManifestCommandEmitsPrivacySafeLastPhaseProgress`, `ManifestContractIsVersionedBoundedAndRejectsDuplicateIds`, and `CandidateLedgerStopsAtTheDeclaredByteBudgetWithoutTruncation` |

Timing and sampled-memory fields from the process matrix are observations. CI does
not pass or fail on them; it gates the semantic, privacy, reuse, boundedness, and
unchanged-target assertions above. The exact measurement protocol and controlled
before/after table live in `BENCHMARKS.md`.

Git portfolios additionally use complete admitted normalization context and immutable-
inventory reuse rules in `CHANGE_ESTIMATION.md`. Identity and time still select
rows only; neither the candidate count nor the size of the reachable graph enters
an effort rule.

`change-portfolio/0.2.5` keeps one invocation-scoped execution context per local
repository. Candidate plans are grouped by canonical repository root and
scheduled with at most two repository sessions active at once. Within each
repository, a deterministic 16-row delta-prime chunk feeds one ordered snapshot
producer and four row consumers, allowing the next immutable snapshot pair to be
opened while earlier pairs are analyzed. Common scanning also enqueues discovered
paths while bounded workers read and inspect earlier files; a process-wide read
budget bounds buffered content across snapshots. All repository sessions share
separate process-wide budgets: at most eight Git tree readers for object-store I/O
and at most 24 visible logical processors for common file inspection,
.NET/JavaScript semantic parsing, and thread-safe seed estimation; unmarked custom
estimators remain serialized. The two work classes may overlap through the bounded
snapshot pipeline, so an I/O wait does not reserve a managed CPU slot. Results are
restored to canonical path order before aggregation, and immutable file/snapshot
requests are single-flight. The repository context owns one lazy
`git cat-file --batch` content reader, one lazy `git cat-file --batch-check`
metadata reader, a 64-MiB blob cache that admits no single blob above 1 MiB,
16,384 retained object lengths, 10,000 structurally shared immutable snapshot
inventories across at most 16 full-tree root lineages, 10,000 remembered first
parents, a 16-entry snapshot-analysis LRU, and an 8,192-entry historical immutable file-
analysis artifact cache with deterministic key-ranked retention. Current file/stage
slots additionally have a 65,536-entry/512-MiB serialized-size charge bound, as
defined in `CHANGE_ESTIMATION.md`; obsolete slot versions are replaced and exact
immutable keys remain mandatory. The artifact
cache retains only analyzer-versioned, content-addressed common scanned-file
facts, .NET/JavaScript per-file results, and exact .NET project-context models and
facts. Project-context reuse additionally requires matching immutable descriptor
object IDs and a matching full repository path-set identity; a path-set or
descriptor change invalidates the entry, and providers without that proof retain
cold analysis. Source text, keys, and local paths never enter a report. Its entry
bound permits an intentional
memory-for-latency tradeoff without making memory unbounded. A separate first-parent lineage cache retains at most eight states and 16 MiB
of charged decoded-text/local-result storage per repository. It can reuse exact evidence when a scope is unchanged
or when one unique maintained C# body has a syntax-clean, same-size numeric-token
edit. A second bounded proof accepts at most 64-KiB bodies with exactly unchanged
common and local Roslyn evidence under the same immutable project context; both
body digests remain globally unique. The complete proof and fallback boundaries
are specified in [CHANGE_ESTIMATION.md](CHANGE_ESTIMATION.md). Every unproven
case uses full analysis. Inventory derivation
retains the existing 1,024-changed-path and 16,000-path-character fallback
boundaries. Before row analysis, eligible non-merge first-parent deltas and changed
blob sizes are read with one `diff-tree --stdin` and one `cat-file --batch-check`
process per repository rather than two Git processes per selected change. The
diff batch always emits one explicit commit frame, including a zero-path frame for
a valid empty commit; absence of that frame remains a missing-object failure. Each
batch output is capped at 64 MiB; exceeding it uses the existing row fallback.
Roots, merges, custom snapshot providers, oversized deltas, and missing cached
parents retain the exact existing fallback. Full-tree enumeration asks `ls-tree`
only for path, mode, and immutable object identity; unchanged blob lengths are
resolved only when admitted analysis requests them. The object-storage layout is
read once per repository session. Packed stores and stores with fewer than 1,024
loose objects use one exact recursive reader. Larger loose stores with at least
128 disjoint shallow tree paths are deterministically partitioned across at most
four recursive readers per tree and eight readers process-wide; smaller or
command-line-oversized shapes retain the exact single-reader fallback. Cached
inventories retain
their persistent content index, canonical Merkle source digest, object-ID set,
and already-read first-parent diff so repeated scopes and Change evidence do not
rebuild complete tree maps. Each context is disposed after its repository,
including cancellation and failures.
Optional parent-derived snapshot and C# evidence is reused only after that parent
analysis has completed; optional reuse never waits on another in-flight lineage.
Within each row the base analysis precedes the head analysis, retaining direct
base-to-head reuse while preventing overlapping row lineages from forming a
circular wait. Consecutive rows normally overlap through the same bounded workers
and exact snapshot single-flight cache. Only a bounded same-size C# equivalent-
local-analysis scheduling hint waits for the earlier queued row to finish so its
optional evidence derivation can be used. The hint cannot authorize reuse; every
ordinary proof still applies, without recursive ancestor waits. A producer or
consumer failure cancels further preparation, drains unclaimed snapshot pairs,
and reports the first substantive failure rather than a secondary cancellation or
channel-closure exception.
The two-session maximum deliberately spends bounded additional memory to overlap
independent Git/tree work and reduce wall time; it does not make caches or
repository concurrency unbounded.

The CLI and Change benchmark executables request .NET server garbage collection.
Closed-month portfolios retain many immutable analysis artifacts and allocate
heavily enough that parallel collection materially reduces elapsed time. This is
a bounded memory-for-latency choice, not permission to expand the repository,
cache, read-buffer, or queue limits above. It does not change report semantics.

This scheduling contract removes avoidable phase barriers; it does not promise
near-linear core scaling. Protocol `change/1.11.0` retains the storage-aware
heterogeneous scheduler and diagnostics from 1.10.0 and adds the bounded exact
evidence-lineage optimization above. On the 1.10.0
prepared loose-object fixture, tree-read elapsed improves from 0.697 to 0.368
seconds and whole-command wall time from 3.305 to 2.907 seconds at 12 requested
workers, with an unchanged semantic digest. One to eight active tree readers
improves that isolated path by 3.28x; the requested 12-worker result is only 3.25x
and whole-command one-to-twelve speedup is 1.10x. That approximately three-second
fixture diagnoses tree scheduling but is too short to establish whole-command
core scaling.

The longer prepared checkpoint contains two repositories, eight heads, 512
selected changes, 1,024 snapshot requests, and 210,147,148 unique blob bytes.
Across three fresh-process measurements per point, server-GC median wall time is
16.744 seconds at one admitted worker, 12.799 at two, 11.943 at four, 11.464 at
six, 11.399 at eight, and 11.540 at twelve. The best measured speedup is therefore
1.47x at eight workers, followed by a plateau. At twelve workers, enabling server
GC lowers the workstation-GC median from 17.374 to 11.540 seconds while median
sampled peak working set rises from 608.92 to 754.63 MiB. Every run retains the
same estimate-semantic digest. A controlled attempt to widen the fixed four row
consumers per repository to six made both time and memory worse, so the fixed
bound remains four. General logarithmic core scaling is unresolved. Reaching a
configured maximum proves only admission; performance claims use repeated CPU and
wall observations, and CI never gates on those timings.

On that same longer fixture at eight workers, three fresh 1.11.0 processes have a
6.279-second median versus the 11.399-second 1.10.0 median (`1.82x` faster).
Full repository-estimate invocations fall from 516 to 13 and immutable analysis-
artifact requests from 42,828 to 1,079. Managed allocation falls 49.8% and sampled
peak working set falls 19.5%. All new runs have identical report bytes, and the
estimate-semantic digest is unchanged across protocols. The fixture deliberately
changes one same-size numeric literal per commit; these numbers establish that
specific lineage optimization, not general repository shapes, field latency, or
core scaling. Issue #182 was later closed as not planned without establishing a
broader performance claim.

A separate prepared structural-identifier checkpoint forces full Roslyn analysis
while repeating 80 immutable .NET project-context files per repository across 260
unique snapshot analyses. Across three fresh processes per revision at eight
workers, exact project-context reuse lowers median wall time from 12.261 to 11.166
seconds (8.9%), managed CPU from 47.188 to 41.891 seconds (11.2%), allocation from
8,889.73 to 6,633.30 MiB (25.4%), sampled peak working set from 881.44 to 755.51
MiB (14.3%), and Git blob requests from 22,504 to 1,606 (92.9%). Four bounded
project-context artifacts receive 516 exact hits. The estimate-semantic digest is
unchanged and repeated optimized report bytes are identical. This removes one
measured allocation-heavy redundancy; unique structural C# bodies still require
full analysis. The remaining general-latency and scaling work in issue #182 was
later closed as not planned.

The per-commit result cache was measured on a private 20-repository,
6,943-commit independent-day calendar manifest (one contributor, about eight
months), one Windows workstation, single runs. An uncached run took 562 seconds.
After a cold checkpointed run over the same heads with the window ending about 11
hours earlier (667 seconds including cache writes), the full-window rerun found
140 new commits, among them a newly added repository, served 6,803 commit and 245
of 249 final-delta results from 122 MB of compressed entries, and finished in 92
seconds (6.1x faster than uncached). Its report was identical to the uncached
report apart from the operational `execution` section, including the semantic
digest. The remaining time is planning, repository-checkpoint I/O, cache reads,
and the new commits.

Snapshot analysis is keyed by repository, canonical immutable-inventory digest,
and complete admitted normalization-policy identity. Reused evidence is rebound
to the requesting pair's changed/unchanged-context and inventory counts before
report construction. The complete context is the canonical independent Change
input as well as the portfolio row input; portfolio execution cannot substitute
an arbitrary broader or narrower context to increase cache hits. Equal immutable
trees under the same admission policy reuse their scan across different commits.
The earlier exact changed-mask measurements remain historical checkpoints.
Endpoint normalization uses a separate bounded stage namespace; reuse counters
sum observed requests and cache-local unique keys across the row and endpoint
stages, rather than claiming global distinct object counts across both caches.

Report diagnostic `FB5325` records deterministic, privacy-safe request/hit,
unique-key, revisit-miss, byte, eviction, retention, and batched-inventory counts
for snapshot, inventory, file-analysis-artifact, Git-blob, and object-metadata
reuse without paths, aliases, source, or timings. Direct and
manifest author-period runs announce each active phase on stderr before it begins,
emit processed/total and cache counters every 16 estimated rows, then write
elapsed phase summaries after successful output. Cancellation emits the last
phase, elapsed time, processed/remaining units, cache counters, current working
set, and highest observed working set without paths or aliases. Direct runs report
head validation, history union, selection, snapshot/diff construction, static
analysis, reconciliation, and rendering. Manifest runs additionally report
manifest validation and contributor/head allocation. Durations and sampled memory
are operational telemetry, not effort inputs or ordinary CI gates. The canonical
`change-portfolio-report` continues to exclude them. A comparison report
deliberately includes them in its execution section so a saved findings report can
identify a stalled phase, while its `verification.semanticDigest` excludes all
timings and resource samples. Aggregate phase time can exceed wall time when two
repository sessions overlap.

Manifest paths resolve against the manifest directory and may point to any local
Git repository the process can read, including a sibling. Validation opens the
specified repository rather than imposing containment beneath another worktree.
The bounded `--workspace` catalog treats a malformed `.git` marker as not being a
repository and continues through its children without traversing the marker
itself, so unrelated stale markers cannot abort or hide a valid checkout.
Unknown unreadable-path failures remain sanitized, so an operating-system,
sandbox, or process-permission denial does not disclose the rejected local path or
raw Git stderr. Known Git categories retain a privacy-safe actionable cause. In
particular, dubious ownership reports identify Git's `safe.directory` rejection
without copying the path; automation can admit only the intended repositories for
one process with `GIT_CONFIG_COUNT`, `GIT_CONFIG_KEY_n=safe.directory`, and matching
`GIT_CONFIG_VALUE_n` variables instead of changing global Git configuration.

Author-date selection intentionally does not pass a date cutoff to Git history
traversal. Git revision date pruning uses the commit/committer timestamp, while an
author timestamp may differ arbitrarily and need not be monotonic through the
graph. Applying that cutoff to `--date-field author` could silently omit valid
commits. EffortHours instead streams Git's identity-prefiltered metadata and
applies the exact selected timestamp, timezone, merge, and co-author rules locally
before retaining the bounded in-window ledger. A separate committer-only traversal
shortcut remains deferred until measurements justify the extra policy path.

## Safety and limitations

- Ordinary `scan` and repository `estimate` remain history-free. Only an explicit
  author-period selector reads bounded identity, timestamp, parent, and co-author
  metadata.
- Exact patch and bounded retained-composition proofs do not provide general
  semantic-clone, altered rebase/squash, or conflict-resolution equivalence.
- Mechanically split work on distinct paths with no structural overlap stays
  additive in the unproven fallback. An exact joint endpoint can share canonical
  repository context across those paths. Filenames, timestamps, and contributor
  identity do not invent shared feature identity.
- Pair work, reviews, requirements, design, mentoring, incidents, debugging,
  coordination, and work committed under another identity cannot be recovered as
  individual credit from repository history.
- Cross-repository totals are additive after independent per-repository
  normalization. Similar-looking work in different repositories is never silently
  deduplicated.
- Portfolio aggregation does not widen Change model admission.
- Ranking, grading, performance-review scoring, and compensation workflows are
  deliberately unsupported.

Future evidence may justify reviewed public portfolio examples, broader semantic
equivalence, cross-platform concurrency repetition, larger public monorepository
shapes, and universal regression thresholds. Any extension must preserve the
selector-only identity boundary and explicit uncertainty.

## Independent local-day normalization

`--bucket independent-day` and `eh calendar` normalize selected changes separately
for each local date and repository, then sum the independent groups. This uses
`independent-local-day-change/1.1.0`, joint contributor allocation within each day,
and at most 512 daily buckets. Selection, immutable analysis, bounded sessions,
and checkpoint reuse still run as one batch. Adding another date cannot alter
an existing day's low/expected/high effort, project cells, or category ledger.
The optional `dailyNormalization` source field records timezone, day groups,
base contexts, categories, and adjustment lineage. Semantic digests bind this
policy and ledger; JSON schema and contract validation reject inconsistent sums.

Existing calendar-day/week/month/custom modes retain joint interval allocation.
Independent-day reports require calendar-day geometry and reject isolated
contributor normalization. Complete no-match dates remain zero. Author/committer,
merge, coauthor, and immutable-head policies remain explicit selection inputs.
Daily Change represents normalized selected deltas, not replacement-stock growth.
Stock remains the separate native snapshot daily series with signed differences.
No equality with stock is asserted. Commit-partition invariance requires the exact
selected endpoint proof described below.

## Exact selected final effects

`selected-final-delta/1.1.0` first applies retained rewrite/composition suppression,
then verifies that each suppression preserves the complete raw patch, including
excluded and mechanical paths. A represented-only match with different excluded
changes cannot establish an endpoint. Moved paths become removal and addition.

The initial proof retains exact chronological blob-state composition. When that
fails, a bounded per-path graph accepts only one acyclic blob-state chain with
unique incoming/outgoing transitions and no disconnected states. A first-parent
merge transition can repeat an exact retained non-merge path chain; it is removed
only after matching both blob boundaries. Repeated non-merge edges, competing
branches, disconnected states, and cycles fail this graph proof. Ordinary exact
chronological reversal remains supported. Dates, authors, and graph sizes remain
selection/proof metadata and do not enter work budgets. No causal replay or general semantic merge equivalence is claimed.

The chronological anchor pair is tried first. Alternate anchors must be selected
comparison graph boundaries: bases not present as selected heads, and heads not
present as selected bases. At most eight distinct bases and eight heads are
searched (64 inventory comparisons); larger sets try the original pair only.
Every accepted pair must match all composed initial/final states in its complete
admitted inventories, contain no extra changed path, and preserve supported modes.
Links, submodules, mode changes, omitted work, more than 16,384 composed paths,
or the one-million-transition graph bound retain conservative normalization.

`FB5337` records rejection codes `composition-unproven`, `inventory-mismatch`,
`unsupported-mode`, `suppressed-raw-mismatch`, or `anchor-bound`, the selected-input
digest, and a SHA-256 path digest when a rejecting path is established. It emits
no source paths, aliases, or bodies. The path digest lets an authorized consumer
correlate a rejecting path with local evidence. Rejections persist in checkpoints.
The versioned proof and current Change identity invalidate prior receipts,
including prior runs without a proven endpoint.

A successful proof invokes the canonical Change engine once on that immutable
pair. Its low/expected/high category ledger replaces the intermediate maxima for
that repository group. Isolated rows and suppression lineage remain intact;
expected allocations reconcile exactly using existing deterministic weights.
A named interaction adjustment explains the canonical endpoint replacement.
Diagnostic `FB5336` records the policy, repository ID, selected count, immutable
anchors, canonical-input digest, raw-final-delta digest, and source-report digest.
It contains no paths, aliases, or source. Digests bind the execution receipt to
the selected reports, profile, attribution, and immutable endpoints.

Independent local-day execution applies this proof separately inside each local
date/repository group. Work across a date boundary is deliberately valued in each
date's own endpoint context; a longer interval cannot change an earlier date.
Joint interval execution may instead prove one larger endpoint. Exact partition
invariance applies within a proven group, not across independent dates or an
unproven selection. Signed replacement stock remains a separate measurement.

Endpoint construction and scans run sequentially by repository under the existing
bounded readers, 16-entry analysis cache, 8,192 file-artifact bound, and fixed
CPU/read-buffer limits. Measured operation counters include the additional stage;
preflight's projected requests continue to describe canonical selected rows.
Failures propagate through the repository shard and never publish a partial
aggregate. Checkpoints persist digest-bound endpoint receipts and bind joint
versus independent-day grouping in addition to selection/admission/model identity.
Changing presentation geometry within one grouping policy still reuses evidence.
Changing grouping policy requires a different checkpoint. Old daily v1.0.0 reports
remain schema-valid; newly generated reports use v1.1.0. Frozen artifacts are not
rewritten, and no model-admission or numerical-calibration claim changes.

## Capability lineage revision (0.6.2)

Portfolio 0.6.2 composes Change 0.21.2's exact capability path binding and test-only
source exclusion. Exact selected endpoint proof 1.1.0, independent-local-day 1.1.0,
full admitted context, contributor allocation, and resource limits remain in force.
Estimator-bound checkpoints invalidate earlier receipts rather than reusing their
old numerical/categorical budgets. Geometry changes within the same independent
policy retain exact semantics. See [REMAINING_BUDGET_REVIEW.md](REMAINING_BUDGET_REVIEW.md).

## Rust evidence revision (0.6.3)

Portfolio 0.6.3 composes Change 0.21.3 and Rust analyzer 0.1.1 synchronization
qualification. Receipt identities invalidate prior evidence; selected endpoints,
independent-day policy 1.1.0, allocation, and complete context are unchanged.
The [overlap review](REMAINING_OVERLAP_REVIEW.md) records both changed stock operands
and Change totals without treating equality as a calibration target.

## Complete-context performance boundary

The bounded current-artifact working set and identity-before-length paths in
`CHANGE_ESTIMATION.md` apply to ordinary Change, ranges, author-period portfolios,
and their canonical endpoint stages. They do not narrow normalization, split a
joint portfolio, or turn historical activity into effort. `FB5325` additionally
records maximum observed current slots and charged bytes per repository and the
fixed retention bounds. Charged bytes are a size proxy; sampled working set
remains the separate observed process-memory measurement. Cold scans, global
normalization/ownership, and seed estimation remain necessary for unique trees.
Persistent Change artifacts and provider-discovery filtering are separate work.

Small, regular first-parent deltas of at most eight C#/TypeScript/TSX/SQL bodies
may wait for their immediate parent's completed immutable evidence. Numeric-shape
hints affect scheduling only; the complete evidence proof remains mandatory.
Dependents are released after base/head evidence is ready, allowing the parent's
remaining normalization and reconciliation to overlap under the same four-worker
bound. Larger or unproven edits keep ordinary overlap. Failure cancellation and
canonical result order remain unchanged. Exact local, stock and capability reuse
boundaries are defined in `CHANGE_ESTIMATION.md`.


## Declared rewrite event attribution

Portfolio 0.6.4 adds the optional, versioned `rewriteEvents` pairing described in
[Rewrite event attribution](REWRITE_EVENT_ATTRIBUTION.md). It binds immutable
before/after commits and their first-parent upstream bases. Joint reconciliation
still determines the total. The pair budget preserves the original baseline first
and dates only its retained remainder at the caller-declared event instant.
Out-of-window pair members are bounded, identity-matched support evidence with
zero allocation; this prevents charging the original feature again in an event-only
period. Full-interval category and effort totals do not change. This does not
establish actual labor or recover unobserved intermediate commits.

Offline `--author-period-manifest --scope engineering` now uses the same effective
engineering path admission as native reports, including repository overrides. A local locator may supply execution-only
`scopeRepository: "owner/repository"` to select those overrides; provider locators
already identify the repository. This identity binds the manifest/checkpoint
digest but is absent from public report text. Comparison JSON exposes its digest and selected/admitted/scope-empty counts
without implying provider discovery. Scope digest binds checkpoints and endpoint
analysis as well as the source rows. Ordinary manifest execution remains offline;
missing provider-located objects require the existing explicit acquisition opt-in.

## Reviewed path exclusion

An author-period manifest repository may declare
`exclude: ["Content/Pack/**", ...]`: 1 to 256 unique repository-relative globs
under `repository-path-exclusion/1.0.0`, with the snapshot-area selector
semantics (relative paths/directories, `*`, `**`, `?`). Absolute paths, `..`,
`.`, empty segments, backslashes, character classes, `!`, and globs that match
every path (`**`, `**/*`) are rejected before execution. Exclusion is admission:
excluded paths never enter a change's changed/context/representative scope, the
complete-normalization population, final deltas, endpoint proofs, or a day. It
composes with `--scope engineering` (a path must pass both); without scope it is
the only admission. Repositories without `exclude` keep no admission and every
previous digest, checkpoint, and cache key. A configured list binds the
manifest digest (sorted, so authored order is irrelevant), the repository
checkpoint input digest, the admission digest, and therefore the per-commit
result cache; changing it invalidates exactly that repository. If a pinned head
admits no file the run fails rather than estimating zero. Globs are execution
inputs like paths: they never appear in comparison reports. `exclude` cannot yet
be combined with `rewriteEvents` or `replayEvents`, whose reviews use their own
scope admission.

```json
{ "id": "example", "repositoryPath": "...", "heads": [...],
  "exclude": ["Content/Market/Character/**", "Content/Template/**"] }
```

A pull-request manifest item (`eh change portfolio --manifest`) accepts the same
`exclude` list with the same validation, so a whole PR can be priced without its
generated output or media. Exclusion is applied as admission before the item's
base, head, and final delta are analyzed; it composes with `--scope engineering`.
The sorted list binds the item's admission digest and therefore its evidence
digest. Each excluded item reports `pathExclusion` with the policy, the exclusion
digest, and the number of head files kept out; the Markdown report states how many
items used an exclusion. Globs never appear in reports. If the head admits no
file, the item fails rather than estimating zero.

```json
{ "id": "example-pr", "repositoryId": "example", "pullRequest": "42",
  "gitHubRepository": "owner/repo", "exclude": ["web/pkg/**", "assets/audio/**"] }
```

## Explicit external workday projection

A maintainer-authorized opt-in `eh change allocate-days` surface consumes a
complete joint single-contributor calendar-day comparison and digest-bound
external declarations. [WORKDAY_ALLOCATION.md](WORKDAY_ALLOCATION.md) defines
`equal-declared-days/1.0.0`: exact category/range conservation, preserved reference
capacity, visibly allocated output and unresolved original workdays. It reads
saved artifacts only and never changes estimator priors, logged time entries,
shared-credit policy, or the experimental/uncalibrated boundary. Native provider
coverage restrictions and acquisition limits are governed by
[HISTORICAL_CHANGE_REPORTS.md](HISTORICAL_CHANGE_REPORTS.md).

## External work-record discrepancy review

[WORKDAY_REVIEW.md](WORKDAY_REVIEW.md) defines the separate offline `eh change
review-days` diagnostic. Blank retained dates, missing implementation records,
mixed entries and mismatched repository relationships stay unresolved. Optional
explicit entry allocations conserve the rounded daily expected EHE/8 multiplier;
logged durations never set weights, and no external entries are overwritten.

## Separate immutable replay range review

[REWRITE_REPLAY_REVIEW.md](REWRITE_REPLAY_REVIEW.md) governs the opt-in offline
`eh change review-rewrite` command and `immutable-replay-review/1.0.0`. Original,
upstream, retained feature, declared replay and novel retained delta are separate
canonical non-additive comparisons, with exact path proof and caller-declared
conflict/date provenance. Multi-commit, squashed and copied endpoints need no
single-commit mapping. Missing evidence stays unresolved. This review does not
alter source priors, joint portfolio totals or the existing single-commit daily
allocation policy; the novel delta must never be added again to a portfolio.

## Safe historical refresh planning

The offline [historical note refresh plan](HISTORICAL_NOTE_REFRESH.md) preserves
original entry snapshots, creates one idempotent managed annotation, and keeps
note/EHE permissions and locked/invoiced states separate. It never edits entries.
Retained reviews expose `attributionCompleteness`; missing declared dates/baselines
block retained-date entry allocation with `unresolved-event-attribution`. Execution completion
and retained zero values do not certify original workdays or zero labor.

An explicit declared-workday review can bridge approved external record dates into
review/refresh projections without altering canonical retained selection or EHE.
It preserves original source-date values and unresolved history/event warnings,
requires exact complete source/declaration/record bindings, and conserves its
separate period-rounded entry multiplier. See [WORKDAY_REVIEW.md](WORKDAY_REVIEW.md).

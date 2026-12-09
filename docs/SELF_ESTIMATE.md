# EffortHours repository self-estimate

On 2026-12-09, EffortHours estimated **6,015.00 Equivalent Human Effort (EHE)
hours** to recreate the functional and quality state of its own repository.
At an explicit rate of **$160 USD/hour**, the expected replacement cost was
**$962,400 USD**.

| Measure | Low | Expected | High |
| --- | ---: | ---: | ---: |
| Equivalent Human Effort (hours) | 3,153.25 | 6,015.00 | 10,882.75 |
| Equivalent Replacement Cost (USD) | $504,520 | $962,400 | $1,741,240 |

The `implementation` profile assumes detailed requirements and designs are
supplied and includes technical design and implementation decisions. The modeled
worker is one competent senior contractor new to the business domain and working
without AI. The estimate covers the whole checked-in repository, including tests,
documentation, benchmarks, calibration fixtures, and developer tooling. Work
items scoped to `calibration/` account for 898.50 expected hours.

The estimator is **experimental and uncalibrated**. The low and high figures
are planning bounds. EHE describes replacement effort independently of actual
labor, compensation, and billing. This was a static analysis with an assumed
working state and assumed passing tests.

## Expected effort by category

| Category | Expected EHE hours |
| --- | ---: |
| Specification and domain learning | 72.25 |
| Repository and solution setup | 252.25 |
| Architecture and technical design | 343.75 |
| Production implementation | 3,514.25 |
| UI implementation and UX decisions | 29.25 |
| Data modeling, persistence, and migrations | 17.75 |
| External integrations and protocols | 58.50 |
| Unit testing | 303.75 |
| Integration, contract, and component testing | 71.50 |
| End-to-end and UI testing | 675.25 |
| Manual validation, debugging, and hardening | 175.00 |
| Documentation | 125.25 |
| Build configuration and developer tooling | 49.25 |
| CI/CD and infrastructure as code | 52.50 |
| Security and accessibility | 69.25 |
| Packaging, deployment, and release artifacts | 86.25 |
| Self-review and system integration | 119.00 |
| **Total** | **6,015.00** |

## Reproduction

- Analyzed `main` revision `e0d06f679a4449e2c57612705545b83fb37a3ee0`.
- CLI `0.10.0-alpha.46+27f8c2571ff209fd493d5aa1599375f66e73edf7`, estimator
  `seed-rules/0.4.0`, and canonical report schema `1.0.0`.
- Source digest `sha256:6df02b4d8f2f7b4f1cff1c5ae11efb8eea03e9440ffe02a9324802d2fedc7f6d`.

Use `EffortHours.Tool` version `0.10.0-alpha.46` and run these commands from a
directory where `repository` and `estimate-report.json` can be created. Git
prepares the pinned checkout. Both `eh` commands then operate locally.

```text
git clone --config core.autocrlf=false --no-checkout https://github.com/VictorZakharov/efforthours.git repository
git -C repository switch --detach e0d06f679a4449e2c57612705545b83fb37a3ee0
eh estimate ./repository --profile implementation --hourly-rate 160 --currency USD --format json --output ./estimate-report.json
eh report ./estimate-report.json --view category --format markdown
```

Two runs produced byte-identical reports. The report passed canonical schema
validation, and both the category and work-item totals reconcile to all three
effort bounds. Each cost is the corresponding effort bound multiplied by $160.

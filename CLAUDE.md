# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

The solution is `src/Sanitiser.sln`; run commands from the repo root.

- Build everything: `dotnet build src/Sanitiser.sln -c Release`
- Run all tests: `dotnet test src/Sanitiser.Tests/Sanitiser.Tests.csproj -c Release`
- Run a subset of tests: add `--filter "FullyQualifiedName~EmailHelperTests"` (or `~Integration` for the integration tests only)
- Pack the NuGet packages: `dotnet pack src/Sanitiser/Sanitiser.csproj -c Release`
- Run a test site: `dotnet run --project src/Sanitiser.TestSite.V17 -c Release` (or `.V13`). Set `ASPNETCORE_ENVIRONMENT=Development`, otherwise the production guard skips sanitisation.
- End-to-end smoke tests: `cd e2e && npm ci && npx playwright install chromium && npm test`
- Code style / inspections (the same checks Rider reports, driven by `src/.editorconfig`):
  - Quick, Roslyn only: `dotnet build src/Sanitiser.sln -c Release -p:EnforceCodeStyleInBuild=true --no-incremental` and look for `IDE*` warnings.
  - Full Rider/ReSharper inspections: `dotnet tool restore`, build in Release, then
    `dotnet jb inspectcode src/Sanitiser.sln --output=<report>.xml --format=Xml --severity=WARNING --no-build --properties:Configuration=Release`
    (`jb` is pinned in `.config/dotnet-tools.json`; write the report outside the repo). Ignore items under
    `Sanitiser.TestSite.*` Razor views, which are analyser noise. `dotnet jb cleanupcode` can auto-fix some.
    After editing `src/.editorconfig`, pass `--caches-home=<fresh dir>`: Rider caches settings per file, so unchanged
    files otherwise report stale results. Rider only honours `resharper_*_highlighting` severity changes for some rules
    (`none` works everywhere, but promoting hint-level style rules such as `InvertIf` to `warning` has no effect), so
    the CI gate cannot guard those.

Tests use xUnit + NSubstitute. Integration tests run against a real SQLite database.

## Architecture

Sanitiser removes or anonymises personal data from an Umbraco site on startup (for privacy in non-production
environments). It is a family of NuGet packages under `src/`:

- **Sanitiser.Core** — the extension point and orchestration: `ISanitiser`, `SanitizationService`, the
  `SanitisersCollection(Builder)`, `SanitiserComposer`, `SanitiserOptions`, `SanitiserDbContext`, the
  `IPersonalDataReplacer` abstraction + template implementation, and the `DatabaseTableSanitiser` /
  `DirectorySanitiser` abstract base classes.
- **Sanitiser** (`src/Sanitiser`, package `Umbraco.Community.Sanitiser`) — the main package: contains the
  built-in User and Member sanitisers (+ their options and composers) and depends on Core. This is what most
  sites install.
- **Sanitiser.Faker / Sanitiser.AI** — optional replacer packages (Bogus / Umbraco AI) that depend on Core.
  Opt-in. Only one replacer can be active at a time.
- **Sanitiser.Forms** — optional *strategy* package (not a replacer) that deletes Umbraco Forms submissions
  (the `UFRecord*` tables, via Core's `SanitiserDbContext`) and their uploaded files. Depends on Core +
  `Umbraco.Forms.Core`; install only on sites that use Umbraco Forms. It was merged in from a separate
  repository with history preserved.

### Multi-targeting (important)

A single package version supports several Umbraco majors via per-target-framework dependencies in
`Sanitiser.Core.csproj`:

- `net8.0` → Umbraco 13 (`[13.0.0,14)`)
- `net9.0` → Umbraco 15/16 (`[15.0.0,17)`)
- `net10.0` → Umbraco 17/18 (`[17.0.0,19)`)

`Sanitiser.AI` is `net10.0`-only (Umbraco 17.4+/18), because Umbraco.AI only ships there. `Sanitiser.Forms`
references `Umbraco.Forms.Core` per-TFM as well (Forms 13/16/17/18 — Forms skipped 14/15, so the `net9.0`
target pins the CMS floor to 16 via a `VersionOverride` to match Forms 16). Package versions are centralised in
`src/Directory.Packages.props`. Code that calls Umbraco APIs must compile against the *floor* of each range,
and those APIs differ across majors — e.g. `SanitiserComposer` uses `#if NET10_0_OR_GREATER` around
`AddUmbracoDbContext` because the older overload was removed in Umbraco 18. Verify API availability across
floors before using it.

### Runtime flow

`SanitiserComposer` registers the service, the DbContext, the default `TemplatePersonalDataReplacer` (via
`TryAddSingleton` so replacer packages can override it regardless of composer order), and a handler for
`UmbracoApplicationStartingNotification`. On startup `SanitizationService` runs — unless disabled, or in
Production without `ProductionOverride`/`DryRun` — iterating every discovered `ISanitiser`. The built-in user/member
sanitisers use the registered `IPersonalDataReplacer` to produce replacement values, then delete (`Delete`
mode) or save (`Anonymise` mode) each record; other strategies (Forms, and the `DatabaseTableSanitiser` /
`DirectorySanitiser` base classes) simply remove data and do not use a replacer. After all sanitisers have run,
the service clears pending
`umbracoCacheInstruction` entries once via `ICacheInstructionCleaner` (which calls the supported
`ICacheInstructionRepository.DeleteInstructionsOlderThan` within a scope) because member cache-refresh payloads
can contain usernames; this clears *all* pending instructions, not just member/user ones (see the README for
the load-balanced implication).

### Conventions

- Each strategy/replacer package binds its own options section in its own composer (e.g.
  `Sanitiser:UsersSanitiser`, `Sanitiser:AiReplacement`). Core owns only the top-level `SanitiserOptions`
  (`Enable`, `ProductionOverride`, `DryRun`).
- Custom replacers register with `builder.SetPersonalDataReplacer<T>()`.
- `SanitizationService` builds a `SanitisationContext` (carrying `DryRun` and a logger) and passes it to every
  `ISanitiser.Sanitise(context)`. All built-in sanitisers and the base classes honour `context.DryRun`; a
  custom `ISanitiser` should too.
- `NuGetAuditMode=direct` (in `src/Directory.Build.props`): the flagged transitive vulnerabilities belong to
  Umbraco, not this library. Shared package metadata/version also live there; `NuGet.config` pins restore to
  nuget.org.
- Keep `CHANGELOG.md` updated — the release workflow extracts the tagged version's section into the GitHub
  release.
- **Branching:** `develop` is the working/integration branch; `main` is the released branch. Branch off
  `develop` and open PRs into `develop`. `main` only receives release PRs from `develop` plus the version tags,
  so don't commit or push directly to `main` (contributor guidance lives in `CONTRIBUTING.md`).

## Test sites and CI

There is a test site per supported Umbraco major: `Sanitiser.TestSite.V13` (net8/Umbraco 13),
`.V16` (net9/Umbraco 16), `.V17` (net10/Umbraco 17) and `.V18` (net10/Umbraco 18). They are manual harnesses
using unattended install + SQLite; their `umbraco/` runtime artifacts (database, logs) are not committed. V17
exercises Faker + Anonymise mode; the others use the default template replacer. All four also install Umbraco
Forms and enable the Forms sanitiser, so the e2e smoke test asserts it ran against each real Forms schema.
`build.yml` builds the whole
solution (so every test site and TFM compiles) and runs the unit/integration tests on push and PR. It also fails
on Roslyn code-style (`IDE*`) warnings, and a parallel `inspect` job runs the full Rider/ReSharper inspections
(`dotnet jb inspectcode`) and fails on any warning or error outside the test sites via
`.github/scripts/check-inspections.py`. `e2e.yml`
runs the Playwright smoke tests as a matrix over every test site, manually or nightly (kept off the push/PR
path deliberately); the target site is chosen via the `SITE_PROJECT` env var read by `e2e/playwright.config.ts`.

`release.yml` triggers on a `N.N.N` tag (no `v` prefix). It runs the tests, then packs and pushes all five
packages to NuGet and creates a GitHub release from the matching `CHANGELOG.md` section — so **the version being
tagged must have a `## [N.N.N]` changelog entry**, and the whole family ships together on the single `Version`
in `src/Directory.Build.props`. Publishing uses the `NUGET_API_KEY` secret (a glob-scoped
`Umbraco.Community.Sanitiser*` key); a move to NuGet Trusted Publishing (OIDC, keyless) is planned for a later
release. Dependabot (`.github/dependabot.yml`) keeps the workflow actions current, and the workflows cache
`~/.nuget/packages`. Packaging happens **only** at release: the packable projects deliberately omit
`GeneratePackageOnBuild`, so a plain `dotnet build` (and the build CI) produces no `.nupkg`s — use `dotnet pack`.

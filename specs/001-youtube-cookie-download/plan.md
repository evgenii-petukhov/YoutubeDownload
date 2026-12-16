# Implementation Plan: YouTube Download with Browser Cookies

**Branch**: `001-youtube-cookie-download` | **Date**: 2026-12-17 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-youtube-cookie-download/spec.md`

## Summary

A single-argument console app. It validates a YouTube video URL, opens YouTube in headless Firefox through Playwright to collect anonymous cookies, writes them to a temporary Netscape-format cookie file, runs `yt-dlp` with `--cookies` (and the browser's user agent), streams its output, and reports the saved file path. The cookie file is always deleted afterwards. Failures are classified into stable exit codes. Technical decisions and their rationale are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (`net10.0`, already set in the csproj)

**Primary Dependencies**: `Microsoft.Playwright` (Firefox only); external `yt-dlp` executable on PATH. No other third-party packages for the app.

**Storage**: Files only: a temporary cookie file (deleted after each run) and the downloaded video in the current working directory.

**Testing**: NUnit with Moq (mocking) and FluentAssertions 7 (assertions). Unit tests cover URL validation, cookie file serialisation, yt-dlp error classification, cleanup, and the yt-dlp runner's handling of process results (through a mocked `IProcessLauncher`). Browser and download steps are covered by the manual quickstart, because they need the network and YouTube.

**Target Platform**: Production: Ubuntu server (headless, no display). Development: Windows. Code must be cross-platform, with no Windows-only APIs and no reliance on `pwsh`.

**Project Type**: CLI (single console project plus one test project)

**Performance Goals**: Cookie retrieval under 30 seconds (SC-006); invalid input rejected in under 2 seconds with no browser launched (SC-003).

**Constraints**: No interactive prompts; no visible browser window; no cookie values in output; cookie file removed on success, failure and Ctrl+C.

**Scale/Scope**: One URL per run, one download at a time.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

`.specify/memory/constitution.md` is still the unfilled template, so there are no ratified principles to gate on. Gate result: **pass (vacuous)**. Run `/speckit-constitution` if principles should apply to later work. The design below follows the usual defaults anyway: simple structure, tests for pure logic, no secrets in output.

Post-design re-check: unchanged, still pass.

## Project Structure

### Documentation (this feature)

```text
specs/001-youtube-cookie-download/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── cli.md
└── tasks.md             # Produced by /speckit-tasks
```

### Source Code (repository root)

```text
YoutubeDownload/                     # existing console project
├── Program.cs                       # entry point: wire services, map outcome to exit code
├── Cli/
│   └── VideoUrlValidator.cs         # argument and URL validation
├── Cookies/
│   ├── CookieProvider.cs            # Playwright Firefox session -> cookies + user agent
│   └── NetscapeCookieFile.cs        # write/delete the temp cookie file
├── Download/
│   ├── IProcessLauncher.cs          # seam over starting a process (mocked in tests)
│   ├── ProcessLauncher.cs           # real implementation using System.Diagnostics.Process
│   ├── YtDlpRunner.cs               # build yt-dlp arguments, stream output, capture saved path
│   └── YtDlpErrorClassifier.cs      # stderr/exit code -> failure type
└── Results/
    ├── FailureKind.cs               # failure types and their exit codes
    └── DownloadException.cs

YoutubeDownload.Tests/               # new NUnit project, added to the solution
├── VideoUrlValidatorTests.cs
├── NetscapeCookieFileTests.cs
├── YtDlpErrorClassifierTests.cs
└── YtDlpRunnerTests.cs
```

**Structure Decision**: Keep the existing single console project and group code by responsibility in folders. Add one test project. A separate class library is unnecessary at this size.

## Complexity Tracking

No constitution violations, so nothing to justify.

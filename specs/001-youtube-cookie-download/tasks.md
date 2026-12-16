---

description: "Task list for YouTube Download with Browser Cookies"
---

# Tasks: YouTube Download with Browser Cookies

**Input**: Design documents from `/specs/001-youtube-cookie-download/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/cli.md, quickstart.md

**Tests**: The plan calls for NUnit unit tests, with Moq for mocking and FluentAssertions 7 for assertions, covering URL validation, cookie file format, error classification, cleanup and the yt-dlp runner. Browser and download steps are validated manually via quickstart.md.

**Organization**: Tasks are grouped by user story. Paths are relative to the repository root.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: US1, US2 or US3, from spec.md

## Phase 1: Setup

- [ ] T001 Add the `Microsoft.Playwright` package to `YoutubeDownload/YoutubeDownload.csproj`
- [ ] T002 Create the NUnit test project `YoutubeDownload.Tests/YoutubeDownload.Tests.csproj` (net10.0, references `YoutubeDownload`) with packages `NUnit`, `NUnit3TestAdapter`, `Microsoft.NET.Test.Sdk`, `Moq` and `FluentAssertions` pinned to `[7.0.0,8.0)`, and add it to `YoutubeDownload.sln`
- [ ] T003 [P] Create the folders `YoutubeDownload/Cli/`, `YoutubeDownload/Cookies/`, `YoutubeDownload/Download/`, `YoutubeDownload/Results/`

---

## Phase 2: Foundational (blocks all user stories)

- [ ] T004 [P] Define `FailureKind` (General, InvalidInput, Browser, DownloaderMissing, VideoUnavailable, BotDetected, Network) with the exit-code mapping from `specs/001-youtube-cookie-download/contracts/cli.md` in `YoutubeDownload/Results/FailureKind.cs`
- [ ] T005 [P] Create `DownloadException` carrying a `FailureKind` and message in `YoutubeDownload/Results/DownloadException.cs`
- [ ] T006 Rewrite `YoutubeDownload/Program.cs` as the entry point skeleton: run the pipeline, catch `DownloadException`, print `Error (<kind>): <message>` to stderr, return the mapped exit code (stages are filled in by the user story phases)

**Checkpoint**: Shared types and exit-code handling exist.

---

## Phase 3: User Story 1 - Download a video despite bot detection (Priority: P1) 🎯 MVP

**Goal**: Given a valid video URL, get cookies through headless Firefox, run yt-dlp with them, and report the saved path.

**Independent Test**: Quickstart scenarios 1 and 2: a valid public URL downloads, prints `Saved: <path>`, exits 0.

### Tests for User Story 1

- [ ] T007 [P] [US1] Unit tests for Netscape cookie serialisation (header line, tab-separated fields, session expiry `0`, `#HttpOnly_` prefix, secure flag) in `YoutubeDownload.Tests/NetscapeCookieFileTests.cs`
- [ ] T008 [P] [US1] Unit tests for `VideoUrlValidator` accepting `watch?v=`, `youtu.be/<id>`, `/shorts/<id>` and `m.youtube.com` forms, per `data-model.md` `VideoUrl.Value`, in `YoutubeDownload.Tests/VideoUrlValidatorTests.cs`
- [ ] T009 [P] [US1] Unit tests for `YtDlpRunner` using a Moq `IProcessLauncher`: builds the expected arguments (cookie file, user agent, `--no-playlist`, URL as a single argument), returns the last printed path as the saved file, and throws on a non-zero exit, in `YoutubeDownload.Tests/YtDlpRunnerTests.cs`

### Implementation for User Story 1

- [ ] T010 [P] [US1] Implement `VideoUrlValidator` returning a normalised absolute URI, following `data-model.md` `VideoUrl.Raw` and `VideoUrl.Value` and research.md section 7, in `YoutubeDownload/Cli/VideoUrlValidator.cs`
- [ ] T011 [P] [US1] Implement `NetscapeCookieFile` to write a `CookieSet` (`data-model.md` `CookieSet.Cookies`) to a uniquely named temp file with mode 0600 on Unix via `File.SetUnixFileMode` (and a 0700 directory), in `YoutubeDownload/Cookies/NetscapeCookieFile.cs`
- [ ] T012 [US1] Implement `CookieProvider`: launch headless Firefox through Playwright, open the video URL, dismiss the consent page if shown, wait for the page to settle, read the context cookies and `navigator.userAgent` (`data-model.md` `CookieSet.UserAgent`), in `YoutubeDownload/Cookies/CookieProvider.cs`. Throw `DownloadException(Browser)` if Firefox is missing and include the `playwright install firefox` hint
- [ ] T013 [P] [US1] Define `IProcessLauncher` (start a process with an argument list, stream stdout and stderr lines, return the exit code) in `YoutubeDownload/Download/IProcessLauncher.cs` and its `System.Diagnostics.Process` implementation in `YoutubeDownload/Download/ProcessLauncher.cs`
- [ ] T014 [US1] Implement `YtDlpRunner` on top of `IProcessLauncher`: start `yt-dlp` with `ArgumentList` (`--cookies`, `--user-agent`, `--no-playlist`, `--no-simulate`, `--print after_move:filepath`, `--newline`, URL), forward progress output to the console, and capture the final path (`data-model.md` `DownloadResult.FilePath`), in `YoutubeDownload/Download/YtDlpRunner.cs`
- [ ] T015 [US1] Wire the pipeline in `YoutubeDownload/Program.cs`: validate the argument, get cookies, write the cookie file, run yt-dlp, print `Saved: <path>`, return 0
- [ ] T016 [US1] Run quickstart scenarios 1 and 2 (including the "things to check" list: progress output, consent page, cookie time under 30 s) and fix any issues found

**Checkpoint**: The core download works end to end. This is the MVP.

---

## Phase 4: User Story 2 - Clear feedback on invalid input and failures (Priority: P2)

**Goal**: Each failure type gives a distinct message and a non-zero exit code. Invalid input never launches a browser.

**Independent Test**: Quickstart scenarios 3 to 6 each give the expected message and exit code.

### Tests for User Story 2

- [ ] T017 [P] [US2] Unit tests for `YtDlpErrorClassifier` covering bot detection, unavailable video, private video, network failure and the general fallback in `YoutubeDownload.Tests/YtDlpErrorClassifierTests.cs`
- [ ] T018 [P] [US2] Extend `YoutubeDownload.Tests/VideoUrlValidatorTests.cs` with rejection cases: no argument, two arguments, non-YouTube host, `http`, playlist-only URL, malformed text

### Implementation for User Story 2

- [ ] T019 [P] [US2] Implement `YtDlpErrorClassifier` mapping yt-dlp exit code and stderr text to `FailureKind` (research.md section 6) in `YoutubeDownload/Download/YtDlpErrorClassifier.cs`
- [ ] T020 [US2] Make `VideoUrlValidator` throw `DownloadException(InvalidInput)` with a usage message for missing or invalid input, and make `Program.cs` run validation before any other work
- [ ] T021 [US2] Add a `yt-dlp --version` check in `YoutubeDownload/Download/YtDlpRunner.cs` that throws `DownloadException(DownloaderMissing)`, and call it before launching the browser
- [ ] T022 [US2] Use `YtDlpErrorClassifier` in `YoutubeDownload/Download/YtDlpRunner.cs` to throw the matching `DownloadException` on a non-zero exit, and add timeouts or network errors in `YoutubeDownload/Cookies/CookieProvider.cs` as `Network` or `Browser`
- [ ] T023 [US2] Run quickstart scenarios 3 to 6 and confirm messages and exit codes match `contracts/cli.md`

**Checkpoint**: Failures are detectable and diagnosable by scripts and operators.

---

## Phase 5: User Story 3 - No leftover sensitive data (Priority: P3)

**Goal**: No cookie data remains on disk after any run, and no cookie values are printed.

**Independent Test**: Quickstart scenarios 7 and 8.

### Tests for User Story 3

- [ ] T024 [P] [US3] Unit tests that `NetscapeCookieFile` deletes its file on dispose, including after an exception, in `YoutubeDownload.Tests/NetscapeCookieFileTests.cs`

### Implementation for User Story 3

- [ ] T025 [US3] Make `NetscapeCookieFile` disposable and delete the file and its temp directory on dispose, in `YoutubeDownload/Cookies/NetscapeCookieFile.cs`
- [ ] T026 [US3] In `YoutubeDownload/Program.cs`, wrap the pipeline in `try/finally` and handle SIGINT and SIGTERM via `PosixSignalRegistration` (with `Console.CancelKeyPress` as the Windows fallback) so the cookie file is deleted on success, failure, Ctrl+C and `kill`, and stop the yt-dlp child process on cancel
- [ ] T027 [US3] Audit `YoutubeDownload/` so no log or console output includes cookie values or `CookieSet` contents (override `ToString` on cookie types to redact)
- [ ] T028 [US3] Run quickstart scenarios 7 and 8 and confirm no cookie files remain

**Checkpoint**: All three user stories work independently.

---

## Phase 6: Polish & Cross-Cutting

- [ ] T029 [P] Update `CLAUDE.md` with the real build, test and single-test commands, the Playwright Firefox install step, and the architecture summary
- [ ] T030 Run `dotnet build` and `dotnet test` from the repo root and the full quickstart.md checklist
- [ ] T031 [P] Verify the Ubuntu setup section of `specs/001-youtube-cookie-download/quickstart.md` on a clean Ubuntu host (ffmpeg, standalone `yt-dlp`, Playwright Firefox with `--with-deps`, headless launch with no display) and correct it

---

## Dependencies & Execution Order

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: needs Phase 1; blocks all stories.
- **US1 (Phase 3)**: needs Phase 2. Delivers the MVP.
- **US2 (Phase 4)**: needs Phase 2; builds on files created in US1 (`VideoUrlValidator`, `YtDlpRunner`, `CookieProvider`), so run it after US1.
- **US3 (Phase 5)**: needs `NetscapeCookieFile` and `Program.cs` from US1; independent of US2.
- **Polish (Phase 6)**: after the stories you want to ship.

Within a story: tests first (they should fail), then implementation, then the quickstart run.

## Parallel Opportunities

- Phase 1: T003 alongside T001 and T002 once T001 and T002 are done separately.
- Phase 2: T004 and T005.
- US1: T007, T008, T009, T010, T011 and T013 together; T012 and T014 depend on the `CookieSet`, cookie file and `IProcessLauncher` types.
- US2: T017, T018 and T019 together.
- US3 and US2 can proceed in parallel after US1 if they do not edit `Program.cs` at the same time (T020 and T026 both touch it, so do those two in sequence).

## Implementation Strategy

1. Complete Phases 1 and 2.
2. Complete Phase 3 (US1) and stop to validate on the production host. This is the MVP.
3. Add US2, then US3, validating each against its quickstart scenarios.
4. Finish with Polish.

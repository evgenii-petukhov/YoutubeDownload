# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A .NET console app (`net10.0`) that downloads one YouTube video. yt-dlp is blocked as a bot on the production host (Ubuntu), so the app first opens the video in headless Firefox through Playwright, exports the resulting cookies, and runs yt-dlp with them. Usage: `YoutubeDownload <youtube-video-url>`. Exit codes are listed in `specs/001-youtube-cookie-download/contracts/cli.md` and mirror the `FailureKind` enum.

## Commands

Run from the repo root:

```
dotnet build
dotnet test
dotnet test --filter "FullyQualifiedName~YtDlpRunnerTests"     # one test class (or use ...~MethodName for a single test)
dotnet run --project YoutubeDownload -- <youtube-video-url>
```

Running the app for real needs `yt-dlp` and `ffmpeg` on PATH and Playwright's Firefox installed. Playwright ships no browsers; install Firefox once with the script generated into the build output (needs PowerShell, `pwsh`):

```
pwsh YoutubeDownload/bin/Debug/net10.0/playwright.ps1 install firefox
```

On Ubuntu add `--with-deps` and run it as root. See `specs/001-youtube-cookie-download/quickstart.md`.

## Architecture

`Program.cs` (top-level statements) is the whole pipeline; each stage lives in its own folder and throws `DownloadException(FailureKind, message)` on failure, which `Program.cs` turns into `Error (<kind>): <message>` on stderr and the kind's numeric value as the exit code.

1. `Cli/VideoUrlValidator` — validates the single argument and normalises every accepted form (`watch?v=`, `youtu.be`, `/shorts/`) to `https://www.youtube.com/watch?v=ID`. Runs first, so bad input never starts a browser.
2. `Download/YtDlpRunner.EnsureAvailableAsync` — `yt-dlp --version` check before any browser work.
3. `Cookies/CookieProvider` — headless Firefox via Playwright: opens the video, dismisses the consent page best-effort, returns a `CookieSet` (cookies plus the browser's user agent, which yt-dlp must reuse).
4. `Cookies/NetscapeCookieFile` — writes the cookies to a temp file (0600 in a 0700 directory on Unix) and deletes it on `Dispose`. `Program.cs` holds it in a `using`.
5. `Download/YtDlpRunner` — runs yt-dlp through the `IProcessLauncher` seam (real implementation: `ProcessLauncher`; tests mock it with Moq). stderr is forwarded as progress; the last stdout line is the saved path. A non-zero exit is mapped to a `FailureKind` by `YtDlpErrorClassifier`, which matches yt-dlp's message text and falls back to General.

SIGINT and SIGTERM (`PosixSignalRegistration`) cancel a shared token instead of killing the process, so the `using` blocks run, the cookie file is removed and the yt-dlp child is killed. SIGKILL cannot be handled.

Cookie values are secrets: `BrowserCookie` and `CookieSet` redact `ToString`, and nothing may print them or the user agent.

## Tests

`YoutubeDownload.Tests` uses NUnit, Moq and FluentAssertions pinned to 7.x (`[7.0.0,8.0)`; do not upgrade to 8, its licence changed). Browser and real download behaviour is not unit-tested; it is checked by hand using `specs/001-youtube-cookie-download/quickstart.md`.

## Spec-driven workflow

This repo uses GitHub Spec Kit (`.specify/`, skills in `.claude/skills/`). Always generate `spec.md`, `plan.md`, and `tasks.md` in one go: when a feature is specified, continue straight through `/speckit-plan` and `/speckit-tasks` without stopping between steps. Feature documents live in `specs/<NNN>-<name>/`; `tasks.md` tracks progress by phase.

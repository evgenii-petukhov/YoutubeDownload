# Quickstart: Validation Guide

## Prerequisites

- .NET 10 SDK (or runtime on the production host), `yt-dlp` on PATH, `ffmpeg`, and Playwright's Firefox installed. See the Ubuntu setup below for the production host. On Windows dev, after the first build run the generated script, for example `pwsh YoutubeDownload/bin/Debug/net10.0/playwright.ps1 install firefox`.
- Network access to YouTube.

## Ubuntu production host setup

Run once, as an admin, then run the app as a normal user:

```text
sudo apt update && sudo apt install -y ffmpeg
sudo curl -L https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp -o /usr/local/bin/yt-dlp && sudo chmod a+rx /usr/local/bin/yt-dlp
yt-dlp --version
```

Install Playwright's Firefox and its system libraries with `--with-deps` (needs root). The generated `playwright.ps1` only loads `Microsoft.Playwright.dll` and calls `Microsoft.Playwright.Program.Main`, so it needs PowerShell (`pwsh`) on the host:

```text
sudo pwsh <app-dir>/playwright.ps1 install --with-deps firefox
```

If `pwsh` is not installed, install it first (for example `sudo snap install powershell --classic`), or call `Microsoft.Playwright.Program.Main(["install", "--with-deps", "firefox"])` from any one-off .NET program that references the same package version. The browser is stored per user (`~/.cache/ms-playwright`), so install it as, or share it with, the user that runs the app. These Ubuntu steps have not been tested on a real host yet (task T031). Then confirm a headless launch works with no display attached. Keep `yt-dlp` updated with `yt-dlp -U`.

## Build and unit tests

```text
dotnet build
dotnet test
```

Expected: build succeeds; unit tests for URL validation, cookie file format and error classification pass.

## Scenarios

Run from a scratch directory so the downloaded file lands somewhere disposable.

| # | Command | Expected |
|---|---------|----------|
| 1 | `dotnet run --project <repo>/YoutubeDownload -- <valid public video URL>` | File saved, `Saved: <path>` printed, exit 0 (US1) |
| 2 | Same as 1 on the production host where plain `yt-dlp` is blocked | Download succeeds (US1, SC-001) |
| 3 | Run with no argument | Usage message, exit 2, no browser started (US2) |
| 4 | Run with `https://example.com/x` | Invalid-URL error, exit 2, under 2 seconds (US2, SC-003) |
| 5 | Run with a private or removed video URL | VideoUnavailable message, exit 5 (US2) |
| 6 | Temporarily remove `yt-dlp` from PATH | DownloaderMissing, exit 4, no browser started |
| 7 | Press Ctrl+C mid-download | App stops; no cookie file left in the temp directory (US3) |
| 8 | After runs 1, 5 and 7, check the temp directory | No cookie files remain (US3, SC-005) |

## Things to check on first live run

- Whether progress output is shown (see [research.md](research.md) section 5).
- Whether a consent page appears and is dismissed (section 2).
- That cookie retrieval takes under 30 seconds (SC-006).

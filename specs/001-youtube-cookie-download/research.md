# Research: YouTube Download with Browser Cookies

All Technical Context items were resolvable without open clarifications. Items marked **Verify** are checked during the quickstart run, because they depend on live YouTube behaviour.

## 1. Browser automation: Playwright for .NET with Firefox

- **Decision**: Use `Microsoft.Playwright` and launch `Firefox` headless (operator preference, recorded in the spec's Assumptions).
- **Rationale**: First-class .NET support, one API for launching, navigating, and reading cookies from a context.
- **Alternatives considered**: Chromium (rejected: operator prefers Firefox); Selenium (heavier, needs a separate driver); reading cookies from an installed browser profile via `yt-dlp --cookies-from-browser` (rejected: needs a profile on a headless server and was not what was asked).
- **Provisioning**: Playwright downloads its own Firefox build. On Ubuntu it also needs system libraries, so deployment runs the install with dependencies once (`--with-deps`, needs root). The install is invoked without PowerShell by running `Microsoft.Playwright.Program.Main(["install", "--with-deps", "firefox"])` from a small one-off step, or the equivalent `playwright` CLI. The app does not install the browser at run time; on a missing browser it fails with the browser failure kind and prints the install hint.

## 2. Getting useful cookies

- **Decision**: Create a fresh browser context, go to the supplied video URL, handle the consent interstitial if shown, wait for the page to settle, then read `context.CookiesAsync()` for the YouTube and Google domains.
- **Rationale**: Visiting the actual watch page gives the same visitor cookies yt-dlp needs, and keeps the flow to a single navigation.
- **Alternatives considered**: Visit `youtube.com` home first (extra navigation, no benefit for an anonymous session).
- **Verify**: Whether the consent page appears on the production host's region, and which selector dismisses it. YouTube's markup changes, so the dismissal is best-effort and its failure must not hide the real cause.

## 3. Cookie hand-off to yt-dlp

- **Decision**: Write the cookies as a Netscape-format file in a uniquely named temp file and pass `--cookies <file>`. Also capture the browser's `navigator.userAgent` and pass it with `--user-agent`.
- **Rationale**: `--cookies` is yt-dlp's supported file input. Matching the user agent to the browser that received the cookies avoids a mismatch that can itself look like a bot.
- **Netscape format**: tab-separated `domain, includeSubdomains, path, secure, expiry, name, value`; header `# Netscape HTTP Cookie File`; session cookies use expiry `0`; `HttpOnly` cookies are prefixed `#HttpOnly_`.
- **Alternatives considered**: Passing cookies as a header (yt-dlp has no stable option for this).

## 4. Cleanup and secrecy

- **Decision**: Create the file in a per-run temp directory (`Path.GetTempPath()`, `/tmp` on Ubuntu). Restrict it to the owner with `File.SetUnixFileMode(UserRead | UserWrite)` (mode 0600) on Unix, and mode 0700 on the directory. Delete it in a `finally` block and when the process receives SIGINT or SIGTERM (`PosixSignalRegistration`, with `Console.CancelKeyPress` as the Windows fallback). Never log cookie values or the user agent together with them.
- **Rationale**: Covers FR-009, FR-010 and the interrupted-run scenario.
- **Note**: SIGTERM (for example from systemd or `timeout`) is handled, but SIGKILL cannot run cleanup. The temp location is process-specific so a stale file is the only residue, and it is documented as a known limit.

## 5. Running yt-dlp

- **Decision**: Start `yt-dlp` with `Process` and `ArgumentList`, not a shell string, so the URL cannot inject arguments. Arguments: `--cookies <file> --user-agent <ua> --no-playlist --format-sort res:720 --no-simulate --print after_move:filepath --newline <url>`. Forward stderr to the console as it arrives and capture the printed final path from stdout.
- **Rationale**: `--no-playlist` enforces the single-video scope. `--format-sort res:720` caps quality at 720p: yt-dlp prefers the best format at or below 720p and, unlike a hard `height<=720` filter, still downloads the lowest available format when a video has nothing that small. `--print after_move:filepath` is the documented way to learn the final saved path.
- **Verify**: That progress output still appears with `--print`. If it does not, add `--progress`.
- **Missing executable**: Detect "file not found" at process start and report the downloader-missing failure kind before any browser work, by checking with `yt-dlp --version` first.

## 6. Failure classification

- **Decision**: Map yt-dlp's exit code and stderr text to a `FailureKind`:
  - "Sign in to confirm you're not a bot" -> bot detection
  - "Video unavailable", "Private video", "not available in your country" -> video unavailable
  - "Unable to download", timeouts, DNS errors -> network
  - anything else -> general failure
- **Rationale**: Satisfies FR-007. Matching on message text is brittle, so the classifier is a small pure function with unit tests and a general fallback.

## 7. URL validation

- **Decision**: Accept `https` URLs whose host is `youtube.com`, `www.youtube.com`, `m.youtube.com` (path `/watch` with a `v` query value, or `/shorts/<id>`), or `youtu.be/<id>`. Reject everything else, including playlist-only URLs and `file:` or other schemes.
- **Rationale**: Enforces the spec's single-video scope before any browser launch (SC-003).

## 8. Exit codes

- **Decision**: 0 success; 1 general failure; 2 invalid input; 3 browser or cookie failure; 4 yt-dlp missing; 5 video unavailable; 6 bot detection still blocking; 7 network failure. Documented in [contracts/cli.md](contracts/cli.md).

## 9. Testing approach

- **Decision**: NUnit tests with FluentAssertions 7 for assertions and Moq for fakes. FluentAssertions is pinned to the 7.x line (`[7.0.0,8.0)`), which keeps its Apache-2.0 licence; version 8 and later use a commercial licence for some uses. `YtDlpRunner` takes an `IProcessLauncher` so Moq can simulate yt-dlp output and exit codes without running the real tool. Pure components (URL validator, cookie file writer, error classifier) are tested directly. End-to-end behaviour is checked by the manual steps in [quickstart.md](quickstart.md), because it depends on live YouTube and on the production network.

## 10. Ubuntu production host

- **Decision**: Treat Ubuntu as the primary deployment target.
- **yt-dlp**: Install the current standalone release binary to `/usr/local/bin/yt-dlp` (or via `pipx`), not the `apt` package, which is usually too old to handle YouTube changes. Keep it updated, because YouTube breaks old versions often.
- **ffmpeg**: Install `ffmpeg` with apt. yt-dlp needs it to merge separate video and audio streams.
- **Playwright Firefox**: Needs `--with-deps` on a fresh Ubuntu install (see section 1). Run it headless without a display server; no Xvfb is needed.
- **Runtime**: .NET 10 runtime installed on the host, or a self-contained publish (`dotnet publish -r linux-x64 --self-contained`).
- **Run user**: Run as a non-root user. Playwright's browser cache lives under that user's home (`~/.cache/ms-playwright`), so the install must be done as, or shared with, that user.
- **Verify**: Whether the production host runs under a restricted environment (container, no `/tmp` write access, no `HOME`). If it does, the temp path and Playwright cache path must be set explicitly.

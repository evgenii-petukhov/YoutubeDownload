# Feature Specification: YouTube Download with Browser Cookies

**Feature Branch**: `001-youtube-cookie-download`

**Created**: 2026-12-17

**Status**: Draft

**Input**: User description: "A .NET console app that downloads a YouTube video given its URL as a command line argument. On the prod environment yt-dlp fails because YouTube flags it as a bot. As a workaround, the app uses Playwright to open YouTube in a browser and obtain cookies, then runs yt-dlp with those cookies to perform the download."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Download a video despite bot detection (Priority: P1)

An operator runs the console app on the production environment with a YouTube video URL as the only argument. Running the downloader directly fails there because YouTube treats it as a bot. The app first obtains a set of YouTube cookies by visiting YouTube in a real browser session, then runs the downloader with those cookies, and the video ends up on disk.

**Why this priority**: This is the whole purpose of the app. Without it the operator cannot download videos on the production environment.

**Independent Test**: Run the app with a valid public video URL on the production environment, where a plain downloader run is known to be blocked. The video file appears in the output location and the app exits with a success code.

**Acceptance Scenarios**:

1. **Given** a valid public YouTube video URL, **When** the operator runs the app with that URL as its argument, **Then** the video is downloaded to the output location and the app exits with code 0.
2. **Given** an environment where a plain downloader run is blocked as a bot, **When** the operator runs the app with a valid URL, **Then** the download succeeds because the browser-obtained cookies are used.
3. **Given** a successful run, **When** the app finishes, **Then** it reports the path of the downloaded file.

---

### User Story 2 - Clear feedback on invalid input and failures (Priority: P2)

An operator who passes a missing, malformed, or non-YouTube URL, or whose download fails for any reason, gets a clear message saying what went wrong and a non-zero exit code. Scripts and schedulers can therefore tell success from failure.

**Why this priority**: The app runs unattended on production, so failures must be detectable and diagnosable. It is secondary to making the download work.

**Independent Test**: Run the app with no argument, with a malformed URL, and with a URL for an unavailable video. Each run prints a distinct, readable error and exits non-zero.

**Acceptance Scenarios**:

1. **Given** no argument, **When** the app is run, **Then** it prints usage instructions and exits non-zero without launching a browser.
2. **Given** an argument that is not a valid YouTube video URL, **When** the app is run, **Then** it rejects the input with an explanatory message and exits non-zero without launching a browser.
3. **Given** a valid URL for a private, removed, or region-blocked video, **When** the app is run, **Then** it reports that the video is unavailable and exits non-zero.
4. **Given** that YouTube still blocks the download even with cookies, **When** the app is run, **Then** it reports the bot-detection failure distinctly from other failures and exits non-zero.

---

### User Story 3 - No leftover sensitive data (Priority: P3)

Cookies obtained from the browser session are sensitive. After each run, whether it succeeds or fails, no cookie data remains on disk.

**Why this priority**: This is a hygiene and security requirement. It matters on a shared production host but does not change whether downloads work.

**Independent Test**: Run the app to success and to failure, then inspect the working and temporary locations. No cookie files remain.

**Acceptance Scenarios**:

1. **Given** a completed run, **When** it exits for any reason, **Then** any temporary cookie file has been deleted.
2. **Given** the app is interrupted by the operator, **When** it shuts down, **Then** any temporary cookie file is still deleted.

---

### Edge Cases

- The browser cannot be launched or is not installed on the host: the app reports this specifically and exits non-zero.
- YouTube shows a cookie consent page or interstitial before the video page: the app gets past it or reports a clear failure.
- Network is unavailable or times out during cookie retrieval or download: the app reports which stage failed and exits non-zero.
- The URL points to a playlist, channel, or live stream rather than a single video: the behaviour is defined in Assumptions.
- The output file already exists: the app does not silently corrupt it.
- The downloader executable is missing from the host: the app reports this specifically before attempting a download.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The app MUST accept exactly one command line argument, a YouTube video URL.
- **FR-002**: The app MUST validate the URL before doing any other work and reject missing or invalid input with a usage message and a non-zero exit code.
- **FR-003**: The app MUST obtain YouTube cookies by opening YouTube in an automated browser session before downloading.
- **FR-004**: The app MUST run the downloader against the supplied URL using the obtained cookies.
- **FR-005**: The app MUST save the downloaded video to the output location and report its final path on success.
- **FR-006**: The app MUST exit with code 0 only when the video was downloaded successfully, and with a non-zero code otherwise.
- **FR-007**: The app MUST distinguish at least these failure types in its messages: invalid input, browser or cookie retrieval failure, downloader missing, video unavailable, bot detection still blocking, and network failure.
- **FR-008**: The app MUST show the downloader's progress or output so the operator can follow a long download.
- **FR-009**: The app MUST delete any cookie data it wrote to disk when it finishes, whether it succeeds, fails, or is interrupted.
- **FR-010**: The app MUST NOT print cookie values to the console or logs.
- **FR-011**: The app MUST run without any interactive prompts or visible browser window so it works unattended on the production environment.
- **FR-012**: The app MUST download the best available quality up to 720p. If a video offers nothing at or below 720p, it MUST fall back to the lowest quality available rather than fail.

### Key Entities

- **Video URL**: The single operator-supplied input identifying the video to download.
- **Cookie Set**: The YouTube cookies obtained from the browser session. It is short-lived, sensitive, used only for the current run, and never retained afterwards.
- **Downloaded Video**: The resulting media file at the output location, identified by its path.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On the production environment, where a plain downloader run is blocked, at least 95% of downloads of valid public videos succeed through the app.
- **SC-002**: An operator can start a download with a single command and one argument, with no manual steps.
- **SC-003**: Invalid input is rejected in under 2 seconds, before any browser is launched.
- **SC-004**: 100% of failed runs exit non-zero and print a message that names the failing stage.
- **SC-005**: After 100% of runs, whether successful, failed, or interrupted, no cookie data remains on disk.
- **SC-006**: Cookie retrieval adds no more than 30 seconds to a typical download.

## Assumptions

- The operator is technical and runs the app from a command line or a scheduler on the production host.
- Only single public video URLs are in scope. Playlists, channels, live streams, and age- or login-restricted videos are out of scope for this version, and the app rejects them or reports them as unsupported.
- The cookies come from an anonymous browser session. Signing in to a YouTube account is out of scope.
- The downloader executable is already installed on the host and reachable on the path. Installing or updating it is out of scope.
- The browser used for cookie retrieval is headless Firefox (operator preference), provisioned on the host as part of deployment. The app reports a clear error if it is missing.
- The video is saved in the current working directory under the downloader's default naming. Configurable output locations, formats and quality limits are out of scope for this version; the 720p cap is fixed.
- Downloads are one at a time, with one URL per run.
- YouTube may change its anti-bot behaviour at any time, so success is best-effort rather than guaranteed.

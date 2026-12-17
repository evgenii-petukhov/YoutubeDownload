# Data Model: YouTube Download with Browser Cookies

There is no persistent storage. These are in-memory types for one run.

## VideoUrl

The validated operator input.

| Field | Notes |
|-------|-------|
| Raw | The argument as typed |
| Value | Normalised absolute URI |

**Validation**: exactly one argument; absolute `https` URI; host and path match the accepted single-video forms in [research.md](research.md) section 7. Playlist-only, channel, and non-YouTube URLs are invalid.

## CookieSet

| Field | Notes |
|-------|-------|
| Cookies | List of cookie records: domain, path, name, value, secure, httpOnly, expiry |
| UserAgent | The browser's user agent string, passed to yt-dlp with the cookies |

**Rules**: values are never written to logs or the console. The set exists only for the current run.

## CookieFile

| Field | Notes |
|-------|-------|
| Path | Unique temp path |

**Lifecycle**: Created -> in use by yt-dlp -> Deleted. Deletion happens on success, failure and interruption.

## DownloadResult

| Field | Notes |
|-------|-------|
| FilePath | Final saved file path as printed by yt-dlp |

## FailureKind

Maps to the exit codes in [contracts/cli.md](contracts/cli.md): General, InvalidInput, Browser, DownloaderMissing, VideoUnavailable, BotDetected, Network.

## State flow

```text
Validate input -> Check yt-dlp present -> Get cookies (browser) -> Write cookie file
   -> Run yt-dlp -> Report path -> Delete cookie file
Any step failing -> Delete cookie file (if written) -> Report FailureKind -> Exit non-zero
```

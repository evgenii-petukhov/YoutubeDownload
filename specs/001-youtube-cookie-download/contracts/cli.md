# CLI Contract

## Usage

```text
YoutubeDownload <video-url>
```

Exactly one argument. No options in this version.

## Output

- **stdout**: yt-dlp progress passes through; on success the final line is `Saved: <path>`.
- **stderr**: errors in the form `Error (<kind>): <message>`. Cookie values are never printed.

## Exit codes

| Code | Kind | Meaning |
|------|------|---------|
| 0 | Success | Video downloaded |
| 1 | General | Unclassified failure |
| 2 | InvalidInput | Missing or invalid URL; usage printed; no browser launched |
| 3 | Browser | Firefox not installed or could not launch, or cookies could not be obtained |
| 4 | DownloaderMissing | `yt-dlp` not found on PATH |
| 5 | VideoUnavailable | Private, removed, or region-blocked video |
| 6 | BotDetected | YouTube still blocks the download even with cookies |
| 7 | Network | Network failure or timeout |

## Environment

- `yt-dlp` on PATH.
- Playwright Firefox installed on the host.

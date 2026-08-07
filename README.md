# RipNConvert 🎵

Paste a link from YouTube, Instagram, TikTok, Facebook, or hundreds of other
sites, and get an MP4 or MP3. Or drop a video you already have on disk and
convert it to MP3. A free, open-source Windows desktop app built for
**personal use** — no cloud, no accounts, no ads.

![RipNConvert screenshot](docs/assets/screenshot-download.png)

## Tech Stack & Tools 🛠️

* Framework: .NET 8 / WPF, MVVM pattern (`CommunityToolkit.Mvvm`)
* Download engine: [YoutubeDLSharp](https://github.com/Bluegrams/YoutubeDLSharp) (a wrapper around `yt-dlp`)
* Audio/video processing: `ffmpeg` (downloaded automatically on first launch)
* UI: hand-built dark theme and controls, no third-party UI framework
* Packaging: self-contained, single-file executable (`win-x64`)

## Features ⚡

* **Download video** — paste a URL from YouTube, Instagram, TikTok, Facebook,
  or any site [yt-dlp supports](https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md),
  pick from the resolutions actually available (2160p down to 480p), and
  download it.
* **Extract audio** — the same video, audio-only, as an MP3 at 320 / 192 /
  128 kbps, with embedded cover art and metadata.
* **Convert a local MP4** — pick a file from your computer, or drag it onto
  the window, and it comes out as MP3.
* **Playlists** — paste a playlist URL, pick which videos to include, queue
  them as one job.
* **Trim** — download or convert just a portion of a video/audio (start/end
  time), instead of the whole thing.
* **Subtitles** — embed a video's subtitles in the requested language when
  downloading.
* **Batch links** — paste several URLs at once (one per line) to queue them
  all in one go.
* **Download queue** — queue up several jobs at once, they process in order;
  pause and resume, cancel, or retry a failed one. The queue survives a
  restart — anything still queued, paused, or failed picks up where it left
  off.
* **History** — see what you've already downloaded or converted, with
  search; delete an entry or clear it all.
* **Self-updating** — checks GitHub for a newer release on startup, shows
  the release notes, and can update itself in place, one click, no
  reinstalling.
* **System tray** — minimizing hides the app to the tray, with a
  notification when a job finishes.
* **Accessibility** — scale the whole interface up (Normal / Large / Extra
  large), a high-contrast theme for low vision, and screen-reader labels on
  icon-only controls.
* **Network controls** — turn off automatic update checks, or cap download
  speed, for shared or metered connections.
* **Crash log** — unexpected errors are caught and written to
  `%AppData%\RipNConvert\log.txt` instead of the app silently vanishing.
* **Zero telemetry** — everything runs locally; nothing is collected or sent
  anywhere.

## Building Process & What I Learned 🧠

* **Why I built this:** every existing yt-dlp GUI I tried was either
  ad-supported, bundled unrelated features I didn't want, or didn't feel
  native on Windows. I wanted a small, single-purpose tool that just
  downloads/converts and gets out of the way — and a reason to build a real
  WPF app with a fully custom look instead of relying on a UI toolkit.
* **Challenges faced:** building a fully custom window chrome (no native
  title bar) while keeping dragging, snapping and the taskbar behaving
  correctly, using `WindowChrome` instead of fighting `WindowStyle="None"`
  by hand; turning raw `yt-dlp` failures into specific, human-readable
  messages (private video, invalid URL, no connection) instead of a generic
  crash; and a real bug where a network timeout inside `HttpClient` threw the
  same `OperationCanceledException` as a genuine user cancellation — treating
  them the same was silently swallowing real failures as if they were just a
  canceled action.
* **Key learnings:** WPF's property-value precedence between a local
  `Binding` and a `Style.Triggers` `Setter` (a local value always wins, so a
  trigger meant to override it silently does nothing unless the base value
  also lives inside the `Style`); and the practical side of publishing a
  self-contained, single-file WPF app that still needs to shell out to
  external tools it downloads next to itself at runtime.

## How to Run / Usage 💻

Two ways to get it from [Releases](../../releases):

* **`RipNConvert-Setup.exe`** — an installer: adds a Start Menu (and
  optional desktop) shortcut and an uninstaller. Installs per-user, no
  admin rights needed.
* **`RipNConvert.exe`** — the portable exe, no installation. Just run it
  from wherever you put it.

Both are the same self-contained build (the .NET runtime is bundled in),
so neither needs anything installed on the machine beforehand.

Or build it from source:

```
# Clone the repository
git clone https://github.com/TirsoTormo/RipNConvert.git
cd RipNConvert

# Build and run
dotnet build RipNConvert.sln
dotnet run --project RipNConvert
```

Requires the .NET 8 SDK and Windows (it's a WPF app). On first launch it
downloads `yt-dlp` and `ffmpeg` next to the executable automatically.

## Project Structure 📁

```
RipNConvert.Core/         Services and models — no WPF reference
RipNConvert.Core.Tests/   xunit tests for the Core project
RipNConvert/               WPF app (ViewModels, Views, Controls, Styles)
RipNConvert.ConsoleTest/   Console smoke test for the download service
docs/                      Project website (GitHub Pages)
```

## Security 🔒

* No telemetry, no analytics, no data collection of any kind — everything
  runs locally on your machine.
* The only binaries downloaded (`yt-dlp`, `ffmpeg`) come from their official
  sources via YoutubeDLSharp's built-in downloader — nothing custom or
  third-party-hosted.
* The app checks `api.github.com` for a newer release on startup and, if you
  choose to update, downloads the new `.exe` from `github.com` and verifies
  its SHA256 checksum before replacing itself. No personal data is sent with
  either request.
* Settings (destination folder) are stored locally at
  `%AppData%\RipNConvert\settings.json`. Nothing is ever sent externally.

## Terms of Use & License

* [CHANGELOG.md](CHANGELOG.md) — what changed in each release.
* [TERMS.md](TERMS.md) — personal use, your responsibility for downloaded
  content, third-party tool notices.
* [LICENSE](LICENSE) — MIT license.

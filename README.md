# RipNConvert 🎵

Paste a YouTube link and get an MP4 or MP3. Or drop a video you already have
on disk and convert it to MP3. A free, open-source Windows desktop app built
for **personal use** — no cloud, no accounts, no ads.

![RipNConvert screenshot](docs/assets/screenshot-download.png)

## Tech Stack & Tools 🛠️

* Framework: .NET 8 / WPF, MVVM pattern (`CommunityToolkit.Mvvm`)
* Download engine: [YoutubeDLSharp](https://github.com/Bluegrams/YoutubeDLSharp) (a wrapper around `yt-dlp`)
* Audio/video processing: `ffmpeg` (downloaded automatically on first launch)
* UI: hand-built dark theme and controls, no third-party UI framework
* Packaging: self-contained, single-file executable (`win-x64`)

## Features ⚡

* **Download video** — paste a URL, pick from the resolutions actually
  available (2160p down to 480p), and download the MP4.
* **Extract audio** — the same video, audio-only, as an MP3 at 320 / 192 /
  128 kbps, with embedded cover art and metadata.
* **Convert a local MP4** — pick a file from your computer, or drag it onto
  the window, and it comes out as MP3.
* **Download queue** — queue up several jobs at once, they process in order,
  cancel the one currently running.
* **History** — see what you've already downloaded or converted.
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

Download the latest `RipNConvert.exe` from [Releases](../../releases) — no
installation needed, just run it.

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
* Settings (destination folder) are stored locally at
  `%AppData%\RipNConvert\settings.json`. Nothing is ever sent externally.

## Terms of Use & License

* [TERMS.md](TERMS.md) — personal use, your responsibility for downloaded
  content, third-party tool notices.
* [LICENSE](LICENSE) — MIT license.

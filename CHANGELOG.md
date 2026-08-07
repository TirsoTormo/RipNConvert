# Changelog

## v1.0.0 - 2026-08-07

- Crash log at `%AppData%\RipNConvert\log.txt`; unhandled errors are now caught and reported
  instead of the app silently disappearing.
- The download queue no longer stops processing on an unexpected error - it logs the failure
  and moves on to the next job.
- Settings and history are written atomically, so a crash mid-save can no longer corrupt them.
- Converting a local file to MP3 no longer silently overwrites an existing file of the same name.
- "Open folder" shows a message instead of opening a random folder when the file has been
  moved or deleted.
- Only one instance of RipNConvert can run at a time, preventing corrupted settings/history
  from two instances writing at once.
- Analyzing a URL now times out after 60 seconds instead of hanging forever.
- Invalid trim times (e.g. "1:2a", or a start after the end) are now rejected with a message
  instead of silently downloading the untrimmed video.
- History entries can be deleted individually, or cleared all at once.
- Closing the app while downloads are in progress now asks for confirmation. Minimizing hides
  to the tray icon instead of just sitting in the taskbar.
- Icon-only buttons (pause/resume/cancel/minimize/close/dismiss) now have accessible names for
  screen readers. The window no longer requests a size larger than the screen at large UI scales.
- The "Update available" banner now shows the release notes.
- The download queue survives a restart - anything still queued, paused, or failed picks up
  where it left off. Failed jobs can now be retried or dismissed.
- The destination folder is checked (exists, writable) before a job is queued, instead of
  failing later with a raw yt-dlp/ffmpeg error.
- Fixed a race where applying an update could close the app instead of relaunching it, caused
  by the new instance and the old one briefly fighting over the single-instance lock.
- CI now runs the test suite before publishing a tagged release.

## v0.2.0 - 2026-08-06

- English translation of the app and docs.
- Self-updating version pipeline: the app checks GitHub for new releases and can update itself.
- Quality fixes and the v0.2 feature set (playlists, trim, subtitles, batch links, rate limiting,
  accessibility scaling, high-contrast theme).

## v0.1 - 2026-08-04

- First release: download/convert video and audio via yt-dlp, download queue, history.

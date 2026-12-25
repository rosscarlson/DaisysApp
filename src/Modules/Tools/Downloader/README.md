# Downloader

*A tool of the [Tools](../README.md) tab (since 4.33.0).*

YouTube videos saved as files: a video, a playlist or a whole channel, in the best quality there is, any version
YouTube has, or only the sound.

## Using it

1. **Paste an address** (a video, a Short, a playlist, a channel, `youtu.be`, YouTube Music): it's looked up at once.
   Typed, press Enter or **Find**. A video's address from inside a playlist lists the playlist with only that video
   ticked; the box at the top ticks them all.
2. **What to take** (the row under the address):
   - **Video**: **Best quality**, or the best up to 4320p–360p (a Short counts by its width). **Any codec** takes the
     best picture (usually AV1 or VP9, in an MP4 or MKV); **MP4 (H.264)** plays everywhere, up to 1080p, where
     YouTube has one.
   - **Audio only**: **Original** (Opus or M4A, not converted), **M4A**, **MP3** or **WAV**.
   - **Playlist folder**: a playlist's or channel's files in a folder of its name. **Number files**: `01 - Title`.
   - The folder they go in: **Change…**, and a button that opens it. `Videos\YouTube` until changed.
3. **Download** takes the ticked ones, two at a time (Settings), each with its progress, speed and time left. **Stop**
   stops them all; a finished one is unticked and says what it is.

**Versions** (at the right) lists everything YouTube has of the video picked: size, frame rate, HDR, codec, bit rate
and file size, pictures first, then sounds. Pick one to take exactly that (a picture gets the best sound with it);
**Auto** goes by the options.

**Right-click** a video: Open, Show in folder, Stop, Download (again), Open on YouTube, Copy address. A double-click
opens the file.

A file is never written over: another with its name gets `(2)`. One already downloaded into that folder, in that
version, is skipped (*Already downloaded*) while its file is there; **Download again** takes it anyway.

YouTube keeps its own re-encoded copies, not the file that was uploaded: the best version here is the best YouTube
plays.

## Settings → Tools → Downloader

- **At once**: 1–4 downloads together.
- **Cover and details in the file**: the thumbnail, title, channel, date, description and chapters (no cover in a WAV).
- **Sign-in**, for private and age-restricted videos: YouTube's sign-in from **Firefox** on this PC, or a **Cookies
  file** (a `cookies.txt` exported from a browser). Chrome and Edge lock theirs away from other programs. Unlisted
  videos need none.
- **yt-dlp**: its version, and **Update**.

## How it works

[yt-dlp](https://github.com/yt-dlp/yt-dlp) does the finding and downloading, with [Deno](https://deno.com) for
YouTube's scripts and FFmpeg to join the picture and sound. None comes with the app: the first use downloads them from
their makers' GitHub releases (about 70 MB, and 90 MB for FFmpeg if there's none), each checked against its SHA-256. A
newer yt-dlp is looked for once a day when the tool is used, as an old one stops working when YouTube changes.

Each download goes in a hidden folder beside where it's saved (`.downloading-DaisysApp`), then is moved into place;
what a crash leaves there is cleaned up by the next download.

| Where | What |
|---|---|
| `%APPDATA%\DaisysApp\Downloader.json` | the settings, and what was downloaded |
| `%LOCALAPPDATA%\DaisysApp\Downloader\` | yt-dlp and Deno |
| `%LOCALAPPDATA%\DaisysApp\ffmpeg\` | FFmpeg, shared with Plex → Scanner |

## Code

| File | |
|---|---|
| `DownloaderApplet.cs` | The sub-tab and its Settings page |
| `DownloaderView.cs` | The tab: the address, the options, the list, the versions |
| `Media.cs` | `Lookup` (an address: a video, playlist or channel), `MediaVersion` (a version, from yt-dlp's JSON), `Pick` (what to take, as yt-dlp's options), `MediaItem` (a row) |
| `DownloadQueue.cs` | The downloads: so many at once, progress, names, moving into place, skipping what's there |
| `YtDlp.cs` | yt-dlp, Deno and FFmpeg: fetched, updated, run |
| `DownloaderSettings.cs` | `Downloader.json` |

Core's `Shared/Network/Download` (a file fetched and checked) and `Shared/Video/FfmpegFiles` are shared with Music and Plex.

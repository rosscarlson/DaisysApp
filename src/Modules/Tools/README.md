# Tools

*A module of [Daisy's App](../../../README.md): the Tools tab. Switch it on or off in Settings → General → Modules. Its code is in this folder; it's installed to `modules\Tools\` next to `DaisysApp.exe`.*

Nine tools, each on its own sub-tab at the top of the tab (the one you used last opens next time):

| Tool | What it does | Guide |
|---|---|---|
| **File Sync** | Two folders kept the same, like FreeFileSync: **Mirror** (the destination exactly like the source) or **Update** (new and changed files only), Compare to see what would happen, and each sync in its own window with a speed graph, or in the background on the tab, so the app stays free | [FileSync/README.md](FileSync/README.md) |
| **Disk Usage** | What takes the space on a drive or in a folder, like WizTree and WinDirStat: the folders largest first, the file types, and a treemap; a whole NTFS drive in seconds | [DiskUsage/README.md](DiskUsage/README.md) |
| **DiskMark** | A drive's read and write speeds measured as CrystalDiskMark 8 does (since 3.21.0): its profiles or your own tests, the file size, runs and times chosen; a live gauge and a map of the test file lighting up as it's read and written; every run kept, its history graphed, all drives compared; a schedule (off at first) | [DiskMark/README.md](DiskMark/README.md) |
| **Renamer** | Many files and folders renamed at once, like Bulk Rename Utility: its eleven numbered panels, in three columns you can rearrange (RegEx, Name, Replace, Case, Remove, Move/Copy, Add, Auto Date, Folder Name, Numbering, Extension), every new name shown as you go, and Undo | [Renamer/README.md](Renamer/README.md) |
| **Notepad** | Notes in tabs shared between your PCs (since 3.0.0; tabs since 3.0.6): one Daisy's App hosts them and the others connect, over the AI module's remote control (its port and passphrase); what's typed on any shows on all at once; Bold, Italic, Underline; `---` drawn as a line; pops out into its own window; can be Windows' app for text files (Settings → Tools → Notepad) | [Notepad/README.md](Notepad/README.md) |
| **Terminal** | CMD, PowerShell and WSL sessions in tabs (since 3.1.7), each the real shell in Windows Terminal's own control, with Windows' console colours and font; + opens the default kind (Settings → Tools → Terminal), right-click a tab to rename it | [Terminal/README.md](Terminal/README.md) |
| **Screen** | Tools for the desktop's windows (since 3.27.0): **Spacebar Drag**, hold the spacebar and drag any window from anywhere on it, as some X window managers did, and **Always on top** (since 3.37.1), in every window's title bar menu, and **Black screens** (since 4.10.4), every monitor (or those picked) black at a press of its shortcut; a card each, On / Off and shortcuts | [Screen/README.md](Screen/README.md) |
| **Keyboard** | Any key made to send another (since 4.21.1): press it, see what it sends, keep it or pick a key (with Ctrl, Shift, Alt or Win) or nothing; the Copilot key as Right Ctrl, an F key a keyboard's F Lock made a media key back to F2; a list of the remaps, each switched off, edited or deleted | [Keyboard/README.md](Keyboard/README.md) |
| **Downloader** | YouTube videos, playlists and channels saved as files (since 4.33.0): the best quality, any version there is, or only the sound | [Downloader/README.md](Downloader/README.md) |

Each tool keeps its own settings file in `%APPDATA%\DaisysApp\`: `FileSync.json`, `DiskUsage.json`, `DiskMark.json`, `Renamer.json`, `Notepad.json`, `Terminal.json`, `Screen.json`, `Keyboard.json` and `Downloader.json`; `Tools.json`
remembers which tool was showing. Their log is `Tools-<date>.log`.

**Code:** `ToolsApplet.cs` (the tab: an `AppletGroup` from DaisysApp.Core); each tool's code is in its folder,
`FileSync/`, `DiskUsage/`, `DiskMark/` (its own unbuffered I/O), `Renamer/`, `Notepad/`, `Terminal/` (which brings NuGet's `CI.Microsoft.Terminal.Wpf`) `Screen/`, `Keyboard/` and `Downloader/` (runs yt-dlp), and what they share is in `Shared/`: `FastWalk` (a folder tree read with several threads,
FindFirstFileEx with large fetches), `Native` (Windows' calls: listing, copying with progress, the Recycle Bin, a
drive's raw reads), `Sizes` and `Ui` (the last two also built into Support for its Tools sub-tab). The translations for all nine are in `lang/`. Logs and Tools moved to the [Support](../Support/README.md) tab in 3.24.9.

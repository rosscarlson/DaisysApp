using DaisysApp.Applets.Tools.DiskMark;
using DaisysApp.Applets.Tools.DiskUsage;
using DaisysApp.Applets.Tools.Downloader;
using DaisysApp.Applets.Tools.FileSync;
using DaisysApp.Applets.Tools.Keyboards;
using DaisysApp.Applets.Tools.Notepad;
using DaisysApp.Applets.Tools.Renamer;
using DaisysApp.Applets.Tools.Screen;
using DaisysApp.Applets.Tools.Terminal;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Tools;

/// <summary>
/// Tools tab: nine tools, each on its own sub-tab. <b>File Sync</b>: two folders kept the same (Mirror or Update), like
/// FreeFileSync. <b>Disk Usage</b>: what takes the space on a drive or in a folder, like WizTree and WinDirStat.
/// <b>DiskMark</b>: a drive's speeds measured as CrystalDiskMark does. <b>Renamer</b>: many files renamed at once, like Bulk Rename Utility. <b>Notepad</b>: notes shared by several PCs.
/// <b>Terminal</b>: CMD, PowerShell and WSL sessions in tabs. <b>Screen</b>: tools for windows (Spacebar Drag, Always on top) and black screens. <b>Keyboard</b>: any key remapped. <b>Downloader</b>: YouTube videos and playlists saved as files. (Logs and Tools went to the Support tab in 3.24.9.)
/// Each keeps its own settings file.
/// </summary>
[Applet("Tools", "Tools", "", Order = 50,
    Description = "File Sync keeps two folders the same (mirror or update), Disk Usage shows what takes the space on a drive in seconds, DiskMark measures a drive's read and write speeds as CrystalDiskMark does, Renamer renames many files at once, Notepad shares notes between PCs, Terminal runs CMD, PowerShell and WSL in tabs, Screen drags any window with the spacebar held, keeps one on top or turns every monitor black, Keyboard remaps any key, and Downloader saves YouTube videos, playlists and their sound as files")]
public sealed class ToolsApplet : AppletGroup
{
    public const string FileSync = "FileSync", DiskUsage = "DiskUsage", DiskMark = "DiskMark", Renamer = "Renamer", Notepad = "Notepad", Terminal = "Terminal", Screen = "Screen", Keyboard = "Keyboard", Downloader = "Downloader";

    public ToolsApplet()
    {
        Add(FileSync, T("File Sync"), "", () => new FileSyncApplet());
        Add(DiskUsage, T("Disk Usage"), "", () => new DiskUsageApplet());
        Add(DiskMark, T("DiskMark"), "", () => new DiskMarkApplet());
        Add(Renamer, T("Renamer"), "", () => new RenamerApplet());
        Add(Notepad, T("Notepad"), "", () => new NotepadApplet());
        Add(Terminal, T("Terminal"), "", () => new TerminalApplet());
        Add(Screen, T("Screen"), "", () => new ScreenApplet());
        Add(Keyboard, T("Keyboard"), "", () => new KeyboardApplet());
        Add(Downloader, T("Downloader"), "", () => new DownloaderApplet());
    }
}

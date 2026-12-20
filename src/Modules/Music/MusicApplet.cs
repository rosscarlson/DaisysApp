using DaisysApp.Applets.Music.Tracker;
using DaisysApp.Shell;

namespace DaisysApp.Applets.Music;

/// <summary>
/// Music tab: tools for playing music along with songs, each on its own sub-tab. <b>Tracker</b>: a song split into its
/// instruments (vocals, drums, bass, guitar, piano, the rest), each turned up, down or off, slowed down and transposed,
/// a part looped.
/// </summary>
[Applet("Music", "Music", "\uEC4F", Order = 45,
    Description = "Songs split into their instruments, to turn any of them down or off and play along")]
public sealed class MusicApplet : AppletGroup
{
    public const string Tracker = "Tracker";

    public MusicApplet()
    {
        Add(Tracker, T("Tracker"), "\uE9E9", () => new TrackerApplet());
    }
}

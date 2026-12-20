# Music

*A module of [Daisy's App](../../../README.md): tools for playing an instrument along with songs.*

| Tool (sub-tab) | What it does | Guide |
|---|---|---|
| **Tracker** | A song split into its instruments (vocals, drums, bass, guitar, piano and the rest), each turned up, down, muted or soloed, the song slowed down or sped up without changing its key, transposed, tuned and a part looped: to practise along with it | [Tracker](Tracker/README.md) |

**Settings:** Settings → Music → Tracker (what splits songs: the CPU or the NVIDIA GPU, and its GPU pack).
**Shortcuts** (Settings → Shortcuts → Music): play / pause, back and forward 5 s, loop on / off, vocals on / off.
**Files:** `%APPDATA%\DaisysApp\MusicTracker.json` (its settings), `%LOCALAPPDATA%\DaisysApp\Music\` (the model, the GPU
pack and the split songs; Settings → General → Storage lists the songs as **Split songs**).

## Code

| File | |
|---|---|
| `MusicApplet.cs` | The tab: an `AppletGroup`, a sub-tab per tool |
| `Tracker/` | Tracker (its README's Code section) |

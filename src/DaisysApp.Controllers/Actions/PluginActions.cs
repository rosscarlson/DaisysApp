namespace DaisysApp.Controllers;

/// <summary>(4.35.1h) One thing a control plugin can do (its Id is kept in the action's <see cref="J2KAction.Command"/>).</summary>
public sealed record PluginCommand(string Id, string Name);

/// <summary>(4.35.1h) A control plugin: something outside the app an input can drive (Voicemeeter, …). A module registers
/// it in <see cref="PluginActions"/>; the binding window then offers "Plugin command" with its commands.</summary>
public interface IActionPlugin
{
    string Id { get; }
    string Name { get; }

    /// <summary>Off in its module's Plugins page: not offered for new bindings, and bindings to it do nothing.</summary>
    bool Enabled { get; }

    IReadOnlyList<PluginCommand> Commands { get; }

    /// <summary>Takes a command of its own that isn't in <see cref="Commands"/>, typed in (Voicemeeter: any script line).</summary>
    bool AcceptsCustom { get; }

    /// <summary>Does it (called off the UI thread); false with why not.</summary>
    bool Run(string command, out string? error);
}

/// <summary>(4.35.1h) The control plugins there are, by id.</summary>
public static class PluginActions
{
    private static readonly List<IActionPlugin> all = new();

    public static IReadOnlyList<IActionPlugin> All { get { lock (all) return all.ToList(); } }

    public static void Register(IActionPlugin plugin)
    {
        lock (all)
        {
            all.RemoveAll(p => p.Id == plugin.Id);
            all.Add(plugin);
        }
    }

    public static IActionPlugin? Find(string? id) => id == null ? null : All.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>A command's name in its plugin ("Restart audio engine"), or the command itself if it was typed in.</summary>
    public static string Describe(string? plugin, string? command)
    {
        var p = Find(plugin);
        string name = p?.Commands.FirstOrDefault(c => c.Id == command)?.Name ?? command ?? "";
        return p == null ? name : p.Name + ": " + name;
    }

    /// <summary>Runs a plugin command in the background; the error (if any) goes to <paramref name="failed"/>.</summary>
    public static void Run(string? plugin, string? command, Action<string>? failed = null)
    {
        var p = Find(plugin);
        if (p == null || string.IsNullOrWhiteSpace(command)) { failed?.Invoke(F("No plugin {0}.", plugin ?? "")); return; }
        if (!p.Enabled) { failed?.Invoke(F("The {0} plugin is off.", p.Name)); return; }
        Task.Run(() =>
        {
            try
            {
                if (!p.Run(command, out var error)) failed?.Invoke(p.Name + ": " + (error ?? T("didn't work")));
            }
            catch (Exception ex) { failed?.Invoke(p.Name + ": " + ex.Message); }
        });
    }
}

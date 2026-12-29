using System.Windows;
using DaisysApp.Logging;
using DaisysApp.Settings;
using DaisysApp.Shell;
using DaisysApp.Theming;

namespace DaisysApp;

public partial class App : Application
{
    private bool sessionStarted;

    protected override void OnExit(ExitEventArgs e)
    {
        JsonStore.Flush(); // settings saved soon after a change
        if (sessionStarted)
        {
            Log.App.Info($"Exited cleanly (exit code {e.ApplicationExitCode}).");
            ErrorLog.EndSession(); // a second copy that only signalled the first one leaves its marker alone
        }
        Log.Close();
        base.OnExit(e);
    }

    [ThreadStatic] private static bool inFirstChance;

    /// <summary>Debug logging: every exception as it's thrown, even ones that are caught (most are harmless).</summary>
    private static void OnFirstChance(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs args)
    {
        if (!Log.DebugEnabled || inFirstChance || args.Exception is OperationCanceledException) return;
        inFirstChance = true;
        try
        {
            var ex = args.Exception;
            Log.App.Debug($"Exception thrown (it may be caught): {ex.GetType().FullName}: {ex.Message} (in {ex.TargetSite?.DeclaringType?.FullName}.{ex.TargetSite?.Name})");
        }
        catch { }
        finally { inFirstChance = false; }
    }

    private static void LogStartup(AppSettings settings, string[] args)
    {
        var log = Log.App;
        log.Info($"{AppPaths.DisplayName} {Updates.UpdateService.CurrentLabel} starting" +
                 $" (process {Environment.ProcessId}{(args.Length > 0 ? ", arguments " + string.Join(" ", args) : "")})");
        log.Info($"Windows {Environment.OSVersion.Version} {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}, " +
                 $".NET {Environment.Version}, {Environment.ProcessorCount} logical processors, " +
                 $"culture {System.Globalization.CultureInfo.CurrentCulture.Name}, language {settings.Language}, " +
                 $"logging {(settings.DebugLogging ? "Debug" : "Normal")}");
        log.Info($"Program {Environment.ProcessPath}; settings {AppPaths.SettingsFolder}; logs {Log.Folder}");
        log.Debug(() => "Settings: " + System.Text.Json.JsonSerializer.Serialize(settings));
    }

    // (named after the program: Daisy's App and the wrapper, e.g. Wrapper.exe, each run once, side by side)
    private static string ShowEventName => $@"Local\{AppPaths.ShortName}.Show";
    /// <summary>Text for Core's Speech on FileHandoff's pipe (a file's path never starts so).</summary>
    private const string SayPrefix = "say:";
    private static string ExitEventName => $@"Local\{AppPaths.ShortName}.Exit";

    private static Mutex? singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // build.ps1: the list of modules for a release ("--write-catalog <modules> <zips> <version> <out.json> [names…]")
        if (e.Args.Length >= 5 && e.Args[0] == "--write-catalog")
        {
            int code = 0;
            try { Updates.ModuleStore.WriteCatalog(e.Args[1], e.Args[2], e.Args[3], e.Args[4], e.Args.Skip(5).ToList()); }
            catch (Exception ex) { System.IO.File.WriteAllText(e.Args[4] + ".error.txt", ex.ToString()); code = 1; }
            Shutdown(code);
            return;
        }

        // build.ps1 -Lan: a LAN build on the share ("--lan-pack <published> <share> <version> <commit> <commits file> <key.pem>")
        if (e.Args.Length >= 7 && e.Args[0] == "--lan-pack")
        {
            int code = 0;
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(e.Args[1], "..", "lan-build.txt"), Updates.LanUpdates.Pack(e.Args[1], e.Args[2], e.Args[3], e.Args[4], e.Args[5], e.Args[6])); }
            catch (Exception ex) { System.IO.File.WriteAllText(System.IO.Path.Combine(e.Args[1], "..", "lan-build.error.txt"), ex.ToString()); code = 1; }
            Shutdown(code);
            return;
        }

        // a copy started to run a module's job (often as administrator): just that, then exit (no window, no single-instance check)
        if (e.Args.Length > 0 && e.Args[0] == ModuleTasks.Argument)
        {
            Shutdown(ModuleTasks.RunHere(e.Args));
            return;
        }
        // the Input task (elevated): sends the app's keys to programs run as administrator, until the app closes
        if (e.Args.Length > 0 && e.Args[0] == Shared.Win32.AdminInput.Argument)
        {
            Shutdown(Shared.Win32.AdminInput.RunHelper());
            return;
        }
        // the Update task (elevated): the newest release downloaded and installed with no window (a quick update)
        if (e.Args.Length > 0 && e.Args[0] == "--install-update")
        {
            Shutdown(Task.Run(Updates.UpdateService.RunElevatedUpdate).GetAwaiter().GetResult());
            return;
        }

        // Windows' DirectInput corrupts the heap when a controller goes (the rig's crashes): mended before anything uses it
        Shared.Hotkeys.DirectInputFix.Apply();

        MainWindow? window = null;
        // exceptions on background threads end the process; at least say why in the log
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            ErrorLog.Write($"Unhandled exception ({AppPaths.DisplayName} is closing)", args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString()));
            Log.Close();
        };
        AppDomain.CurrentDomain.FirstChanceException += OnFirstChance;
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ErrorLog.Write("Unobserved task exception", args.Exception);
            args.SetObserved();
        };

        DispatcherUnhandledException += (_, args) =>
        {
            ErrorLog.Write("DispatcherUnhandledException", args.Exception);
            window?.ShowNotice(T("Something went wrong: ") + args.Exception.Message);
            args.Handled = true;
        };

        // Single instance: a second launch just brings the running one to the front.
        singleInstance = new Mutex(true, $@"Local\{AppPaths.ShortName}.SingleInstance", out bool first);
        bool exitRequest = e.Args.Contains("--exit", StringComparer.OrdinalIgnoreCase);
        if (!first && e.Args.Contains("--restart", StringComparer.OrdinalIgnoreCase))
        {
            // Settings → Restart now: wait for the previous copy to finish closing, then carry on as the only instance.
            try { first = singleInstance.WaitOne(TimeSpan.FromSeconds(15)); }
            catch (AbandonedMutexException) { first = true; } // it exited without releasing: the mutex is ours now
        }
        // a file opened with the app (Tools → Notepad, when Windows has it as the default app): to the running copy, if there is one
        // (since 4.18.0) or a daisysapp:// link (a website's Open in Daisy's App), the same way
        string? openFile = exitRequest ? null : FileHandoff.FileIn(e.Args) ?? FileHandoff.LinkIn(e.Args);
        // "--say text" (an AI session speaking to you): to the running copy, never a copy of its own
        if (Speech.TextIn(e.Args) is { } say)
        {
            if (!first) FileHandoff.Send(SayPrefix + say);
            Shutdown();
            return;
        }
        if (!first && openFile != null && FileHandoff.Send(openFile))
        {
            Shutdown();
            return;
        }
        if (!first)
        {
            // "DaisysApp.exe --exit" closes the running instance cleanly (used by the uninstaller); otherwise bring it forward.
            try { using var signal = EventWaitHandle.OpenExisting(exitRequest ? ExitEventName : ShowEventName); signal.Set(); } catch { }
            Shutdown();
            return;
        }
        if (exitRequest)
        {
            // We just became the only instance, so there was nothing running to exit.
            Shutdown();
            return;
        }

        // the only copy from here on: settings chosen with Settings → General → Load go in place before anything reads them
        SettingsBackup.ApplyPending();
        // start the day's logs, note in them if the last run crashed, and mark this one as running
        var settings = AppSettings.Load();
        Log.DebugEnabled = settings.DebugLogging;
        Log.Prune();
        LogStartup(settings, e.Args);
        ErrorLog.StartSession(Updates.UpdateService.CurrentLabel);
        sessionStarted = true;
        // drawn without the graphics card: Settings → General → Appearance, or "--software" for this run (BlankWindowCheck)
        bool softwareThisTime = e.Args.Contains("--software", StringComparer.OrdinalIgnoreCase);
        if (settings.SoftwareRendering || softwareThisTime)
        {
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            Log.App.Info("Drawing in software, without the graphics card");
        }
        // (Daisy's App's settings from before its tools became sub-tabs; the wrapper never had them)
        if (AppPaths.IsDaisysApp)
        {
            try { ModuleMoves.Apply(settings); }
            catch (Exception ex) { ErrorLog.Write("Moving settings to the Video and Hardware tabs", ex); }
        }
        try { ModuleMoves.LogsToTools(settings); }
        catch (Exception ex) { ErrorLog.Write("Moving Logs to the Tools tab", ex); }

        // the wrapper: modules downloaded (or taken off) since the last run go in place before anything loads
        if (AppPaths.IsWrapper)
        {
            try { Updates.ModuleStore.ApplyPending(); }
            catch (Exception ex) { ErrorLog.Write("Putting downloaded modules in place", ex); }
        }

        Loc.Init(settings.Language);
        // Settings, General, Storage: the daily clean-up, if it's on
        Shell.Storage.StartAutoClean(settings);
        ThemeManager.Apply(settings.Theme);

        // Every applet in the modules folder, except the ones switched off in Settings → General.
        var applets = new List<IApplet>();
        // (the wrapper with none yet asks which to download, once its window shows)
        var failed = AppletCatalog.All.Count == 0 && AppletCatalog.Failed.Count == 0 && !AppPaths.IsWrapper
            ? new List<string> { F("No modules found: the modules folder next to {0}.exe is missing or empty. Reinstalling puts them back.", AppPaths.ShortName) }
            : AppletCatalog.Failed.Select(f => F("The {0} module couldn't load: {1}", f.Module, f.Error)).ToList();
        var folderOf = new Dictionary<IApplet, string>();
        // (a module's own sub-tabs switched off in Settings → General → Modules: the modules don't make them)
        ToolSwitches.Off = new HashSet<string>(settings.DisabledTools, StringComparer.OrdinalIgnoreCase);
        bool IsOn(AppletAttribute meta) => AppletCatalog.IsOn(meta, settings);
        foreach (var entry in AppletCatalog.All)
        {
            // (a tab of other modules' applets, Gaming, with every one of them switched off: off too)
            if (!IsOn(entry.Meta) || (entry.Type == null && entry.Tools.Count > 0 && !entry.Tools.Any(t => IsOn(t.Meta))))
            {
                Log.App.Info($"{entry.Meta.Id} is switched off: not loaded");
                continue;
            }
            var log = Log.For(entry.Folder);
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var applet = entry.Create(IsOn);
                applets.Add(applet);
                folderOf[applet] = entry.Folder;
                log.Info($"{entry.Meta.Id} created in {sw.ElapsedMilliseconds} ms");
            }
            catch (Exception ex)
            {
                log.Error($"{entry.Meta.Id} couldn't be created", ex);
                ErrorLog.Write($"{entry.Meta.Id} create", ex);
                failed.Add(F("{0} couldn't load: {1}", Any(entry.Meta.Title), (ex.InnerException ?? ex).Message));
            }
        }
        // what each module's sub-tabs are, for Settings → General → Modules to list (kept for when a module is off)
        ModuleTools.Remember(settings, ToolSwitches.Declared);
        var built = System.Diagnostics.Stopwatch.StartNew();
        window = new MainWindow(settings, applets);
        Log.App.Info($"Main window built in {built.ElapsedMilliseconds} ms");
        MainWindow = window;
        HangWatch.Start(new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle());

        foreach (var applet in applets)
        {
            var log = Log.For(folderOf[applet]);
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                applet.Start();
                log.Info($"{applet.Meta.Id} started in {sw.ElapsedMilliseconds} ms");
            }
            catch (Exception ex)
            {
                log.Error($"{applet.Meta.Id} couldn't start", ex);
                ErrorLog.Write($"{applet.Meta.Id}.Start", ex);
                failed.Add(F("{0} couldn't start: {1}", Any(applet.Meta.Title), ex.Message));
            }
        }
        // the Status overlay's keyboard keys (Core's; not in a product)
        if (AppPaths.Product == null) StatusOverlay.Start();
        // keys for programs run as administrator (a product sends none)
        if (AppPaths.Product == null) Shared.Win32.AdminInput.Start();
        if (failed.Count > 0)
        {
            Log.App.Warn("Shown at startup: " + string.Join(" ", failed));
            window.ShowNotice(string.Join(" ", failed));
        }

        // (a file opened with the app opens in its own window: the main one stays in the tray, if it can)
        bool startHidden = (e.Args.Contains("--tray", StringComparer.OrdinalIgnoreCase) || openFile != null && !OpenFiles.IsLink(openFile) && OpenFiles.Handler != null) && settings.RunInTray;
        if (!startHidden) window.Show();
        Log.App.Info(startHidden ? "Started hidden in the tray" : "Window shown");
        if (SettingsBackup.Restored is { } restored) window.ShowNotice(restored, SettingsBackup.RestoreFailed ? DaisysApp.MainWindow.NoticeKind.Problem : DaisysApp.MainWindow.NoticeKind.Info);
        if (softwareThisTime && !settings.SoftwareRendering)
            window.ShowNotice(T("The graphics card left the window blank, so it's drawn without it this time. Resetting the graphics driver (Win+Ctrl+Shift+B) or restarting Windows usually fixes that; if it keeps happening, switch on Draw without the graphics card in Settings → General → Appearance."));
        else if (!settings.SoftwareRendering) BlankWindowCheck.Watch(window);

        var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName);
        new Thread(() =>
        {
            var handles = new WaitHandle[] { showEvent, exitEvent };
            while (true)
            {
                if (WaitHandle.WaitAny(handles) == 0) Dispatcher.BeginInvoke(window.ShowFromTray);
                else Dispatcher.BeginInvoke(window.ExitApp);
            }
        }) { IsBackground = true, Name = "DaisysApp instance listener" }.Start();

        void Open(string path)
        {
            if (OpenFiles.IsLink(path))
            {
                OpenLink(path);
                return;
            }
            Log.App.Info($"Opening {path}");
            if (OpenFiles.Handler is { } open)
            {
                try { open(path); return; }
                catch (Exception ex) { ErrorLog.Write("Opening " + path, ex); window.ShowFromTray(); window.ShowNotice(F("Couldn't open {0}: {1}", System.IO.Path.GetFileName(path), ex.Message)); return; }
            }
            window.ShowFromTray();
            window.ShowNotice(F("{0} can't be opened here: Tools → Notepad is switched off.", System.IO.Path.GetFileName(path)));
        }
        // (since 4.18.0) a daisysapp:// link: to the module for its kind ("daisysapp://session/…": SimEffects → Analysis)
        void OpenLink(string link)
        {
            Log.App.Info($"Opening a link: {(link.Length > 200 ? link[..200] : link)}");
            if (Uri.TryCreate(link, UriKind.Absolute, out var uri) && OpenFiles.Links.TryGetValue(uri.Host, out var handler))
            {
                try { handler(uri); return; }
                catch (Exception ex) { ErrorLog.Write("Opening a link", ex); window.ShowFromTray(); window.ShowNotice(F("Couldn't open the link: {0}", ex.Message)); return; }
            }
            window.ShowFromTray();
            window.ShowNotice(uri?.Host.Equals("session", StringComparison.OrdinalIgnoreCase) == true
                ? T("A shared session can't be opened here: SimEffects → Analysis is switched off.") : T("That link isn't one Daisy's App knows."));
        }
        if (openFile != null) Open(openFile);
        FileHandoff.RegisterLinks();
        FileHandoff.Listen(path => Dispatcher.BeginInvoke(() =>
        {
            if (!path.StartsWith(SayPrefix, StringComparison.Ordinal)) Open(path);
            else if (Speech.Say is { } say) say(path[SayPrefix.Length..]);
            else Log.App.Info("--say: the AI module isn't loaded");
        }));

        // Restart Manager (installer / auto-update) and Windows shutdown must be able to close the app.
        SessionEnding += (_, _) => window.PrepareForSessionEnd();

        if (settings.AutoCheckUpdates) _ = window.CheckForUpdatesAsync(manual: false);
    }
}

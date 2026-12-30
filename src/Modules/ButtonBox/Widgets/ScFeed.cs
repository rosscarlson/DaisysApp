using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>(4.33.0h) Star Citizen's own telemetry: the game's local gRPC service (sc.game.telemetry.v1, RSI's SDK
/// 5.0.4; Options → Comms, FOIP, VR &amp; Head Tracking → Game Telemetry: Yes), read while a Star Citizen widget is
/// showing. Plain HTTP/2 to 127.0.0.1:2942 with "authorization: Bearer &lt;passphrase&gt;"; the frames decoded by hand
/// (no gRPC packages). Read only: no game actions are sent. Other apps (RSI's launcher add-ons, StarDeck) can read it at
/// the same time.</summary>
internal static class ScFeed
{
    private static readonly Logging.Logger log = Logging.Log.Here;
    private static readonly object gate = new();
    private static int wants;
    private static CancellationTokenSource? run;

    /// <summary>The passphrase typed in the connections window (empty: the game's own, read from its files).</summary>
    public static volatile string Passphrase = "";
    public static volatile int Port = 2942;

    /// <summary>The newest frame (null: none for 2 s), and why there's none.</summary>
    public static volatile ScReading? Latest;
    private static long vitalsLogged;
    public static volatile string Status = "";
    /// <summary>The passphrase found in the game's files (for the connections window), and where.</summary>
    public static volatile string? Found;

    private static long latestAt;

    public static ScReading? Fresh => Latest is { } r && Environment.TickCount64 - Interlocked.Read(ref latestAt) < 2000 ? r : null;

    /// <summary>Held while a widget wants the game's figures; the service is read until the last is let go.</summary>
    public static IDisposable Want()
    {
        lock (gate)
        {
            if (wants++ == 0)
            {
                run = new CancellationTokenSource();
                var token = run.Token;
                Task.Run(() => Loop(token));
            }
        }
        return new Release();
    }

    /// <summary>Reconnects now (a new passphrase or port).</summary>
    public static void Restart()
    {
        lock (gate)
        {
            if (wants == 0) return;
            run?.Cancel();
            run = new CancellationTokenSource();
            var token = run.Token;
            Task.Run(() => Loop(token));
        }
    }

    private sealed class Release : IDisposable
    {
        private int done;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref done, 1) != 0) return;
            lock (gate)
            {
                if (--wants > 0) return;
                run?.Cancel();
                run = null;
                Latest = null;
            }
        }
    }

    private static async Task Loop(CancellationToken token)
    {
        using var http = new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(2), EnableMultipleHttp2Connections = false })
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        var contract = new ScContractCache();
        while (!token.IsCancellationRequested)
        {
            int wait = 3000;
            try
            {
                string pass = Passphrase.Trim();
                if (pass.Length == 0) pass = Found = FindPassphrase() ?? "";
                if (pass.Length == 0 && !IsRunning()) { Status = T("Star Citizen isn't running"); await Task.Delay(wait, token); continue; }
                using var req = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{Port}/sc.game.telemetry.v1.GameTelemetryService/TelemetryStream")
                {
                    Version = HttpVersion.Version20,
                    VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                    // an empty TelemetryStreamRequest: not compressed, 0 bytes long
                    Content = new ByteArrayContent(new byte[5]),
                };
                req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
                req.Headers.TE.Add(new TransferCodingWithQualityHeaderValue("trailers"));
                if (pass.Length > 0) req.Headers.TryAddWithoutValidation("authorization", "Bearer " + pass);
                using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
                if (Refused(res.Headers, out wait)) continue;
                using var body = await res.Content.ReadAsStreamAsync(token);
                var head = new byte[5];
                // "Connected" only once a frame comes: the game opens the stream, then refuses a wrong passphrase
                bool first = true;
                while (!token.IsCancellationRequested)
                {
                    if (!await Fill(body, head, token)) break;
                    int len = (head[1] << 24) | (head[2] << 16) | (head[3] << 8) | head[4];
                    if (len < 0 || len > 4 << 20) throw new InvalidDataException("frame of " + len);
                    var msg = new byte[len];
                    if (!await Fill(body, msg, token)) break;
                    if (head[0] != 0) continue; // compressed: not asked for
                    var r = ScReading.Parse(msg, contract);
                    Latest = r;
                    // (4.35.1k) the vitals as the game sends them, once a minute: to see what water and food really read
                    if (r.HasActor && Environment.TickCount64 - vitalsLogged > 60_000)
                    {
                        vitalsLogged = Environment.TickCount64;
                        log.Info($"Star Citizen vitals: health {r.Health}/{r.HealthMax}, oxygen {r.Oxygen}/{r.OxygenMax}, food {r.Hunger}/{r.HungerMax}, water {r.Thirst}/{r.ThirstMax}");
                    }
                    if (first) { first = false; Status = T("Connected"); }
                    Interlocked.Exchange(ref latestAt, Environment.TickCount64);
                }
                if (Refused(res.TrailingHeaders, out wait)) continue;
                Status = T("Star Citizen stopped sending");
                wait = 1000;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
            catch (HttpRequestException ex)
            {
                // nothing listening: the game isn't running, or its telemetry is off
                Status = IsRunning() ? T("Turn on Game Telemetry in Star Citizen (Options → Comms, FOIP, VR & Head Tracking)") : T("Star Citizen isn't running");
                log.Debug($"Star Citizen telemetry: {ex.Message}");
            }
            catch (Exception ex)
            {
                Status = T("Star Citizen's telemetry: ") + ex.Message;
                log.Warn($"Star Citizen telemetry: {ex.Message}");
            }
            try { await Task.Delay(wait, token); } catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>A gRPC error in the headers or trailers: says why, and how long to wait before trying again.</summary>
    private static bool Refused(HttpHeaders h, out int wait)
    {
        wait = 3000;
        if (!h.TryGetValues("grpc-status", out var v) || v.FirstOrDefault() is not { } code || code == "0") return false;
        Status = code switch
        {
            "16" => T("Wrong passphrase: copy Game Telemetry Passphrase from Star Citizen's options into ButtonBox connections"),
            "14" => T("Star Citizen has no telemetry passphrase yet"),
            "8" => T("Star Citizen is refusing for a moment (wrong passphrases)"),
            _ => F("Star Citizen's telemetry said {0}", h.TryGetValues("grpc-message", out var m) ? Uri.UnescapeDataString(m.FirstOrDefault() ?? code) : code),
        };
        if (code == "16") wait = 5000;
        return true;
    }

    private static async Task<bool> Fill(Stream s, byte[] into, CancellationToken token)
    {
        int at = 0;
        while (at < into.Length)
        {
            int n = await s.ReadAsync(into.AsMemory(at), token);
            if (n == 0) return false;
            at += n;
        }
        return true;
    }

    private static bool IsRunning()
    {
        try { return System.Diagnostics.Process.GetProcessesByName("StarCitizen").Length > 0; }
        catch { return false; }
    }

    private static readonly Regex cfgLine = new(@"^\s*server\.game\.telemetry\.passphrase\s*=?\s*(\S+)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
    private static readonly Regex attr = new(@"name=""GameTelemetryPassphrase""\s+value=""([^""]*)""", RegexOptions.IgnoreCase);

    /// <summary>The passphrase the game uses: user.cfg's, else the one it saved in the profile (attributes.xml), from
    /// the running game's folder or the usual install places (LIVE first).</summary>
    public static string? FindPassphrase()
    {
        foreach (var dir in GameFolders())
        {
            try
            {
                var cfg = Path.Combine(dir, "user.cfg");
                if (File.Exists(cfg) && cfgLine.Match(File.ReadAllText(cfg)) is { Success: true } m) return m.Groups[1].Value;
                var xml = Path.Combine(dir, "user", "client", "0", "Profiles", "default", "attributes.xml");
                if (File.Exists(xml) && attr.Match(File.ReadAllText(xml)) is { Success: true } a && a.Groups[1].Value.Length > 0) return WebUtility.HtmlDecode(a.Groups[1].Value);
            }
            catch (Exception ex) { log.Debug($"Star Citizen passphrase in {dir}: {ex.Message}"); }
        }
        return null;
    }

    /// <summary>Game folders (…\StarCitizen\LIVE and its siblings): the running game's first.</summary>
    private static IEnumerable<string> GameFolders()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();
        try
        {
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("StarCitizen"))
            {
                try
                {
                    // …\StarCitizen\LIVE\Bin64\StarCitizen.exe
                    var exe = p.MainModule?.FileName;
                    var live = exe == null ? null : Path.GetDirectoryName(Path.GetDirectoryName(exe));
                    if (live != null) list.Add(live);
                }
                catch { }
            }
        }
        catch { }
        var roots = new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };
        foreach (var d in DriveInfo.GetDrives())
        {
            if (d.DriveType != DriveType.Fixed) continue;
            roots.Add(d.RootDirectory.FullName);
            roots.Add(Path.Combine(d.RootDirectory.FullName, "Games"));
            roots.Add(Path.Combine(d.RootDirectory.FullName, "Program Files"));
        }
        foreach (var root in roots)
        {
            var sc = Path.Combine(root, "Roberts Space Industries", "StarCitizen");
            try
            {
                if (!Directory.Exists(sc)) continue;
                list.Add(Path.Combine(sc, "LIVE"));
                list.AddRange(Directory.GetDirectories(sc));
            }
            catch { }
        }
        foreach (var d in list) if (Directory.Exists(d) && seen.Add(d)) yield return d;
    }
}

/// <summary>The tracked contract's details, kept between frames (the game sends them only when they change).</summary>
internal sealed class ScContractCache
{
    public uint Revision;
    public ScContract? Details;
}

internal sealed record ScContract(string Title, string Giver, string Objective, int Done, int Total, long EndsAtMs);

internal sealed record ScWeapon(string Name, bool Powered, bool Ready, bool InPreset);

/// <summary>One telemetry frame, decoded (RSI SDK 5.0.4's types.proto; field numbers in the comments). NaN: not sent.</summary>
internal sealed class ScReading
{
    public ulong Sequence;
    public int GameState;       // 1 front end, 2 loading, 3 in game
    public bool MenuOpen;

    // vehicle (3): only while the player controls one
    public bool InVehicle;
    public string Ship = "", Manufacturer = "";
    public int VehicleType;     // 1 spaceship, 2 ground, 3 gravlev, 4 boat
    public bool Lights;
    public int DoorOpen, DoorLock; // 0 none; open 1 / closed 2; unlocked 1 / locked 2
    /// <summary>Warning lights: PWR, WPN, THR, SHLD, COOL, QDRV, RADR, PROX, HIT, MISL (0 none, 1 nominal, 2 off,
    /// 3 minor flashing, 4 minor on, 5 major flashing, 6 major on).</summary>
    public readonly int[] Warnings = new int[10];
    public bool HasWarnings;
    public bool Landed;
    public int Gear, Vtol;      // 0 none, 1 retracted, 2 deploying, 3 deployed, 4 retracting
    public float Speed = float.NaN, Fuel = float.NaN, QuantumFuel = float.NaN, G = float.NaN, GMax = float.NaN;
    public float Altitude = float.NaN, RadarAltitude = float.NaN, ClimbRate = float.NaN, Heading = float.NaN, Density = float.NaN;
    public bool Boosting, BoostCritical;
    public float BoostOutput = float.NaN, BoostReserve = float.NaN;
    /// <summary>Flight assists: (enabled, active) each.</summary>
    public (bool On, bool Active) Coupled, Esp, GravComp, GSafe, Cruise, SpeedLimiter, Proximity, LandingAssist, Stability;
    public bool HasPower;
    /// <summary>Powered: power plants, engines, weapons, coolers, life support, gravity, sensors, shield generators,
    /// shield emitters.</summary>
    public readonly bool[] Power = new bool[9];
    public float Shields = float.NaN;
    public float[] Faces = Array.Empty<float>(); // front, back, left, right (1, 2 or 4)
    public float Hull = float.NaN;
    public int MasterMode;      // 0 none, 1 NAV, 2 SCM, 3 stealth
    public bool Spooled;
    public int Quantum;         // 0 none, 1 off, 2 idle, 3 aligning, 4 travelling, 5 cooldown
    public float QuantumSpool = float.NaN, QuantumCalibration = float.NaN, QuantumEta = float.NaN;
    public double QuantumDistance = double.NaN;
    public string QuantumTo = "";

    // weapons (4)
    public bool HasWeapons;
    public string Preset = "";
    public List<ScWeapon> Weapons = new();
    public int Decoys = -1, Noise = -1;
    public bool GimbalsLocked;

    // actor (6)
    public bool HasActor;
    public float Health = float.NaN, HealthMax = float.NaN, Oxygen = float.NaN, OxygenMax = float.NaN, Hunger = float.NaN, HungerMax = float.NaN,
        Thirst = float.NaN, ThirstMax = float.NaN, BodyTemp = float.NaN, HeartRate = float.NaN, Gravity = float.NaN, Pressure = float.NaN;
    public int Locomotion, CrewRole, OperatorMode; // locomotion 1 on foot, 2 EVA, 3 seated
    /// <summary>(4.33.0i) Drugs: 0 sober, 1 mildly intoxicated, 2 intoxicated, 3 overdosed.</summary>
    public int Intoxication;
    public string Seat = "", Player = "", Jurisdiction = "";
    public long Uec;
    public List<string> Location = new();
    public bool Armistice;
    public uint CrimeStat;
    public ScContract? Contract;
    public float OutsideTemp = float.NaN, Radiation = float.NaN;
    public bool Breathable;

    // game debug (9.5)
    public float Fps = float.NaN, Ping = float.NaN;

    public static ScReading Parse(byte[] b, ScContractCache contract)
    {
        var r = new ScReading();
        bool contractSeen = false;
        var p = new Pb(b, 0, b.Length);
        while (p.Next(out int f, out int wt))
        {
            switch (f)
            {
                case 1: { var h = p.Sub(); while (h.Next(out int g, out int w)) { if (g == 1) r.Sequence = h.Varint(); else h.Skip(w); } break; }
                case 3: r.ParseVehicle(p.Sub()); break;
                case 4: r.ParseWeapons(p.Sub()); break;
                case 6: contractSeen = r.ParseActor(p.Sub(), contract); break;
                case 9: r.ParseGame(p.Sub()); break;
                default: p.Skip(wt); break;
            }
        }
        if (!contractSeen) { contract.Details = null; contract.Revision = 0; }
        r.Contract = contract.Details;
        return r;
    }

    private void ParseGame(Pb p)
    {
        while (p.Next(out int f, out int wt))
        {
            if (f == 1) GameState = (int)p.Varint();
            else if (f == 2) MenuOpen = p.Varint() != 0;
            else if (f == 5)
            {
                var d = p.Sub();
                while (d.Next(out int g, out int w))
                {
                    if (g == 1) Fps = d.Float();
                    else if (g == 7) { var n = d.Sub(); while (n.Next(out int h, out int x)) { if (h == 1) Ping = n.Float(); else n.Skip(x); } }
                    else d.Skip(w);
                }
            }
            else p.Skip(wt);
        }
    }

    private void ParseVehicle(Pb frame)
    {
        while (frame.Next(out int f, out int wt))
        {
            if (f != 2) { frame.Skip(wt); continue; }
            InVehicle = true;
            var p = frame.Sub();
            while (p.Next(out int g, out int w))
            {
                switch (g)
                {
                    case 1: Ship = p.Text(); break;
                    case 3: Manufacturer = p.Text(); break;
                    case 4: VehicleType = (int)p.Varint(); break;
                    case 5: Lights = p.Varint() != 0; break;
                    case 6: { var d = p.Sub(); while (d.Next(out int h, out int x)) { if (h == 1) DoorOpen = (int)d.Varint(); else if (h == 2) DoorLock = (int)d.Varint(); else d.Skip(x); } break; }
                    case 7: { HasWarnings = true; var a = p.Sub(); while (a.Next(out int h, out int x)) { if (h is >= 1 and <= 10 && x == 0) Warnings[h - 1] = (int)a.Varint(); else a.Skip(x); } break; }
                    case 8: ParseFlight(p.Sub()); break;
                    case 9: { HasPower = true; var a = p.Sub(); while (a.Next(out int h, out int x)) { if (h is >= 1 and <= 9 && x == 0) Power[h - 1] = a.Varint() != 0; else a.Skip(x); } break; }
                    case 10:
                    {
                        var s = p.Sub();
                        Shields = 0;
                        var faces = new List<float>();
                        while (s.Next(out int h, out int x))
                        {
                            if (h == 1) Shields = s.Float();
                            else if (h == 2 && x == 2) { var pk = s.Sub(); while (pk.Left >= 4) faces.Add(pk.Fixed32()); }
                            else if (h == 2 && x == 5) faces.Add(s.Float());
                            else s.Skip(x);
                        }
                        Faces = faces.ToArray();
                        break;
                    }
                    case 11: Hull = p.Float(); break;
                    case 12: { var m = p.Sub(); MasterMode = 0; while (m.Next(out int h, out int x)) { if (h == 1) MasterMode = (int)m.Varint(); else if (h == 2) Spooled = m.Varint() != 0; else m.Skip(x); } break; }
                    case 13: ParseQuantum(p.Sub()); break;
                    default: p.Skip(w); break;
                }
            }
        }
    }

    private void ParseFlight(Pb p)
    {
        while (p.Next(out int f, out int wt))
        {
            if (f == 1)
            {
                var s = p.Sub();
                while (s.Next(out int g, out int w))
                {
                    if (g == 1) Landed = s.Varint() != 0;
                    else if (g == 2) Gear = (int)s.Varint();
                    else if (g == 3) Vtol = (int)s.Varint();
                    else s.Skip(w);
                }
            }
            else if (f == 2)
            {
                var s = p.Sub();
                while (s.Next(out int g, out int w))
                {
                    if (w != 2) { s.Skip(w); continue; }
                    var a = Availability(s.Sub());
                    switch (g)
                    {
                        case 1: Coupled = a; break;
                        case 2: Esp = a; break;
                        case 3: GravComp = a; break;
                        case 4: GSafe = a; break;
                        case 5: Cruise = a; break;
                        case 7: SpeedLimiter = a; break;
                        case 8: Proximity = a; break;
                        case 9: LandingAssist = a; break;
                        case 10: Stability = a; break;
                    }
                }
            }
            else if (f == 3)
            {
                var s = p.Sub();
                Speed = 0; Fuel = 0; RadarAltitude = 0; ClimbRate = 0; Heading = 0;
                while (s.Next(out int g, out int w))
                {
                    switch (g)
                    {
                        case 1: Speed = s.Float(); break;
                        case 2: Fuel = s.Float(); break;
                        case 3: QuantumFuel = s.Float(); break;
                        case 4: { var gm = s.Sub(); G = 0; while (gm.Next(out int h, out int x)) { if (h == 1) G = gm.Float(); else if (h == 2) GMax = gm.Float(); else gm.Skip(x); } break; }
                        case 5:
                        {
                            var bo = s.Sub();
                            BoostOutput = 0; BoostReserve = 0;
                            while (bo.Next(out int h, out int x))
                            {
                                if (h == 1) Boosting = bo.Varint() != 0;
                                else if (h == 2) BoostOutput = bo.Float();
                                else if (h == 3) BoostReserve = bo.Float();
                                else if (h == 4) BoostCritical = bo.Varint() != 0;
                                else bo.Skip(x);
                            }
                            break;
                        }
                        case 6: Altitude = s.Float(); break;
                        case 7: RadarAltitude = s.Float(); break;
                        case 8: ClimbRate = s.Float(); break;
                        case 9: Density = s.Float(); break;
                        case 10: Heading = s.Float(); break;
                        default: s.Skip(w); break;
                    }
                }
            }
            else p.Skip(wt);
        }
    }

    private static (bool, bool) Availability(Pb p)
    {
        bool on = false, active = false;
        while (p.Next(out int f, out int w))
        {
            if (f == 1) on = p.Varint() != 0;
            else if (f == 2) active = p.Varint() != 0;
            else p.Skip(w);
        }
        return (on, active);
    }

    private void ParseQuantum(Pb p)
    {
        Quantum = 0; QuantumSpool = 0; QuantumCalibration = 0;
        while (p.Next(out int f, out int w))
        {
            switch (f)
            {
                case 1: Quantum = (int)p.Varint(); break;
                case 2: QuantumSpool = p.Float(); break;
                case 3: QuantumCalibration = p.Float(); break;
                case 4: QuantumTo = LocationName(p.Sub()); break;
                case 5: QuantumEta = p.Float(); break;
                case 6: QuantumDistance = p.Double(); break;
                default: p.Skip(w); break;
            }
        }
    }

    private static string LocationName(Pb p)
    {
        string id = "", name = "";
        while (p.Next(out int f, out int w))
        {
            if (f == 1) id = p.Text();
            else if (f == 2) name = p.Text();
            else p.Skip(w);
        }
        return name.Length > 0 ? name : id;
    }

    private void ParseWeapons(Pb p)
    {
        HasWeapons = true;
        while (p.Next(out int f, out int wt))
        {
            switch (f)
            {
                case 1: { var s = p.Sub(); while (s.Next(out int g, out int w)) { if (g == 8) GimbalsLocked = s.Varint() != 0; else s.Skip(w); } break; }
                case 3: Preset = p.Text(); break;
                case 4:
                {
                    var s = p.Sub();
                    string name = ""; bool powered = false, ready = false, preset = false;
                    while (s.Next(out int g, out int w))
                    {
                        if (g == 1) name = s.Text();
                        else if (g == 2) powered = s.Varint() != 0;
                        else if (g == 3) ready = s.Varint() != 0;
                        else if (g == 4) preset = s.Varint() != 0;
                        else s.Skip(w);
                    }
                    Weapons.Add(new ScWeapon(name, powered, ready, preset));
                    break;
                }
                case 5:
                {
                    var s = p.Sub();
                    int type = 0, amount = 0;
                    while (s.Next(out int g, out int w))
                    {
                        if (g == 1) type = (int)s.Varint();
                        else if (g == 2) amount = (int)s.Varint();
                        else s.Skip(w);
                    }
                    if (type == 1) Decoys = Math.Max(0, Decoys) + amount;
                    else if (type == 2) Noise = Math.Max(0, Noise) + amount;
                    break;
                }
                default: p.Skip(wt); break;
            }
        }
    }

    /// <summary>The actor frame; whether it had a tracked contract.</summary>
    private bool ParseActor(Pb p, ScContractCache contract)
    {
        HasActor = true;
        bool tracked = false;
        while (p.Next(out int f, out int wt))
        {
            if (f == 1)
            {
                var v = p.Sub();
                while (v.Next(out int g, out int w))
                {
                    switch (g)
                    {
                        case 1: (Health, HealthMax) = Gauge(v.Sub()); break;
                        case 2: (Oxygen, OxygenMax) = Gauge(v.Sub()); break;
                        case 3: (Hunger, HungerMax) = Gauge(v.Sub()); break;
                        case 4: (Thirst, ThirstMax) = Gauge(v.Sub()); break;
                        case 5: BodyTemp = Gauge(v.Sub()).Item1; break;
                        case 7: HeartRate = v.Float(); break;
                        case 8: Gravity = v.Float(); break;
                        case 9: Pressure = v.Float(); break;
                        case 10: Intoxication = (int)v.Varint(); break;
                        default: v.Skip(w); break;
                    }
                }
            }
            else if (f == 2)
            {
                var s = p.Sub();
                while (s.Next(out int g, out int w))
                {
                    switch (g)
                    {
                        case 1: Locomotion = (int)s.Varint(); break;
                        case 2: CrewRole = (int)s.Varint(); break;
                        case 3: Seat = s.Text(); break;
                        case 4: Uec = (long)s.Varint(); break;
                        case 5: OperatorMode = (int)s.Varint(); break;
                        case 6:
                        {
                            var l = s.Sub();
                            while (l.Next(out int h, out int x))
                            {
                                if (h == 1) Location.Add(LocationName(l.Sub()));
                                else if (h == 2) Jurisdiction = LocationName(l.Sub());
                                else if (h == 3) Armistice = l.Varint() != 0;
                                else l.Skip(x);
                            }
                            break;
                        }
                        case 7: tracked = true; ParseContract(s.Sub(), contract); break;
                        case 8: CrimeStat = (uint)s.Varint(); break;
                        case 9: Player = s.Text(); break;
                        default: s.Skip(w); break;
                    }
                }
            }
            else if (f == 3)
            {
                var e = p.Sub();
                OutsideTemp = 0; Radiation = 0;
                while (e.Next(out int g, out int w))
                {
                    if (g == 1) OutsideTemp = e.Float();
                    else if (g == 2) Radiation = e.Float();
                    else if (g == 3) Breathable = e.Varint() != 0;
                    else e.Skip(w);
                }
            }
            else p.Skip(wt);
        }
        return tracked;
    }

    private static void ParseContract(Pb p, ScContractCache cache)
    {
        uint revision = 0;
        ScContract? details = null;
        while (p.Next(out int f, out int w))
        {
            if (f == 1) revision = (uint)p.Varint();
            else if (f == 2)
            {
                var d = p.Sub();
                string title = "", giver = "", objective = "";
                int done = 0, total = 0;
                long ends = 0;
                while (d.Next(out int g, out int x))
                {
                    switch (g)
                    {
                        case 2: title = d.Text(); break;
                        case 3: giver = d.Text(); break;
                        case 4: { var o = d.Sub(); while (o.Next(out int h, out int y)) { if (h == 1) objective = o.Text(); else o.Skip(y); } break; }
                        case 5: done = (int)d.Varint(); break;
                        case 6: total = (int)d.Varint(); break;
                        case 7: ends = (long)d.Varint(); break;
                        default: d.Skip(x); break;
                    }
                }
                details = new ScContract(title, giver, objective, done, total, ends);
            }
            else p.Skip(w);
        }
        if (details != null) cache.Details = details;
        else if (revision != cache.Revision) cache.Details = null;
        cache.Revision = revision;
    }

    private static (float, float) Gauge(Pb p)
    {
        float cur = 0, max = 0;
        while (p.Next(out int f, out int w))
        {
            if (f == 1) cur = p.Float();
            else if (f == 2) max = p.Float();
            else p.Skip(w);
        }
        return (cur, max);
    }
}

/// <summary>A protobuf reader over a slice of bytes (proto3 wire format: varints, fixed 32 / 64, length-delimited).</summary>
internal struct Pb
{
    private readonly byte[] b;
    private int at;
    private readonly int end;

    public Pb(byte[] b, int at, int end) { this.b = b; this.at = at; this.end = end; }

    public int Left => end - at;

    public bool Next(out int field, out int wire)
    {
        field = wire = 0;
        if (at >= end) return false;
        ulong tag = Varint();
        field = (int)(tag >> 3);
        wire = (int)(tag & 7);
        return field > 0;
    }

    public ulong Varint()
    {
        ulong v = 0;
        for (int shift = 0; shift < 64 && at < end; shift += 7)
        {
            byte x = b[at++];
            v |= (ulong)(x & 0x7F) << shift;
            if ((x & 0x80) == 0) return v;
        }
        return v;
    }

    public float Fixed32()
    {
        if (at + 4 > end) { at = end; return float.NaN; }
        float v = BitConverter.ToSingle(b, at);
        at += 4;
        return v;
    }

    public float Float() => Fixed32();

    public double Double()
    {
        if (at + 8 > end) { at = end; return double.NaN; }
        double v = BitConverter.ToDouble(b, at);
        at += 8;
        return v;
    }

    public Pb Sub()
    {
        int len = (int)Varint();
        int start = at, stop = Math.Min(end, at + Math.Max(0, len));
        at = stop;
        return new Pb(b, start, stop);
    }

    public string Text()
    {
        var s = Sub();
        return Encoding.UTF8.GetString(s.b, s.at, s.end - s.at);
    }

    public void Skip(int wire)
    {
        switch (wire)
        {
            case 0: Varint(); break;
            case 1: at = Math.Min(end, at + 8); break;
            case 2: Sub(); break;
            case 5: at = Math.Min(end, at + 4); break;
            default: at = end; break;
        }
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DaisysApp.Shared.Hotkeys;

/// <summary>
/// Click, then press a key combination (with Ctrl, Alt or Shift) to set a global shortcut; Esc cancels. With
/// <see cref="AllowControllerButtons"/> a controller / wheel button can be pressed instead. Every shortcut in the app
/// (<see cref="Hotkeys"/>) is paused while listening, so a combination already used elsewhere can still be typed.
/// Give it a <see cref="Hotkey"/> and it does the rest: what may be pressed, storing it, and a line under it when the
/// shortcut is taken by another program or used by another binding too.
/// </summary>
public partial class ShortcutBox : UserControl
{
    private Action? suspend, resume;
    private IDisposable? controllers, paused;
    private string? value;
    private bool listening;
    private Hotkey? hotkey;

    /// <summary>(Core 0.74) Only the button box's inputs are taken while listening (kept for every box until DA closes).</summary>
    private static bool boxOnly;

    public ShortcutBox()
    {
        InitializeComponent();
        BoxOnly.Content = T("ButtonBox only: link it to the box's button, switch or knob");
        BoxOnly.ToolTip = T("Listens to the button box alone, linked to it directly (not as a joystick button or a key)");
        NotifyBox.ToolTip = T("Show its press on the Status overlay");
        System.Windows.Automation.AutomationProperties.SetName(NotifyBox, T("Show on the Status overlay"));
        Show();
        Loaded += (_, _) => Watch(true);
        Unloaded += (_, _) =>
        {
            if (listening) StopListening();
            Watch(false);
        };
    }

    public ShortcutBox(Hotkey hotkey) : this() => Hotkey = hotkey;

    /// <summary>The binding it shows and sets.</summary>
    public Hotkey? Hotkey
    {
        get => hotkey;
        set
        {
            Watch(false);
            hotkey = value;
            if (value != null)
            {
                AllowControllerButtons = value.Spec.Buttons;
                AllowPlainKeys = value.Spec.Plain;
                System.Windows.Automation.AutomationProperties.SetName(this, value.Spec.Name);
            }
            if (IsLoaded) Watch(true);
            Reload();
        }
    }

    /// <summary>The × that clears it (Settings → Shortcuts has a Delete instead).</summary>
    public bool ShowClear
    {
        get => ClearButton.Visibility == Visibility.Visible;
        set => ClearButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>A set shortcut stays shown until it's cleared with the ×, which then listens for the new one.</summary>
    public bool ClearFirst { get; set; }

    /// <summary>Starts listening, as a click does (a window that opens to pick one).</summary>
    public void Listen()
    {
        if (!listening) Capture_Click(this, new RoutedEventArgs());
    }

    private bool watching;

    private void Watch(bool on)
    {
        if (hotkey == null || on == watching) return;
        watching = on;
        if (on) hotkey.Changed += Reload; else hotkey.Changed -= Reload;
    }

    private void Reload()
    {
        if (hotkey == null) return;
        if (!listening) value = hotkey.Value;
        Show();
    }

    /// <summary>Raised when the shortcut is set or cleared.</summary>
    public event Action? Changed;

    /// <summary>Also accept a game controller / wheel button press.</summary>
    public bool AllowControllerButtons { get; set; }

    /// <summary>Also accept a key by itself, without Ctrl, Alt or Shift (F9, NumPad5…).</summary>
    public bool AllowPlainKeys { get; set; }

    /// <summary>Called when listening starts and stops, to pause and restore the owner's registered hotkeys.</summary>
    public void Attach(Action suspend, Action resume)
    {
        this.suspend = suspend;
        this.resume = resume;
    }

    public string? Value
    {
        get => value;
        set
        {
            this.value = string.IsNullOrWhiteSpace(value) ? null : value;
            Show();
        }
    }

    /// <summary>The button box's inputs can be picked (its module is there, and buttons may be).</summary>
    private bool BoxListen => AllowControllerButtons && BoxInputs.Provided;

    private void Show()
    {
        BoxOnly.Visibility = BoxListen && listening ? Visibility.Visible : Visibility.Collapsed;
        BoxOnly.IsChecked = boxOnly;
        string prompt = BoxListen && boxOnly ? T("Press a button, switch or knob on the ButtonBox… (Esc to cancel)") : AllowPlainKeys
            ? AllowControllerButtons ? T("Press a key, a key combination or a controller button… (Esc to cancel)") : T("Press a key or a key combination… (Esc to cancel)")
            : AllowControllerButtons ? T("Press a key combination or controller button… (Esc to cancel)") : T("Press a key combination… (Esc to cancel)");
        CaptureText.Text = listening ? prompt : value is { } v ? ControllerButtons.Describe(v) : T("Click to set a shortcut");
        CaptureText.Opacity = listening || value != null ? 1 : 0.6;
        ClearButton.IsEnabled = value != null && !listening;
        NotifyBox.Visibility = hotkey != null ? Visibility.Visible : Visibility.Collapsed;
        NotifyBox.IsChecked = hotkey?.Notify == true;
        ShowNote();
    }

    private void Notify_Click(object sender, RoutedEventArgs e)
    {
        if (hotkey != null) hotkey.Notify = NotifyBox.IsChecked == true;
    }

    /// <summary>
    /// (Core 0.75) The bell for above a column of boxes, over their checkboxes (put it in the boxes' column, in a row
    /// of its own above them): a box's checkbox shows its press on the Status overlay.
    /// </summary>
    public static FrameworkElement NotifyHeader()
    {
        var bell = new TextBlock
        {
            Text = "\uEA8F", FontSize = 13, Width = 20, TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 4),
            ToolTip = T("Ticked: its press shows on the Status overlay"),
        };
        bell.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        bell.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        System.Windows.Automation.AutomationProperties.SetName(bell, T("Status overlay"));
        return bell;
    }

    private void ShowNote()
    {
        string? note = null;
        bool bad = false;
        if (hotkey?.Value != null && !listening)
        {
            if (hotkey.Failed) { note = T("Another program has it, so it doesn't work here"); bad = true; }
            else if (hotkey.Clashes is { Count: > 0 } c) note = T("Also:") + "\n" + string.Join("\n", c.Select(Brief).Distinct());
        }
        NoteText.Text = note ?? "";
        NoteText.Visibility = note == null ? Visibility.Collapsed : Visibility.Visible;
        NoteText.SetResourceReference(TextBlock.ForegroundProperty, bad ? "ErrorTextBrush" : "TextSecondaryBrush");
    }

    /// <summary>"Audio · Forzahorizon6": a clashing binding in short, its action left out when it's this one's.</summary>
    private string Brief(Hotkey h)
    {
        var parts = new List<string> { h.Spec.Module };
        if (h.Spec.Target is { } t) parts.Add(Proper(t));
        if (h.Spec.Name != hotkey?.Spec.Name || h.Spec.Target == null) parts.Add(h.Spec.Name);
        return "  " + string.Join(" · ", parts);
    }

    /// <summary>A word in lower case ("rpcs3") gets a capital; others ("ForzaHorizon5") stay as they are.</summary>
    private static string Proper(string text) => string.Join(" ", text.Split(' ').Select(w =>
        w.Length > 0 && w == w.ToLowerInvariant() ? char.ToUpperInvariant(w[0]) + w[1..] : w));

    private void Capture_Click(object sender, RoutedEventArgs e)
    {
        if (listening || ClearFirst && value != null) return;
        listening = true;
        paused = Hotkeys.Suspend();
        suspend?.Invoke();
        if (AllowControllerButtons)
        {
            ControllerButtons.Pressed += OnControllerButton;
            controllers = ControllerButtons.Listen();
        }
        if (BoxListen) BoxInputs.Pressed += OnBoxInput;
        CaptureButton.Focus();
        Show();
    }

    private void CaptureButton_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!listening) return;
        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            StopListening();
            return;
        }
        if (BoxListen && boxOnly) return;
        if (HotkeyManager.FromKeyEvent(e, AllowPlainKeys) is { } shortcut) Set(shortcut);
    }

    private void OnControllerButton(string button)
    {
        if (!listening || BoxListen && boxOnly) return;
        // the box's own joystick button: its input comes as itself (OnBoxInput)
        if (BoxListen && BoxInputs.JoystickName is { Length: > 0 } box && ControllerButtons.ControllerOf(button)?.Name is { } name
            && name.StartsWith(box, StringComparison.OrdinalIgnoreCase)) return;
        Set(button);
    }

    private void OnBoxInput(string value)
    {
        if (listening) Set(value);
    }

    private void BoxOnly_Click(object sender, RoutedEventArgs e)
    {
        boxOnly = BoxOnly.IsChecked == true;
        if (listening) CaptureButton.Focus();
        Show();
    }

    private void Set(string shortcut)
    {
        value = shortcut;
        // (bound before listening stops: resuming re-registers and raises Changed, which reloads the stored value)
        hotkey?.Bind(value);
        StopListening();
        Changed?.Invoke();
        Show();
    }

    private void Store()
    {
        hotkey?.Bind(value);
        Changed?.Invoke();
        Show();
    }

    private void CaptureButton_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (listening) StopListening();
    }

    private void StopListening()
    {
        listening = false;
        ControllerButtons.Pressed -= OnControllerButton;
        BoxInputs.Pressed -= OnBoxInput;
        controllers?.Dispose();
        controllers = null;
        resume?.Invoke();
        paused?.Dispose();
        paused = null;
        Show();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        Value = null;
        Store();
        if (ClearFirst) Listen();
    }
}

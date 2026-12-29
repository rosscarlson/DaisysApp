# Session notes: Devices (GameDevices)

Read only when working in this folder. Keep it short.

**Where things stand (2026-12-09):** 4.29.1 released (profiles renamed). Waiting on the user (rig): 4.29.x's profiles with
real devices (Normal ticked after the update; a different set → alert → Save as Profile; back and forth: no alert,
the tick follows); 4.6.7's Calibration (Find Ranges, Apply) on the SimJack pedals and the PXN-HB; the Device Widget
with real devices; Apply Order with a real veto; thrusters (4.17.25) on a real device. If Apply Order fails, read
`Reorder:` and `SetConfig` lines in the rig's `GameDevices-<date>.log`.

**4.34.0f (local, 2026-12-28; asked: the alert card was unreadable; show what changed visually, and a button that puts things
BACK to a profile after a reboot; "most important"):** `Restore(profile, force)` → `Change` (shared with Apply Order): order
first, then numbers. Findings on the rig: DirectInput's order == `CM_Get_Device_Interface_List` of the HID class; a replug
or off/on keeps the place, a new instance (another port) is appended, a restart reseeds it. Hence `ReorderTask order`:
disable (names the vetoer) → `DiUninstallDevice` → `CM_Reenumerate_DevNode(parent)`, one device at a time, stopping with
`NoEffect` if the first isn't last. **That an uninstalled device comes back last is inferred from new instances, not yet
seen on real hardware**: read `Reorder:` lines in the rig's log after the user's first Restore. Alerts = what differs now
(no sticky ones); `Closest` picks the profile by devices, `picked` = the one restored while the same set is plugged in;
`OrderPlan.Moved` = all but the longest common order. That day's case: numbers all right, only PXN-HB (new port) and TinyUSB
moved. Tested off screen with fakes (`%TEMP%\da-devrestore-tmp`: `go.sh`; `DAISYSAPP_FAKE_ONLY=1`). Worktree
`%TEMP%\da-devrestore`, branch `devices-restore`. 4.34.0k's one picture by joystick number was the wrong
direction (two numberings in one list). **4.34.0m (asked): pick a profile, see Now against it, force its order; one with a
device missing greyed, with why:** `Viewed`/`View` (looking never alerts), `Missing`, `Against` → a `ChangeMap` per numbering
(only the wrong ones), Restore on the rows removed. The user hasn't pressed Force on the rig yet. Not done: restoring by itself at the start (offer).

**4.31.1a (local, 2026-12-14; asked: a toggle left of Refresh, green while on, every input on Core's Status overlay
with the device's name and axis/button, the Device Widget merged into it and removed; right-click to rename, a red
reset in edit mode, Windows' name in brackets in the right side's header):** hub `InputsOnStatus` (settings, kept;
turning it on with no overlay calls `StatusOverlay.MakeWidget`), `ToStatus` on the tick: a `DeviceActivity
{ OnStatus = true }` per connected device, its `Change` → `StatusOverlay.Show(..., name, note: change, drawing)`.
Reading runs while the tab shows or (on and the overlay made). `KnownDevice.Activity` only read to migrate (an open
widget turns it on), then nulled. Reset button `Focusable = false` so the box's LostFocus doesn't close it first.
Tested in DaisysDev with `DAISYSAPP_FAKE_CONTROLLER=1` (UIA: "Inputs on Status Overlay", "Default name").

**4.29.0 (asked 2026-12-09: profiles in place of Set as Normal; a change matching a known profile switches to it
silently, else warn with a way to save it as a new profile; publish as 4.29):** `DeviceProfile` (Name, Slots) in
`Profiles`, `Profile` = the one in use (`Active`); the old `Normal` is migrated in `Load` to a profile "Normal" (then
nulled); first run makes "Default". Hub: `Compare` → `Matching` (in-use first) = `Differences(profile)` empty, else
alerts = `Differences(Active)`; matched clears every alert (sticky order ones too). `SaveProfile(name)` (same name
replaces; empty → `NextName`), `DeleteProfile`, `NameOf`. Apply Order success with no match updates the active
profile only if it has the same alerting devices (`SameDevices`). View: name box + Save as Profile in the alert card,
Profiles rows on the left (tick, count, tooltip, `Widget.DeleteButton`). Decisions (mine): matching leaves out
Alert-off devices (as alerts did); a silent switch is only logged (the user said "do nothing"). Tested: private copy
`%TEMP%\DaisysDevProf` (the bin with `DaisysApp.exe` copied to `DaisysDevProf.exe`: settings
`%APPDATA%\DaisysDevProf`, only GameDevices on), fakes, `%LOCALAPPDATA%\Temp\da-devprofiles-tmp\save.ps1`/`shot.ps1`:
migration, Save as Profile, a switch at start, Delete. Next: nothing asked; maybe a notification
on a switch, if the user wants it.

**4.29.1 (asked 2026-12-09: rename a profile, "Normal" means nothing: Racing, Flight, FPS):** a pencil left of the
trash can, or a double-click on the name (an inline TextBox, as a device's rename); `RenameProfile` refuses empty or
another's name (the edit just closes) and moves `Profile` with it. Tested by UIA (`da-devprofiles-tmp\rename.ps1`).

**4.34.0x (2026-12-28, "no way to accept this"):** Update was hidden while a wheel's parts were mixed up. Now it (and Save as
Profile) accepts them: `KnownDevice.Parts` = the order of the collections in the HID list ("3 1 2"; null = their own), what
`Mixed` compares with and `WithParts` keeps (passed to the task as "Parts: path|3 1 2"). If Windows goes back to the parts'
own order later, that alerts too, and Update accepts it. `ApplyOrder`'s own save doesn't accept them.

**4.34.0q (2026-12-28, restart what Force closed; a wheel's parts):** `ClosedPrograms.cs`: before a kill the elevated task
keeps file, arguments, folder and elevation ("Program: {json}" in the report); `Start` runs it as it was (runas, plain, or
Explorer's token when only the app is elevated); services, Store apps and helpers of a running program are greyed.
**DirectInput's instance GUIDs aren't the device's:** `Calibration\<n>`'s GUID goes to the n-th device of that VID/PID in the HID
list, parts that aren't controllers too. 4.34.0n moved Fanatec's Col01/02 but not Col03, so the wheel got the second GUID
(joystick 7 for 3) and games' saved ids pointed at Col03. Now `OrderPlan.WithParts` moves a device with all its parts, in
Col order; `Mixed` finds one already mixed up (alert, Force offered); `KeepPlaces` re-sorts a profile saved meanwhile; the
numbers are worked out after the order (`Change(Func…)`), by the ids then. Order is compared by paths, not instances.

**4.34.0n (2026-12-28, Force on the rig):** uninstall + re-enumerate does put a device last (Throttle, VKB Black Box: seen).
The wheel was vetoed by DaisysApp and SimHub: Fanatec's `FAWForceFeedbackDrv64.dll` (loaded by DirectInput in any process
that reads the wheel) keeps a handle until the device is *disposed*, `Unacquire` isn't enough, and an idle `ControllerFeed`
lease never saw `LetGo`. Now the feed closes everything while `GameControllers.Away`; `LettingGo` for other handles (SimEffects'
Wheel). While a device is away its joystick number can be given to Fanatec's Col03 (not a game controller; same "Joystick
Id" twice, the first in the HID list wins winmm's slot): `JoyOrder.Free` deletes the stray one's. Tested on the real
controllers in a separate process (handles counted), the number on a private copy (`RegOverridePredefKey`).

**Layout (4.17.25–26):** art fixed `DeviceArt.W×H` (480×280) in an Auto column, axes the rest; buttons under
Calibration with a count drop-down (`KnownDevice.ButtonCount`, null = all); `DeviceKinds.Thruster` roles
`ThrusterX/Y` (only their Prefer axes, never a free one); Make Widget removed: the picture's right-click makes the
Device Widget (`DeviceActivity`: main control per type, a tile per other axis/buttons/hat, fading 2.5 s after its last
change; text sizes in its constants).

**Calibration (here since 4.6.7; was its own module 3.10.0–4.6.6):** `Calibration/` (`CalibrationPanel` re-added by
`ShowDevice`, pending/saved by DIJOYSTATE2 place = Devices' axis index; `Paused` during Apply Order). DIPROP_CALIBRATION
(11) on an unacquired device persists in HKCU `…\DirectInput\VID_x&PID_y\Calibration\<n>\Type\Axes\<axis>` (12 bytes),
no admin; Vortice keeps Get/SetProperty internal: vtable 5 Get, 6 Set, 9 GetDeviceState (272-byte DIJOYSTATE2); raw
from a second instance in CALIBRATIONMODE raw. An object's `Offset` is native, and Vortice's `GetObjectInfoByOffset`
always throws, so axes are placed by type (`GameControllers.AxisIndex`); the `Opened …` log line shows them. Find
Ranges off by default; hand-set axes skip it until Reset; Cancel = `ConfirmButton.ArmIcon`.

**Order and alerts:** number = winmm id checked against VID:PID, DI's `DIPROP_JOYSTICKID`; DirectInput order ranked
among devices in both lists (4.2.4); `KnownDevice.Alert` off = no own alerts, left out of ranks. Apply Order
(3.36–3.37): SetConfig (`IDirectInputJoyConfig8`) then `ReorderTask` (elevated `--module-task`: CM_Disable_DevNode,
"Joystick Id", enable ascending); success only by reading numbers back; `GameControllers.LetGo()` during it; vetoer from
Kernel-PnP 225; **Force** kills those (not system, not DaisysApp*), 3 rounds. Drag to renumber: the host's own mouse
capture only. Properties: joy.cpl's dialog (list 1020, Properties 1002).

**Working here:** a Controllers change: refresh the test copy from the solution's bin (Core too). Local builds:
`-p:CustomAfterMicrosoftCommonTargets=<file with Compile Remove="**/*-GAMER11*.cs">`. Write scripts with Write (Bash
heredocs can break). UIA can't drag or double-click; PostMessage'd mouse input doesn't reach WPF. DaisysDev restarting
into `--software` loses the fakes: start with `--software` and `DAISYSAPP_FAKE_CONTROLLER=1`.

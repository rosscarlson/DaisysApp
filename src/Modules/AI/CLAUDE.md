# Session notes: AI

Claude Code reads this file only when it works in this folder. Keep it under about 8 KB: what each release did is in
`CHANGELOG.md` and git (`git log -- src/Modules/AI`); here only what a session can't get from the code.

## Decisions and how things work

- **Accounts (3.2.1):** another account than Claude Code's own runs with `CLAUDE_CONFIG_DIR` =
  `%LOCALAPPDATA%\DaisysApp\Claude accounts\<id>` (`ClaudeAccounts.Prepare`: junctions to `~/.claude` folders but
  `backups`, its own `.claude.json` oauthAccount). Never swap the global sign-in: a running claude.exe re-reads
  `.credentials.json` on mtime change, so it moved every session. A switch = the session resumed on the other account
  (`UseAccount` → `Restart(carryOn: false)`). `/usage` (`claude -p /usage`) costs no tokens.
- **Local and remote draw the same (3.15.3):** the same controls, fed locally or by a mirror of the server
  (`PlanUsage.Mirror`/`ApplyRemote`); snapshots only when changed. Protocol: `API.md` only.
- **Mid-turn messages (3.1.1):** a message sent during a tool step is read after it, in the same turn.
- **/compact (3.16.4):** stream-json: `status: compacting`, `compact_result`, a new `init`, `compact_boundary` with
  `pre_tokens`/`post_tokens`. Compact after Release: `/compact` after the notes' turn of a request that pushed a `v*`
  tag (`PushesRelease`). Brief Replies: `AiSettings.BriefNote` on the host only (`WithoutBrief`). **Auto-Compact
  (3.36.3, 🗜):** `AutoCompact()` from `Result`; `compactDue` only from a non-slash bubble (no loop); since 3.36.11
  (the user: "only after replies where you publish to github") also needs `published` (`Publishes`: `git push`,
  `gh release create|upload|edit`, `gh pr create|merge`). Local only. Buttons: 💬 🔊 🗜 Search (the user's order).
- **Compacting (3.37.8–3.37.9):** the ✂ line counts up (`CompactingText()`, refreshed in `Tick`). Read back, a line with
  `isCompactSummary` is a `FoldedNote`, not a bubble (`DrawHistory`, remote tabs too).
- **Tokens (3.14.0–3.22.1):** usage is mostly cached context: the app writes REQUESTS.md itself, read-first skips
  CLAUDE.md, the notes turn runs only after Edit/Write (`filesEdited`), each CLAUDE.md under ~8 KB.
- **Undo (3.37.11):** WPF undo's XamlWriter throws on a decoded PNG or `ImageChip`, so `RichInput` keeps its own
  (`IsUndoEnabled` false): a `State` per step, closed by `Flush` (700 ms idle, Enter, paste, image, Undo). Harness `%TEMP%\undotest`.
- **Box buttons (3.37.12):** Context; Pause ⏸/▶ and Stop ■ in a `UniformGrid` (`pauseRow`; a collapsed one leaves
  the other the width); `compactButton` (`/compact`) once `Info.Started`, disabled while `compactingLine`; Send + 🎤.
  Ctrl+Shift+1…9 = `tabs[n-1]` (`AiView.TabNumber`, keypad too). Built only.
- **Module Docs (3.8.6):** "Tab → Sub-tab" from README headings in tab order (`AppNavigation.TabsShown`,
  `ShownTab.Named`: the user's AI tab is "Claude"); waits up to 10 s for `TabsShown`.
- **In-session dot (3.24.9):** `AccountsUsage.InUse(ids)` from `AiView.ShowInUse`; sent as `inUse`.
- **Voice (3.25.2):** `--say text` → FileHandoff's pipe `say:` → Core `Speech.Say` → `Voice.Say` (SAPI via `dynamic`,
  a new SpVoice per text on an STA thread; OneCore voices via `Speech_OneCore`). Told by `--append-system-prompt`
  (`Voice.Prompt`; since 3.36.4, the user: "as little as absolutely necessary": a few words, one short sentence).
- **Narrator voices (3.36.9/3.36.12; "local and free", the user):** NaturalVoiceSAPIAdapter v0.2.11 (MIT, third
  party; a Windows update can break it), never bundled: `VoiceAdapter.cs` fetches it on a click, elevated, URL +
  pinned SHA-256 (update both to move on), `regsvr32 /s`. Button only while `Voice.Narrator()` is null. The button
  itself not clicked; ARM64 not run.
- **Conversation Mode, mute (3.35.3):** `FeedShows` decides (set in `Add`/`StartNotes`, all at once in `ShowFeed`).
  "Everything except the replies" (the user); their bubbles, errors and questions stay (a hidden permission would
  stall silently). Toggles use Checked/Unchecked (UIA's Toggle raises no Click). `Voice.Speak` async so
  `Voice.Muted` can purge it. **Doing line (3.37.5–3.37.7):** `doingLine` under `chat` (`activity` is the
  dashboard's grid), `ShowDoing()` from `SetState(state, what, brief)` and `ShowFeed`, while `Busy`. The user asked:
  left edge, one line with … (full text in the tooltip), a Bash/PowerShell with no `description` says only the tool
  name (`brief`). Not seen in a real turn.
- **Hold to talk (3.36.12; not tried by the user):** the package's `modules\AI\System.Speech.dll` is a stub; the real
  one is in `runtimes\win\lib\net8.0`, tried first by `AppletCatalog.FindDependency`. `Dictation` records, then
  recognizes (`SpeechModel`). Heard text goes through `Dictated` + `SendInput`; `AiSettings.VoiceNote` on
  the host, stripped by `WithoutBrief`; the app reads `result` out (`speakReply`), not `--say`. A mic opening cost
  1.6 s of UI in `AudioLevelsView.Refresh` with Voicemeeter: filtered in `DeviceService`. Fixture: DaisysDev,
  `TalkKey` F24, `VoiceMuted`, `keybd_event` 0x87 (it really sends what the mic hears).
- **DI (4.35.1c; the user, 2026-12-29: "nearly identical to a tab, just verbally", over anything, not only games):** `Di/`. Since
  4.35.1f a real session (`DiSettings.Session`, resumed; a tab's tools and MCP servers, `--effort low`, no `Agent`: with it, web pages went through agents, 48–75 s against ~20), folder
  `%LOCALAPPDATA%\DaisysApp\DI`; the widget only the flower ("I don't need to see text in the widget"), the whiteboard a chat (My prompts'
  controls). Answer: `sentence <board>Markdown</board>`, said as `<board>` streams in; `<clip>` (4.35.1i) goes
  on the clipboard, always shown on the whiteboard too (a web page could ask for one); `Split` keeps it short. It never follows Allow
  everything (misheard words). `Touched` (a tool but the web used): WebFetch asks and pictures aren't fetched, else an address could
  carry data out. `OrderIn` matches a whole utterance only. The widget is pre-sized (`Di.Place`), else Core makes it click-through.
  Harness `%TEMP%\da-di-probe\diharness` (each argument is something said; REOPEN).
- **"Hey Daisy" and stopping by itself (4.35.1m):** sherpa-onnx's keyword spotter (any phrase, in BPE pieces: nothing trained) and Silero VAD in
  `ListenTask`. Measured, keep: 10 paths, score 1.0, threshold 0.03, 11 spellings; a **fresh stream at each start of speech** with 0.5 s before
  it (with 1.2 s of silence ahead it missed 28%). 97% of 68 computer-voice calls, 0 false in ~2 h of LibriSpeech; a "High" setting caught no more, 4× the
  near-misses. The zh-en model: 75%. `Check` has Parakeet read the last 2 s ("Hey Daisy" every time when clean) and drops it if it's not there. Pipes hold
  nothing: read and write side by side. The wrapper garbles ▁ in `KeywordsBuf` (a file is fine). Harness `%TEMP%\da-di-probe\wake`
  (`h`: `listen`, `di`): **never on PLEX's real microphone** (a film in the room was asked to Claude): it picks a silent input.
- **Own wake word, "Daisy, stop" (4.35.1o):** `WakeWord.Pieces` cuts a phrase as sentencepiece's unigram model does (`Listen/pieces.txt`, scores from bpe.model).
  Computer voices: ordinary phrases 92–100% untrained, "Hey Xanthe" 0%, trained (what the same model writes down, `OnlineRecognizer` greedy + beam, as
  more spellings) ~85–100%; 0 false in 0.8 h. **`CreateStream(words)` adds the keywords file's own**: it's something nobody says, else the old
  name still wakes. While DI speaks (`speaking`), `NAME_STOP` acts at once, bare `STOP` only if Parakeet reads just that in the last 1.6 s. The user:
  only the voice stops; Compact isn't answered aloud. Harness `wake\h`: `words`, `learn`, `stop`; voices `cwtts.py` (sherpa-onnx 1.13.8 in `old`: 2.x can't).
- **A few words aloud (4.35.1p; the user: "45.4", never the question restated; the text may be slightly longer):** the prompt's examples do it in a new session;
  a carried-on one kept its old style until its first question got `Reminder` too. Check: `%TEMP%\da-di-probe\brief.py`.
- **"Reply silently" (4.35.1r):** `Silently` cuts it off what you said before anything else reads it; `silent` holds until the next request. Bare "silently" isn't one ("install it silently").
- **Private mic (4.35.1l; the user: friends shouldn't hear them talk to DI):** Core 0.81 `AppAudio.MicrophonePrivate` (Noise's gain to 0) and
  `MicrophoneHeard` → `Dictation.Feed` (16 kHz); the louder of it and the device's recording is recognized (DI's input is B3, after Noise).
  **4.35.1n: on Windows 11 a capture session's mute IS the device's** (every session and the endpoint, any device, shared or not: harness `quiet who`), so
  l's per-program mute was always undone and Discord heard. Now endpoint mutes (`Microphones` in the file): all devices others record, but `needed` ones; DI's
  input only once `Ear.Clearly` hears you by Noise's feed (`InputToo`). What's left: `StillHear` → a ⚠ line.
- **Paste (4.35.1n):** `<paste>` → clipboard + Ctrl+V only if the window in front is still the one from when you spoke, and only if your words had a word for it
  (a web page could write the tag). No Enter, no trailing line break. Harness `wake\h paste`, `priv`.
- **Quiet (4.35.1j; the user: only "the main system audio device", nothing else touched):** the endpoint mute of Windows' default
  playback device, id in `AiMuted.json` until it's back; not if it's Noise's output (Core's `AppAudio.MicrophoneOutput`). 4.35.1f–i muted
  every session on every device (Noise's own output in f): never again. `Sounds` in the file = what they left muted, still given back.
  On Voicemeeter the endpoint mute works and its loopback goes silent too (Noise's reference). Harness `%TEMP%\da-di-probe\gaps`.
- **Speech model (4.35.1e; the user: Windows' dictation "AWFUL", never got "can you hear me"; Claude takes no audio):** Parakeet
  v2 int8 through sherpa-onnx in `SpeechTask` (named pipe, `ModuleTasks`): all test phrases right, clean, at 10 dB of noise
  and at -46 dB, ~0.4 s; Whisper small.en as good but ~3 s. Own process: Music has another ONNX Runtime, System32 an older
  one. PLEX's default input is Voicemeeter Out B2 (the log's `Dictation:` line names it, with its level). Harness `%TEMP%\da-di-probe\stt`.
- **Files dropped (3.26.7):** chips (`attached`) above the box, sent as paths (`Attachments.Note`) in `sent` only.
  Remote: `files` [{name, data}] on `send`, the server `Attachments.Save`s them (two weeks). A new remote tab's first
  message (`sendOverride`) doesn't take files.
- **Tables (3.30.1):** a null Paragraph Foreground draws nothing (set only when non-null); FlowDocument `Table`.
- **Antigravity (3.29.0, `AntigravityAgent.cs`):** Gemini on the user's Google AI plan (Gemini CLI lost those plans in
  June 2026), so a preset runs `agy.exe` (`%LOCALAPPDATA%\agy\bin`). No control channel: Stop/mode/model = restart
  with `--conversation`. Tested: `%TEMP%\agyharness`, `%TEMP%\agyscripts\drive.py`.
- **4.18.13:** `Markdown.Inlines` links `[t](url)`, `<url>`, bare/backticked http(s) (trailing punctuation trimmed),
  absolute paths (Explorer). Queue ✕: `Unqueue` → `RichInput.Put` (images and files back; one undo step).

## Testing

- DaisysDev (`%TEMP%\DaisysDev`, `%APPDATA%\DaisysDev`): back up `AI.json` first. UIA by name only, no keys or mouse
  to its window: `%TEMP%\tokui.ps1 -Click "AI|+" -Shot x.png -List`. Posted mouse messages don't reach WPF.
- DaisysDev2 as a second PC on localhost for remote tabs; Python wire clients in `%TEMP%` (`renametest`,
  `accteditiles.py`), passphrase from DaisysDev's AI.json (DPAPI). Reflection harnesses on the built DLL
  (`%TEMP%\accttest`, `promptstest`, `reqlogharness`, `imgsel`, `mdharness`, `voiceharness`, `ailinkharness`: links and Put).

## Not tested yet (needs a real turn, a limit or a second account)

- In a real turn: Auto-Compact, Conversation Mode/voice, the doing line, Compact after Release, Brief Replies, the
  compacting counter and folded summary on screen; Alt+Enter/Enter (3.23.3); a link clicked
  and a queued message's ✕ on screen (4.18.13).
- A real second Claude account (sign-in, `/usage`, a switch, a switch while waiting for a limit); mouse-only bits;
  Ctrl+Shift+T on a remote tab; Show All over 600 messages.

## Offered, waiting on the user

- Antigravity: Providers' Install, Sign in, Fetch, a Workspace account untried; maybe an account picker, plan usage.
- A per-session Keep session notes switch (the setting is global).
- Daisy's App Mobile: handle `daisy_name` (3.16.2), send `compact_after_release`/`brief_replies` on `new` (3.16.5).
- DI: a picture of the screen with a question ("what is *this*"), off by default.
- Not started: a block above "Claude Account" listing active sessions on every remote PC (needs a server op listing
  running sessions, asked of each of `RemoteSettings.Pcs`).

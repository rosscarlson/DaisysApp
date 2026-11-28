# Session notes: SimEffects

Read only when working in this folder. Current state and lessons; history is in git and `CHANGELOG.md`. Keep under ~8 KB.

## 4.23.1i: Norikura Skyline (LAN, 2026-11-28)

- Driven 15:24 (sprint, 144 s, -50,7151 → -161,4948, 5.7 km): not kept, no track there. Tracks.json: new entry
  (Found = the race's start, Laps 1, Racers 0); Routes.json: its road (361 points, one per 20 m cell). No stored road
  matched it. Harness: nothing moves.

## 4.23.1h: Mt. Haruna (LAN, 2026-11-28)

- Mt. Haruna (14:44, 2 racers, 6.6 km point to point, 3552,6088) kept as Norikura Skyline: that grid's 3 races
  (11-12, 11-23, today) drive one road. The old labels were the app's start guesses, not the user's. Norikura Skyline
  entry (Found 10-31 13:47:42) renamed Mt. Haruna; Norikura Skyline's real start unknown. Harness: nothing moves.
  Pattern: Tracks.json's 10-30/10-31 names often sit on a neighbour's grid; only a drive from the event says which.

## 4.23.1g: Nukabira Trail (LAN, 2026-11-28)

- 13:34–13:58 recognised: Horizon Stadium Scramble, Chiheisen, Hirosaki, Sotoyama, Sunflower Scramble, Cherry Field
  Trail. Nukabira Trail (14:01, 7.9 km point to point, 3105,6334) kept as Mt. Haruna: its grid and road (11-23 20:53
  race, labelled wrongly, the user says). Mt. Haruna entry (Found 10-30 22:19:24) renamed Nukabira Trail; Mt. Haruna's
  real start (nearby) unknown: next drive. Harness: nothing moves.

## 4.23.1f: Taiyaki Scramble (LAN, 2026-11-28)

- Edogawa XC driven (13:16, 2 laps): recognised. Taiyaki Scramble driven (13:25, 2 laps, 7 racers): kept as Nukabira
  Trail (its grid, -4106,-4817). That grid's 3 races (11-23 21:00, 11-25 14:27 labelled Taiyaki then, today) drive one
  3.6 km loop: Taiyaki. Tracks.json/Routes.json: the Nukabira entry (Found 14:04:50) renamed Taiyaki Scramble; harness:
  nothing moves (the track is renamed by Found). Nukabira Trail's real start unknown: add it when driven. The 10-31
  labels (Nukabira → Taiyaki → City Docks → Edogawa) were each one off: suspect other 10-31 neighbours too.

## 4.23.1e: City Docks XC (LAN, 2026-11-28)

- The user drove City Docks XC (13:01, 2 laps solo, 241 s) from its marker: kept as Taiyaki Scramble (0 m from that
  grid, road 100%). So 11-25's labels were one off: 14:37 "Taiyaki" = City Docks, 14:43 "City Docks" = Edogawa (its
  grid and road). Tracks.json: City Docks = the old Taiyaki entry (Found 14:05:42, 430,-5278, Laps 2), old City Docks
  (Found 14:07:20) and Taiyaki taken out; Routes.json: same (66 roads). Merge moves the old City Docks track to
  Edogawa (`TracksMoved`, at its grid); harness: nothing else moves. Taiyaki Scramble's real start unknown (the user:
  nowhere near): add it when driven. The 13:01 upload went to the server as Taiyaki Scramble: the server agent.

## 4.23.1d: Shimanoyama Sprint (LAN, 2026-11-28)

- The user drove the Sprint (12:31, -6347,-3753 → -4902,-1225, point to point, not kept: no track there) and the
  Circuit (12:35, 3 laps, kept as the Sprint: both on the Circuit's grid since 4.21.15, whose "Sprint" was a 2-lap
  Circuit race). Tracks.json: Sprint at its grid, Laps 1, no Entry/Time; Routes.json: its road from 12:31.
  `RoutesChecked` = `TrackRoutes.Stamp` (Routes.json hash) re-runs `Rerouted` when the roads change (was a bool once).
  Harness on the rig's data (`rigtest-d`): the 21:47 and 12:35 races → Circuit, nothing else. The 12:31 Sprint race
  isn't kept anywhere (its log stays). Next: City Docks XC / Edogawa XC driven, then their roads.

## 4.23.1c: laps aren't a count (LAN, 2026-11-28)

- The user: Highway Circuit's 2 laps was a seasonal event; laps change with the event kind or the driver, so never
  count them, only lap race (2+) vs sprint (1). Removed: `Twin` (4.21.15), `ByTime`/`OffRoute`/`TwinRadius`,
  `KnownTracks.Laps`/`Time` (file `Time` left, unread), `Unfinished`'s "drove the known laps = finish missed", Better's
  laps/time tie (now nearest start), the Lap box's "n / total" in Forza (`f.Sessions` only). Harness: still 3 moved.
- Open: Shimanoyama Circuit / Sprint and City Docks XC / Edogawa XC (same grid, same road) are now told apart only
  by the start guess (entry marker, nearest start); ask the user how those events differ (or one leaderboard).

## 4.23.1b: tracks by road (LAN, 2026-11-28)

- Asked: fix FH6 recognition for good from GAMER11's data (the user races only there); no renaming by users; a lap
  race's whole laps on the leaderboards even left, a sprint not finished never.
- Data: the rig's Analysis* and 698 logs copied by a rig session (`%LOCALAPPDATA%\Temp\da-rig\rig.py run`, prompt3) to
  `Z:\Temp\rig-2026-11-28`. Scripts `%LOCALAPPDATA%\Temp\fh6paths.py` (paths), `fh6ref.py` (each track's latest race with
  others, else solo; Goliath from the server), `fh6routes.py` (Routes.json + the rule replayed: 4 of 99 races move).
- `TrackRoutes` (Routes.json: 67 FH6 roads, 20 m cells, ±2 cells): `Better` = own road <50%, another ≥90% (finished:
  min of on-road and road-driven), ties (3%) by file laps then Time. `LapTracker.ByRoute` before Twin/ByTime;
  `OffRoute` stops Twin/ByTime leaving a road that matched. `Unfinished` too (on-road share only).
  `LapStore.Rerouted` once (`RoutesMended`): the rig's 258 races → 3 moved (12:42 Goliath, 14:27 Taiyaki → Nukabira,
  17:35 Nangan → Irokawa). Harness: `%LOCALAPPDATA%\Temp\routeharness` (`rh.exe <dir>`).
- No road (left out): Cherry Field Trail / Horizon Stadium Scramble and Shimanoyama Charge / Shinjuku Gyoen XC (the
  rig's races drove the same road for both: one label is wrong; ask the user which), and 12 with no log (Airfield
  Trail, Daikoku Chase, Hirosaki, Hokubu Circuit/Trail, Legend Island, Narai-Juku, Rainbow Bridge, Shirakawa,
  Sotoyama, Sunflower Charge/Scramble). Tracks.json: Edo 3 laps (Time 300.4), Highway 2 (its events).
- `SessionShares.Share`: no whole lap → "No whole lap" (by hand too). Tested in DaisysDevX: Trail stays, Goliath →
  The Goliath by road, Edo 3 laps stays. Not done: live display still the start's guess until the finish.

## 4.22.0: FH6 from the rig (2026-11-26)

- The user drove every FH6 track on GAMER11 and asked for its data to be everyone's. Tracks.json from the rig's
  Analysis.json and AnalysisRaces.jsonl (rig on 4.21.15): The Colossus and Gauntlet's grids and laps (Entry = the old
  markers), Stadium XC 3 laps / 7 racers (the 7-racer race; a solo 2-lap one too), Kinkaku-ji 11 racers, `Time` for
  71 of 83 (median of the races with the file's laps; none for Irokawa, Nangan: their races look wrong). Every FH6
  track now has a Length, so `Merge` sets them all. `Merge` sets Laps from the file (was Max: the rig's Shimanoyama
  Circuit 5, Airfield Trail 3); Racers stays Max. Tested: DaisysDevT with the rig's files, 83 FH6 tracks = the file.
  Not done: the rig's Goliath race (12:42) still on Legend Island Trail.

## 4.21.16: The Goliath (2026-11-26)

- The user's 12:42 FH6 Goliath (26:10.969, 1 lap) kept and shared as Legend Island Trail: grids 61 m apart on one road
  (Goliath 4190,-5481; Trail 4200,-5541), both 1 lap, Horizon's distance ~5,950 m for both; the start picked Trail by
  its Entry. `LapTracker.ByTime`: at the result, a track within `TwinRadius` with the same file laps whose file `Time`
  (`KnownTracks.Time`, new field) is nearer by ratio (+0.5 log margin) takes the race. Tracks.json: Goliath's grid,
  lap 5953.9, Laps 1, Entry = its old marker; Time 1571 / 138.4. Data from the server (`flbfetch get 19183dc11fb631ef`).
- Tested in DaisysDevX (FH profile Version 6, port 8123; `da-fakefh\replayk.py <log> 8123 <y> <speed>`): Trail stays
  Trail; Goliath at 8x → The Goliath. Not done: the rig's 12:42 race and the server's session keep "Legend Island Trail".

## 4.21.15: shared grids (2026-11-25)

- The user's 21:48 Shimanoyama Sprint started on Shimanoyama Circuit's grid (-1862,1579, the same 1.08 km loop as
  19:09's Circuit) and was kept as the Circuit: 2 laps vs 3. Tracks.json's Sprint place (-6282,-3782) was a guess.
  FH6 grids shared (within 100 m): Shimanoyama Circuit 3 / Sprint 2, City Docks XC 1 / Edogawa XC 3 (one 4.6 km
  loop, 6 m), Ine Scramble 3 / Ito Trail 1 (3 m), Oka XC 3 / Shirakawa 4 (11 m).
- `LapTracker.Twin`: at a race's result, a track within `TwinRadius` (100 m) whose file laps (`KnownTracks.Laps`, not
  the rig's Max-learnt `Track.Laps`) are nearer the race's: the race and its laps (`LapStore.Retrack`, since raceAt)
  go on it. Shimanoyama Circuit's file laps 5 → 3 (races seen: 4 on 11-05, 3 at 19:09).
- Tracks.json: 14 guessed FH6 starts set from the rig's races today (start, lap, laps, racers; Entry dropped: Cedar
  Run's guess was Arashiyama Takao's marker); Edogawa from the log's race start (-2119,115,-4587). Taken off: second
  Kinkaku-ji Trail (10-30 20:12, no lap) and Oyashirazu Trail (11-12 13:01, 5474 m) (laps moved: within 50 m), a
  Takashiro Trail at -112,3448 (10-31 19:41, no event's) and a Sekibe Scramble of 20178 m (11-12 20:29) (their one race
  each on Unknown track). FH6: 83 tracks, 83 names; only The Colossus, Gauntlet and Goliath without a lap.
- The rig's 21:48 laps and race moved onto Shimanoyama Sprint by hand; the server's session keeps its name.

## 4.21.14: Naruto XC (2026-11-25)

- The user: Naruto XC Circuit at 21:27 (3 laps, 1:17-1:24, 8 racers) kept as Airfield Trail (start 867,-1218, 152 m
  from the grid at 933.6,-1082.1); Tracks.json's Naruto place (1053,-799, a marker guess, no lap) was 307 m off.
  Tracks.json: Naruto's start set to the race's, its lap 5960.3 (lap 2), 3 laps. The rig's 21:27 laps and race moved
  onto Naruto by hand (jsonl; backups in `%LOCALAPPDATA%\Temp`); the rig's Airfield Trail keeps Laps 3 (Max). The
  server's session keeps its name.

## 4.21.13: Stadium XC (2026-11-25)

- The user: ran Stadium Cross Country Circuit at 20:39, kept as "Takashiro XC" (3 laps, 1:22-1:24). 4.21.2's
  Tracks.json had all three right (Stadium XC at -7529,-2541; Takashiro XC at 2018,6807; Soni at the 2384,4920
  marker): 4.21.3 rotated the names. Tracks.json: Found 14:08:55 renamed Stadium XC Circuit (its id kept: the
  15:32 and 20:39 races follow); 14:12:28 back as Takashiro XC (no lap). The server's sessions keep their names.

## 4.21.12: Soni Highlands XC (2026-11-25)

- The user: raced and shared "Stadium Cross Country Circuit", really Soni Highlands Cross Country. Server: Ross's
  (Entered at the marker 2384.7,4920 = 4.21.3's "Stadium XC" place, which until 4.21.3 was "Soni Highlands") and
  Nacho's (by start: "Snow Forest XC Circuit", 9 racers, the same route, 2476,4948 → -118,1271, a sprint). Tracks.json:
  Found 14:12:13 renamed Soni Highlands XC; 14:12:53 (Stadium XC at the marker) and 14:12:28 (4.21.3's guessed Soni at
  2018,6807, once "Takashiro XC") taken off. Real Snow Forest and Stadium XC places unknown (a race there isn't kept;
  KeepAll keeps its log). `KnownTracks.Merge`: a track taken off within 50 m (start or Entry) of a kept one →
  `AnalysisSettings.TracksMoved`, applied by `LapStore.MoveTracks` at the applet's start. Tested in DaisysDev (a lap
  and race on the Stadium place moved, the 2018 one's lap left orphaned). The server's sessions keep their names.

## 4.21.10: a sprint's last frame (2026-11-25)

- Festival Sprint 18:55: 2:03.529 kept, 2:03.540 on the results screen ("a frame 0.0 ms"). Back after the finish with
  the clock as it was, `See` emptied the ring (`RaceTime <=` the last) before `Judge`: 11 of today's 16 sprint finishes
  had no frame, two had 33 ms (from frames after). Fix: `furthestStep`, the step when `furthest` was seen; the middle
  of the 5 steps, not the average (the tracker and `SessionData`: a frame dropped made it ~2 ms long). One-time
  `ShortLaps(sprints: true)` (`SprintFramesMended`): one-lap sessions within 0.05 s of their log.
- Not exact by nature: frames are 10-14 ms apart at 90 Hz, so tracker and log differ 2-3 ms on some races (Cedar
  Run 161.424/161.421). Exact needs the results screen read (OCR of the race video): offered. lapreplay: `festival2`,
  `file:<csv>` (any log, game clock), `logs` (SessionData's laps).

## 4.21.9: nothing deleted, for now (2026-11-25)

- The user checks FH6 tracks one race at a time: `RaceLog.KeepAll` (true) leaves a race not kept in ForzaSessions and
  its video in the folder (link removed, so not uploaded); fix by hand (records, `RaceVideos` link) and share from
  Uploads. Set it false when that's done. 17:35 (4.21.7) "Festival Sprint" kept as Nangan Cross Country: started 41 m
  from Irokawa Circuit's start, 6,013 m vs its 5,534 → Nangan (Length 0); 4.21.8's replay keeps it as Irokawa.

## 4.21.8: Horizon's Fits (2026-11-25)

- Festival Sprint 17:29 (4.21.5): 5,734 m vs its 5,399 (an online race's, Tracks.json): over `LengthSlack` → no track,
  dropped. `Fits` is now per instance: in `KnownTracks.Games` any `Whole` lap fits (start decides). Other FH file
  lengths 5,000–5,900: Panoramica Sprint (FH5), Irokawa Circuit, Oyashirazu Trail (FH6).

## 4.21.7: entries far from the start (2026-11-25)

- Edo Circuit 17:21 kept as The Gauntlet: the car sat at The Gauntlet's marker (Length 0: `EntryOf` = its marker),
  Edo picked from the map 12 km away, `Entered` matched by the entry alone. Fix: `Entered` only tracks within
  `EntryReach` (2 km) of the race's start; `EntryOf` ignores an Entry further than that from its track; `Add` keeps
  only a near one. `KnownTracks.Merge`: a learnt start (file Length 0) on another file track's known start is learnt
  again. Tracks.json: Edo's lap (5981.6), far Entries dropped. Rig's jsonl: the race moved to Edo (`edo-bak`).

## 4.21.6: races left with whole laps shared (2026-11-25)

- The user: a race not finished is still uploaded (the server shows only whole laps in leaderboards/analysis, the whole
  session on the driver's page); "3 laps, quit after 2" is shared. Done: `Unfinished` deletes (DeleteIncomplete) only
  with 0 laps; `Share`/`Wanted` take Incomplete (`finished` false; `lapTimes` are only ended laps); `Withdraw` gone.
  Open, asked: a race left with no whole lap (Wanted needs Laps > 0; solo runs with no lap still dropped as "no lap or
  race kept"), and whether the server hides `finished: false` from leaderboards per lap (the Server agent's).

## 4.21.5: the results screen's gap (2026-11-25)

- 4.21.3's "clock run on = app missed frames" lost Bandai Asuma 16:47 (4.21.4): finish 136.96 s, 35 s of !Live frames
  (results), then 2.5 s Live with the clock at 165.8, then free roam: no gap at the end → "not a finish". Fix: `notLiveAt`
  (Feed's !Live frames); a gap with the clock run on ends the race if the game sent !Live frames in it, or after a
  whole FH sprint (`Whole(furthestDriven)`), wherever the car is. lapreplay scenarios `touge`, `touge2`.

## 4.21.4: Horizon's start radius floor (2026-11-25)

- Rig's StartRadius is 50: places (Tracks.json, Length 0) are event markers, races start 120–615 m off, so six races
  (Bandai Asuma twice, likely Shikisai Sprint, Ruriko-ji XC, Cedar Run) fitted nothing: log and video deleted. Fix: in
  `KnownTracks.Games` StartRadius at least the default (500), PlaceRadius at least 750; `Entered` stays on the setting
  (a floor matched Bandai's race to Takashiro: the event was picked from the map near Takashiro's entry). Open: an
  entered track whose known start is km from the race's (Shimanoyama Charge 15:19 started 9.8 km from its start).

## 4.21.3: restarts and short laps (2026-11-25)

- Rig: a Rivals restart (back at the start, clock as it was) was "back somewhere else" → finish → half-lap first race
  set the place's Length; the whole run after fitted nothing (dropped, log and video deleted). A 5.9 s UI stall with the
  clock running on also ended a race. Fix: `LapTracker.HorizonWhole` (5,000; FH Distance is progress, ~5,950 a lap)
  for data-stop and clock-stop finishes; "back somewhere else" needs the clock as it was; `KnownTracks.Merge` drops
  learnt FH lengths under it. Tracks.json: the user said the place named Stadium XC was Takashiro XC and Soni
  Highlands' was Stadium XC; Soni got Takashiro's old place (a guess). Short lengths zeroed, rig's FH6 lengths added.
- Tested: `%LOCALAPPDATA%\Temp\lapreplay` (replays a session csv through LapTracker; settings in `%APPDATA%\LapReplay`).

## 4.21.2: Forza's race times exact (2026-11-25)

- The user: Wind Farm (Nacho's, 2:06.945 kept) showed 2:37.000 in the lap box, and "2:07.144 in the video". 2:07.144
  was the **Rival** (CMDRExigeous) on the results screen; Nacho's own was 2:07.056. Checked on 3 videos (yt-dlp +
  ffmpeg in `%LOCALAPPDATA%\Temp\ytv`, clips in `ytclips`): game time = last frame sent + one frame (the 5-frame
  average step, rounded to ms) exactly, at 90 Hz and 60 Hz; middle laps too (`LastLap` = last row + a frame).
- Causes: tracker fed by the 10/s tick (`furthest` up to 0.1 s old) → `LapTracker.See` every frame from the reading
  thread (under `gate`) and `AFrameOn`; `FindLaps` ran a lap over the post-finish gap and loading frames (lap 1, or the
  same lap with no time) → trimmed to its last timed row, raw `ends` (time, step) per lap. One-time `ShortLaps`/`Mend`
  (`LastLapsMended`): last laps 0.0005–0.25 s short of their log. `Blocks.LapTime`/`LapClock` truncated floats.
- Data: the rig's sign-ins had all expired (remote copy failed); Nacho's 139 shared sessions fetched anonymously from
  ForzaLeaderBoard (`%LOCALAPPDATA%\Temp\da-flb`: `flbfetch list|get`, `cmp.py`). Tested in DaisysDev: the mend
  (128.637 → 128.705) and a replay of the race (`da-fakefh
eplay.py`, port 8123, Playing on) → 127.056.
- Not done: sessions already on the server keep their old `lapTimes`/`best` (no op to change them; the user has the
  server's session on it). Old records far from their logs (0.4.x, some 4.18) left alone.

## 4.20.2: only whole races shared (2026-11-23)

- Asked: verify a session is complete before upload, or delete incomplete uploads; client-side preferred. Done: the
  tracker's `Undecided` (race not finished or left) keeps it out of `ShareQueue.Wanted` and `Share`; `Left` (quit,
  incomplete) → `ShareQueue.Withdraw` unshares; `Close()` at Dispose judges a race in progress; `lapsRaised`: a race
  that set its track's `Laps` can't be "a finish missed". Meta `finished` sent (server can check).
- Not covered: a Forza race led from P1 the whole way then quit (`racers` stays 1, looks like Rivals); a first race
  whose finish wasn't detected now counts as left. Harness: `%LOCALAPPDATA%\Temp\da-verify-tools\TrkVerify`.

## 4.20.1: the Radar's cars to the side (2026-11-22)

- The user: a car stays behind, pops to the side as it passes, then back in front; better position data? iRacing has no
  place across for other cars (327 variables looked at live on GAMER11; Lat/Lon only in .ibt). Lap pct is exact at 60 Hz;
  `CarLeftRight` fires at about 3.9 m (Ray FF1600). `CarIdxSteer` is sent for every car: `CarsAcross`.
- Measured on his AI practice (Navarra, 18 alongside moments; read-only capture and scripts in `%LOCALAPPDATA%\Temp\radarlive`,
  `rep.py` replays it through the class): 0.1 s before the spotter, right side by > 0.7 m 12, wrong 0, neither 6; left to
  move 1.36 m of 3. Tuned on the same moments, so optimistic. His own steering carries most of it (alone 11/2); the
  others' alone 8/4, and on the AI race (not tuned on, he wasn't driving) no better than chance at the moment of overlap,
  so it counts half (`Theirs`). Steering past 0.4 rad: useless. Not seen on screen in the game; other cars' steering online untested.
- The CarIdx arrays are 72 now (was 64 here).

## 4.20.0: Recordings (2026-11-22)

- Asked: Record (between Play and its shortcut button, bindable) and a Recordings tab playing one as if the game ran, with its
  video. Decided: a race with Record each race on ends a recording (kept); Record needs Video → Recording; Stop playback
  restores the profile before; frames, not packets, recorded (every game, `FrameFile.cs`'s reflection); Loop, Sync, pop-out added.
- A new reader of `SimData` must check `TelemetryFrame.Playback` before keeping or learning anything.
- Tested in a copy (DaisysRec: only SimEffects and Video; fake Forza `%LOCALAPPDATA%\Temp\rectest\fake_fh.py`, `ui.ps1`
  UIA): record, play from Desktop and back, loop, pause, seek, pop-out, Shaker meters, a race ending it, killed while
  recording (its 20 s play), delete. Store Python writes to a virtual AppData: copy settings in with bash. Not run: a
  real game, the shortcut, shakers' feel.

## 4.18.14: Overlays → Radar, iRacing (2026-11-22)

- Asked: FH6-style radar fading in as drivers near. Forza sends no other cars; ACC/EVO give every car's world place
  (`carCoordinates`) but not done: the heading's sign wasn't checkable here (offer it). iRacing: `IRacingSource.Near`
  (lap pct × track length; `CarLeftRight` sides to the nearest overlapping cars, lane kept to 30 m) → `TelemetryFrame.Nearby`.
- Tested in DaisysDev with `%LOCALAPPDATA%\Temp\radartest\fake_ir.py` (a fake irsdk memory map; `shot`/`crop.ps1`):
  pass on the left, alongside on the right, drop back, fade out; the tab's box. Not run in iRacing.

## 4.18.9: the app's tracks only (2026-11-19)

- The user: clients use the current tracks, no track editing (asked: lock app tracks vs. no editing at all → none).
  `Tracks.json` unchanged: the rig's `Analysis.json` (copied 2026-11-19 by a remote session on GAMER11, account
  RossCarlson: Ross's sign-in there had expired) matched it exactly. `KnownTracks.Merge` every start: file games'
  (`Games`) tracks matched by Found, name+map, start <1 m, then <50 m with the lap; set to the file's; the rest taken
  off (laps orphaned, "Unknown track"). `LapTracker.Add` returns null in those games (laps not kept); `NameHere`,
  pending places, `AdoptPlaces`, `TagHere`/`Rename`, Delete, the rows' Map picker gone. Keyed games and FM7 still add.
- Tested in DaisysDev: a renamed, a moved (map too), a deleted and a friend's own FH5 track → file's 333 exactly,
  iRacing's kept; second start no change; Known Tracks plain text, no Delete; Current Location's box read-only.
  To add tracks now: map them on the rig with an older build or edit `Tracks.json` (Export's format).

## 4.18.6: Tracks.json from GAMER11 (2026-11-18)

- Regenerated from the rig's `Analysis.json` (FH4/5/6, named, no Key; `Entry` kept). The merge matches the file's own
  tracks by `Found`: a track deleted and made again (La Cantera) keeps the old file's `Found` so friends' copies move.
  Not decided: server-side track matching (the log lacks the entry point and map; told the user, 2026-11-18).

## 4.18.0: Share Session on ForzaLeaderBoard (2026-11-17)

- **4.18.3, the user (a remote client got *Can't reach*; ping and the ports were fine):** www's 38900 is
  Daisy's Server on PLEX (key mismatch); ForzaLeaderBoard is on 38901 (192.168.1.5 now listens only there).
  Built-in port 38901; Account's **Port** box beside Server. Tested in DaisysDev: www:38901 connected anonymously.
- **4.18.2, the user (on the LAN, www's public address fails there):** Account's **Server** box back, filled with `Link.Host`; `SetUpAsync` is given the built-in key, so any address is pinned to
  ForzaLeaderBoard's key; no user/password allowed only when the address changed (anonymous). Tested in DaisysDev:
  www failed (*Can't reach*), 192.168.1.5 anonymous connected, `ForzaLeaderBoard.json` Host 192.168.1.5 + the key.
- **4.18.1, the user:** users deal only with a user and password, never a server key: Account's Server section
  (address, port, key) removed; key problems shown as *Can't reach ForzaLeaderBoard* (`SessionServer.Friendly`). Testing
  another server: write `Host`/`Port`/`ServerKey` into `ForzaLeaderBoard.json` by hand. Settings → General's Daisy's
  Server card still shows its Server key row (4.17.27): not asked about; offered.

- The user's brief (from the ForzaLeaderBoard server's agent): Share Session on its own server, key pinned, account
  optional, `daisysapp://session/<id>?server=&key=` links. Core 0.66: `ServerLink`'s code is now `ServerConnection`
  (an instance per server; `ServerLink.Connection` is Daisy's Server's; one device id, `ServerLink.Device()`), and
  `OpenFiles.Links` (the shell hands `daisysapp:` args over FileHandoff's pipe). Module: `SessionServer.Leaderboard`,
  `SessionServer.Shared` (an instance now), `FetchAsync`, `AccountWindow`, `SessionLinks`.
- **Host is `www.forzaleaderboard.com`**: on 2026-11-17 the bare domain had no A record (pi.hole and 1.1.1.1), and the
  public IP's 38900 reached Daisy's Server on PLEX (key `DXjD02…`), not ForzaLeaderBoard (192.168.1.5); the pinned key
  refuses it. Links name `forzaleaderboard.com`: a link is "ours" by its key, whatever the host. Told the user.
- Tested: DaisysDev with `ForzaLeaderBoard.json` pointing at 192.168.1.5 (same key): links at start and handed to the
  running copy (downloaded, Session 1, Session 2 emptied), a missing id (*isn't on the server any more*), a bad link,
  the manager's list (52 sessions), Account rendered; harness (`D:\Temp\flb-harness`): wrong password, wrong key,
  anonymous, built-in key refused at www. Not tested: signing in with a real account; share/edit/delete on the public
  server (unchanged code); the website's button in a browser; another server's question.

## 4.17.23: the readout on the mouse's left (not run: the user gaming)

- `CompareChart.Readout`: left of the mouse unless it would go past 0; the user: never on the right (it covers what's coming).

## 4.17.22: Tips half, class in the drop-downs, no app names (not run: the user gaming)

- Tips: `SplitTips` from `ShowLegend(a, b)`: column 4 2.05* comparing (the 24 px of gaps are left), 1.5* alone.
- "[A] " in `Item.Title` (the drop-downs, labels, title row); only when `Blocks.ClassName` names one.
- The user: no "Daisy's App/Server" anywhere in the module; generic ("Share to Server"). YouTube credit and tag gone.

## 4.17.21: Shared Session Manager (not run: the user gaming)

- **Asked:** Driver by the server's display name (store only the user name, look it up at runtime, by id ideally);
  a double-click into Session 1, Session 2 emptied (its list the matches, or says none); a search box at Clear's
  right in every column filter with more than 5 choices, in Core.
- **Done:** `HeaderFilter` moved to Core (`Shared/HeaderFilter.cs`, public; `NoWidth` keeps the box from widening
  it). `ServerSession.DisplayName`/`Name`; a share sends the server user name as `# driver`, no meta `driver`; the
  downloaded copy's `# driver` rewritten to the display name. `CompareDownloaded(key, 1, alone)` → `emptyOther`,
  consumed in `FillOtherSessions` once that's Session 1. **Server 0.2.4** (DaisysServer repo, committed locally,
  not pushed or released): `ServerUser.DisplayName`, `SessionStore` adds `displayName` by `userId` when sending.

## Latest released: 4.17.20, Profiles: Activate (2026-11-14)

- **Asked:** no checkbox on the blocks: Use becomes Activate / Active (the blue edge); a game's processes make its
  profile active too; Processes scroll after 3; clicking in the box shows the running programs (typing narrows),
  in place of Add a running program…; Defaults gone; publish.
- **Done:** `SimProfile.Enabled` and `SetEnabled` removed (old files' `Enabled` ignored); `SimProfiles.Load` makes
  any game's or Desktop's profile that's missing (`New(game)`, Auto Start Yes with programs). `ProfileCard.Build(game,
  p)`: p never null; Active is an accent Button (plays if stopped). Core `Ui.ProgramList(..., rows, runningInBox)`
  (opt-in; `RunningDropDown`: a Popup ListBox, not focusable, picked on mouse-up; ↓/↑ Enter, Esc).
- **Tested** in DaisysDev via UIA (`%TEMP%\p4120\drop.ps1`: focus the box, list the "Running programs" popup, type,
  Add). PrintWindow doesn't show the popup.

## 4.17.17, Profiles as a block per game

- `ProfileCard.Build(game, profile)` per `Games.All` + Desktop (null game); a game's block = its first profile (the
  active one if it's that game's). Options and Modules fold (`Fold`, state in static `open`); Modules are `Ui.Chip`s.
  Columns: 3, or 4 for 4/7/8 blocks, fewer under 300 px each. Cards `VerticalAlignment.Top` (an unfolded block
  mustn't stretch its row). One profile per game (Edit/New/Delete/rename went; old extra profiles stay in the
  drop-down); Desktop kept so its tools (Arduino, Notify) don't vanish; defaults in `Games.Port`/`Programs`.
- UIA shot script: `%TEMP%\prof4117\shot.ps1 -path SimEffects,Profiles,<names…>` (selects/invokes/toggles by Name,
  PrintWindow PNG). The Write/Edit tools turn `"\uE70D"` into the literal glyph: harmless.

## 4.17.18: one title bar bubble, Short Name, scores one tile, Delta always listed (not run: the user gaming)

- `Profiles/SimBadges` gathers the Shaker's, Overlays', Wheel's (new), AmbiLight's and Arduino's parts (`SimBadges.Set(toolId,
  text, tip)` instead of `TitleBadges.Set`; Analysis' upload/share bubbles stay apart). `SimProfile.ShortName`
  (`DefaultShort` at Load/Add) in a block's Options. Scores: `ScoreGroup` one `Tile` of all parts. Delta: `Entry`
  lists it whenever `both`, disabled while `!CompareChart.HasDelta` (it showed only with a Session 2 by distance).
- **Lesson:** a release worktree in `D:\Temp` may be another session's (4.17.17's was `da-prof`): recreating it reset
  its index, and its next commit (5218ac3) put 4.17.17 back to 4.17.16 (restored in 022f9d6). Use a new name each time.

## How the module fits together

- `AppletGroup` tab: Profiles, Shaker (⚠ `BassShaker/`), Arduino, Notify (needs Arduino), Wheel (⚠ id "Fanatec":
  Fanatec or Moza, `IWheelLights`), AmbiLight, Overlays (⚠ `InputOverlay/`), Analysis. `HeaderRight` = Profile
  drop-down + Play/Stop + shortcut.
- **Profiles:** `SimProfiles` (static, `SimProfiles.json`); each tool `Register`s a `ToolScope` **before building its
  view**; its settings' Save calls `SimProfiles.Saved`. `On => Enabled && SimProfiles.Playing`: runtime uses `On`, UI
  `Enabled`. Hardware (devices, boards, lights, widget places, redlines) is global. The app rewrites hand edits of
  `SimProfiles.json`.
- **Telemetry:** `SimData.Open()` over `TelemetryHub` (one reader per game + port). Every game since 4.10.0:
  `TrackKey`, `Sessions`, `Checkered`, `LapInvalid`; cars/classes by `CarNames.Number` (FNV). EVO offsets from
  dSyncro/acevo-shared-memory; iRacing's line is dead reckoning (handedness a guess). SimHub holds UDP 8000 on the rig.
- **Widgets:** always Core's `Widget`; a closed one lets its body go.
- **Analysis:** `LapTracker` (maps per world: `Track.Map`, `Terrain`, `raceMap`/`MapSeen`, `Intro` for Horizon's
  event intros), `Sessions/` (race logs via `RaceLog`, `SessionsView`, Compare: `CompareChart` on `LayeredChart`,
  `Playback`, pauses hidden, YouTube via Shared `YouTubePlayer` (WebView2 HwndHost), `RaceUploads`), sharing
  (`SessionShares.cs`: `SessionServer`, `ShareQueue`, `ShareWindow` with ticked sessions, "n of m" badge). The app's
  YouTube OAuth client is the `YOUTUBE_CLIENT` GitHub secret → Core metadata; not in source. (4.18.5: the secret has a UTF-8 BOM; Core strips it, so 4.15.1–4.18.4 had no app client. Check: the installed exe's `YouTubeClient` metadata decodes.) `Tracks.json` ships the
  user's FH4/5/6 tracks (merged once per hash, never deletes).
- **YouTube limits (4.20.3):** the friend's channel (unverified) took 9 uploads, then `uploadLimitExceeded` on every
  one; it looked signed in with nothing going. Core's `YouTubeLimitException` (that and `quotaExceeded`) holds
  `RaceUploads` an hour (amber bubble, a notification a day). A share whose server copy is gone is forgotten.
- **Shaker:** effects per wheel, `ShakerOutput` (BigHz for BST-300EX resonance, 32 Hz), `DeviceVolumes`,
  `SpectrumMeter` (a marker per column always, on its right; the master's red left of the first device, 4.18.7), Highlight / Effect ± keys, Level Wizard keys only while it's open.
- Arduino: SimHub's sketch (ARQ) or DaisysSim; Wheel: Fanatec HID `01 F8 09 08 hi lo`, Moza serial (untested, no
  Moza here). AmbiLight: Govee LAN `razer` stream, DXGI duplication. Overlays: 9 boxes, Dash layouts.

## Test fixtures and tools

- DaisysDev (`%TEMP%\DaisysDev`, settings `%APPDATA%\DaisysDev`): copy the build's
  `modules\SimEffects\DaisysApp.SimEffects.dll` (and `lang\en.json`; Core changes: `DaisysApp.Core.dll`) in;
  `taskkill /F /IM DaisysDev.exe` to restart. Back up settings you change. The other session may use it too.
  Analysis test data: copy `%APPDATA%\DaisysApp\Analysis*.jsonl` into `%APPDATA%\DaisysDev`.
- Fakes: `%TEMP%\xg\` (`fake_ac.py`, `fake_ir.py`, `fake_fh.py`, `run.sh` → DaisysDevX), `%TEMP%\da317\fh_send.py`;
  harnesses `%TEMP%\trk4136\TrkTest`, `%TEMP%\playtest`, `%TEMP%\sharetest` (fake share server), `D:\Temp\shakerlisten`
  (WASAPI loopback). UIA helpers: `%TEMP%\da317\uia.ps1`, `%TEMP%\da324\*.ps1`, `%TEMP%\share419\`.
  `PING.EXE` as a profile program stands in for a game.
- Build the module's csproj (the app's build doesn't rebuild modules). Race logs from DaisysDev land in the real
  `ForzaSessions`: delete test ones.

## Lessons

- A UIA Toggle raises no `Click`: use `Checked`/`Unchecked`.
- `strings.py --prune` drops keys used through variables and rewrites line endings: add new keys to `en.json` by
  hand (HEAD's blob plus yours). It also reads `*-GAMER11.cs`.
- Build shared docs (CHANGELOG, README, UNTESTED) from the very commit the new one goes on (4.17.11 undid 4.17.10's).
- A field-held element put into a box that's rebuilt must leave its old parent first (4.17.12).
- A card's body must never hide itself; don't name a Window method `Show()`; UIA "Delete" can hit the wrong one.
- Edit files with Python, not `sed -i` over globs (it once mangled `AccSource.cs`'s BEL char).
- A HID write to the Fanatec base must never block (4.17.19): with ForzaWheel's FFB on it, the base stopped taking
  output reports and a plain `WriteFile` waited for ever on the Lights thread. Overlapped, 250 ms, `CancelIoEx`.
- Shaker tuning: the ForzaSessions CSVs' `susp` column is the quickest real data; the meters show what's asked,
  the log's "last 30 s" lines what played.

## Waiting on the user (`docs/UNTESTED.md`)

4.17.20's Profiles (the drop-down picked by mouse / ↓ Enter, its look, a game activating its profile); Analysis on real games (4.10.x in each, FH5 maps), sharing from the window and
auto share; real hardware throughout (shakers, Arduino with SimHub's sketch, Fanatec RS LEDs, Moza, Govee ropes).
Open questions to the user: whether Position drops Lap too; the Trace's "Both pedals" marks. Ordinal suffixes
("1st") are English-only.

"""Reads the Track Manager's exports (SimEffects -> Analysis, since 4.24.0: drivers' word on their FH4 and FH5 races'
tracks) and says what they change in the app's tracks (src/Modules/SimEffects/Analysis/Tracks.json and Routes.json).

    python tools/track_reports.py TrackChanges-*.json            # what they say, track by track
    python tools/track_reports.py TrackChanges-*.json --apply    # also add their new tracks (and roads) to the files

A new track (Add, or Rename to a name the app hasn't got) is added with the Found the driver's app gave it, so their
races stay on it when they update (KnownTracks.Merge finds it by that). Renames to a track the file has (the app took
the race for another), unnamed new starts and Correct marks are listed only: they need a look before the file changes.
"""
import glob
import json
import os
import sys

ROOT = os.path.join(os.path.dirname(__file__), '..', 'src', 'Modules', 'SimEffects', 'Analysis')
TRACKS = os.path.join(ROOT, 'Tracks.json')
ROUTES = os.path.join(ROOT, 'Routes.json')
GAMES = {'FH4', 'FH5'}


def read_reports(paths):
    seen, out = set(), []
    for pattern in paths:
        for path in glob.glob(pattern) or [pattern]:
            with open(path, encoding='utf-8-sig') as f:
                data = json.load(f)
            if data.get('Format') != 'DaisysApp.TrackReports':
                print(f'{path}: not a Track Manager export')
                continue
            for r in data.get('Reports', []):
                if r.get('Id') in seen or r.get('Game') not in GAMES:
                    continue
                seen.add(r.get('Id'))
                r['By'] = r.get('By') or data.get('By') or os.path.basename(path)
                out.append(r)
    return out


def same_name(a, b):
    return (a or '').strip().lower() == (b or '').strip().lower()


def find(tracks, r):
    """The file's track a report means: by its Found, else its game, map and name."""
    for t in tracks:
        if t['Game'] == r['Game'] and r.get('Found') and t.get('Found') == r['Found']:
            return t
    for t in tracks:
        if t['Game'] == r['Game'] and t.get('Map') == r.get('Map') and same_name(t['Name'], r.get('Name')):
            return t
    return None


def main(args):
    apply = '--apply' in args
    paths = [a for a in args if not a.startswith('--')]
    if not paths:
        print(__doc__)
        return 1
    reports = read_reports(paths)
    with open(TRACKS, encoding='utf-8') as f:
        tracks_file = json.load(f)
    with open(ROUTES, encoding='utf-8') as f:
        routes_file = json.load(f)
    tracks, routes = tracks_file['Tracks'], routes_file['Routes']
    added, correct = [], {}
    for r in sorted(reports, key=lambda r: r.get('RaceAt', '')):
        kind, by, at = r.get('Kind'), r['By'], f"{r.get('X', 0):.0f}, {r.get('Z', 0):.0f}"
        if kind == 'Correct':
            correct.setdefault((r['Game'], r.get('Name')), set()).add(by)
            continue
        if not r.get('Name'):
            print(f"{r['Game']}: a start the app doesn't know at {at} ({by}, {r.get('RaceAt')}), not named")
            continue
        known = find(tracks, r)
        if known is not None:
            print(f"{r['Game']}: {by}'s race at {at} was {r['Name']} (the app said {r.get('Was') or 'no track'})")
            continue
        if any(a['Game'] == r['Game'] and same_name(a['Name'], r['Name']) for a in added):
            print(f"{r['Game']}: {r['Name']} again ({by}, {at})")
            continue
        entry = {
            'Game': r['Game'], 'Map': r.get('Map'), 'Name': r['Name'].strip(), 'Type': r.get('Type'),
            'X': r.get('X', 0), 'Y': r.get('Y', 0), 'Z': r.get('Z', 0), 'Length': r.get('Length', 0),
            'Laps': r.get('Laps', 0), 'Racers': r.get('Racers', 0), 'Found': r['Found'],
        }
        if r.get('Entry'):
            entry['Entry'] = r['Entry']
        added.append(entry)
        print(f"{r['Game']}: new track {entry['Name']} at {at} ({by}{', the app said ' + r['Was'] if r.get('Was') else ''})")
        if apply:
            # (in the file's order: each game's tracks by name)
            at_index = next((i for i, t in enumerate(tracks) if t['Game'] == entry['Game'] and t['Name'].lower() > entry['Name'].lower()), None)
            if at_index is None:
                at_index = max((i + 1 for i, t in enumerate(tracks) if t['Game'] <= entry['Game']), default=len(tracks))
            tracks.insert(at_index, entry)
            if r.get('Points') and len(r['Points']) >= 8:
                routes.append({'Game': entry['Game'], 'Name': entry['Name'], 'Found': entry['Found'], 'Points': r['Points']})
    for (game, name), who in sorted(correct.items()):
        print(f"{game}: {name} correct ({', '.join(sorted(who))})")
    if apply and added:
        with open(TRACKS, 'w', encoding='utf-8', newline='\r\n') as f:
            f.write(json.dumps(tracks_file, indent=2, ensure_ascii=False) + '\n')
        with open(ROUTES, 'w', encoding='utf-8', newline='') as f:
            f.write(json.dumps(routes_file, ensure_ascii=False, separators=(',', ':')))
        print(f'{len(added)} tracks added to Tracks.json')
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))

using System.IO;
using System.Xml.Linq;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>A score as MusicXML 4.0 (partwise; MuseScore, Finale, Sibelius, Dorico open it): some or all of its bars.</summary>
public static class MusicXml
{
    private static readonly string[] Letters = { "C", "D", "E", "F", "G", "A", "B" };

    public static void Save(string path, Score score, string title, string part, int fromBar, int toBar)
    {
        var p = new XElement("part", new XAttribute("id", "P1"));
        bool first = true;
        for (int i = Math.Max(0, fromBar); i <= Math.Min(score.Measures.Count - 1, toBar); i++)
        {
            var m = score.Measures[i];
            var x = new XElement("measure", new XAttribute("number", m.Number));
            if (first)
            {
                var attributes = new XElement("attributes",
                    new XElement("divisions", Score.TicksPerBeat),
                    new XElement("key", new XElement("fifths", score.Fifths)),
                    new XElement("time", new XElement("beats", score.Meter), new XElement("beat-type", 4)));
                if (score.Clefs.Length > 1) attributes.Add(new XElement("staves", score.Clefs.Length));
                for (int s = 0; s < score.Clefs.Length; s++)
                {
                    var clef = new XElement("clef", new XElement("sign", score.Clefs[s] == Clef.Bass ? "F" : "G"), new XElement("line", score.Clefs[s] == Clef.Bass ? 4 : 2));
                    if (score.Clefs.Length > 1) clef.Add(new XAttribute("number", s + 1));
                    attributes.Add(clef);
                }
                x.Add(attributes);
                x.Add(new XElement("direction", new XAttribute("placement", "above"),
                    new XElement("direction-type", new XElement("metronome", new XElement("beat-unit", "quarter"), new XElement("per-minute", Math.Round(score.Bpm)))),
                    new XElement("sound", new XAttribute("tempo", Math.Round(score.Bpm)))));
                if (score.Grid == NoteGrid.Swing)
                    x.Add(new XElement("direction", new XAttribute("placement", "above"), new XElement("direction-type", new XElement("words", "Swing"))));
                first = false;
            }
            for (int s = 0; s < m.Staves.Length; s++)
            {
                if (s > 0) x.Add(new XElement("backup", new XElement("duration", score.BarTicks)));
                foreach (var piece in m.Staves[s]) Add(x, piece, s, score.Clefs.Length);
            }
            p.Add(x);
        }
        var doc = new XDocument(
            new XDocumentType("score-partwise", "-//Recordare//DTD MusicXML 4.0 Partwise//EN", "http://www.musicxml.org/dtds/partwise.dtd", null),
            new XElement("score-partwise", new XAttribute("version", "4.0"),
                new XElement("work", new XElement("work-title", title)),
                new XElement("identification", new XElement("encoding", new XElement("software", "Daisy's App"))),
                new XElement("part-list", new XElement("score-part", new XAttribute("id", "P1"), new XElement("part-name", part))),
                p));
        doc.Save(path);
    }

    private static void Add(XElement measure, Piece piece, int staff, int staves)
    {
        var (value, dot) = piece.Shape;
        string type = value switch { 1 => "whole", 2 => "half", 4 => "quarter", 8 => "eighth", _ => "16th" };
        var heads = piece.IsRest ? new Head?[] { null } : piece.Heads.Select(h => (Head?)h).ToArray();
        for (int i = 0; i < heads.Length; i++)
        {
            var note = new XElement("note");
            if (i > 0) note.Add(new XElement("chord"));
            if (heads[i] is { } h)
            {
                int letter = ((h.Step % 7) + 7) % 7, octave = (int)Math.Floor(h.Step / 7.0);
                var pitch = new XElement("pitch", new XElement("step", Letters[letter]));
                if (h.Alter != 0) pitch.Add(new XElement("alter", h.Alter));
                pitch.Add(new XElement("octave", octave));
                note.Add(pitch);
            }
            else note.Add(piece.Whole ? new XElement("rest", new XAttribute("measure", "yes")) : new XElement("rest"));
            note.Add(new XElement("duration", piece.Len));
            if (piece.TieIn && !piece.IsRest) note.Add(new XElement("tie", new XAttribute("type", "stop")));
            if (piece.TieOut && !piece.IsRest) note.Add(new XElement("tie", new XAttribute("type", "start")));
            note.Add(new XElement("voice", staff + 1));
            if (!piece.Whole)
            {
                note.Add(new XElement("type", type));
                if (dot) note.Add(new XElement("dot"));
            }
            if (heads[i] is { Shown: { } shown }) note.Add(new XElement("accidental", shown switch { 1 => "sharp", -1 => "flat", _ => "natural" }));
            if (piece.Triplet)
                note.Add(new XElement("time-modification", new XElement("actual-notes", 3), new XElement("normal-notes", 2)));
            if (staves > 1) note.Add(new XElement("staff", staff + 1));
            var notations = new XElement("notations");
            if (piece.TieIn && !piece.IsRest) notations.Add(new XElement("tied", new XAttribute("type", "stop")));
            if (piece.TieOut && !piece.IsRest) notations.Add(new XElement("tied", new XAttribute("type", "start")));
            if (notations.HasElements) note.Add(notations);
            measure.Add(note);
        }
    }
}

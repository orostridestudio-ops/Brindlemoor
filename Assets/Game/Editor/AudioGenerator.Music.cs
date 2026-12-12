using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The music, written as scores: a small band (plucked strings, an electric piano, warm pads, a flute, bells, a
    /// marimba, a bass) played from chords - no drums (only the fights have them: AudioGenerator.Battle). One tune for
    /// each place, written to its mood. Each is taken down as notes and played by real instruments (RenderMusic): which
    /// General MIDI instrument plays each part is Program in AudioGenerator.Battle.
    /// </summary>
    public static partial class AudioGenerator
    {
        // ------------------------------------------------------------------ the score

        /// <summary>One tune being written: its tempo and key, and a chord for every bar.</summary>
        class Score
        {
            public float beat, swing;
            public int bars, key;
            public int[] scale;
            public int[][] chord;          // per bar: the chord's notes, semitones from the key
            public System.Random rng;
            /// <summary>Seconds of a place in the bar (beats from the start of the tune); offbeat eighths lean late by the swing.</summary>
            public float T(float beats)
            {
                float whole = Mathf.Floor(beats), f = beats - whole;
                if (Mathf.Abs(f - 0.5f) < 0.01f) f += swing * 0.5f;
                return (whole + f) * beat;
            }
            public float Hz(int semi) => NoteHz(key + semi);
            /// <summary>A little life: notes a few milliseconds early or late, a little softer or louder.</summary>
            public float Jitter => (float)(rng.NextDouble() - 0.5) * 0.012f;
            public float Vel => 0.85f + (float)rng.NextDouble() * 0.15f;
            public int[] Chord(int bar) => chord[((bar % chord.Length) + chord.Length) % chord.Length];
        }

        static int[] Ch(int root, params int[] type) { var r = new int[type.Length]; for (int i = 0; i < type.Length; i++) r[i] = root + type[i]; return r; }
        static readonly int[] Maj = { 0, 4, 7 }, Min = { 0, 3, 7 }, Maj7 = { 0, 4, 7, 11 }, Min7 = { 0, 3, 7, 10 }, Dom7 = { 0, 4, 7, 10 }, Sus2 = { 0, 2, 7 }, Sus4 = { 0, 5, 7 }, Add9 = { 0, 4, 7, 14 }, Min9 = { 0, 3, 7, 10, 14 };
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 }, Phrygian = { 0, 1, 3, 5, 7, 8, 10 },
            Lydian = { 0, 2, 4, 6, 7, 9, 11 }, Mixolydian = { 0, 2, 4, 5, 7, 9, 10 }, HarmonicMinor = { 0, 2, 3, 5, 7, 8, 11 }, Hijaz = { 0, 1, 4, 5, 7, 8, 10 };

        delegate void Compose(Score s);

        /// <summary>Writes one tune (compose: its parts over the score) and takes it down as MIDI. gain: how loud it is
        /// against the others, 0.55 the usual.</summary>
        static void Song(string id, int bpm, int bars, int key, int[] scale, int[][] chords, float swing, float gain, int seed, Compose compose)
        {
            float beat = 60f / bpm;
            var s = new Score { beat = beat, bars = bars, key = key, scale = scale, chord = chords, swing = swing, rng = new System.Random(seed) };
            score = new List<Note>();
            try { compose(s); WriteMidi(id, bars * 4, beat, gain); }
            finally { score = null; }
        }

        // ------------------------------------------------------------------ the instruments
        // (each takes one note down: start in seconds, length in seconds, pitch in Hz, loudness)

        static void Pluck(float t0, float dur, float f, float vol) => NoteDown(Part.Pluck, t0, dur, f, vol);
        static void EPiano(float t0, float dur, float f, float vol) => NoteDown(Part.EPiano, t0, dur, f, vol);
        static void Pad(float t0, float dur, float f, float vol) => NoteDown(Part.Pad, t0, dur, f, vol);
        static void Choir(float t0, float dur, float f, float vol) => NoteDown(Part.Choir, t0, dur, f, vol);
        static void Flute(float t0, float dur, float f, float vol) => NoteDown(Part.Flute, t0, dur, f, vol);
        static void Horn(float t0, float dur, float f, float vol) => NoteDown(Part.Horn, t0, dur, f, vol);
        static void Bell(float t0, float dur, float f, float vol) => NoteDown(Part.Bell, t0, dur, f, vol);
        static void Glass(float t0, float dur, float f, float vol) => NoteDown(Part.Glass, t0, dur, f, vol);
        static void Bass(float t0, float dur, float f, float vol) => NoteDown(Part.Bass, t0, dur, f, vol);
        /// <summary>A marimba or kalimba: its note lasts as long as the wood rings (decay seconds, twice over).</summary>
        static void Marimba(float t0, float f, float vol, float decay) => NoteDown(Part.Marimba, t0, decay * 2f, f, vol);

        // ------------------------------------------------------------------ the parts

        /// <summary>The chord's notes placed round a pitch (semitones from the key), lowest first.</summary>
        static List<int> Voice(int[] chord, int center)
        {
            var r = new List<int>();
            foreach (int c in chord)
            {
                int n = c;
                while (n < center - 6) n += 12;
                while (n >= center + 6) n -= 12;
                r.Add(n);
            }
            r.Sort();
            return r;
        }

        static int ChordRoot(Score s, int bar) => s.Chord(bar)[0];

        delegate void Inst(float t0, float dur, float f, float vol);

        /// <summary>The chord struck at the given beats of every bar (beat, length).</summary>
        static void Comp(Score s, Inst inst, float[] hits, int center, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                var v = Voice(s.Chord(bar), center);
                for (int h = 0; h + 1 < hits.Length; h += 2)
                {
                    float vel = s.Vel;
                    for (int i = 0; i < v.Count; i++) inst(s.T(bar * 4 + hits[h]) + i * 0.012f + s.Jitter, hits[h + 1] * s.beat, s.Hz(v[i]), vol * vel);
                }
            }
        }

        /// <summary>The chord held for the whole bar (a pad).</summary>
        static void Hold(Score s, Inst inst, int center, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
                foreach (int n in Voice(s.Chord(bar), center)) inst(s.T(bar * 4), 4f * s.beat, s.Hz(n), vol);
        }

        /// <summary>The chord broken into notes, one every step (beats), going through the pattern of chord tones
        /// (index into the voiced chord; 10+ = an octave up).</summary>
        static void Arp(Score s, Inst inst, float step, int[] pattern, int center, float vol, float len = 1f, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                var v = Voice(s.Chord(bar), center);
                int k = 0;
                for (float at = 0f; at < 3.999f; at += step, k++)
                {
                    int p = pattern[k % pattern.Length];
                    if (p < 0) continue;
                    int n = v[(p % 10) % v.Count] + 12 * (p / 10);
                    inst(s.T(bar * 4 + at) + s.Jitter, step * len * s.beat, s.Hz(n), vol * s.Vel);
                }
            }
        }

        /// <summary>A bass line. style 0: root on one, fifth on three; 1: driving eighths with octave leaps; 2: the root
        /// held all bar; 3: walking quarters (root, chord tones, a step into the next bar's root).</summary>
        static void BassLine(Score s, int style, int octave, float vol, int fromBar = 0, int toBar = int.MaxValue)
        {
            for (int bar = fromBar; bar < Mathf.Min(s.bars, toBar); bar++)
            {
                int r = ChordRoot(s, bar) % 12; if (r > 6) r -= 12;
                int lo = r + octave;
                var c = s.Chord(bar);
                vol *= BassLevel;
                switch (style)
                {
                    case 0:
                        Bass(s.T(bar * 4) + s.Jitter, 1.8f * s.beat, s.Hz(lo), vol);
                        Bass(s.T(bar * 4 + 2) + s.Jitter, 1.4f * s.beat, s.Hz(lo + 7), vol * 0.8f);
                        if (bar % 2 == 1) Bass(s.T(bar * 4 + 3.5f), 0.45f * s.beat, s.Hz(lo + 12), vol * 0.6f);
                        break;
                    case 1:
                        for (int e = 0; e < 8; e++) Bass(s.T(bar * 4 + e * 0.5f) + s.Jitter, 0.42f * s.beat, s.Hz(lo + (e % 4 == 3 ? 12 : 0) + (e == 6 && bar % 2 == 1 ? 7 : 0)), vol * (e % 2 == 0 ? 1f : 0.7f));
                        break;
                    case 2:
                        Bass(s.T(bar * 4), 3.9f * s.beat, s.Hz(lo), vol);
                        break;
                    default:
                        int next = ChordRoot(s, bar + 1) % 12; if (next > 6) next -= 12; next += octave;
                        int third = c.Length > 1 ? (c[1] - c[0]) : 4, fifth = c.Length > 2 ? (c[2] - c[0]) : 7;
                        int[] walk = { lo, lo + third, lo + fifth, next + (next > lo + fifth ? -1 : 1) };
                        for (int q = 0; q < 4; q++) Bass(s.T(bar * 4 + q) + s.Jitter, 0.9f * s.beat, s.Hz(walk[q]), vol * (q == 0 ? 1f : 0.8f));
                        break;
                }
            }
        }

        /// <summary>
        /// A tune over the chords: a short rhythmic idea for two bars, stated, answered, contrasted and stated again
        /// (A A' B A'), moving by steps of the scale; the notes on the strong beats and the long ones always belong to
        /// the bar's chord, and each four-bar phrase comes to rest on a chord tone. density 0..1: how busy it is.
        /// </summary>
        static List<Vector3> Melody(Score s, int center, float density, int fromBar = 0, int toBar = int.MaxValue, int seed = 1)
        {
            var r = new System.Random(seed * 7919 + s.key);
            List<Vector2> Rhythm()
            {
                var cells = new List<Vector2>();
                float at = 0f;
                while (at < 7.99f)
                {
                    double p = r.NextDouble();
                    if (p > density * 0.95f + 0.05f) { at += at % 1f > 0.01f ? 0.5f : 1f; continue; }       // a rest
                    double q = r.NextDouble();
                    float len = at % 1f > 0.01f ? 0.5f : q < 0.35 ? 1f : q < 0.6 ? 0.5f : q < 0.8 ? 1.5f : 2f;
                    if (at + len > 8f) len = 8f - at;
                    cells.Add(new Vector2(at, len));
                    at += len;
                }
                if (cells.Count == 0) cells.Add(new Vector2(0f, 2f));
                return cells;
            }
            int[] Steps(int count) { var st = new int[count]; for (int i = 0; i < count; i++) { double p = r.NextDouble(); st[i] = p < 0.3 ? 1 : p < 0.6 ? -1 : p < 0.72 ? 2 : p < 0.84 ? -2 : p < 0.92 ? 0 : (r.Next(2) == 0 ? 3 : -3); } return st; }
            var rhA = Rhythm(); var rhB = Rhythm(); var stA = Steps(rhA.Count); var stB = Steps(rhB.Count);

            bool InScale(int n) => Array.IndexOf(s.scale, ((n % 12) + 12) % 12) >= 0;
            int StepScale(int n, int steps)
            {
                int dir = Math.Sign(steps);
                for (int k = 0; k < Math.Abs(steps); k++) { n += dir; while (!InScale(n)) n += dir; }
                return n;
            }
            int NearestChordTone(int n, int[] chord)
            {
                int best = n, bd = 99;
                foreach (int c in chord) for (int o = -3; o <= 3; o++) { int m = c + 12 * o; int d = Math.Abs(m - n); if (d < bd) { bd = d; best = m; } }
                return best;
            }

            var notes = new List<Vector3>();
            int last = NearestChordTone(center, s.Chord(fromBar));
            int endBar = Mathf.Min(s.bars, toBar);
            for (int bar = fromBar; bar < endBar; bar += 2)
            {
                int phraseBar = (bar - fromBar) % 8;               // A (0-1), A' (2-3), B (4-5), A' (6-7) of each eight
                bool b = phraseBar == 4;
                var rh = b ? rhB : rhA; var st = b ? stB : stA;
                bool answer = phraseBar == 2 || phraseBar == 6;
                for (int i = 0; i < rh.Count; i++)
                {
                    float at = rh[i].x, len = rh[i].y;
                    int barHere = bar + (int)(at / 4f);
                    if (barHere >= endBar) break;
                    bool lastOfPhrase = answer && i == rh.Count - 1;
                    int step = st[i] * (answer && i >= rh.Count / 2 ? -1 : 1);     // the answer turns back down
                    int n = StepScale(last, step);
                    if (n > center + 9) n = StepScale(last, -Math.Abs(step) - 1);
                    if (n < center - 5) n = StepScale(last, Math.Abs(step) + 1);
                    float inBar = at % 4f;
                    var chord = s.Chord(barHere);
                    if (inBar < 0.01f || Mathf.Abs(inBar - 2f) < 0.01f || len >= 1.5f || lastOfPhrase) n = NearestChordTone(n, chord);
                    if (lastOfPhrase) { len = Mathf.Max(len, 8f - at - 0.5f); n = NearestChordTone(n, new[] { chord[0], chord[1] }); }
                    notes.Add(new Vector3(bar * 4 + at, len, n));
                    last = n;
                }
            }
            return notes;
        }

        /// <summary>How loud the bass and the kick are against what is written for them, and the tune against its own:
        /// the low end under the tune, never over it.</summary>
        const float BassLevel = 0.65f, KickLevel = 0.65f, TuneLevel = 1.4f;

        static void Play(Score s, Inst inst, List<Vector3> notes, float vol)
        {
            vol *= TuneLevel;
            foreach (var n in notes) inst(s.T(n.x) + s.Jitter, n.y * s.beat * 0.95f, s.Hz((int)n.z), vol * s.Vel);
        }

        static readonly Inst PluckI = Pluck, EPianoI = EPiano, PadI = Pad, BellI = Bell, GlassI = Glass, FluteI = Flute, HornI = Horn, ChoirI = Choir;
        static Inst MarimbaI(float decay = 0.35f) => (t, d, f, v) => Marimba(t, f, v, decay);

        // ------------------------------------------------------------------ the tunes

        static void Songs()
        {
            // Brindlemoor: a warm room by the fire. Jazzy seventh chords on an electric piano, a soft guitar picking,
            // a walking bass and a lazy swing; a breathy flute wanders in after the first eight bars.
            Song("village", 76, 16, -9, Major,
                new[] { Ch(5, Maj7), Ch(4, Min7), Ch(2, Min7), Ch(0, Maj7), Ch(5, Maj7), Ch(4, Min7), Ch(2, Min7), Ch(7, Dom7),
                        Ch(9, Min7), Ch(4, Min7), Ch(5, Maj7), Ch(0, Maj7), Ch(2, Min7), Ch(4, Min7), Ch(5, Maj7), Ch(7, Sus4) },
                0.33f, 0.55f, 11, s =>
                {
                    Comp(s, EPianoI, new[] { 0f, 1.5f, 1.5f, 2f }, 2, 0.13f);
                    Arp(s, PluckI, 0.5f, new[] { 0, 2, 1, 2, 10, 2, 1, -1 }, 14, 0.13f, 1.6f, 2);
                    BassLine(s, 3, -24, 0.42f);
                    Play(s, FluteI, Melody(s, 16, 0.45f, 8, 16, 3), 0.17f);
                });

            // the title: dawn over the mountain, still and wide. Pads, a slow harp, a few bell notes.
            Song("title", 68, 16, -7, Major,
                new[] { Ch(0, Maj7), Ch(-3, Min7), Ch(-5, Maj7), Ch(-3, Sus4), Ch(0, Maj7), Ch(4, Min7), Ch(-5, Maj7), Ch(-3, Maj) },
                0f, 0.55f, 21, s =>
                {
                    Hold(s, PadI, 2, 0.07f);
                    Arp(s, PluckI, 0.5f, new[] { 0, 1, 2, 10, 2, 1, 0, -1 }, 7, 0.12f, 2f);
                    BassLine(s, 2, -24, 0.3f);
                    Play(s, BellI, Melody(s, 19, 0.3f, 4, 16, 5), 0.13f);
                });

            // Mossroot Caverns: a green, dripping wood under the stone. D dorian, a kalimba picking out the chords,
            // a soft pad, a wooden flute.
            Song("mossroot", 100, 16, -7, Dorian,
                new[] { Ch(0, Min7), Ch(5, Maj), Ch(0, Min7), Ch(-2, Maj), Ch(0, Min7), Ch(5, Maj), Ch(3, Maj7), Ch(-2, Maj) },
                0.1f, 0.55f, 31, s =>
                {
                    Arp(s, MarimbaI(0.4f), 0.5f, new[] { 0, 2, 1, 2, 0, 2, 10, 2 }, 9, 0.16f);
                    Hold(s, PadI, 0, 0.045f);
                    BassLine(s, 0, -24, 0.4f);
                    Play(s, FluteI, Melody(s, 14, 0.55f, 4, 16, 7), 0.16f);
                });

            // Emberdeep Mines: heat and hammers. E phrygian, a driving low bass, toms like picks in the rock, an anvil,
            // a dark warm horn.
            Song("emberdeep", 108, 16, -5, Phrygian,
                new[] { Ch(0, Min), Ch(1, Maj), Ch(0, Min), Ch(-2, Min), Ch(0, Min), Ch(1, Maj), Ch(3, Maj), Ch(1, Maj) },
                0f, 0.6f, 41, s =>
                {
                    BassLine(s, 0, -24, 0.4f);
                    Hold(s, PadI, -2, 0.06f);
                    Play(s, HornI, Melody(s, 4, 0.4f, 4, 16, 9), 0.2f);
                });

            // Sunfall Cliffs: the heights and a wide sky. A mixolydian, a bright harp, open pads,
            // a high flute.
            Song("sunfall", 94, 16, -12, Mixolydian,
                new[] { Ch(0, Maj), Ch(-2, Maj), Ch(5, Maj), Ch(0, Sus2), Ch(-3, Min7), Ch(5, Maj), Ch(7, Sus4), Ch(-2, Maj) },
                0f, 0.55f, 51, s =>
                {
                    Arp(s, PluckI, 0.5f, new[] { 0, 1, 2, 10, 11, 10, 2, 1 }, 12, 0.13f, 1.4f);
                    Hold(s, PadI, 7, 0.06f);
                    BassLine(s, 0, -12, 0.36f);
                    Play(s, FluteI, Melody(s, 24, 0.5f, 4, 16, 11), 0.15f);
                });

            // Frostdeep Hollows: still, cold, glittering. B minor, a celesta, a glassy pad, slow bells.
            Song("frostdeep", 66, 16, -10, Minor,
                new[] { Ch(0, Min9), Ch(-4, Maj7), Ch(5, Min7), Ch(7, Sus4), Ch(0, Min9), Ch(-4, Maj7), Ch(-2, Maj), Ch(7, Min7) },
                0f, 0.55f, 61, s =>
                {
                    Hold(s, PadI, 7, 0.06f);
                    Arp(s, BellI, 1f, new[] { 10, 2, 1, 11 }, 19, 0.09f);
                    BassLine(s, 2, -12, 0.26f);
                    Play(s, GlassI, Melody(s, 24, 0.28f, 4, 16, 13), 0.14f);
                });

            // Sporegloom: a dim, breathing fungus dark. C# minor with the flat second, a wavering pad, a low drone,
            // soft marimba notes.
            Song("sporegloom", 80, 16, -20, Phrygian,
                new[] { Ch(0, Min), Ch(1, Maj7), Ch(0, Min), Ch(-2, Maj), Ch(0, Min), Ch(-4, Maj7), Ch(1, Maj), Ch(-1, Dom7) },
                0f, 0.6f, 71, s =>
                {
                    Hold(s, PadI, 12, 0.07f);
                    BassLine(s, 2, 0, 0.32f);
                    Arp(s, MarimbaI(0.5f), 1.5f, new[] { 10, 2, 1 }, 14, 0.1f);
                    Play(s, FluteI, Melody(s, 12, 0.35f, 4, 16, 15), 0.15f);
                });

            // Gearworks: wheels, springs and steam. G minor, a steady bass, the
            // electric piano chopping the chords.
            Song("gearworks", 118, 16, -14, Minor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(5, Min), Ch(7, Dom7), Ch(0, Min), Ch(3, Maj), Ch(-2, Maj), Ch(7, Dom7) },
                0f, 0.6f, 81, s =>
                {
                    BassLine(s, 0, -12, 0.36f);
                    Comp(s, EPianoI, new[] { 0.5f, 0.3f, 1.5f, 0.3f, 2.5f, 0.3f, 3.5f, 0.3f }, 12, 0.1f);
                    Play(s, HornI, Melody(s, 12, 0.55f, 4, 16, 17), 0.17f);
                });

            // Sandsunk Tombs: a desert and its old dead. D hijaz, an oud plucked over a held drone, a reedy flute.
            Song("sandsunk", 92, 16, -7, Hijaz,
                new[] { Ch(0, Maj), Ch(1, Maj), Ch(0, Maj), Ch(-2, Min), Ch(0, Maj), Ch(1, Maj), Ch(5, Min), Ch(0, Maj) },
                0f, 0.55f, 91, s =>
                {
                    BassLine(s, 2, -24, 0.3f);
                    for (int bar = 0; bar < s.bars; bar++) Bass(s.T(bar * 4), 3.9f * s.beat, s.Hz(-17), 0.12f);    // the drone's fifth
                    Arp(s, PluckI, 1f, new[] { 0, -1, 2, 1 }, 7, 0.1f, 1.2f);
                    Play(s, PluckI, Melody(s, 12, 0.7f, 2, 16, 19), 0.22f);
                    Play(s, FluteI, Melody(s, 19, 0.35f, 8, 16, 23), 0.1f);
                });

            // Shardlight Geode: wonder among the crystals. E lydian, glass bells sparkling, a shimmering pad, a soft pulse.
            Song("geode", 86, 16, -5, Lydian,
                new[] { Ch(0, Maj7), Ch(2, Maj), Ch(0, Maj7), Ch(-3, Min7), Ch(-7, Maj7), Ch(-5, Maj), Ch(0, Maj7), Ch(2, Add9) },
                0f, 0.55f, 101, s =>
                {
                    Arp(s, GlassI, 0.5f, new[] { 0, 2, 1, 10, 2, 11, 1, 2 }, 19, 0.08f);
                    Hold(s, PadI, 7, 0.055f);
                    BassLine(s, 0, -12, 0.32f);
                    Play(s, BellI, Melody(s, 24, 0.45f, 4, 16, 25), 0.12f);
                });

            // Drowned Grotto: under the water, slow and swaying. F minor, a watery electric piano, bubbles, a deep bass,
            // everything a little dulled by the water.
            Song("grotto", 70, 16, -16, Minor,
                new[] { Ch(0, Min9), Ch(-4, Maj7), Ch(5, Min9), Ch(7, Sus4), Ch(0, Min9), Ch(-4, Maj7), Ch(3, Maj7), Ch(7, Dom7) },
                0.2f, 0.6f, 111, s =>
                {
                    Comp(s, EPianoI, new[] { 0f, 2.5f, 2.5f, 1.5f }, 12, 0.11f);
                    BassLine(s, 0, -12, 0.42f);
                    Play(s, FluteI, Melody(s, 15, 0.35f, 4, 16, 27), 0.15f);
                });

            // Briarwood Canopy: climbing up into the light through the leaves. G mixolydian-ish major, bright plucked strings
            // in a quick ostinato, a marimba in the branches, a light pad, a flute high up.
            Song("briarwood", 112, 16, -2, Major,
                new[] { Ch(0, Maj), Ch(-2, Maj), Ch(5, Add9), Ch(0, Maj), Ch(9, Min7), Ch(5, Maj), Ch(-2, Maj), Ch(7, Sus4) },
                0.12f, 0.55f, 141, s =>
                {
                    Arp(s, PluckI, 0.5f, new[] { 0, 1, 2, 1, 0, 2, 1, 2 }, 12, 0.13f);
                    Arp(s, MarimbaI(0.3f), 1f, new[] { 2, 0, 1, 0 }, 0, 0.08f);
                    Hold(s, PadI, 0, 0.04f);
                    BassLine(s, 0, -24, 0.38f);
                    Play(s, FluteI, Melody(s, 19, 0.6f, 4, 16, 41), 0.15f);
                });

            // Waxhive: warm and close, a little drowsy. D dorian, a marimba in a busy ostinato like work in the comb,
            // a low buzzing drone, soft electric piano chords, a horn far off.
            Song("waxhive", 98, 16, 2, Dorian,
                new[] { Ch(0, Min7), Ch(5, Maj), Ch(0, Min7), Ch(-2, Maj7), Ch(3, Maj), Ch(5, Dom7), Ch(0, Min9), Ch(-5, Sus4) },
                0.18f, 0.55f, 173, s =>
                {
                    Arp(s, MarimbaI(0.32f), 0.5f, new[] { 0, 2, 1, 2, 0, 2, 1, 3 }, 12, 0.11f);
                    Hold(s, PadI, -12, 0.05f);
                    Arp(s, EPianoI, 2f, new[] { 0, 1, 2 }, 0, 0.06f);
                    BassLine(s, 1, -24, 0.36f);
                    Play(s, HornI, Melody(s, 7, 0.45f, 4, 16, 53), 0.1f);
                });

            // Cinderfall Caldera: heat and weight. E harmonic minor, slow; a low pad like the mountain breathing, bells
            // struck on the bars like cooling rock, a pulsing bass, a horn calling over the lava.
            Song("caldera", 84, 16, 4, HarmonicMinor,
                new[] { Ch(0, Min), Ch(1, Maj), Ch(0, Min), Ch(-4, Maj), Ch(-7, Min), Ch(1, Maj), Ch(-5, Maj), Ch(-1, Dom7) },
                0.06f, 0.6f, 199, s =>
                {
                    Hold(s, PadI, -12, 0.07f);
                    for (int bar = 0; bar < s.bars; bar++) Bell(s.T(bar * 4), 1.6f, s.Hz(ChordRoot(s, bar)), 0.08f);
                    BassLine(s, 0, -24, 0.42f);
                    Arp(s, MarimbaI(0.25f), 1f, new[] { 0, 1, 2, 1 }, -12, 0.06f);
                    Play(s, HornI, Melody(s, 3, 0.4f, 4, 16, 67), 0.17f);
                });

            // The Mirrormere: still water under the moon. F lydian, slow and floating; a music-box arpeggio that
            // answers itself an octave down (its reflection), a wide soft pad, bells on the bars, a flute over the lake.
            Song("mirrormere", 72, 16, 5, Lydian,
                new[] { Ch(0, Maj7), Ch(2, Maj), Ch(-3, Min7), Ch(4, Min), Ch(0, Add9), Ch(2, Maj), Ch(7, Sus2), Ch(-5, Sus4) },
                0.05f, 0.55f, 227, s =>
                {
                    Arp(s, MarimbaI(0.22f), 0.5f, new[] { 0, 1, 2, 3, 2, 1, 0, 2 }, 12, 0.07f);
                    Arp(s, MarimbaI(0.22f), 0.5f, new[] { 2, 1, 0, 1, 2, 3, 2, 1 }, -12, 0.045f);
                    Hold(s, PadI, 0, 0.06f);
                    for (int bar = 0; bar < s.bars; bar += 2) Bell(s.T(bar * 4), 2.2f, s.Hz(ChordRoot(s, bar) + 12), 0.06f);
                    BassLine(s, 2, -24, 0.3f);
                    Play(s, FluteI, Melody(s, 7, 0.35f, 4, 16, 89), 0.14f);
                });

            // The Stilled Hours: a tower where time has stopped. A minor, steady; a wood block ticking every beat like a
            // great clock, a harp turning over the chords, the hour struck on bells every four bars, a soft pad, a flute.
            Song("hours", 88, 16, -3, Dorian,
                new[] { Ch(0, Min), Ch(-2, Maj), Ch(-4, Maj), Ch(-5, Maj), Ch(0, Min7), Ch(3, Maj), Ch(-2, Maj), Ch(-5, Dom7) },
                0f, 0.55f, 251, s =>
                {
                    Arp(s, MarimbaI(0.06f), 1f, new[] { 0, 0, 0, 0 }, 24, 0.07f);
                    Arp(s, PluckI, 0.5f, new[] { 0, 1, 2, 1, 0, 2, 1, 2 }, 0, 0.06f);
                    Hold(s, PadI, -12, 0.05f);
                    for (int bar = 0; bar < s.bars; bar += 4) Bell(s.T(bar * 4), 2.6f, s.Hz(ChordRoot(s, bar) + 12), 0.08f);
                    BassLine(s, 2, -24, 0.3f);
                    Play(s, FluteI, Melody(s, 5, 0.35f, 4, 16, 97), 0.13f);
                });

            // Wyrmgut: inside a great worm asleep. Slow and close; its heart under everything - a low double beat (lub-dub)
            // every two beats - a pad swelling like breath, low marimba notes gurgling now and then, a low flute wandering.
            // B minor, with the flat sixth and the flat second for unease.
            Song("wyrmgut", 66, 16, -10, Minor,
                new[] { Ch(0, Min9), Ch(-4, Maj7), Ch(5, Min7), Ch(1, Maj), Ch(0, Min9), Ch(-4, Maj7), Ch(-2, Maj), Ch(7, Sus4) },
                0f, 0.6f, 263, s =>
                {
                    for (int bar = 0; bar < s.bars; bar++)
                    {
                        int r = ChordRoot(s, bar) % 12; if (r > 6) r -= 12;
                        for (int beat = 0; beat < 4; beat += 2)
                        {
                            Bass(s.T(bar * 4 + beat), 0.4f * s.beat, s.Hz(r - 24), 0.5f * BassLevel);
                            Bass(s.T(bar * 4 + beat + 0.45f), 0.35f * s.beat, s.Hz(r - 24), 0.34f * BassLevel);
                        }
                    }
                    Hold(s, PadI, -5, 0.07f);
                    Arp(s, MarimbaI(0.18f), 0.5f, new[] { 0, -1, -1, 2, -1, 1, -1, -1, -1, -1, 0, -1, 2, -1, -1, -1 }, -10, 0.07f);
                    Play(s, FluteI, Melody(s, 2, 0.3f, 4, 16, 113), 0.15f);
                });

            // The Sunken Vault: an old, solemn place of stone. C minor, a choir, low bells on the bars, a slow horn.
            Song("vault", 76, 16, -9, HarmonicMinor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(-7, Min), Ch(-5, Maj), Ch(0, Min), Ch(-4, Maj), Ch(-2, Maj), Ch(-5, Dom7) },
                0f, 0.6f, 121, s =>
                {
                    Hold(s, ChoirI, 0, 0.5f);
                    for (int bar = 0; bar < s.bars; bar += 2) Bell(s.T(bar * 4), 2f, s.Hz(ChordRoot(s, bar) - 12), 0.14f);
                    BassLine(s, 2, -24, 0.32f);
                    Play(s, HornI, Melody(s, 0, 0.3f, 4, 16, 29), 0.2f);
                });

            // the fights: every boss to one tune, the last hall to its own (AudioGenerator.Battle)
            BattleSongs();
        }
    }
}

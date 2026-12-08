using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The fight music: the one tune every boss is fought to ("boss") and the last hall's own ("final"). Unlike the
    /// places' tunes these have drums - a kick, a snare, soft hats, toms and a deep taiko - a running string
    /// ostinato, brass stabs and a brass tune written out note by note, and they build: an intro of drums, the tune,
    /// a broader middle, a fill back round. Kept clear and round (a low-pass over the whole, hats soft), so a long
    /// fight never tires the ear.
    /// </summary>
    public static partial class AudioGenerator
    {
        // ------------------------------------------------------------------ the drums

        /// <summary>A kick: a sine falling from a punch to a thump, a little click on top.</summary>
        static void Kick(float[] b, float t0, float vol)
        {
            if (Noted(Part.Kick, t0, 0.1f, 0f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)(0.4f * SR);
            float ph = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float f = 48f + 110f * Mathf.Exp(-t * 28f);
                ph += 2f * Mathf.PI * f / SR;
                float x = Mathf.Sin(ph) * Mathf.Exp(-t * 7f) + Noise() * 0.06f * Mathf.Exp(-t * 300f);
                b[s0 + i] += x * vol;
            }
        }

        /// <summary>A snare: a short tone for the drum's body and a burst of filtered noise for its wires.</summary>
        static void Snare(float[] b, float t0, float vol, float bright = 1f)
        {
            if (Noted(Part.Snare, t0, 0.1f, 0f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)(0.3f * SR);
            float lo = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float w = Noise(); lo += (w - lo) * 0.3f;
                float wires = lo * 1.2f * Mathf.Exp(-t * 18f) * bright;
                float body = Mathf.Sin(2f * Mathf.PI * (180f + 60f * Mathf.Exp(-t * 40f)) * t) * Mathf.Exp(-t * 22f);
                b[s0 + i] += (wires * 0.35f + body * 0.6f) * vol;
            }
        }

        /// <summary>A soft hat: a tick of high noise (closed), or a short wash (open).</summary>
        static void Hat(float[] b, float t0, float vol, bool open = false)
        {
            if (Noted(open ? Part.HatOpen : Part.Hat, t0, 0.1f, 0f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((open ? 0.3f : 0.06f) * SR);
            float lo = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float w = Noise(); lo += (w - lo) * 0.35f;
                b[s0 + i] += lo * 0.6f * vol * Mathf.Exp(-t * (open ? 9f : 70f));
            }
        }

        /// <summary>A tom (or, deep and long, a taiko): a sine that drops into its note, a thump of noise at the strike.</summary>
        static void Tom(float[] b, float t0, float f, float vol, float decay = 0.25f)
        {
            if (Noted(decay > 0.35f ? Part.Taiko : Part.Tom, t0, 0.3f, f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)(decay * 4f * SR);
            float ph = 0f, lo = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * f * (1f + 0.6f * Mathf.Exp(-t * 30f)) / SR;
                float w = Noise(); lo += (w - lo) * 0.1f;
                b[s0 + i] += (Mathf.Sin(ph) * Mathf.Exp(-t / decay) + lo * 0.8f * Mathf.Exp(-t * 40f)) * vol;
            }
        }

        static void Taiko(float[] b, float t0, float vol) => Tom(b, t0, 62f, vol, 0.42f);

        /// <summary>A cymbal swell under a new section: a soft wash of noise, never a crash that stings.</summary>
        static void Wash(float[] b, float t0, float vol)
        {
            if (Noted(Part.Wash, t0, 0.1f, 0f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)(1.6f * SR);
            float lo = 0f, lo2 = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float w = Noise(); lo += (w - lo) * 0.3f; lo2 += (w - lo2) * 0.06f;
                b[s0 + i] += (lo - lo2) * vol * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t / 0.01f);
            }
        }

        // ------------------------------------------------------------------ the band

        /// <summary>Brass: two soft saws a hair apart whose brightness opens as the note is blown, then settles.</summary>
        static void Brass(float[] b, float t0, float dur, float f, float vol)
        {
            if (Noted(Part.Brass, t0, dur, f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.15f) * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float bright = 600f + 1400f * Mathf.Clamp01(t / 0.07f) * (0.75f + 0.25f * Mathf.Exp(-t * 3f));
                float vib = 1f + 0.003f * Mathf.Sin(t * 2f * Mathf.PI * 5.5f) * Mathf.Clamp01((t - 0.3f) * 3f);
                float ph = 2f * Mathf.PI * f * vib * t;
                float x = SoftSaw(ph, f, bright) + SoftSaw(ph * 1.003f + 1.3f, f, bright);
                b[s0 + i] += x * 0.42f * vol * Env(t, dur, 0.03f, 0.12f);
            }
        }

        /// <summary>Strings played short (spiccato): a quick soft saw, the bow lifted at once.</summary>
        static void Spiccato(float[] b, float t0, float dur, float f, float vol)
        {
            if (Noted(Part.Strings, t0, dur, f, vol)) return;
            int s0 = (int)(t0 * SR); if (s0 < 0) return;
            int n = (int)((dur + 0.06f) * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, ph = 2f * Mathf.PI * f * t;
                float x = SoftSaw(ph, f, 1600f) + SoftSaw(ph * 1.005f + 0.7f, f, 1600f) * 0.7f;
                b[s0 + i] += x * 0.4f * vol * Mathf.Exp(-t * 6f) * Env(t, dur, 0.006f, 0.05f);
            }
        }

        static readonly Inst BrassI = Brass, SpiccatoI = Spiccato;
        /// <summary>The drums against what is written for them: under the tune, never over it.</summary>
        const float DrumLevel = 0.3f;

        /// <summary>A tune written out: (beat from the section's start, length in beats, note in semitones from the key).</summary>
        static List<Vector3> Tune(int fromBar, params float[] notes)
        {
            var r = new List<Vector3>();
            for (int i = 0; i + 2 < notes.Length; i += 3) r.Add(new Vector3(fromBar * 4 + notes[i], notes[i + 1], notes[i + 2]));
            return r;
        }

        static List<Vector3> Shift(List<Vector3> t, int semis) { var r = new List<Vector3>(); foreach (var n in t) r.Add(new Vector3(n.x, n.y, n.z + semis)); return r; }

        /// <summary>
        /// The drums for bars [from, to): 0 driving (kick on one and the and of two, snare on two and four, eighth hats),
        /// 1 half time (kick on one and the and of three, snare on three, quarter hats, a taiko on one), 2 taiko and toms
        /// only (the intro). The last bar of each eight (and the last of the range) is a fill: snare rolling up into the next.
        /// </summary>
        static void Drums(Score s, int from, int to, int style, float vol, bool sixteenths = false)
        {
            vol *= DrumLevel;
            for (int bar = from; bar < Mathf.Min(s.bars, to); bar++)
            {
                float at = bar * 4;
                bool fill = bar == to - 1 || (bar - from) % 8 == 7;
                if (style == 2)
                {
                    Taiko(s.b, s.T(at), vol * 0.9f); Taiko(s.b, s.T(at + 1.5f), vol * 0.55f); Taiko(s.b, s.T(at + 2f), vol * 0.75f);
                    Tom(s.b, s.T(at + 3f), 110f, vol * 0.45f); Tom(s.b, s.T(at + 3.5f), 92f, vol * 0.5f);
                    if (fill) for (int k = 0; k < 8; k++) Snare(s.b, s.T(at + 2f + k * 0.25f), vol * (0.15f + 0.05f * k), 0.8f);
                    continue;
                }
                if (style == 0)
                {
                    Kick(s.b, s.T(at), vol * KickLevel); Kick(s.b, s.T(at + 1.5f), vol * KickLevel * 0.8f);
                    Kick(s.b, s.T(at + 2f), vol * KickLevel * 0.9f);
                    if (bar % 2 == 1 && !fill) Kick(s.b, s.T(at + 3.5f), vol * KickLevel * 0.7f);
                    Snare(s.b, s.T(at + 1f), vol * 0.55f);
                    if (!fill) Snare(s.b, s.T(at + 3f), vol * 0.55f);
                    float step = sixteenths ? 0.25f : 0.5f;
                    for (float h = 0f; h < 3.99f; h += step)
                        if (!(fill && h >= 2f)) Hat(s.b, s.T(at + h), vol * (h % 1f < 0.01f ? 0.16f : 0.1f), !sixteenths && Mathf.Abs(h - 3.5f) < 0.01f);
                }
                else
                {
                    Taiko(s.b, s.T(at), vol * 0.35f);
                    Kick(s.b, s.T(at), vol * KickLevel); Kick(s.b, s.T(at + 2.5f), vol * KickLevel * 0.75f);
                    if (!fill) Snare(s.b, s.T(at + 2f), vol * 0.55f);
                    for (int h = 0; h < 4; h++) if (!(fill && h >= 2)) Hat(s.b, s.T(at + h), vol * 0.12f);
                }
                if (fill)
                {
                    // the fill: snare and toms rolling up into the next bar
                    for (int k = 0; k < 8; k++) Snare(s.b, s.T(at + 2f + k * 0.25f), vol * (0.25f + 0.05f * k));
                    Tom(s.b, s.T(at + 3f), 140f, vol * 0.4f); Tom(s.b, s.T(at + 3.25f), 120f, vol * 0.45f);
                    Tom(s.b, s.T(at + 3.5f), 100f, vol * 0.5f); Tom(s.b, s.T(at + 3.75f), 82f, vol * 0.55f);
                }
            }
        }

        /// <summary>A soft cymbal wash on each of these bars (where a section begins).</summary>
        static void Washes(Score s, float vol, params int[] bars) { foreach (int bar in bars) Wash(s.b, s.T(bar * 4), vol); }

        static void BattleSongs()
        {
            // ---- a boss: the fight. D harmonic minor, 150 a minute. Four bars of taiko and strings, a brass tune over
            // driving drums (twice, the second time an octave of horn over it), a broader half-time middle with a choir
            // and the horns answering, a fill back round.
            Song("boss", 150, 32, -7, HarmonicMinor,
                new[] { Ch(0, Min), Ch(-4, Maj), Ch(5, Min), Ch(7, Maj), Ch(0, Min), Ch(-4, Maj), Ch(-2, Maj), Ch(7, Dom7) },
                0f, 0.14f, 0.72f, 2000f, 0.62f, 151, s =>
                {
                    // intro (0-3): taiko and toms, the strings running, a pedal in the bass
                    Drums(s, 0, 4, 2, 0.42f);
                    Arp(s, SpiccatoI, 0.25f, new[] { 0, 0, 1, 0, 2, 0, 1, 0 }, -2, 0.11f, 0.7f, 0, 4);
                    for (int bar = 0; bar < 4; bar++) for (int e = 0; e < 8; e++) Bass(s.b, s.T(bar * 4 + e * 0.5f), 0.4f * s.beat, s.Hz(-24), 0.22f * BassLevel);
                    // the tune (4-19): driving drums, eighths in the bass, the strings in sixteenths, brass stabs on the chords
                    Washes(s, 0.18f, 4, 12, 20, 28);
                    Drums(s, 4, 20, 0, 0.85f);
                    BassLine(s, 1, -12, 0.2f, 4, 20);
                    Arp(s, SpiccatoI, 0.25f, new[] { 0, 1, 2, 1, 0, 1, 2, 10 }, 0, 0.09f, 0.7f, 4, 20);
                    Comp(s, BrassI, new[] { 0f, 0.4f, 1.5f, 0.4f }, 2, 0.06f, 4, 20);
                    var tune = Tune(0,
                        0, 1.5f, 12, 1.5f, 0.5f, 7, 2, 0.5f, 12, 2.5f, 0.5f, 14, 3, 1, 15,              // Dm
                        4, 1, 15, 5, 0.5f, 14, 5.5f, 0.5f, 12, 6, 2, 12,                                 // Bb
                        8, 1.5f, 17, 9.5f, 0.5f, 15, 10, 0.5f, 14, 10.5f, 0.5f, 12, 11, 1, 8,             // Gm
                        12, 1, 11, 13, 1, 14, 14, 2, 19,                                                 // A
                        16, 1.5f, 12, 17.5f, 0.5f, 7, 18, 0.5f, 12, 18.5f, 0.5f, 14, 19, 1, 15,           // Dm
                        20, 1, 15, 21, 0.5f, 17, 21.5f, 0.5f, 19, 22, 2, 20,                             // Bb
                        24, 1, 19, 25, 0.5f, 17, 25.5f, 0.5f, 14, 26, 1, 17, 27, 1, 14,                  // C
                        28, 0.5f, 19, 28.5f, 0.5f, 17, 29, 0.5f, 14, 29.5f, 0.5f, 11, 30, 2, 7);         // A7
                    var at4 = new List<Vector3>(); foreach (var n in tune) at4.Add(new Vector3(n.x + 16, n.y, n.z));
                    var at12 = new List<Vector3>(); foreach (var n in tune) at12.Add(new Vector3(n.x + 48, n.y, n.z));
                    Play(s, BrassI, at4, 0.16f);
                    Play(s, BrassI, at12, 0.16f);
                    Play(s, HornI, Shift(at12, 12), 0.06f);
                    // the middle (20-27): half time, a choir under it, the horn answering, the strings in eighths
                    Drums(s, 20, 28, 1, 0.75f);
                    Hold(s, ChoirI, 2, 0.16f, 20, 28);
                    BassLine(s, 0, -12, 0.2f, 20, 28);
                    Arp(s, SpiccatoI, 0.5f, new[] { 0, 2, 1, 2 }, 0, 0.08f, 0.8f, 20, 28);
                    Play(s, HornI, Melody(s, 9, 0.45f, 20, 28, 57), 0.16f);
                    // the build (28-31): driving again, brass stabs on every off-beat, the fill into the top
                    Drums(s, 28, 32, 0, 0.9f, true);
                    BassLine(s, 1, -12, 0.2f, 28, 32);
                    Arp(s, SpiccatoI, 0.25f, new[] { 0, 1, 2, 10, 2, 1, 0, 1 }, 0, 0.1f, 0.7f, 28, 32);
                    Comp(s, BrassI, new[] { 0.5f, 0.35f, 1.5f, 0.35f, 2.5f, 0.35f, 3.5f, 0.35f }, 4, 0.07f, 28, 32);
                });

            // ---- the last hall: the Eclipse King. E Hijaz (the Phrygian with the bright third), 125 a minute: a choir
            // and bells over taiko, the brass tune grave and wide, a breakdown on the bells alone, the whole band at the end.
            Song("final", 125, 32, -5, Hijaz,
                new[] { Ch(0, Maj), Ch(1, Maj), Ch(-2, Min), Ch(0, Maj), Ch(5, Min), Ch(1, Maj), Ch(0, Maj), Ch(0, Maj) },
                0f, 0.18f, 0.78f, 2000f, 0.62f, 263, s =>
                {
                    // intro (0-3): choir and taiko, a bell on each bar
                    Drums(s, 0, 4, 2, 0.42f);
                    Hold(s, ChoirI, 0, 0.3f, 0, 4);
                    for (int bar = 0; bar < 4; bar++) Bell(s.b, s.T(bar * 4), 2.5f, s.Hz(ChordRoot(s, bar)), 0.1f, 2.2f);
                    BassLine(s, 2, -24, 0.28f, 0, 4);
                    // the tune (4-19), twice: driving drums, the strings in eighths and sixteenths, the choir under it
                    Washes(s, 0.2f, 4, 12, 20, 28);
                    Drums(s, 4, 20, 0, 0.85f);
                    BassLine(s, 1, -12, 0.2f, 4, 20);
                    Hold(s, ChoirI, 0, 0.18f, 4, 20);
                    Arp(s, SpiccatoI, 0.25f, new[] { 0, 0, 1, 0, 2, 0, 1, 0 }, -2, 0.09f, 0.7f, 4, 20);
                    for (int bar = 4; bar < 20; bar += 2) Bell(s.b, s.T(bar * 4), 2f, s.Hz(ChordRoot(s, bar) + 12), 0.07f, 2.5f);
                    var tune = Tune(0,
                        0, 1.5f, 7, 1.5f, 0.5f, 8, 2, 0.5f, 7, 2.5f, 0.5f, 4, 3, 1, 5,                   // E
                        4, 1.5f, 8, 5.5f, 0.5f, 5, 6, 2, 1,                                              // F
                        8, 1, 10, 9, 0.5f, 8, 9.5f, 0.5f, 5, 10, 1, 1, 11, 1, 5,                          // Dm
                        12, 1, 4, 13, 1, 7, 14, 2, 12,                                                   // E
                        16, 1.5f, 12, 17.5f, 0.5f, 10, 18, 1, 8, 19, 1, 5,                               // Am
                        20, 1, 8, 21, 0.5f, 5, 21.5f, 0.5f, 8, 22, 2, 13,                                // F
                        24, 1, 12, 25, 0.5f, 10, 25.5f, 0.5f, 8, 26, 1, 7, 27, 1, 4,                     // E
                        28, 2, 7, 30, 2, 12);                                                            // E
                    var first = new List<Vector3>(); foreach (var n in tune) first.Add(new Vector3(n.x + 16, n.y, n.z));
                    var second = new List<Vector3>(); foreach (var n in tune) second.Add(new Vector3(n.x + 48, n.y, n.z));
                    Play(s, BrassI, first, 0.16f);
                    Play(s, BrassI, second, 0.15f);
                    Play(s, ChoirI, second, 0.05f);
                    // the breakdown (20-27): half time, the bells carry the tune, the choir swells
                    Drums(s, 20, 28, 1, 0.7f);
                    Hold(s, ChoirI, 0, 0.22f, 20, 28);
                    BassLine(s, 2, -12, 0.28f, 20, 28);
                    var bells = new List<Vector3>(); foreach (var n in tune) if (n.x < 16) bells.Add(new Vector3(n.x + 80, n.y, n.z + 12));
                    Play(s, BellI(1.6f), bells, 0.08f);
                    Arp(s, SpiccatoI, 0.5f, new[] { 0, 2, 1, 2 }, -2, 0.07f, 0.8f, 20, 28);
                    // the end (28-31): everything, brass stabs on the off-beats, the fill back to the top
                    Drums(s, 28, 32, 0, 0.95f, true);
                    BassLine(s, 1, -12, 0.2f, 28, 32);
                    Hold(s, ChoirI, 0, 0.25f, 28, 32);
                    Comp(s, BrassI, new[] { 0.5f, 0.35f, 1.5f, 0.35f, 2.5f, 0.35f, 3.5f, 0.35f }, 4, 0.07f, 28, 32);
                    Arp(s, SpiccatoI, 0.25f, new[] { 0, 1, 2, 10, 2, 1, 0, 1 }, 0, 0.1f, 0.7f, 28, 32);
                });
        }

        // ------------------------------------------------------------------ the score as MIDI (real instruments)

        /// <summary>The parts of a fight tune, each a General MIDI instrument (or a drum of the kit) when taken down.</summary>
        enum Part { Brass, Horn, Strings, Choir, Bass, Bell, Taiko, Pad, Pluck, EPiano, Flute, Marimba, Glass, Kick, Snare, Hat, HatOpen, Tom, Wash }

        struct Note { public Part part; public float t, dur, vol; public int key; }

        /// <summary>While a score is being taken down (RenderMusic) the notes go here instead of into the sound.</summary>
        static List<Note> score;
        /// <summary>How long one time round of each tune taken down is (seconds).</summary>
        static readonly Dictionary<string, float> midiLoops = new Dictionary<string, float>();
        /// <summary>How loud each tune is wanted against the others (Song's gain: 0.55 the usual).</summary>
        static readonly Dictionary<string, float> midiGains = new Dictionary<string, float>();

        static bool Noted(Part p, float t0, float dur, float f, float vol)
        {
            if (score == null) return false;
            int key = f > 0f ? Mathf.RoundToInt(69f + 12f * Mathf.Log(f / 440f, 2f)) : 0;
            score.Add(new Note { part = p, t = Mathf.Max(0f, t0), dur = Mathf.Max(0.05f, dur), vol = vol, key = key });
            return true;
        }

        // (channel, General MIDI program) of each part; the drums on channel 10 with their note of the kit
        static int Channel(Part p) => p switch
        {
            Part.Brass => 0, Part.Horn => 1, Part.Strings => 2, Part.Choir => 3, Part.Bass => 4, Part.Bell => 5, Part.Taiko => 6, Part.Pad => 7,
            Part.Pluck => 8, Part.EPiano => 10, Part.Flute => 11, Part.Marimba => 12, Part.Glass => 13, _ => 9,
        };
        /// <summary>The instrument a part is played by: one for every tune, but for the places whose own sound is written
        /// into them (the village's guitar, Mossroot's kalimba, the tombs' sitar, the mere's music box...).</summary>
        static int Program(Part p, string song)
        {
            switch (song + "/" + p)
            {
                case "village/Pluck": return 24;          // nylon guitar
                case "briarwood/Pluck": return 25;        // steel guitar
                case "sandsunk/Pluck": return 104;        // sitar (for the oud)
                case "mossroot/Marimba": return 108;      // kalimba
                case "mirrormere/Marimba": return 10;     // music box
                case "title/Bell": return 8;              // celesta
                case "frostdeep/Bell": return 11;         // vibraphone
                case "boss/Bass": case "final/Bass": return 43;     // contrabass under the fights
            }
            return p switch
            {
                Part.Brass => 61, Part.Horn => 60, Part.Strings => 48, Part.Choir => 52, Part.Bass => 32, Part.Bell => 14, Part.Taiko => 116,
                Part.Pad => 89, Part.Pluck => 46, Part.EPiano => 4, Part.Flute => 73, Part.Marimba => 12, Part.Glass => 8, _ => 0,
            };
        }
        static int DrumKey(Note n) => n.part switch
        {
            Part.Kick => 36, Part.Snare => 38, Part.Hat => 42, Part.HatOpen => 46, Part.Wash => 49,
            _ => n.key >= 51 ? 48 : n.key >= 47 ? 45 : n.key >= 43 ? 43 : 41,      // (a tom by how high it was tuned)
        };

        /// <summary>The notes taken down, as a MIDI file in the tune's own tempo (960 ticks a beat, so a loop is a whole
        /// number of ticks and each time round starts on exactly the same tick): the loop three times running, so what
        /// rings on at its end is heard over its start once the middle time is cut out.</summary>
        static void WriteMidi(string id, int beats, float beat, float gain)
        {
            int loopTicks = beats * 960;
            int Tick(float seconds) => Mathf.RoundToInt(seconds / beat * 960f);
            var maxVol = new Dictionary<Part, float>();
            foreach (var n in score) maxVol[n.part] = Mathf.Max(maxVol.TryGetValue(n.part, out var m) ? m : 0f, n.vol);
            var ev = new List<(int tick, int order, byte[] data)>();
            for (int ch = 0; ch < 16; ch++)
                foreach (Part p in System.Enum.GetValues(typeof(Part)))
                    if (Channel(p) == ch && ch != 9) { ev.Add((0, 0, new byte[] { (byte)(0xC0 | ch), (byte)Program(p, id) })); break; }
            // a note doubled a hair apart (the grotto's piano played twice for a chorus) is one note to a real instrument
            var kept = new List<Note>();
            foreach (var n in score)
            {
                bool twin = false;
                for (int k = kept.Count - 1; k >= 0 && k >= kept.Count - 12; k--)
                    if (kept[k].part == n.part && kept[k].key == n.key && Mathf.Abs(kept[k].t - n.t) < 0.03f) { twin = true; break; }
                if (!twin) kept.Add(n);
            }
            for (int pass = 0; pass < 3; pass++)
                foreach (var n in kept)
                {
                    int ch = Channel(n.part);
                    int key = ch == 9 ? DrumKey(n) : n.key;
                    int vel = Mathf.Clamp(Mathf.RoundToInt(28f + 99f * Mathf.Pow(n.vol / Mathf.Max(0.0001f, maxVol[n.part]), 0.6f)), 1, 127);
                    int on = Tick(n.t) + pass * loopTicks, off = Tick(n.t + n.dur) + pass * loopTicks;
                    ev.Add((on, 2, new byte[] { (byte)(0x90 | ch), (byte)Mathf.Clamp(key, 0, 127), (byte)vel }));
                    ev.Add((Mathf.Max(on + 1, off), 1, new byte[] { (byte)(0x80 | ch), (byte)Mathf.Clamp(key, 0, 127), 0 }));
                }
            ev.Sort((a, b) => a.tick != b.tick ? a.tick.CompareTo(b.tick) : a.order.CompareTo(b.order));
            var track = new List<byte>();
            void VarLen(int v) { var st = new Stack<byte>(); st.Push((byte)(v & 0x7F)); while ((v >>= 7) > 0) st.Push((byte)((v & 0x7F) | 0x80)); track.AddRange(st); }
            int us = Mathf.RoundToInt(beat * 1000000f);
            VarLen(0); track.AddRange(new byte[] { 0xFF, 0x51, 0x03, (byte)(us >> 16), (byte)(us >> 8), (byte)us });       // (the tune's tempo)
            int last = 0;
            foreach (var e in ev) { VarLen(e.tick - last); last = e.tick; track.AddRange(e.data); }
            VarLen(0); track.AddRange(new byte[] { 0xFF, 0x2F, 0x00 });
            var file = new List<byte>();
            void Be32(int v) { file.Add((byte)(v >> 24)); file.Add((byte)(v >> 16)); file.Add((byte)(v >> 8)); file.Add((byte)v); }
            file.AddRange(System.Text.Encoding.ASCII.GetBytes("MThd")); Be32(6); file.AddRange(new byte[] { 0, 0, 0, 1, 0x03, 0xC0 });
            file.AddRange(System.Text.Encoding.ASCII.GetBytes("MTrk")); Be32(track.Count); file.AddRange(track);
            string path = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), (writeRoot ?? Root) + id + ".mid");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            System.IO.File.WriteAllBytes(path, file.ToArray());
            midiLoops[id] = beats * (us / 1000000f);        // (one time round as the file plays it: the tempo is in whole microseconds)
            midiGains[id] = gain;
            // (FluidSynth starts notes on blocks of 64 samples, so where a time round is not a whole number of blocks each
            // round's notes land up to 1.5 ms apart - far under what is heard, and the cut blends its seam anyway)
            Debug.Log($"[Audio] {id}.mid: {score.Count} notes, loop {midiLoops[id]:0.0000} s");
        }

        /// <summary>
        /// Every tune played by real instruments: each is taken down as MIDI, played through a SoundFont by FluidSynth
        /// (both kept outside the project: the folder in the BRINDLEMOOR_TOOLS environment variable, else
        /// E:/Brindlemoor Tools - fluidsynth/**/fluidsynth.exe and soundfont/GeneralUser-GS.sf2), and the middle of its
        /// three times round is kept, its first moments blended with what really follows its end so the loop has no seam.
        /// -executeMethod Gloomdelve.EditorTools.AudioGenerator.RenderMusic [-songs id,id...] [-previewOut dir]: written to
        /// dir to be listened to first; without -previewOut, over the game's own Music/&lt;id&gt;.wav. Without -songs, every tune.
        /// </summary>
        public static void RenderMusic()
        {
            var args = System.Environment.GetCommandLineArgs();
            int si = System.Array.IndexOf(args, "-songs");
            var only = si >= 0 && si + 1 < args.Length ? new HashSet<string>(args[si + 1].Split(',')) : null;
            int ai = System.Array.IndexOf(args, "-previewOut");
            string outDir = ai >= 0 && ai + 1 < args.Length ? args[ai + 1] : System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), Root + "Music");
            string tools = System.Environment.GetEnvironmentVariable("BRINDLEMOOR_TOOLS");
            if (string.IsNullOrEmpty(tools)) tools = "E:/Brindlemoor Tools";
            string sf2 = System.IO.Path.Combine(tools, "soundfont/GeneralUser-GS.sf2");
            var exes = System.IO.Directory.Exists(System.IO.Path.Combine(tools, "fluidsynth"))
                ? System.IO.Directory.GetFiles(System.IO.Path.Combine(tools, "fluidsynth"), "fluidsynth.exe", System.IO.SearchOption.AllDirectories) : new string[0];
            if (exes.Length == 0 || !System.IO.File.Exists(sf2)) { Debug.LogError($"[Audio] FluidSynth or the SoundFont not found under {tools}"); return; }
            string work = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BrindlemoorMusic");
            System.IO.Directory.CreateDirectory(work);
            System.IO.Directory.CreateDirectory(outDir);
            writeRoot = work.Replace('\\', '/') + "/";
            score = new List<Note>(); midiLoops.Clear(); midiGains.Clear();
            try { Songs(); }
            finally { score = null; writeRoot = null; }
            foreach (var kv in midiLoops)
            {
                if (only != null && !only.Contains(kv.Key)) continue;
                string mid = System.IO.Path.Combine(work, kv.Key + ".mid"), full = System.IO.Path.Combine(work, kv.Key + "_full.wav");
                var psi = new System.Diagnostics.ProcessStartInfo(exes[0], $"-ni -q -g 0.5 -r 44100 -F \"{full}\" \"{sf2}\" \"{mid}\"") { UseShellExecute = false, CreateNoWindow = true };
                using (var pr = System.Diagnostics.Process.Start(psi)) pr.WaitForExit();
                CutLoop(full, System.IO.Path.Combine(outDir, kv.Key + ".wav"), kv.Value, midiGains.TryGetValue(kv.Key, out var gn) ? gn : 0.55f);
                Debug.Log($"[Audio] {kv.Key}.wav played through {System.IO.Path.GetFileName(sf2)}");
            }
        }

        /// <summary>Keeps the middle time round of a 16-bit stereo WAV played three times, the first 80 ms blended from what
        /// follows the end (so end to start is one sound), as loud on average as the other tunes.</summary>
        static void CutLoop(string fullPath, string outPath, float loop, float gain)
        {
            var bytes = System.IO.File.ReadAllBytes(fullPath);
            int ch = System.BitConverter.ToInt16(bytes, 22), sr = System.BitConverter.ToInt32(bytes, 24);
            int p = 12, dataAt = -1, dataLen = 0;
            while (p + 8 <= bytes.Length)
            {
                string tag = System.Text.Encoding.ASCII.GetString(bytes, p, 4); int len = System.BitConverter.ToInt32(bytes, p + 4);
                if (tag == "data") { dataAt = p + 8; dataLen = Mathf.Min(len, bytes.Length - p - 8); break; }
                p += 8 + len + (len & 1);
            }
            int frames = dataLen / (2 * ch);
            float S(int f, int c) => f < frames ? System.BitConverter.ToInt16(bytes, dataAt + (f * ch + c) * 2) / 32768f : 0f;
            int s0 = Mathf.RoundToInt(loop * sr), n = Mathf.RoundToInt(loop * sr), fade = (int)(0.08f * sr);
            var o = new float[n * ch];
            double sum = 0; float peak = 0.0001f;
            for (int i = 0; i < n; i++)
                for (int c = 0; c < ch; c++)
                {
                    float v = S(s0 + i, c);
                    if (i < fade) { float k = i / (float)fade; v = Mathf.Lerp(S(s0 + n + i, c), v, k * k * (3f - 2f * k)); }
                    o[i * ch + c] = v; sum += v * v; peak = Mathf.Max(peak, Mathf.Abs(v));
                }
            float rms = Mathf.Max(0.00001f, (float)System.Math.Sqrt(sum / o.Length));
            float g = Mathf.Min(0.12f * (gain / 0.55f) / rms, 0.95f / peak);       // (as loud on average as Song makes them)
            using (var fs = new System.IO.FileStream(outPath, System.IO.FileMode.Create))
            using (var w = new System.IO.BinaryWriter(fs))
            {
                int dataBytes = o.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes); w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(sr); w.Write(sr * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
                foreach (var v in o) w.Write((short)Mathf.Clamp(v * g * 32767f, -32768f, 32767f));
            }
        }

    }
}

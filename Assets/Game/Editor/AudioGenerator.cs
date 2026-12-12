using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>Synthesises the sound effects as WAV files (original, generated from code); the music is written here as
    /// scores and played by real instruments (RenderMusic, AudioGenerator.Battle).</summary>
    public static partial class AudioGenerator
    {
        public const string Root = "Assets/Game/Audio/";
        const int SR = 22050;

        public static readonly List<string> SfxIds = new List<string>();
        public static readonly List<string> MusicIds = new List<string> { "title", "village", "mossroot", "emberdeep", "sunfall", "frostdeep", "sporegloom", "gearworks", "sandsunk", "geode", "grotto", "briarwood", "waxhive", "caldera", "mirrormere", "hours", "wyrmgut", "vault", "boss", "final" };

        // ------------------------------------------------------------------ helpers

        static uint noiseState = 22222;
        static float Noise() { noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5; return (noiseState / (float)uint.MaxValue) * 2f - 1f; }
        static float Sq(float ph, float duty = 0.5f) => (ph - Mathf.Floor(ph)) < duty ? 1f : -1f;
        static float Tri(float ph) { float f = ph - Mathf.Floor(ph); return f < 0.5f ? f * 4f - 1f : 3f - f * 4f; }
        static float Saw(float ph) => (ph - Mathf.Floor(ph)) * 2f - 1f;
        static float Sin(float ph) => Mathf.Sin(ph * Mathf.PI * 2f);
        static float NoteHz(int semisFromA4) => 440f * Mathf.Pow(2f, semisFromA4 / 12f);

        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * SR)];

        delegate float Osc(float ph);

        /// <summary>Tone with exponential pitch sweep and attack/decay envelope.</summary>
        static void Tone(float[] b, float start, float dur, float f0, float f1, Osc osc, float vol, float attack = 0.005f, float vibrato = 0f, float vibHz = 6f)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float ph = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)n;
                float f = f0 * Mathf.Pow(f1 / f0, t);
                if (vibrato > 0f) f *= 1f + vibrato * Mathf.Sin(i / (float)SR * vibHz * Mathf.PI * 2f);
                ph += f / SR;
                float env = Mathf.Min(1f, i / (attack * SR + 1f)) * (1f - t) * (1f - t * 0.3f);
                b[s0 + i] += osc(ph) * vol * env;
            }
        }

        /// <summary>Noise burst with a one-pole low-pass (cut 0..1, lower = darker) and decay.</summary>
        static void NoiseBurst(float[] b, float start, float dur, float vol, float cut0, float cut1, float decayPow = 1.5f)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)n;
                float cut = Mathf.Lerp(cut0, cut1, t);
                y += (Noise() - y) * cut;
                b[s0 + i] += y * vol * Mathf.Pow(1f - t, decayPow) * Mathf.Min(1f, i / 40f);
            }
        }

        /// <summary>A sound under Audio/: its peak brought to 0.9, times gain. A sound that is there already is an asset of
        /// its own: it is kept (delete it to have it made again from here).</summary>
        static void WriteWav(string rel, float[] data, float gain = 1f)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), Root + rel + ".wav");
            if (File.Exists(path)) return;
            float peak = 0.0001f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            WritePcm16(path, data, SR, Mathf.Min(1f, 0.9f / peak) * gain);
        }

        /// <summary>A 16-bit mono WAV of these samples, each times scale (clipped at full scale).</summary>
        static void WritePcm16(string path, float[] data, int sampleRate, float scale)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int bytes = data.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var v in data) w.Write((short)Mathf.Clamp(v * scale * 32767f, -32768f, 32767f));
            }
        }

        /// <summary>The stand-in for a held note of the playing screen: C5 for exactly one second - a whole number of
        /// cycles (523 Hz) and of its gentle vibrato (5 Hz) - with a whisper of air under it, so it loops without a seam.</summary>
        static void HeldNote(float[] b)
        {
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)SR;
                double f = 523.0 * (1.0 + 0.0035 * System.Math.Sin(2 * System.Math.PI * 5.0 * t));
                ph += f / SR;
                double x = System.Math.Sin(2 * System.Math.PI * ph) + 0.035 * System.Math.Sin(4 * System.Math.PI * ph) + 0.012 * System.Math.Sin(6 * System.Math.PI * ph);
                b[i] = (float)(x * 0.5);
            }
            float y = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                y += (Noise() - y) * 0.08f;
                float edge = Mathf.Min(1f, Mathf.Min(i, b.Length - 1 - i) / 400f);
                b[i] += y * 0.05f * edge;      // (faded to nothing at both ends: no click where the loop joins)
            }
        }

        /// <summary>A sound effect: listed (SfxIds), and made only when its file is not there yet.</summary>
        static void Sfx(string id, float seconds, Action<float[]> build, float gain = 1f)
        {
            if (!SfxIds.Contains(id)) SfxIds.Add(id);
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), Root + "Sfx/" + id + ".wav"))) return;
            noiseState = (uint)(id.GetHashCode() | 1);
            var b = Buf(seconds);
            build(b);
            WriteWav("Sfx/" + id, b, gain);
        }

        // ------------------------------------------------------------------ generation

        public static void GenerateAll()
        {
            SfxIds.Clear();
            Sfx("jump", 0.14f, b => Tone(b, 0, 0.14f, 260, 620, p => Sq(p, 0.25f), 0.5f), 0.7f);
            Sfx("land", 0.1f, b => NoiseBurst(b, 0, 0.1f, 0.8f, 0.15f, 0.05f), 0.6f);
            Sfx("whip", 0.2f, b => { NoiseBurst(b, 0, 0.17f, 0.75f, 0.12f, 0.75f, 1f); Tone(b, 0.08f, 0.1f, 2500, 2100, p => Sq(p), 0.07f); });
            Sfx("hit", 0.14f, b => { Tone(b, 0, 0.12f, 220, 70, p => Sq(p, 0.3f), 0.6f); NoiseBurst(b, 0, 0.06f, 0.5f, 0.6f, 0.3f); });
            Sfx("enemy_die", 0.3f, b => { Tone(b, 0, 0.28f, 420, 60, p => Sq(p, 0.4f), 0.5f); NoiseBurst(b, 0.02f, 0.2f, 0.4f, 0.4f, 0.1f); });
            Sfx("hurt", 0.3f, b => { Tone(b, 0, 0.28f, 340, 140, p => Sq(p, 0.5f), 0.6f, 0.002f, 0.06f, 30f); NoiseBurst(b, 0, 0.08f, 0.4f, 0.5f, 0.2f); });
            Sfx("death", 0.8f, b => { int[] n = { 7, 3, 0, -5, -12 }; for (int i = 0; i < n.Length; i++) Tone(b, i * 0.13f, 0.2f, NoteHz(n[i]), NoteHz(n[i]) * 0.97f, Tri, 0.6f); });
            Sfx("coin", 0.22f, b => { Tone(b, 0, 0.05f, 988, 988, p => Sq(p, 0.5f), 0.4f); Tone(b, 0.05f, 0.17f, 1319, 1319, p => Sq(p, 0.5f), 0.4f); }, 0.6f);
            Sfx("gem", 0.3f, b => { float[] f = { 1047, 1319, 1568, 2093 }; for (int i = 0; i < 4; i++) Tone(b, i * 0.05f, 0.12f, f[i], f[i], p => Sq(p, 0.25f), 0.35f); }, 0.6f);
            Sfx("pickup", 0.1f, b => Tone(b, 0, 0.1f, 480, 900, Tri, 0.6f), 0.6f);
            Sfx("throw", 0.14f, b => NoiseBurst(b, 0, 0.14f, 0.7f, 0.03f, 0.4f, 1f), 0.7f);
            Sfx("thud", 0.14f, b => { Tone(b, 0, 0.12f, 140, 60, Sin, 0.8f); NoiseBurst(b, 0, 0.05f, 0.4f, 0.3f, 0.1f); }, 0.8f);
            Sfx("bomb_place", 0.05f, b => Tone(b, 0, 0.04f, 820, 760, p => Sq(p), 0.4f), 0.5f);
            Sfx("fuse", 0.05f, b => NoiseBurst(b, 0, 0.05f, 0.5f, 0.9f, 0.9f), 0.35f);
            Sfx("explosion", 0.9f, b => { NoiseBurst(b, 0, 0.9f, 1f, 0.5f, 0.03f, 1.6f); Tone(b, 0, 0.5f, 90, 35, Sin, 0.9f); });
            Sfx("rope_throw", 0.22f, b => Tone(b, 0, 0.22f, 300, 900, Tri, 0.5f), 0.6f);
            Sfx("rope_deploy", 0.3f, b => { for (int i = 0; i < 6; i++) NoiseBurst(b, i * 0.045f, 0.03f, 0.6f, 0.6f, 0.4f); }, 0.6f);
            Sfx("arrow", 0.25f, b => { NoiseBurst(b, 0, 0.2f, 0.5f, 0.1f, 0.6f, 1f); Tone(b, 0, 0.18f, 620, 300, Saw, 0.3f); });
            Sfx("crack", 0.3f, b => { for (int i = 0; i < 5; i++) NoiseBurst(b, i * 0.05f + (i % 2) * 0.01f, 0.04f, 0.7f, 0.8f, 0.5f); });
            Sfx("shatter", 0.3f, b => { NoiseBurst(b, 0, 0.3f, 0.8f, 0.9f, 0.3f); Tone(b, 0, 0.1f, 160, 80, Sin, 0.5f); });
            Sfx("crusher_warn", 0.4f, b => Tone(b, 0, 0.4f, 70, 60, p => Sq(p, 0.5f) * (0.5f + 0.5f * Sq(p * 0.1f)), 0.5f));
            Sfx("crusher_slam", 0.5f, b => { Tone(b, 0, 0.45f, 80, 30, Sin, 1f); NoiseBurst(b, 0, 0.3f, 0.7f, 0.3f, 0.05f); });
            Sfx("flame", 0.7f, b => { NoiseBurst(b, 0, 0.7f, 0.8f, 0.08f, 0.3f, 0.8f); Tone(b, 0, 0.5f, 110, 90, Saw, 0.15f); }, 0.7f);
            Sfx("door", 0.4f, b => { Tone(b, 0, 0.15f, 392, 392, Tri, 0.5f); Tone(b, 0.1f, 0.15f, 494, 494, Tri, 0.5f); Tone(b, 0.2f, 0.2f, 587, 587, Tri, 0.5f); });
            Sfx("buy", 0.35f, b => { Tone(b, 0, 0.08f, 660, 660, p => Sq(p, 0.25f), 0.4f); Tone(b, 0.08f, 0.08f, 880, 880, p => Sq(p, 0.25f), 0.4f); Tone(b, 0.16f, 0.18f, 1320, 1320, p => Sq(p, 0.25f), 0.4f); }, 0.7f);
            Sfx("error", 0.25f, b => { Tone(b, 0, 0.09f, 150, 150, p => Sq(p), 0.4f); Tone(b, 0.12f, 0.1f, 140, 140, p => Sq(p), 0.4f); }, 0.6f);
            Sfx("grab", 0.05f, b => Tone(b, 0, 0.05f, 700, 600, Tri, 0.5f), 0.5f);
            Sfx("climb", 0.08f, b => Tone(b, 0, 0.08f, 380, 520, Tri, 0.4f), 0.5f);
            Sfx("stomp", 0.12f, b => { Tone(b, 0, 0.1f, 180, 420, p => Sq(p, 0.3f), 0.5f); NoiseBurst(b, 0, 0.05f, 0.4f, 0.4f, 0.2f); }, 0.7f);
            Sfx("bat", 0.2f, b => { for (int i = 0; i < 4; i++) Tone(b, i * 0.045f, 0.03f, 900, 700, p => Sq(p, 0.2f), 0.3f); }, 0.5f);
            Sfx("toad", 0.22f, b => Tone(b, 0, 0.22f, 120, 100, p => Sq(p, 0.3f) * (0.6f + 0.4f * Sin(p * 0.08f)), 0.6f), 0.6f);
            Sfx("brute", 0.45f, b => Tone(b, 0, 0.45f, 95, 70, Saw, 0.7f, 0.02f, 0.08f, 22f), 0.8f);
            Sfx("shopkeeper_angry", 0.4f, b => { Tone(b, 0, 0.18f, 220, 330, Saw, 0.6f); Tone(b, 0.18f, 0.2f, 330, 240, Saw, 0.6f); });
            Sfx("warning", 1.4f, b => { Tone(b, 0, 1.4f, 220, 170, Tri, 0.6f, 0.2f, 0.03f, 4f); Tone(b, 0.1f, 1.3f, 233, 180, Sin, 0.4f, 0.3f, 0.02f, 3f); });
            Sfx("wraith", 1.6f, b => { Tone(b, 0, 1.6f, 330, 300, Sin, 0.5f, 0.3f, 0.04f, 5f); Tone(b, 0, 1.6f, 349, 318, Sin, 0.5f, 0.3f, 0.04f, 5.5f); NoiseBurst(b, 0, 1.6f, 0.25f, 0.05f, 0.02f, 0.5f); });
            Sfx("rumble", 0.6f, b => NoiseBurst(b, 0, 0.6f, 0.8f, 0.03f, 0.02f, 1f), 0.6f);
            // Drowned Grotto: water broken, a breath caught, a shock through the water, the great eel
            Sfx("splash", 0.35f, b => { NoiseBurst(b, 0, 0.32f, 0.8f, 0.5f, 0.08f, 1.3f); Tone(b, 0, 0.12f, 520, 180, Sin, 0.35f); Tone(b, 0.06f, 0.1f, 900, 400, Sin, 0.15f); }, 0.6f);
            Sfx("gasp", 0.25f, b => { NoiseBurst(b, 0, 0.22f, 0.5f, 0.35f, 0.6f, 1f); Tone(b, 0, 0.2f, 300, 420, Tri, 0.12f); }, 0.45f);
            Sfx("zap", 0.45f, b => { for (int i = 0; i < 6; i++) Tone(b, i * 0.06f, 0.08f, 1400 - i * 120, 600, p => Sq(p, 0.2f), 0.25f); NoiseBurst(b, 0, 0.45f, 0.5f, 0.9f, 0.5f, 1f); }, 0.6f);
            Sfx("swirl", 0.8f, b => { NoiseBurst(b, 0, 0.8f, 0.6f, 0.05f, 0.12f, 0.6f); Tone(b, 0, 0.8f, 110, 160, Sin, 0.3f, 0.2f, 0.1f, 3f); }, 0.5f);
            Sfx("snap", 0.12f, b => { NoiseBurst(b, 0, 0.06f, 0.9f, 0.9f, 0.4f); Tone(b, 0, 0.08f, 700, 300, p => Sq(p, 0.3f), 0.4f); }, 0.6f);
            Sfx("hiss", 0.75f, b => { NoiseBurst(b, 0, 0.75f, 0.55f, 0.95f, 0.8f, 0.7f); NoiseBurst(b, 0.02f, 0.3f, 0.2f, 0.5f, 0.3f, 1.2f); }, 0.55f);
            Sfx("eel", 0.7f, b => { Tone(b, 0, 0.7f, 70, 52, Saw, 0.6f, 0.04f, 0.12f, 9f); NoiseBurst(b, 0, 0.5f, 0.4f, 0.1f, 0.04f, 1f); }, 0.8f);
            Sfx("collapse", 1.4f, b => { NoiseBurst(b, 0, 1.4f, 1f, 0.05f, 0.02f, 1f); Tone(b, 0, 1.2f, 60, 40, Sin, 0.8f); });
            Sfx("victory", 1.2f, b => { int[] n = { 3, 7, 10, 15, 10, 15 }; float[] st = { 0, 0.12f, 0.24f, 0.36f, 0.6f, 0.72f }; for (int i = 0; i < n.Length; i++) Tone(b, st[i], i == n.Length - 1 ? 0.45f : 0.14f, NoteHz(n[i]), NoteHz(n[i]), p => Sq(p, 0.25f), 0.4f); });
            Sfx("menu_select", 0.06f, b => Tone(b, 0, 0.06f, 660, 700, p => Sq(p, 0.25f), 0.4f), 0.5f);
            Sfx("idol", 0.6f, b => { float[] f = { 784, 988, 1175, 1568, 1976 }; for (int i = 0; i < f.Length; i++) Tone(b, i * 0.07f, 0.25f, f[i], f[i], Sin, 0.35f); }, 0.7f);
            // the things in the houses: a cat, a brew stirred, an old wooden wheel, a lamp put out
            Sfx("meow", 0.44f, b => { Tone(b, 0, 0.17f, 520, 800, p => Tri(p) * 0.6f + Sq(p, 0.3f) * 0.4f, 0.5f, 0.03f, 0.02f, 7f); Tone(b, 0.13f, 0.3f, 800, 430, p => Tri(p) * 0.6f + Sq(p, 0.3f) * 0.4f, 0.5f, 0.02f, 0.03f, 6f); }, 0.5f);
            Sfx("bubble", 0.42f, b => { float[] st = { 0f, 0.07f, 0.15f, 0.22f, 0.31f }; for (int i = 0; i < st.Length; i++) Tone(b, st[i], 0.07f, 240 + i * 60, 520 + i * 80, Sin, 0.5f); }, 0.6f);
            Sfx("creak", 0.28f, b => { Tone(b, 0, 0.28f, 170, 128, p => Saw(p) * (0.6f + 0.4f * Sq(p * 0.11f)), 0.45f, 0.03f, 0.06f, 35f); NoiseBurst(b, 0, 0.1f, 0.15f, 0.2f, 0.1f); }, 0.45f);
            Sfx("switch", 0.07f, b => { NoiseBurst(b, 0, 0.02f, 0.6f, 0.9f, 0.7f); Tone(b, 0.01f, 0.05f, 1400, 900, p => Sq(p), 0.25f); }, 0.5f);
            Sfx("bellows", 0.55f, b => { NoiseBurst(b, 0, 0.5f, 0.8f, 0.05f, 0.22f, 0.8f); Tone(b, 0, 0.4f, 90, 70, Sin, 0.3f); }, 0.6f);
            Sfx("clang", 0.7f, b => { Tone(b, 0, 0.65f, 1320, 1310, Sin, 0.5f); Tone(b, 0, 0.5f, 1980, 1965, Sin, 0.3f); Tone(b, 0, 0.35f, 2640, 2620, Sin, 0.15f); NoiseBurst(b, 0, 0.03f, 0.5f, 0.9f, 0.6f); }, 0.55f);
            Sfx("hoo", 0.7f, b => { Tone(b, 0, 0.25f, 420, 380, Sin, 0.6f, 0.05f); Tone(b, 0.3f, 0.35f, 400, 350, Sin, 0.6f, 0.05f); }, 0.55f);
            Sfx("chirp", 0.2f, b => { Tone(b, 0, 0.06f, 2400, 3200, Sin, 0.4f); Tone(b, 0.09f, 0.07f, 2600, 3500, Sin, 0.4f); }, 0.45f);
            Sfx("gulp", 0.32f, b => { Tone(b, 0, 0.12f, 190, 120, Sin, 0.7f); Tone(b, 0.18f, 0.12f, 170, 105, Sin, 0.6f); }, 0.6f);
            Sfx("tick", 0.04f, b => { Tone(b, 0, 0.02f, 3000, 2800, p => Sq(p), 0.3f); NoiseBurst(b, 0, 0.012f, 0.3f, 0.9f, 0.8f); }, 0.4f);
            Sfx("rustle", 0.45f, b => { for (int i = 0; i < 5; i++) NoiseBurst(b, i * 0.06f, 0.12f, 0.5f, 0.5f, 0.25f, 1.2f); }, 0.5f);
            // the Blue Ocarina and the Willow Flute: the files in the game are real instruments (the SoundFont's, played
            // through FluidSynth 08/12 - the tune as written here, each held C5 tuned exactly and cut to a seamless loop);
            // what follows is only the stand-in made should a file be missing
            // the Blue Ocarina's own little tune (written for this game): soft, breathy, a rise and a turn
            Sfx("ocarina", 1.7f, b => { int[] n = { 3, 7, 10, 8, 15 }; float[] st = { 0f, 0.22f, 0.44f, 0.7f, 0.95f }; for (int i = 0; i < n.Length; i++) { Tone(b, st[i], i == n.Length - 1 ? 0.7f : 0.3f, NoteHz(n[i] + 12), NoteHz(n[i] + 12), Sin, 0.5f, 0.04f, 0.012f, 5.5f); NoiseBurst(b, st[i], 0.05f, 0.05f, 0.9f, 0.8f); } }, 0.6f);
            // the instruments played on the playing screen (OcarinaScreen): one held C5 each, looping without a seam -
            // in the game a real ocarina and a real flute (the SoundFont's: the Willow Flute is Pip's)
            Sfx("ocarina_note", 1f, HeldNote, 0.7f);
            Sfx("flute_note", 1f, HeldNote, 0.7f);
            Sfx("achievement", 0.6f, b => { Tone(b, 0, 0.18f, NoteHz(15), NoteHz(15), Tri, 0.45f); Tone(b, 0.12f, 0.45f, NoteHz(22), NoteHz(22), Tri, 0.45f); Tone(b, 0.12f, 0.45f, NoteHz(27), NoteHz(27), Sin, 0.2f); }, 0.55f);
            Sfx("pot_break", 0.22f, b => { NoiseBurst(b, 0, 0.18f, 0.8f, 0.7f, 0.3f); for (int i = 0; i < 3; i++) Tone(b, 0.02f + i * 0.04f, 0.03f, 1800 - i * 300, 1500, Tri, 0.2f); });
            Sfx("crate_break", 0.25f, b => { NoiseBurst(b, 0, 0.2f, 0.8f, 0.4f, 0.1f); Tone(b, 0, 0.12f, 160, 90, Sin, 0.5f); });
            // Briarwood Canopy
            Sfx("bramble_cut", 0.2f, b => { NoiseBurst(b, 0, 0.16f, 0.7f, 0.85f, 0.4f, 2f); Tone(b, 0, 0.06f, 1400, 900, Tri, 0.15f); }, 0.6f);
            Sfx("bramble_grow", 0.4f, b => { NoiseBurst(b, 0, 0.35f, 0.25f, 0.15f, 0.5f, 0.8f); Tone(b, 0.05f, 0.3f, 200, 420, Tri, 0.15f); }, 0.5f);
            Sfx("snapjaw_tremble", 0.38f, b => { for (int i = 0; i < 6; i++) NoiseBurst(b, i * 0.06f, 0.04f, 0.35f, 0.3f, 0.2f); Tone(b, 0, 0.36f, 180, 200, Tri, 0.15f, 0.005f, 12f, 18f); }, 0.6f);
            Sfx("snapjaw_snap", 0.22f, b => { NoiseBurst(b, 0, 0.08f, 0.9f, 0.6f, 0.2f, 2.5f); Tone(b, 0, 0.14f, 420, 120, p => Sq(p, 0.3f), 0.4f); }, 0.75f);
            Sfx("snapjaw_open", 0.3f, b => { NoiseBurst(b, 0, 0.25f, 0.2f, 0.2f, 0.35f, 1f); Tone(b, 0, 0.25f, 140, 260, Tri, 0.15f); }, 0.45f);
            Sfx("shrike_call", 0.32f, b => { for (int i = 0; i < 3; i++) Tone(b, i * 0.09f, 0.06f, 2400 - i * 200, 1700 - i * 150, Tri, 0.22f, 0.004f, 20f, 30f); }, 0.4f);
            Sfx("shrike_dart", 0.22f, b => { NoiseBurst(b, 0, 0.2f, 0.35f, 0.75f, 0.55f, 1.2f); Tone(b, 0, 0.1f, 2600, 1500, Tri, 0.18f); }, 0.5f);
            Sfx("leaflurk_hiss", 0.35f, b => { NoiseBurst(b, 0, 0.32f, 0.5f, 0.75f, 0.55f, 1f); Tone(b, 0.02f, 0.1f, 600, 300, Tri, 0.12f); }, 0.5f);
            Sfx("monkeyking_screech", 0.55f, b => { for (int i = 0; i < 3; i++) { Tone(b, i * 0.13f, 0.14f, 900 + i * 120, 1600 + i * 150, Saw, 0.3f, 0.01f, 14f, 22f); Tone(b, i * 0.13f, 0.14f, 1800, 2600, Tri, 0.12f); } NoiseBurst(b, 0, 0.4f, 0.15f, 0.6f, 0.4f, 0.5f); }, 0.6f);
            Sfx("monkeyking_slam", 0.55f, b => { Tone(b, 0, 0.45f, 90, 32, Sin, 1f); NoiseBurst(b, 0, 0.35f, 0.9f, 0.2f, 0.06f, 1.8f); for (int i = 0; i < 4; i++) Tone(b, 0.04f + i * 0.04f, 0.05f, 700 - i * 120, 400, Tri, 0.1f); }, 0.85f);
            Sfx("monkeyking_hoot", 0.95f, b => { for (int i = 0; i < 5; i++) { float t = i * (0.2f - i * 0.025f) + i * 0.02f; Tone(b, t, 0.13f, 260 + i * 70, 420 + i * 110, Sin, 0.7f, 0.02f, 5f, 8f); Tone(b, t, 0.13f, 520 + i * 140, 840 + i * 220, Tri, 0.15f); } }, 0.7f);
            // Waxhive
            Sfx("honey_stick", 0.22f, b => { NoiseBurst(b, 0, 0.18f, 0.35f, 0.2f, 0.6f, 0.8f); Tone(b, 0, 0.16f, 260, 150, Sin, 0.35f); }, 0.5f);
            Sfx("drip_swell", 0.5f, b => { Tone(b, 0, 0.48f, 300, 520, Sin, 0.25f, 0.02f, 9f, 20f); NoiseBurst(b, 0.05f, 0.4f, 0.12f, 0.15f, 0.5f, 0.6f); }, 0.5f);
            Sfx("drip_fall", 0.3f, b => { Tone(b, 0, 0.12f, 900, 380, Sin, 0.45f); Tone(b, 0.1f, 0.18f, 300, 160, Sin, 0.25f); }, 0.55f);
            Sfx("grub_curl", 0.3f, b => { NoiseBurst(b, 0, 0.26f, 0.3f, 0.15f, 0.55f, 0.7f); Tone(b, 0, 0.25f, 180, 120, Tri, 0.2f); }, 0.5f);
            Sfx("grub_roll", 0.45f, b => { for (int i = 0; i < 5; i++) { Tone(b, i * 0.08f, 0.06f, 140, 100, Sin, 0.45f); NoiseBurst(b, i * 0.08f, 0.05f, 0.25f, 0.2f, 0.2f); } }, 0.6f);
            Sfx("honey_burst", 0.35f, b => { NoiseBurst(b, 0, 0.3f, 0.6f, 0.2f, 0.7f, 1f); Tone(b, 0, 0.2f, 220, 90, Sin, 0.45f); }, 0.6f);
            Sfx("bee_buzz", 0.45f, b => { Tone(b, 0, 0.42f, 210, 230, p => Sq(p, 0.3f), 0.25f, 0.02f, 40f, 6f); Tone(b, 0, 0.42f, 420, 450, Saw, 0.08f, 0.02f, 40f, 10f); }, 0.45f);
            Sfx("bee_dart", 0.25f, b => { Tone(b, 0, 0.22f, 330, 520, p => Sq(p, 0.3f), 0.25f, 0.005f, 45f, 8f); NoiseBurst(b, 0, 0.2f, 0.25f, 0.7f, 0.55f, 1.2f); }, 0.5f);
            Sfx("queen_dive", 0.5f, b => { Tone(b, 0, 0.48f, 260, 120, p => Sq(p, 0.3f), 0.4f, 0.01f, 38f, 10f); NoiseBurst(b, 0, 0.45f, 0.35f, 0.6f, 0.5f, 1f); }, 0.7f);
            Sfx("moth_hiss", 0.5f, b => { NoiseBurst(b, 0, 0.46f, 0.55f, 0.75f, 0.6f, 0.9f); Tone(b, 0, 0.3f, 160, 110, Saw, 0.12f); }, 0.6f);
            Sfx("moth_burrow", 0.6f, b => { for (int i = 0; i < 8; i++) NoiseBurst(b, i * 0.07f, 0.06f, 0.4f, 0.25f, 0.15f, 1.3f); Tone(b, 0, 0.55f, 90, 60, Sin, 0.4f); }, 0.6f);
            Sfx("moth_burst", 0.55f, b => { NoiseBurst(b, 0, 0.4f, 0.9f, 0.25f, 0.08f, 1.5f); Tone(b, 0, 0.35f, 120, 45, Sin, 0.7f); for (int i = 0; i < 4; i++) Tone(b, 0.03f + i * 0.05f, 0.05f, 800 - i * 120, 500, Tri, 0.12f); }, 0.75f);
            Sfx("moth_wings", 0.4f, b => { for (int i = 0; i < 4; i++) NoiseBurst(b, i * 0.09f, 0.08f, 0.4f, 0.35f, 0.5f, 0.7f); }, 0.5f);
            Sfx("moth_spit", 0.3f, b => { NoiseBurst(b, 0, 0.2f, 0.5f, 0.6f, 0.5f, 1.4f); Tone(b, 0, 0.14f, 500, 250, Tri, 0.2f); }, 0.55f);
            // Cinderfall Caldera: lava hissing on what falls in, a vent bursting, the salamander, the scorpion's tail
            Sfx("lava_hiss", 0.45f, b => { NoiseBurst(b, 0, 0.42f, 0.55f, 0.85f, 0.65f, 0.9f); Tone(b, 0, 0.18f, 220, 90, Sin, 0.25f); }, 0.55f);
            Sfx("lava_burst", 0.6f, b => { Tone(b, 0, 0.5f, 70, 40, Sin, 0.8f); NoiseBurst(b, 0, 0.55f, 0.8f, 0.3f, 0.25f, 1.4f); for (int i = 0; i < 5; i++) Tone(b, 0.05f + i * 0.07f, 0.05f, 420 - i * 40, 260, Sin, 0.18f); }, 0.75f);
            // Frostdeep made over: thin ice cracking and breaking, a block of ice sliding, a gust, the snow fox
            Sfx("ice_crack", 0.25f, b => { for (int i = 0; i < 3; i++) { Tone(b, i * 0.05f, 0.03f, 2400 - i * 300, 1500, Tri, 0.25f); NoiseBurst(b, i * 0.05f, 0.04f, 0.35f, 0.85f, 0.7f, 2f); } }, 0.55f);
            Sfx("ice_break", 0.5f, b => { NoiseBurst(b, 0, 0.4f, 0.8f, 0.8f, 0.4f, 1.6f); for (int i = 0; i < 6; i++) Tone(b, 0.02f + i * 0.04f, 0.05f, 2600 - i * 250, 1800, Tri, 0.18f); Tone(b, 0, 0.2f, 180, 80, Sin, 0.35f); }, 0.7f);
            Sfx("ice_slide", 0.4f, b => { NoiseBurst(b, 0, 0.38f, 0.45f, 0.75f, 0.55f, 0.8f); Tone(b, 0, 0.35f, 520, 440, Tri, 0.08f); }, 0.5f);
            Sfx("gust", 0.9f, b => { NoiseBurst(b, 0, 0.85f, 0.6f, 0.35f, 0.55f, 0.6f); Tone(b, 0.05f, 0.75f, 300, 420, Sin, 0.1f, 0.15f, 30f, 3f); }, 0.55f);
            Sfx("fox_yip", 0.22f, b => { Swell(b, 0, 0.1f, 900, 1400, Reed, 0.5f, 0.02f, 30f); Swell(b, 0.08f, 0.12f, 1300, 800, Reed, 0.4f, 0.02f, 30f); }, 0.5f);
            // the temple cat: a long meow (rising, then falling away) - it wakes and freezes to the stone_grind already made
            // Sunfall: the goat's bleat as it paws the rock; the marmot's long shrill whistle that calls a hawk down
            Sfx("goat_bleat", 0.45f, b => { Swell(b, 0, 0.4f, 330, 300, Reed, 0.5f, 0.12f, 22f); }, 0.5f);
            Sfx("marmot_whistle", 0.75f, b => { Swell(b, 0, 0.7f, 2600, 2900, p => Mathf.Sin(p * Mathf.PI * 2f), 0.45f, 0.01f, 9f); }, 0.45f);
            Sfx("cat_meow", 0.5f, b => { Swell(b, 0, 0.16f, 520, 760, Reed, 0.45f, 0.02f, 18f); Swell(b, 0.14f, 0.32f, 760, 430, Reed, 0.4f, 0.03f, 14f); }, 0.5f);
            Sfx("root_burst", 0.4f, b => { NoiseBurst(b, 0, 0.3f, 0.9f, 0.25f, 0.08f, 1.5f); Tone(b, 0, 0.25f, 110, 50, Sin, 0.6f); for (int i = 0; i < 3; i++) Tone(b, 0.03f + i * 0.05f, 0.04f, 900 - i * 150, 600, Tri, 0.12f); }, 0.7f);

            MoreSounds();

            // the music is not made here: it is played through a SoundFont (RenderMusic), outside every build
            foreach (var id in MusicIds)
                if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), $"{Root}Music/{id}.wav")))
                    Debug.LogError($"[Audio] Music/{id}.wav is missing: make it with -executeMethod Gloomdelve.EditorTools.AudioGenerator.RenderMusic -songs {id}");
            AssetDatabase.Refresh();
            Debug.Log($"[Audio] Generated {SfxIds.Count} sfx");
        }
    }
}

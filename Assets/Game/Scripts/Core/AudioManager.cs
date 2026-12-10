using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>Plays generated SFX/music. Volumes come from SaveSystem.Settings.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public SfxLibrary library;
        public int voices = 20;

        AudioSource[] pool;
        int next;
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        float duck = 1f;
        bool musicHushed;

        /// <summary>Seconds the tune that is ending takes to fade away, and the new one to come up: going from one
        /// place to the next the two overlap for a moment, never a cut.</summary>
        public const float MusicFadeOut = 0.8f, MusicFadeIn = 1.2f;

        /// <summary>One tune playing: its source, how loud it is meant to be (the library's level), and how far it has
        /// faded in (0 - 1); fading out when it is not the current one.</summary>
        class Track { public AudioSource src; public string id; public float baseVolume = 0.7f, level; }
        Track music, other;           // the tune now, and the one fading out under it

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            music = new Track { src = MusicSource() };
            other = new Track { src = MusicSource() };
            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }
        }

        AudioSource MusicSource()
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            return src;
        }

        AudioListener boosted;

        /// <summary>The listener of the scene gets the loudness boost (LoudnessBoost: the files are mixed quiet).</summary>
        void BoostListener()
        {
            if (boosted != null && boosted.isActiveAndEnabled) return;
            var l = FindAnyObjectByType<AudioListener>();
            if (l == null) return;
#if !(UNITY_WEBGL && !UNITY_EDITOR)       // (the browser boosts the mix itself: a gain and a limiter in the page, WebGLTemplates)
            if (l.GetComponent<LoudnessBoost>() == null) l.gameObject.AddComponent<LoudnessBoost>();
#endif
            boosted = l;
        }

        void Update()
        {
            BoostListener();
            var s = SaveSystem.Settings;
            duck = musicHushed ? Mathf.MoveTowards(duck, 0f, Time.unscaledDeltaTime * 4f) : Mathf.MoveTowards(duck, 1f, Time.unscaledDeltaTime * 0.6f);
            float dt = Time.unscaledDeltaTime;
            if (music.id != null) music.level = Mathf.MoveTowards(music.level, 1f, dt / MusicFadeIn);
            other.level = Mathf.MoveTowards(other.level, 0f, dt / MusicFadeOut);
            if (other.level <= 0f && other.src.isPlaying) { other.src.Stop(); other.src.clip = null; other.id = null; }
            float vol = s.masterVolume * s.musicVolume * duck;
            SetVolume(music, vol); SetVolume(other, vol);
        }

        // (an even-power curve: the two together stay about as loud as one while they cross)
        static void SetVolume(Track tr, float vol) => tr.src.volume = vol * tr.baseVolume * Mathf.Sin(tr.level * Mathf.PI * 0.5f);

        public void Play(string id, Vector2? worldPos = null, float volume = 1f, float pitch = 1f)
        {
            if (library == null || string.IsNullOrEmpty(id)) return;
            var e = library.Get(id);
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out var t) && now - t < e.minInterval) return;

            float vol = e.volume * volume, pan = 0f;
            if (worldPos.HasValue && Ear(out var ear))
            {
                // heard from where the player is: full near them, fading to nothing at the edge of its reach (most
                // things go quiet about where the screen ends), and a little to the side it comes from
                vol *= Falloff(e, Vector2.Distance(ear, worldPos.Value));
                if (vol <= 0.01f) return;
                pan = Mathf.Clamp((worldPos.Value.x - ear.x) / Range(e), -1f, 1f) * 0.5f;
            }
            lastPlayed[id] = now;
            var s = SaveSystem.Settings;
            var src = Voice();
            src.panStereo = pan;
            src.clip = e.clips[Random.Range(0, e.clips.Length)];
            src.volume = Mathf.Clamp01(vol * s.masterVolume * s.sfxVolume);
            src.pitch = pitch * (1f + Random.Range(-e.pitchJitter, e.pitchJitter));
            src.Play();
        }

        /// <summary>A voice to play on: a free one (looking on from the last one taken), else the one nearest its end -
        /// never a long sound cut in its middle while a short one is about to finish.</summary>
        AudioSource Voice()
        {
            AudioSource best = null; float bestLeft = float.MaxValue;
            for (int k = 0; k < pool.Length; k++)
            {
                var src = pool[(next + k) % pool.Length];
                if (!src.isPlaying) { next = (next + k + 1) % pool.Length; return src; }
                float left = src.clip != null && src.clip.loadState == AudioDataLoadState.Loaded ? (src.clip.length - src.time) / Mathf.Max(0.05f, Mathf.Abs(src.pitch)) : 0f;
                if (left < bestLeft) { bestLeft = left; best = src; }
            }
            return best;
        }

        /// <summary>Whether a sound of this library entry is sounding now (tests).</summary>
        public bool Sounding(string id)
        {
            var e = library != null ? library.Get(id) : null;
            if (e == null || e.clips == null) return false;
            foreach (var src in pool) if (src.isPlaying && System.Array.IndexOf(e.clips, src.clip) >= 0) return true;
            return false;
        }

        /// <summary>How far from the player a sound is heard, in cells, unless its library entry says otherwise
        /// (about to the edge of the screen: a creature out of sight is not heard).</summary>
        public const float HearRange = 11f;

        /// <summary>Where sounds are heard from: the player, or the camera when there is none.</summary>
        static bool Ear(out Vector2 at)
        {
            var d = GameDirector.Instance;
            if (d != null && d.Player != null) { at = d.Player.Center; return true; }
            var cam = Camera.main;
            at = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            return cam != null;
        }

        /// <summary>How loud a sound of this library entry is at this distance from the player (0 - 1).</summary>
        public float Reach(string id, float distance) => Falloff(library != null ? library.Get(id) : null, distance);

        static float Range(SfxLibrary.Entry e) => e != null && e.hearRange > 0f ? e.hearRange : HearRange;

        static float Falloff(SfxLibrary.Entry e, float distance)
        {
            float range = Range(e), near = range * 0.35f;
            float k = Mathf.Clamp01(1f - (distance - near) / (range - near));
            return k * k;
        }

        /// <summary>When the sound was last started (unscaled seconds; -1 = never).</summary>
        public float LastPlayed(string id) => lastPlayed.TryGetValue(id, out var t) ? t : -1f;

        /// <summary>The tune now playing (or coming up), null in silence.</summary>
        public string CurrentMusic => music.id;
        /// <summary>The tune fading away under it, null when none is.</summary>
        public string FadingMusic => other.level > 0f ? other.id : null;

        /// <summary>Plays a tune of the library: the one playing fades away while this one comes up (the same one
        /// already playing just goes on).</summary>
        public void PlayMusic(string id)
        {
            if (library == null) return;
            if (music.id == id && music.src.isPlaying) return;
            var m = library.GetMusic(id);
            if (m != null && m.clip != null && other.id == id && other.src.isPlaying)
            {
                // back to the tune that was fading away: it comes up again from where it is, the other fades instead
                (music, other) = (other, music);
                return;
            }
            FadeOutMusic();
            if (m == null || m.clip == null) return;
            music.id = id;
            music.baseVolume = m.volume;
            music.level = 0f;
            music.src.clip = m.clip;
            music.src.pitch = other.src.pitch;
            music.src.Play();
        }

        /// <summary>The tune now playing fades away (to silence).</summary>
        public void StopMusic() => FadeOutMusic();

        void FadeOutMusic()
        {
            if (music.id == null) return;
            if (other.src.isPlaying) other.src.Stop();
            (music, other) = (other, music);
            music.id = null; music.level = 0f; music.src.clip = null;
        }

        /// <summary>The music fades out and stays silent until let go (the Blue Ocarina is being played); then it comes back slowly.</summary>
        public void HushMusic(bool on) { musicHushed = on; }
        public bool MusicHushed => musicHushed;

        /// <summary>Temporarily lowers music (e.g. on death / big moments).</summary>
        public void DuckMusic(float amount) { duck = Mathf.Clamp01(1f - amount); }

        public void SetMusicPitch(float p) { music.src.pitch = p; other.src.pitch = p; }
    }

    /// <summary>Shorthand for gameplay code.</summary>
    public static class Sfx
    {
        public static void Play(string id, Vector2 pos, float volume = 1f, float pitch = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(id, pos, volume, pitch);
        }

        public static void PlayUI(string id, float volume = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(id, null, volume);
        }
    }
}

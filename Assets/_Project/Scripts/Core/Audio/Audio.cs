using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Plays the game's sounds and music (all synthesized: <see cref="SoundBank"/>, <see cref="MusicGen"/>).
    /// Sound effects go through a small pool of 2D sources; music crossfades between two sources.
    /// Volumes follow Settings (master / music / effects). Music is rendered on a background thread
    /// the first time it's needed, then kept.
    /// </summary>
    public static class Audio
    {
        static AudioHost _host;

        static AudioHost Host
        {
            get
            {
                if (_host == null)
                {
                    var go = new GameObject("[Audio]");
                    Object.DontDestroyOnLoad(go);
                    _host = go.AddComponent<AudioHost>();
                }
                return _host;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _host = null;

        /// <summary>How loud each effect is by default (relative), so a hover is a whisper and a crash a crash.</summary>
        static float BaseVolume(Sfx s) => s switch
        {
            Sfx.UiHover => 0.18f, Sfx.UiClick => 0.45f, Sfx.UiOpen => 0.35f, Sfx.UiClose => 0.3f, Sfx.Toast => 0.3f,
            Sfx.Chat => 0.22f, Sfx.Roulette => 0.35f, Sfx.Engine => 0.35f, Sfx.Swing => 0.5f, Sfx.Purr => 0.4f,
            Sfx.Coffee => 0.45f, Sfx.Lamp => 0.6f, Sfx.Door => 0.5f, Sfx.DriftLevel => 0.45f,
            _ => 0.7f,
        };

        /// <summary>Play a sound effect (with a touch of random pitch so repeats don't sound robotic).</summary>
        public static void Play(Sfx s, float volume = 1f, float pitch = 1f, float jitter = 0.04f)
        {
            if (!Application.isPlaying) return;
            Host.PlayOne(s, BaseVolume(s) * volume, pitch * (1f + Random.Range(-jitter, jitter)));
        }

        /// <summary>A looping sound owned by <paramref name="owner"/> (an engine): set its pitch / volume yourself.</summary>
        public static AudioSource Loop(Sfx s, Transform owner, float volume = 1f)
        {
            var src = owner.gameObject.AddComponent<AudioSource>();
            src.clip = Host.Clip(s);
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = BaseVolume(s) * volume * SfxGain;
            src.Play();
            return src;
        }

        public static void PlayMusic(MusicTrack t)
        {
            if (!Application.isPlaying) return;
            Host.PlayMusic(t);
        }

        public static float SfxGain => GameSettings.SfxVolume;
        public static float MusicGain => GameSettings.MusicVolume;

        public static void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;
            if (_host != null) _host.RefreshMusicVolume();
        }

        /// <summary>Render the effects ahead of time (a few per frame) so the first play doesn't hitch.</summary>
        public static void Warm() { if (Application.isPlaying) Host.Warm(); }
    }

    public sealed class AudioHost : MonoBehaviour
    {
        readonly Dictionary<Sfx, AudioClip> _clips = new();
        readonly Dictionary<MusicTrack, AudioClip> _music = new();
        readonly Dictionary<MusicTrack, Task<float[]>> _rendering = new();
        readonly List<AudioSource> _pool = new();
        AudioSource _musicA, _musicB;
        MusicTrack _want = MusicTrack.None, _playing = MusicTrack.None;
        float _fade = 1f;
        bool _warming;

        void Awake()
        {
            for (int i = 0; i < 12; i++) _pool.Add(NewSource(false));
            _musicA = NewSource(true);
            _musicB = NewSource(true);
            Audio.ApplyVolumes();
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        public AudioClip Clip(Sfx s)
        {
            if (!_clips.TryGetValue(s, out var c) || c == null) _clips[s] = c = Synth.Clip("sfx_" + s, SoundBank.Render(s));
            return c;
        }

        public void PlayOne(Sfx s, float volume, float pitch)
        {
            AudioSource src = null;
            foreach (var p in _pool) if (!p.isPlaying) { src = p; break; }
            if (src == null)
            {
                // all busy: take the one closest to finishing
                float best = float.MaxValue;
                foreach (var p in _pool)
                {
                    float left = p.clip != null ? p.clip.length - p.time : 0f;
                    if (left < best) { best = left; src = p; }
                }
            }
            src.clip = Clip(s);
            src.volume = Mathf.Clamp01(volume * Audio.SfxGain);
            src.pitch = pitch;
            src.Play();
        }

        public void Warm()
        {
            if (_warming) return;
            _warming = true;
            StartCoroutine(WarmRoutine());
        }

        System.Collections.IEnumerator WarmRoutine()
        {
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
            {
                Clip(s);
                yield return null;
            }
        }

        public void PlayMusic(MusicTrack t)
        {
            _want = t;
            if (t != MusicTrack.None && !_music.ContainsKey(t) && !_rendering.ContainsKey(t))
                _rendering[t] = Task.Run(() => MusicGen.Render(t));
        }

        public void RefreshMusicVolume()
        {
            if (_musicA != null) _musicA.volume = _fade * Audio.MusicGain * 0.8f;
            if (_musicB != null) _musicB.volume = (1f - _fade) * Audio.MusicGain * 0.8f;
        }

        void Update()
        {
            // finished renders become clips (on the main thread)
            if (_rendering.Count > 0)
            {
                MusicTrack done = MusicTrack.None;
                foreach (var kv in _rendering)
                    if (kv.Value.IsCompleted) { done = kv.Key; break; }
                if (done != MusicTrack.None)
                {
                    var task = _rendering[done];
                    _rendering.Remove(done);
                    if (task.Status == TaskStatus.RanToCompletion) _music[done] = Synth.Clip("music_" + done, task.Result);
                    else Debug.LogWarning("[Audio] music render failed: " + task.Exception?.GetBaseException().Message);
                }
            }

            // switch tracks: the old one fades out on B while the new one fades in on A
            if (_want != _playing && (_want == MusicTrack.None || _music.ContainsKey(_want)))
            {
                (_musicA, _musicB) = (_musicB, _musicA);
                _musicA.Stop();
                if (_want != MusicTrack.None)
                {
                    _musicA.clip = _music[_want];
                    _musicA.time = 0f;
                    _musicA.Play();
                }
                _playing = _want;
                _fade = 0f;
            }
            if (_fade < 1f)
            {
                _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime / 1.5f);
                RefreshMusicVolume();
                if (_fade >= 1f) _musicB.Stop();
            }
        }
    }
}

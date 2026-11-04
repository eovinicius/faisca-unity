using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Toca trilhas (com crossfade) e efeitos sonoros. Os clipes ficam em
    /// Resources/Audio e são carregados sob demanda pelo nome.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string KeyMusicOn = "faisca_music_on";

        static AudioManager _instance;
        static bool _quitting;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null && !_quitting)
                {
                    var go = new GameObject("[AudioManager]");
                    _instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [Range(0, 1)] public float musicVolume = 0.45f;
        [Range(0, 1)] public float sfxVolume = 0.8f;

        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        AudioSource[] _music;
        int _activeMusic;
        AudioSource _sfx;
        string _currentTrack;
        Coroutine _fade;

        public bool MusicOn { get; private set; } = true;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _music = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                _music[i] = gameObject.AddComponent<AudioSource>();
                _music[i].loop = true;
                _music[i].playOnAwake = false;
                _music[i].volume = 0f;
            }
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            MusicOn = PlayerPrefs.GetInt(KeyMusicOn, 1) == 1;
        }

        void OnApplicationQuit() => _quitting = true;

        AudioClip Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!_cache.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (clip == null) Debug.LogWarning($"[Faísca] Áudio não encontrado: {name}");
                _cache[name] = clip;
            }
            return clip;
        }

        /// <summary>Toca um efeito. pitchJitter varia levemente o tom para evitar repetição mecânica.</summary>
        public void PlaySfx(string name, float volume = 1f, float pitchJitter = 0.05f, float minInterval = 0.03f)
        {
            var clip = Get(name);
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(name, out var last) && now - last < minInterval) return;
            _lastPlayed[name] = now;
            _sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfx.PlayOneShot(clip, volume * sfxVolume);
        }

        public void PlayMusic(string name, float fade = 0.8f)
        {
            if (_currentTrack == name) return;
            _currentTrack = name;
            var clip = Get(name);
            int next = 1 - _activeMusic;
            _music[next].clip = clip;
            _music[next].volume = 0f;
            if (clip != null) _music[next].Play();
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(_music[_activeMusic], _music[next], fade));
            _activeMusic = next;
        }

        public void StopMusic(float fade = 0.5f)
        {
            _currentTrack = null;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(_music[_activeMusic], null, fade));
        }

        /// <summary>Abaixa a música temporariamente (ex.: durante a vinheta de fase concluída).</summary>
        public void DuckMusic(float seconds)
        {
            StartCoroutine(Duck(seconds));
        }

        float _duck = 1f;

        IEnumerator Duck(float seconds)
        {
            _duck = 0.15f;
            yield return new WaitForSecondsRealtime(seconds);
            _duck = 1f;
        }

        IEnumerator Crossfade(AudioSource from, AudioSource to, float duration)
        {
            float t = 0f;
            float fromStart = from != null ? from.volume : 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
                if (to != null) to.volume = Mathf.Lerp(0f, TargetMusicVolume, k);
                yield return null;
            }
            if (from != null)
            {
                from.volume = 0f;
                from.Stop();
            }
            _fade = null;
        }

        float TargetMusicVolume => MusicOn ? musicVolume * _duck : 0f;

        void Update()
        {
            if (_fade == null && _music != null)
            {
                var src = _music[_activeMusic];
                src.volume = Mathf.MoveTowards(src.volume, TargetMusicVolume, Time.unscaledDeltaTime);
            }
        }

        public void ToggleMusic()
        {
            MusicOn = !MusicOn;
            PlayerPrefs.SetInt(KeyMusicOn, MusicOn ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}

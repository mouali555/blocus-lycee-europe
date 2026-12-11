using System.Collections.Generic;
using UnityEngine;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Point d'entrée unique du son. Les bruitages viennent de Resources/Audio/Sfx et sont regroupés
    /// par nom : « AttackLight_1 », « AttackLight_2 »... forment le son « AttackLight », joué en
    /// variante au hasard avec une hauteur et un volume légèrement différents à chaque fois.
    /// La musique de combat a une deuxième piste « tension » qu'on fait monter quand un Cœur faiblit.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Range(0f, 1f)] public float musicVolume = 0.45f;
        [Range(0f, 0.3f)] public float pitchJitter = 0.06f;
        [Range(0f, 0.3f)] public float volumeJitter = 0.12f;

        readonly Dictionary<string, List<AudioClip>> banks = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
        AudioSource[] pool;
        int next;
        AudioSource musicMain, musicTension;
        float tension, tensionTarget;

        void Awake()
        {
            Instance = this;
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            {
                string key = clip.name;
                int us = key.LastIndexOf('_');
                if (us > 0) key = key.Substring(0, us);
                List<AudioClip> list;
                if (!banks.TryGetValue(key, out list)) banks[key] = list = new List<AudioClip>();
                list.Add(clip);
            }

            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }
            musicMain = gameObject.AddComponent<AudioSource>();
            musicTension = gameObject.AddComponent<AudioSource>();
            musicMain.loop = musicTension.loop = true;
            musicMain.playOnAwake = musicTension.playOnAwake = false;
        }

        /// <summary>Joue un bruitage. intensity : 1 = normal, plus = plus fort et plus grave.</summary>
        public static void Play(string key, float intensity = 1f)
        {
            if (Instance != null) Instance.PlayInternal(key, intensity);
        }

        void PlayInternal(string key, float intensity)
        {
            List<AudioClip> list;
            if (!banks.TryGetValue(key, out list) || list.Count == 0) return;

            // évite l'effet « mitraillette » : le même son ne repart pas avant 40 ms
            float last;
            if (lastPlayed.TryGetValue(key, out last) && Time.unscaledTime - last < 0.04f) return;
            lastPlayed[key] = Time.unscaledTime;

            // jamais deux fois de suite la même variante
            int prev;
            lastVariant.TryGetValue(key, out prev);
            int idx = Random.Range(0, list.Count);
            if (list.Count > 1 && idx == prev) idx = (idx + 1) % list.Count;
            lastVariant[key] = idx;

            var src = pool[next++ % pool.Length];
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter) - (intensity - 1f) * 0.08f;
            src.PlayOneShot(list[idx], sfxVolume * Mathf.Clamp(intensity, 0.3f, 1.3f) * (1f - Random.Range(0f, volumeJitter)));
        }

        public static void PlayMusic(string champion)
        {
            if (Instance == null) return;
            var main = Resources.Load<AudioClip>("Audio/Music/Combat_" + champion);
            var tens = Resources.Load<AudioClip>("Audio/Music/Tension_" + champion);
            Instance.StartMusic(main, tens);
        }

        /// <summary>Joue une seule musique en boucle (menu, carte...), sans piste de tension.</summary>
        public static void PlayMusicTrack(string name)
        {
            if (Instance == null) return;
            var clip = Resources.Load<AudioClip>("Audio/Music/" + name);
            if (clip != null && Instance.musicMain.clip == clip && Instance.musicMain.isPlaying) return;
            Instance.StartMusic(clip, null);
        }

        void StartMusic(AudioClip main, AudioClip tens)
        {
            musicMain.Stop(); musicTension.Stop();
            musicMain.clip = main; musicTension.clip = tens;
            tension = tensionTarget = 0f;
            if (main != null) musicMain.Play();
            if (tens != null) musicTension.Play();
        }

        public static void StopMusic()
        {
            if (Instance == null) return;
            Instance.musicMain.Stop();
            Instance.musicTension.Stop();
        }

        /// <summary>0 = calme, 1 = tension maximale (un Cœur presque détruit).</summary>
        public static void SetTension(float t)
        {
            if (Instance != null) Instance.tensionTarget = Mathf.Clamp01(t);
        }

        void Update()
        {
            tension = Mathf.MoveTowards(tension, tensionTarget, Time.unscaledDeltaTime * 0.4f);
            musicMain.volume = musicVolume * (1f - 0.6f * tension);
            musicTension.volume = musicVolume * tension;
        }
    }
}

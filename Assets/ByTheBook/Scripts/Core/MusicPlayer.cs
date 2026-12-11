using System.Collections;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>Which part of the game is on screen, for picking music.</summary>
    public enum MusicCue
    {
        Title,
        Day1,
        Day2,
        Day3,
        Dismissed,
        Ending
    }

    /// <summary>
    /// Plays background music and fades smoothly between tracks.
    /// Add it to the GameManager object (Add Component > Music Player) and drag audio files into the slots.
    /// Any slot can stay empty: an empty day slot keeps the previous day's music, and other empty slots fade to silence.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        [Header("Tracks")]
        public AudioClip titleMusic;
        public AudioClip day1Music;
        [Tooltip("Leave empty to keep playing the Day 1 track.")]
        public AudioClip day2Music;
        [Tooltip("Leave empty to keep playing the Day 2 (or Day 1) track. A tenser track suits the day of the decree.")]
        public AudioClip day3Music;
        [Tooltip("Plays when the player is dismissed after three citations.")]
        public AudioClip dismissedMusic;
        [Tooltip("Plays on the end screen after finishing all three days.")]
        public AudioClip endingMusic;

        [Header("Settings")]
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("How long one track takes to fade into the next, in seconds.")]
        [Range(0f, 5f)] public float fadeSeconds = 1.5f;

        AudioSource sourceA;
        AudioSource sourceB;
        AudioSource current;
        AudioClip currentClip;
        Coroutine fade;

        void Awake()
        {
            sourceA = CreateSource();
            sourceB = CreateSource();

            // Without an AudioListener nothing is heard. The camera usually has one; add one if it doesn't.
            if (FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            return source;
        }

        void Update()
        {
            // Lets you change the volume slider while playing.
            if (fade == null && current != null)
                current.volume = volume;
        }

        public void Play(MusicCue cue)
        {
            AudioClip clip = ClipFor(cue);
            if (clip == currentClip)
                return;

            currentClip = clip;
            if (fade != null)
                StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(clip));
        }

        AudioClip ClipFor(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Title: return titleMusic;
                case MusicCue.Day1: return day1Music;
                case MusicCue.Day2: return FirstSet(day2Music, day1Music);
                case MusicCue.Day3: return FirstSet(day3Music, day2Music, day1Music);
                case MusicCue.Dismissed: return dismissedMusic;
                case MusicCue.Ending: return endingMusic;
                default: return null;
            }
        }

        static AudioClip FirstSet(params AudioClip[] clips)
        {
            foreach (AudioClip clip in clips)
                if (clip != null) return clip;
            return null;
        }

        IEnumerator Crossfade(AudioClip clip)
        {
            AudioSource from = current;
            AudioSource to = null;

            if (clip != null)
            {
                to = from == sourceA ? sourceB : sourceA;
                to.Stop();
                to.clip = clip;
                to.volume = 0f;
                to.Play();
            }

            float fromStart = from != null ? from.volume : 0f;
            float time = 0f;
            while (time < fadeSeconds)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / fadeSeconds);
                if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, t);
                if (to != null) to.volume = Mathf.Lerp(0f, volume, t);
                yield return null;
            }

            if (from != null)
            {
                from.volume = 0f;
                from.Stop();
            }
            if (to != null)
                to.volume = volume;

            current = to;
            fade = null;
        }
    }
}

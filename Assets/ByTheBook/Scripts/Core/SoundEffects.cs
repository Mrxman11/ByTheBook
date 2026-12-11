using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// Plays the game's sound effects: traveler speech, stamps, citations and paper.
    /// Works with no setup: any empty slot uses the matching default sound from Assets/Resources/SFX.
    /// To use your own sounds or change volumes, add this to the GameManager object
    /// (Add Component > Sound Effects) and drag clips into the slots.
    /// </summary>
    public class SoundEffects : MonoBehaviour
    {
        [Header("Traveler speech")]
        [Tooltip("Short sounds played while a traveler's line types out. One is picked at random each time.")]
        public AudioClip[] talkSounds = new AudioClip[0];
        [Tooltip("Play a speech sound every this many letters.")]
        [Range(1, 6)] public int lettersPerSound = 2;
        [Tooltip("Random pitch change, so speech doesn't sound robotic.")]
        [Range(0f, 0.5f)] public float talkPitchVariation = 0.12f;
        [Range(0f, 1f)] public float talkVolume = 0.45f;

        [Header("Stamps and citations")]
        public AudioClip approvedStamp;
        public AudioClip deniedStamp;
        public AudioClip citation;

        [Header("Papers")]
        [Tooltip("Plays when you click the Seal, Writ or Oath tab.")]
        public AudioClip paperRustle;

        [Header("Volume")]
        [Range(0f, 1f)] public float volume = 0.8f;

        AudioSource effects;
        AudioSource voice;

        void Awake()
        {
            effects = gameObject.AddComponent<AudioSource>();
            voice = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = voice.playOnAwake = false;

            // Fill any empty slot with the default sound.
            if (talkSounds == null || talkSounds.Length == 0 || talkSounds[0] == null)
                talkSounds = new[] { Load("talk_1"), Load("talk_2"), Load("talk_3"), Load("talk_4"), Load("talk_5") };
            if (approvedStamp == null) approvedStamp = Load("stamp_approved");
            if (deniedStamp == null) deniedStamp = Load("stamp_denied");
            if (citation == null) citation = Load("citation_bell");
            if (paperRustle == null) paperRustle = Load("paper_rustle");

            if (FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>("SFX/" + name);

        public void PlayTalk()
        {
            if (talkSounds == null || talkSounds.Length == 0) return;
            AudioClip clip = talkSounds[Random.Range(0, talkSounds.Length)];
            if (clip == null) return;
            voice.pitch = 1f + Random.Range(-talkPitchVariation, talkPitchVariation);
            voice.PlayOneShot(clip, talkVolume * volume);
        }

        public void PlayStamp(Decision decision) => Play(decision == Decision.Approve ? approvedStamp : deniedStamp);
        public void PlayCitation() => Play(citation);
        public void PlayPaper() => Play(paperRustle, 0.7f);

        void Play(AudioClip clip, float scale = 1f)
        {
            if (clip != null)
                effects.PlayOneShot(clip, volume * scale);
        }
    }
}

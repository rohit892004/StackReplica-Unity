using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// All sound is generated in code when the game starts (no audio files):
    ///  - Perfect: a bell-like note that climbs one step of a major scale per perfect in a row
    ///  - Placed:  a short dull "thock"
    ///  - Missed:  a falling sweep
    /// Clips are built once in Awake; playing them later costs nothing extra.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioFeedback : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] GameManager game;
        [SerializeField] LevelSystem levels;

        const int SampleRate = 44100;
        static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 }; // semitones above the root

        AudioSource source;
        AudioClip[] perfectNotes;
        AudioClip placeClip;
        AudioClip missClip;
        AudioClip levelUpClip;

        void Awake()
        {
            if (settings == null || game == null || levels == null)
            {
                Debug.LogError("AudioFeedback: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            BuildClips();
        }

        void OnEnable()
        {
            if (game != null) game.BlockPlaced += HandleBlockPlaced;
            if (levels != null) levels.LevelChanged += HandleLevelChanged;
        }

        void OnDisable()
        {
            if (game != null) game.BlockPlaced -= HandleBlockPlaced;
            if (levels != null) levels.LevelChanged -= HandleLevelChanged;
        }

        void HandleBlockPlaced(PlacementResult result)
        {
            if (!SaveSystem.SoundEnabled) return;

            if (result.Missed)
            {
                source.PlayOneShot(missClip, settings.volume);
            }
            else if (result.Perfect)
            {
                int note = Mathf.Clamp(result.Combo - 1, 0, perfectNotes.Length - 1);
                source.PlayOneShot(perfectNotes[note], settings.volume);
            }
            else
            {
                source.PlayOneShot(placeClip, settings.volume);
            }
        }

        void HandleLevelChanged(int level)
        {
            if (level <= 1 || !SaveSystem.SoundEnabled || game.State != GameState.Playing) return;
            source.PlayOneShot(levelUpClip, settings.volume);
        }

        void BuildClips()
        {
            int count = Mathf.Max(1, settings.perfectNoteCount);
            perfectNotes = new AudioClip[count];
            for (int i = 0; i < count; i++)
            {
                int semitones = MajorScale[i % 7] + 12 * (i / 7);
                float frequency = settings.perfectBaseFrequency * Mathf.Pow(2f, semitones / 12f);
                perfectNotes[i] = Tone("Perfect" + i, frequency, 0.45f, 6f, 0f);
            }

            placeClip = Tone("Place", 150f, 0.12f, 35f, 0.35f);
            missClip = Sweep("Miss", 320f, 70f, 0.5f);
            levelUpClip = Arpeggio("LevelUp", new[] { 523.25f, 659.25f, 783.99f }, 0.11f);
        }

        /// <summary>A sine tone (plus a soft octave) with a quick attack and exponential fade.</summary>
        static AudioClip Tone(string clipName, float frequency, float duration, float decay, float noise)
        {
            int length = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[length];
            System.Random random = new System.Random(7);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Mathf.Exp(-decay * t) * Mathf.Min(1f, t * 200f); // 5 ms attack, no click
                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t)
                             + 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t);
                if (noise > 0f) sample = Mathf.Lerp(sample, (float)(random.NextDouble() * 2.0 - 1.0), noise);
                data[i] = sample * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A tone that slides from one pitch to another while fading out.</summary>
        static AudioClip Sweep(string clipName, float fromFrequency, float toFrequency, float duration)
        {
            int length = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[length];
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float k = (float)i / length;
                float frequency = Mathf.Lerp(fromFrequency, toFrequency, k);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float envelope = (1f - k) * Mathf.Min(1f, i / (SampleRate * 0.005f));
                data[i] = Mathf.Sin(phase) * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Short rising sequence of notes played on level up.</summary>
        static AudioClip Arpeggio(string clipName, float[] frequencies, float noteDuration)
        {
            int noteSamples = Mathf.CeilToInt(noteDuration * SampleRate);
            float[] data = new float[noteSamples * frequencies.Length];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float freq = frequencies[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / SampleRate;
                    float envelope = Mathf.Exp(-10f * t) * Mathf.Min(1f, t * 200f);
                    float sample = Mathf.Sin(2f * Mathf.PI * freq * t)
                                 + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                    data[offset + i] = sample * envelope * 0.5f;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

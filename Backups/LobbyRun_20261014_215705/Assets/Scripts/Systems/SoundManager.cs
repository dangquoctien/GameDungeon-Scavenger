using System.Collections.Generic;
using UnityEngine;

namespace DungeonCleaner.Systems
{
    public enum SoundType
    {
        BroomSwing,
        BroomHit,
        SolventShoot,
        SolventHit,
        CleanWaste,
        Dash,
        PlayerHurt,
        PlayerDie,
        EnemyHurt,
        EnemyDie,
        BossRoar,
        BossLaser,
        PickupCrystal,
        PickupHealth,
        PickupEnergy,
        UpgradeSelect,
        DoorOpen,
        DoorClose,
        ShieldBlock,
        TerminalBeep
    }

    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource musicSource;
        private Dictionary<SoundType, AudioClip> synthClips = new Dictionary<SoundType, AudioClip>();

        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float musicVolume = 0.4f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;

            GenerateProceduralAudio();
        }

        public void PlaySound(SoundType type, float pitchVar = 0.1f)
        {
            if (synthClips.TryGetValue(type, out AudioClip clip))
            {
                sfxSource.pitch = 1f + Random.Range(-pitchVar, pitchVar);
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }

        private void GenerateProceduralAudio()
        {
            synthClips[SoundType.BroomSwing] = CreateToneClip(0.12f, 220f, 110f, WaveType.Noise, 0.4f);
            synthClips[SoundType.BroomHit] = CreateToneClip(0.15f, 180f, 60f, WaveType.Triangle, 0.6f);
            synthClips[SoundType.SolventShoot] = CreateToneClip(0.15f, 600f, 200f, WaveType.Sawtooth, 0.4f);
            synthClips[SoundType.SolventHit] = CreateToneClip(0.18f, 350f, 120f, WaveType.Noise, 0.5f);
            synthClips[SoundType.CleanWaste] = CreateChimeClip(0.25f, 880f, 1320f);
            synthClips[SoundType.Dash] = CreateToneClip(0.2f, 400f, 100f, WaveType.Noise, 0.5f);
            synthClips[SoundType.PlayerHurt] = CreateToneClip(0.2f, 240f, 80f, WaveType.Square, 0.5f);
            synthClips[SoundType.PlayerDie] = CreateToneClip(0.6f, 300f, 40f, WaveType.Sawtooth, 0.8f);
            synthClips[SoundType.EnemyHurt] = CreateToneClip(0.12f, 300f, 150f, WaveType.Triangle, 0.4f);
            synthClips[SoundType.EnemyDie] = CreateToneClip(0.25f, 200f, 50f, WaveType.Noise, 0.5f);
            synthClips[SoundType.BossRoar] = CreateToneClip(0.8f, 120f, 40f, WaveType.Sawtooth, 0.9f);
            synthClips[SoundType.BossLaser] = CreateToneClip(0.5f, 750f, 450f, WaveType.Square, 0.6f);
            synthClips[SoundType.PickupCrystal] = CreateChimeClip(0.15f, 1046f, 1568f);
            synthClips[SoundType.PickupHealth] = CreateChimeClip(0.25f, 523f, 784f);
            synthClips[SoundType.PickupEnergy] = CreateChimeClip(0.2f, 659f, 987f);
            synthClips[SoundType.UpgradeSelect] = CreateFanfareClip();
            synthClips[SoundType.DoorOpen] = CreateToneClip(0.35f, 150f, 350f, WaveType.Sine, 0.5f);
            synthClips[SoundType.DoorClose] = CreateToneClip(0.35f, 350f, 120f, WaveType.Sine, 0.6f);
            synthClips[SoundType.ShieldBlock] = CreateToneClip(0.2f, 900f, 600f, WaveType.Square, 0.6f);
            synthClips[SoundType.TerminalBeep] = CreateToneClip(0.1f, 1200f, 1200f, WaveType.Sine, 0.3f);
        }

        private enum WaveType { Sine, Square, Sawtooth, Triangle, Noise }

        private AudioClip CreateToneClip(float duration, float startFreq, float endFreq, WaveType type, float volume = 0.5f)
        {
            int sampleRate = 44100;
            int totalSamples = (int)(sampleRate * duration);
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / totalSamples;
                float currentFreq = Mathf.Lerp(startFreq, endFreq, progress);
                float env = 1f - progress;

                float sample = 0f;
                float phase = t * currentFreq * Mathf.PI * 2f;

                switch (type)
                {
                    case WaveType.Sine:
                        sample = Mathf.Sin(phase);
                        break;
                    case WaveType.Square:
                        sample = Mathf.Sin(phase) >= 0 ? 1f : -1f;
                        break;
                    case WaveType.Sawtooth:
                        sample = 2f * (t * currentFreq - Mathf.Floor(t * currentFreq + 0.5f));
                        break;
                    case WaveType.Triangle:
                        sample = Mathf.PingPong(t * currentFreq * 2f, 1f) * 2f - 1f;
                        break;
                    case WaveType.Noise:
                        sample = Random.Range(-1f, 1f);
                        break;
                }

                data[i] = sample * env * volume;
            }

            AudioClip clip = AudioClip.Create("SynthSFX_" + startFreq, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateChimeClip(float duration, float freq1, float freq2)
        {
            int sampleRate = 44100;
            int totalSamples = (int)(sampleRate * duration);
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / totalSamples;
                float env = Mathf.Exp(-progress * 5f);

                float s1 = Mathf.Sin(t * freq1 * Mathf.PI * 2f);
                float s2 = Mathf.Sin(t * freq2 * Mathf.PI * 2f);
                data[i] = (s1 * 0.6f + s2 * 0.4f) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create("ChimeSFX_" + freq1, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateFanfareClip()
        {
            float duration = 0.4f;
            int sampleRate = 44100;
            int totalSamples = (int)(sampleRate * duration);
            float[] data = new float[totalSamples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int noteIndex = Mathf.Clamp((int)(t / (duration / notes.Length)), 0, notes.Length - 1);
                float noteFreq = notes[noteIndex];
                float localT = t - noteIndex * (duration / notes.Length);
                float env = Mathf.Exp(-localT * 12f);
                data[i] = Mathf.Sin(t * noteFreq * Mathf.PI * 2f) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("FanfareSFX", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
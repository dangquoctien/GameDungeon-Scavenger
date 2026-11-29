using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.Systems
{
    public enum MusicTheme
    {
        None,
        Lobby,
        Dungeon,
        Boss,
        Victory,
        Defeat,
        Mining
    }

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
        TerminalBeep,
        Skill,
        Explosion,
        ElectricShock,
        MiningHit,
        MiningBreak,
        NoiseAlarm,
        Exhausted
    }

    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        const string SfxPref = "dc.sfxVolume";
        const string MusicPref = "dc.musicVolume";

        private AudioSource sfxSource;
        private AudioSource musicSource;
        private Dictionary<SoundType, AudioClip> synthClips = new Dictionary<SoundType, AudioClip>();
        private readonly Dictionary<MusicTheme, AudioClip> musicClips = new Dictionary<MusicTheme, AudioClip>();
        MusicTheme currentTheme = MusicTheme.None;

        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float musicVolume = 0.4f;

        public static SoundManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<SoundManager>();
            if (existing != null) return existing;
            var go = new GameObject("SoundManager");
            return go.AddComponent<SoundManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // This SoundManager may share its scene object with GameManager.
                // Destroy only the duplicate audio component, never the whole object.
                Destroy(this);
                return;
            }

            // Keep audio alive across scenes without accidentally persisting GameManager.
            // Game.unity stores both components on Systems, so move audio to its own root.
            if (GetComponent<GameManager>() != null)
            {
                var audioObject = new GameObject("SoundManager");
                audioObject.AddComponent<SoundManager>();
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            sfxVolume = PlayerPrefs.GetFloat(SfxPref, sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(MusicPref, musicVolume);

            sfxSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = musicVolume;

            GenerateProceduralAudio();
            GenerateMusicLoops();
            LoadRealAudioClips();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Lobby") PlayMusic(MusicTheme.Lobby);
            else if (scene.name == "Game") PlayMusic(MusicTheme.Dungeon);
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxPref, sfxVolume);
            PlayerPrefs.Save();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            if (musicSource != null) musicSource.volume = musicVolume;
            PlayerPrefs.SetFloat(MusicPref, musicVolume);
            PlayerPrefs.Save();
        }

        public void PlaySound(SoundType type, float pitchVar = 0.1f)
        {
            if (synthClips.TryGetValue(type, out AudioClip clip))
            {
                sfxSource.pitch = 1f + Random.Range(-pitchVar, pitchVar);
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }

        public void PlayMusic(MusicTheme theme)
        {
            if (musicSource == null || theme == currentTheme) return;
            currentTheme = theme;
            if (theme == MusicTheme.None)
            {
                musicSource.Stop();
                return;
            }
            if (!musicClips.TryGetValue(theme, out var clip) || clip == null) return;
            musicSource.clip = clip;
            musicSource.loop = theme != MusicTheme.Victory && theme != MusicTheme.Defeat;
            musicSource.volume = musicVolume;
            musicSource.Play();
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
            synthClips[SoundType.Skill] = CreateToneClip(0.28f, 520f, 880f, WaveType.Sawtooth, 0.45f);
            synthClips[SoundType.Explosion] = CreateExplosionClip();
            synthClips[SoundType.ElectricShock] = CreateElectricZapClip();
            synthClips[SoundType.MiningHit] = CreateToneClip(0.11f, 1400f, 620f, WaveType.Triangle, 0.45f);
            synthClips[SoundType.MiningBreak] = CreateChimeClip(0.3f, 784f, 1568f);
            synthClips[SoundType.NoiseAlarm] = CreateToneClip(0.55f, 660f, 990f, WaveType.Square, 0.5f);
            synthClips[SoundType.Exhausted] = CreateToneClip(0.5f, 300f, 140f, WaveType.Noise, 0.4f);
        }

        private AudioClip CreateExplosionClip(float duration = 0.65f)
        {
            int sampleRate = 44100;
            int totalSamples = (int)(sampleRate * duration);
            float[] data = new float[totalSamples];
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / totalSamples;
                float env = Mathf.Exp(-progress * 5.5f);
                float subBass = Mathf.Sin(t * Mathf.Lerp(120f, 35f, progress) * Mathf.PI * 2f);
                float noise = (Random.value * 2f - 1f) * 0.75f;
                data[i] = Mathf.Clamp((subBass * 0.65f + noise * 0.55f) * env * 0.9f, -1f, 1f);
            }
            var clip = AudioClip.Create("ExplosionSFX", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateElectricZapClip(float duration = 0.35f)
        {
            int sampleRate = 44100;
            int totalSamples = (int)(sampleRate * duration);
            float[] data = new float[totalSamples];
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / totalSamples;
                float env = progress < 0.05f ? progress / 0.05f : Mathf.Exp(-(progress - 0.05f) * 7f);
                float buzz = Mathf.Sin(t * 180f * Mathf.PI * 2f) >= 0 ? 0.4f : -0.4f;
                float spark = (Random.value * 2f - 1f) * 0.6f;
                data[i] = Mathf.Clamp((buzz + spark) * env * 0.75f, -1f, 1f);
            }
            var clip = AudioClip.Create("ElectricZapSFX", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void GenerateMusicLoops()
        {
            musicClips[MusicTheme.Lobby] = CreateMusicClip(new[] { 262f, 330f, 392f, 330f, 294f, 330f, 392f, 523f }, 0.28f, 180f, WaveType.Triangle, 0.18f);
            musicClips[MusicTheme.Dungeon] = CreateMusicClip(new[] { 196f, 233f, 262f, 233f, 196f, 175f, 196f, 262f }, 0.22f, 98f, WaveType.Square, 0.14f);
            musicClips[MusicTheme.Boss] = CreateMusicClip(new[] { 110f, 110f, 147f, 110f, 98f, 110f, 165f, 147f }, 0.16f, 55f, WaveType.Sawtooth, 0.2f);
            musicClips[MusicTheme.Victory] = CreateMusicClip(new[] { 392f, 494f, 587f, 784f, 659f, 784f, 988f, 1047f }, 0.2f, 196f, WaveType.Triangle, 0.22f);
            // Nhạc đào quặng: tiết tấu nhanh, giai điệu vui, nghe như đang huýt sáo trong hầm.
            musicClips[MusicTheme.Mining] = CreateMusicClip(new[] { 523f, 659f, 784f, 659f, 587f, 784f, 880f, 784f }, 0.17f, 262f, WaveType.Triangle, 0.2f);
        }

        private void LoadRealAudioClips()
        {
            // Load high-fidelity WAV tracks if available in Resources/Audio
            var bgm = Resources.Load<AudioClip>("Audio/BGM");
            if (bgm != null)
            {
                musicClips[MusicTheme.Lobby] = bgm;
                musicClips[MusicTheme.Dungeon] = bgm;
                musicClips[MusicTheme.Boss] = bgm;
            }

            var win = Resources.Load<AudioClip>("Audio/Win");
            if (win != null) musicClips[MusicTheme.Victory] = win;

            var lose = Resources.Load<AudioClip>("Audio/Lose");
            if (lose != null) musicClips[MusicTheme.Defeat] = lose;

            var melee0 = Resources.Load<AudioClip>("Audio/Melee0");
            var melee1 = Resources.Load<AudioClip>("Audio/Melee1");
            if (melee0 != null)
            {
                synthClips[SoundType.BroomSwing] = melee0;
            }
            if (melee1 != null) synthClips[SoundType.BroomHit] = melee1;

            var range = Resources.Load<AudioClip>("Audio/Range");
            if (range != null)
            {
                synthClips[SoundType.SolventShoot] = range;
            }

            var hit0 = Resources.Load<AudioClip>("Audio/Hit0");
            if (hit0 != null)
            {
                synthClips[SoundType.PlayerHurt] = hit0;
                synthClips[SoundType.EnemyHurt] = hit0;
                synthClips[SoundType.SolventHit] = hit0;
            }

            var hit1 = Resources.Load<AudioClip>("Audio/Hit1");
            if (hit1 != null) synthClips[SoundType.EnemyHurt] = hit1;

            var dead = Resources.Load<AudioClip>("Audio/Dead");
            if (dead != null)
            {
                synthClips[SoundType.PlayerDie] = dead;
                synthClips[SoundType.EnemyDie] = dead;
            }

            var lvl = Resources.Load<AudioClip>("Audio/LevelUp");
            if (lvl != null)
            {
                synthClips[SoundType.UpgradeSelect] = lvl;
            }

            var sel = Resources.Load<AudioClip>("Audio/Select");
            if (sel != null)
            {
                synthClips[SoundType.TerminalBeep] = sel;
            }
        }

        AudioClip CreateMusicClip(float[] melody, float noteLen, float bass, WaveType lead, float volume)
        {
            int sampleRate = 22050;
            int noteSamples = Mathf.Max(1, (int)(sampleRate * noteLen));
            int total = noteSamples * melody.Length;
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                int note = i / noteSamples;
                float t = i / (float)sampleRate;
                float local = (i % noteSamples) / (float)noteSamples;
                float env = local < 0.08f ? local / 0.08f : 1f - (local * 0.35f);
                float leadSample = Osc(t, melody[note % melody.Length], lead);
                float bassSample = Osc(t, bass, WaveType.Sine) * 0.55f;
                data[i] = Mathf.Clamp(leadSample * env * volume + bassSample * volume * 0.45f, -1f, 1f);
            }
            var clip = AudioClip.Create("Music_" + melody[0], total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        float Osc(float t, float freq, WaveType type)
        {
            float phase = t * freq * Mathf.PI * 2f;
            switch (type)
            {
                case WaveType.Square: return Mathf.Sin(phase) >= 0 ? 1f : -1f;
                case WaveType.Sawtooth: return 2f * (t * freq - Mathf.Floor(t * freq + 0.5f));
                case WaveType.Triangle: return Mathf.PingPong(t * freq * 2f, 1f) * 2f - 1f;
                default: return Mathf.Sin(phase);
            }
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

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WavwardLobbyAudioGenerator
{
    private sealed class NoteEvent
    {
        public float start, duration, frequency, gain, pan;
        public int voice;
    }

    public static string BuildAndAttach()
    {
        const int sampleRate = 22050;
        const string wavPath = "Assets/Resources/Audio/Wavward_Realms_Lobby_Instrumental.wav";
        var lobby = SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity");
        if (!lobby.IsValid() || !lobby.isLoaded) return "Open Assets/Scenes/Lobby.unity before running this generator.";

        var events = new List<NoteEvent>();
        float seconds = 0f;
        int[][] chordsA = { new[]{57,60,64,69}, new[]{53,57,60,65}, new[]{48,52,55,60}, new[]{55,59,62,67}, new[]{50,53,57,62}, new[]{57,60,64,69}, new[]{52,56,59,64}, new[]{52,56,59,64} };
        int[] melodyA = { 76,74,72,69,72,74,76,81 };
        int[][] chordsB = { new[]{50,53,57,62}, new[]{46,50,53,58}, new[]{53,57,60,65}, new[]{48,52,55,60}, new[]{55,58,62,67}, new[]{50,53,57,62}, new[]{45,49,52,57}, new[]{45,49,52,57} };
        int[] melodyB = { 74,77,81,79,77,74,72,69 };
        int[][] chordsC = { new[]{53,57,60,65}, new[]{48,52,55,60}, new[]{50,53,57,62}, new[]{45,49,52,57}, new[]{46,50,53,58}, new[]{48,52,55,60}, new[]{45,49,52,57}, new[]{45,49,52,57} };
        int[] melodyC = { 81,79,77,76,74,77,81,84 };

        float MidiHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        void Add(int midi, float start, float duration, float gain, float pan, int voice)
        {
            events.Add(new NoteEvent { start = start, duration = duration, frequency = MidiHz(midi), gain = gain, pan = pan, voice = voice });
        }
        void Section(int bpm, int[][] chords, int[] melody, int section)
        {
            float bar = 240f / bpm;
            for (int i = 0; i < 8; i++)
            {
                float t = seconds + i * bar;
                int[] chord = chords[i];
                for (int n = 0; n < chord.Length; n++) Add(chord[n], t, bar * .94f, .055f, (n - 1.5f) * .18f, 0);
                Add(chord[0] - 12, t, bar * .9f, .105f, -.16f, 2);
                Add(chord[0] - 5, t + bar * 2f, bar * 1.7f, .045f, .18f, 2);
                int note = melody[i];
                float leadGain = section == 2 ? .105f : .09f;
                Add(note, t, bar * .47f, leadGain, .1f, 1);
                Add(melody[(i + 1) % 8], t + bar * .5f, bar * .46f, leadGain * .82f, -.1f, 1);
                Add(melody[(i + 3) % 8] - (section == 0 ? 12 : 0), t + bar * .75f, bar * .22f, leadGain * .68f, .08f, 1);
                if (i % 2 == 1)
                {
                    Add(chord[2] + 12, t + bar * .52f, bar * .34f, .035f, .42f, 3);
                    Add(chord[1] + 12, t + bar * .78f, bar * .18f, .028f, -.42f, 3);
                }
                if (section == 2)
                {
                    Add(chord[0] - 24, t + bar, bar * .16f, .045f, -.25f, 4);
                    Add(chord[2] - 12, t + bar * 3f, bar * .14f, .04f, .25f, 4);
                }
            }
            seconds += 8f * bar;
        }

        Section(40, chordsA, melodyA, 0);
        Section(46, chordsB, melodyB, 1);
        Section(56, chordsC, melodyC, 2);
        int frameCount = Mathf.CeilToInt((seconds + 2f) * sampleRate);
        float[] left = new float[frameCount];
        float[] right = new float[frameCount];
        foreach (var ev in events)
        {
            int begin = Mathf.Max(0, Mathf.FloorToInt(ev.start * sampleRate));
            int end = Mathf.Min(frameCount, Mathf.CeilToInt((ev.start + ev.duration) * sampleRate));
            float attack = ev.voice == 0 ? .9f : ev.voice == 2 ? .12f : .035f;
            float release = ev.voice == 0 ? 1.4f : ev.voice == 3 ? 1.2f : .3f;
            float panL = Mathf.Sqrt((1f - ev.pan) * .5f);
            float panR = Mathf.Sqrt((1f + ev.pan) * .5f);
            for (int i = begin; i < end; i++)
            {
                float age = (i - begin) / (float)sampleRate;
                float remain = ev.duration - age;
                float env = Mathf.Min(1f, age / attack, remain / release);
                if (ev.voice == 3) env *= Mathf.Exp(-2.8f * age / ev.duration);
                float vibrato = 1f + (ev.voice == 1 ? .0025f * Mathf.Sin(2f * Mathf.PI * 5.1f * age) : .0007f * Mathf.Sin(2f * Mathf.PI * 4.4f * age));
                float phase = 2f * Mathf.PI * ev.frequency * vibrato * age;
                float wave;
                if (ev.voice == 0) wave = .72f * Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2f + .08f) + .06f * Mathf.Sin(phase * 3f);
                else if (ev.voice == 1) wave = .86f * Mathf.Sin(phase) + .11f * Mathf.Sin(phase * 2.01f) + .03f * Mathf.Sin(phase * 3f);
                else if (ev.voice == 2) wave = .9f * Mathf.Sin(phase) + .1f * Mathf.Sin(phase * 2f);
                else if (ev.voice == 3) wave = .72f * Mathf.Sin(phase) + .2f * Mathf.Sin(phase * 2.76f) + .08f * Mathf.Sin(phase * 5.4f);
                else wave = Mathf.Sin(phase) * Mathf.Exp(-5f * age / ev.duration);
                float value = wave * env * ev.gain;
                left[i] += value * panL;
                right[i] += value * panR;
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(wavPath));
        using (var stream = new FileStream(wavPath, FileMode.Create, FileAccess.Write))
        using (var writer = new BinaryWriter(stream))
        {
            int dataBytes = frameCount * 4;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + dataBytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1);
            writer.Write((short)2); writer.Write(sampleRate); writer.Write(sampleRate * 4); writer.Write((short)4); writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(dataBytes);
            float peak = 0f;
            for (int i = 0; i < frameCount; i++) peak = Mathf.Max(peak, Mathf.Abs(left[i]), Mathf.Abs(right[i]));
            float scale = peak > .88f ? .88f / peak : 1f;
            for (int i = 0; i < frameCount; i++)
            {
                float fade = Mathf.Min(1f, i / (float)sampleRate * 1.5f, (frameCount - 1 - i) / (float)sampleRate * 2f);
                short l = (short)(Mathf.Clamp(left[i] * scale * fade, -1f, 1f) * 32767f);
                short r = (short)(Mathf.Clamp(right[i] * scale * fade, -1f, 1f) * 32767f);
                writer.Write(l); writer.Write(r);
            }
        }

        AssetDatabase.ImportAsset(wavPath, ImportAssetOptions.ForceSynchronousImport);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wavPath);
        if (clip == null) return "WAV was rendered, but Unity did not import it as an AudioClip.";
        SceneManager.SetActiveScene(lobby);
        var oldSource = GameObject.Find("Lobby_BGM_Wavward_Instrumental");
        if (oldSource != null) UnityEngine.Object.DestroyImmediate(oldSource);
        var sourceObject = new GameObject("Lobby_BGM_Wavward_Instrumental");
        SceneManager.MoveGameObjectToScene(sourceObject, lobby);
        var source = sourceObject.AddComponent<AudioSource>();
        source.clip = clip; source.loop = true; source.playOnAwake = true;
        source.spatialBlend = 0f; source.volume = .38f;
        source.outputAudioMixerGroup = null;
        EditorSceneManager.MarkSceneDirty(lobby);
        EditorSceneManager.SaveScene(lobby);
        AssetDatabase.SaveAssets();
        return $"Created and attached a {seconds + 2f:0}s instrumental BGM loop ({events.Count} synthesized note events) to Lobby.";
    }
}

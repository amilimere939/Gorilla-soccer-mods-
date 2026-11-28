using System;
using System.Collections.Generic;
using System.IO;
using GorillaLib;
using Il2CppDissonance;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

[assembly: MelonInfo(typeof(SoundboardMod), "Soundboard", "1.5", "me")]

// Adds a SOUNDBOARD tab to the GorillaLib menu.
public class SoundboardMod : MelonMod
{
    private AudioSource _speaker;
    private ModPage _page;
    private string _dir, _soundId = "";

    // "Late" so that GorillaLib has already set up its menu.
    public override void OnLateInitializeMelon()
    {
        string dir = Path.Combine(MelonEnvironment.UserDataDirectory, "Sounds");
        ColorTab.Init();
        CosmeticsTab.Init();
        SkinsTab.Init();
        HolidayTab.Init();
        FunTab.Init();
        BallTab.Init();
        AvatarTab.Init();
        GraphicsTab.Init();
        EffectsTab.Init(HarmonyInstance);
        Directory.CreateDirectory(dir);
        _dir = dir;
        LoggerInstance.Msg("Put .wav files in " + dir);

        _page = ModPage.Create("SOUNDBOARD", new Color(0.5f, 0.2f, 0.9f));
        _page.Button("STOP", () => { VoiceInject.Stop(); if (_speaker != null) _speaker.Stop(); }, null);
        _page.Slider("VOLUME", 0.7f, 0.1f, 0.1f, 1f, v => VoiceInject.Volume = v, null);

        // Pitch is in semitones: 12 = one octave up, -12 = one octave down.
        _page.Slider("VOICE PITCH", 0f, 1f, -12f, 12f, v => VoiceInject.VoicePitch = Ratio(v), null);
        _page.Slider("SOUND PITCH", 0f, 1f, -12f, 12f, v => VoiceInject.ClipPitch = Ratio(v), null);
        _page.String("SOUND ID", "", v => _soundId = v, 32, null);
        _page.Button("PLAY ID", PlayId, null);

        foreach (string file in Directory.GetFiles(dir, "*.wav"))
        {
            string path = file;
            _page.Button(Path.GetFileNameWithoutExtension(path), () => Play(path), null);
        }
    }

    private static float Ratio(float semitones) => MathF.Pow(2f, semitones / 12f);

    // A sound's ID is its file name without ".wav" (capitals don't matter).
    private void PlayId()
    {
        foreach (string file in Directory.GetFiles(_dir, "*.wav"))
        {
            if (string.Equals(Path.GetFileNameWithoutExtension(file), _soundId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                Play(file);
                return;
            }
        }
        _page.Popup("SOUNDBOARD", "No sound with ID " + _soundId);
    }

    // Keeps your mic transmitting while a song plays, then restores the old setting.
    private readonly List<(VoiceBroadcastTrigger trigger, CommActivationMode mode)> _held = new();
    private float _playUntil;

    public override void OnLateUpdate()
    {
        CosmeticsTab.Update();
        HolidayTab.Update();
        FunTab.Update();
        BallTab.Update();
        AvatarTab.Update();
        GraphicsTab.Update();
        EffectsTab.Update();
    }

    public override void OnUpdate()
    {
        ColorTab.Update();
        SkinsTab.Update();

        // The time limit stops the mic staying open if audio frames stop arriving.
        bool playing = VoiceInject.IsPlaying && Time.unscaledTime < _playUntil;
        if (playing && _held.Count == 0)
        {
            foreach (var trigger in UnityEngine.Object.FindObjectsOfType<VoiceBroadcastTrigger>())
            {
                _held.Add((trigger, trigger.Mode));
                trigger.Mode = CommActivationMode.Open;
            }
        }
        else if (!playing && _held.Count > 0)
        {
            foreach (var (trigger, mode) in _held)
                if (trigger != null) trigger.Mode = mode;
            _held.Clear();
        }
    }

    private void Play(string path)
    {
        try
        {
            float[] samples = LoadWav(path, out int rate);
            VoiceInject.Play(samples, rate);   // others hear it
            _playUntil = Time.unscaledTime + samples.Length / (float)rate / VoiceInject.ClipPitch + 0.5f;
            PlayForMe(samples, rate);          // you hear it
            LoggerInstance.Msg($"Playing. Voice hook seen: {VoiceInject.HookSeen}");
        }
        catch (Exception e) { LoggerInstance.Error(e.ToString()); }
    }

    private void PlayForMe(float[] samples, int rate)
    {
        if (_speaker == null)
        {
            var go = new GameObject("SoundboardSpeaker");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _speaker = go.AddComponent<AudioSource>();
            _speaker.spatialBlend = 0f;
        }
        var clip = AudioClip.Create("sb", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        _speaker.Stop();
        _speaker.clip = clip;
        _speaker.pitch = VoiceInject.ClipPitch;
        _speaker.volume = VoiceInject.Volume;
        _speaker.Play();
    }

    // Reads 16-bit PCM WAV and returns mono samples.
    private static float[] LoadWav(string path, out int rate)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        r.ReadBytes(12); // RIFF header
        int channels = 0, bits = 0, format = 0;
        rate = 0;
        while (r.BaseStream.Position + 8 <= r.BaseStream.Length)
        {
            string id = new string(r.ReadChars(4));
            int size = r.ReadInt32();
            long next = r.BaseStream.Position + size + (size & 1);
            if (id == "fmt ")
            {
                format = r.ReadInt16();
                channels = r.ReadInt16();
                rate = r.ReadInt32();
                r.ReadBytes(6);
                bits = r.ReadInt16();
            }
            else if (id == "data")
            {
                if (format != 1 || bits != 16 || channels < 1)
                    throw new Exception("Use a 16-bit PCM WAV file: " + path);
                var result = new float[size / (2 * channels)];
                for (int i = 0; i < result.Length; i++)
                {
                    float sum = 0;
                    for (int c = 0; c < channels; c++) sum += r.ReadInt16() / 32768f;
                    result[i] = sum / channels;
                }
                return result;
            }
            r.BaseStream.Position = next;
        }
        throw new Exception("No audio data in " + path);
    }
}

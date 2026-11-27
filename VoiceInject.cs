using System;
using HarmonyLib;
using Il2CppDissonance.Audio.Capture;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

// Mixes a clip into your outgoing Dissonance voice, after noise suppression.
// Call VoiceInject.Play(samples, sampleRate) with mono samples in -1..1.
public static class VoiceInject
{
    private static readonly object Gate = new object();
    private static float[] _clip;
    private static int _clipRate;
    private static double _pos;

    public static float Volume = 0.7f;
    public static float ClipPitch = 1f;   // 1 = normal, 2 = one octave up
    public static float VoicePitch = 1f;  // same scale, for your mic
    private static readonly float[] _ring = new float[8192];
    private static int _write;
    private static double _phase;
    public static bool IsPlaying { get { lock (Gate) return _clip != null; } }
    public static bool HookSeen; // true once Dissonance has sent a frame through the patch

    public static void Play(float[] monoSamples, int sampleRate)
    {
        lock (Gate) { _clip = monoSamples; _clipRate = sampleRate; _pos = 0; }
    }

    public static void Stop()
    {
        lock (Gate) { _clip = null; }
    }

    // Delay-line pitch shifter: two read points sweep a 40 ms window and crossfade.
    private static void ShiftVoice(Il2CppStructArray<float> frame, int rate)
    {
        float ratio = VoicePitch;
        if (rate <= 0) return;
        double window = Math.Min(rate * 0.04, _ring.Length - 2);
        for (int i = 0; i < frame.Length; i++)
        {
            _ring[_write] = frame[i];
            if (Math.Abs(ratio - 1f) > 0.001f)
            {
                double other = (_phase + 0.5) % 1.0;
                double gain = Math.Sin(Math.PI * _phase);
                gain *= gain;
                frame[i] = (float)(Read(_phase * window) * gain + Read(other * window) * (1 - gain));
                _phase = (_phase + (1 - ratio) / window + 1.0) % 1.0;
            }
            _write = (_write + 1) % _ring.Length;
        }
    }

    private static float Read(double delay)
    {
        double pos = (_write - delay + _ring.Length) % _ring.Length;
        int a = (int)pos;
        float t = (float)(pos - a);
        return _ring[a % _ring.Length] * (1 - t) + _ring[(a + 1) % _ring.Length] * t;
    }

    // Runs on Dissonance's audio thread: no Unity API calls in here.
    internal static void Mix(Il2CppStructArray<float> frame, int outputRate)
    {
        HookSeen = true;
        ShiftVoice(frame, outputRate);
        lock (Gate)
        {
            if (_clip == null || outputRate <= 0) return;
            double step = (double)_clipRate / outputRate * ClipPitch;
            for (int i = 0; i < frame.Length; i++)
            {
                int n = (int)_pos;
                if (n >= _clip.Length) { _clip = null; return; }
                frame[i] = Math.Clamp(frame[i] + _clip[n] * Volume, -1f, 1f);
                _pos += step;
            }
        }
    }
}

[HarmonyPatch(typeof(BasePreprocessingPipeline), "SendSamplesToSubscribers")]
internal static class SendSamplesPatch
{
    private static void Prefix(BasePreprocessingPipeline __instance, Il2CppStructArray<float> __0)
    {
        VoiceInject.Mix(__0, __instance.OutputFormat.SampleRate);
    }
}

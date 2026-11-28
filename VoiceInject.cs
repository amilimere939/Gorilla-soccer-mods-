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
    public static int Effect;             // 0 none, 1 robot, 2 echo, 3 radio, 4 underwater, 5 8-bit, 6 megaphone, 7 cave, 8 wobble, 9 bad mic
    private static readonly Random _noise = new Random();
    private static int _cutLeft;
    private static float _held;
    private static int _holdCount;
    private static readonly float[] _echo = new float[48000];
    private static int _echoPos;
    private static double _tone;
    private static float _low, _lower;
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

    private static void ApplyEffect(Il2CppStructArray<float> frame, int rate)
    {
        int effect = Effect;
        if (effect == 0 || rate <= 0) return;
        // quarter-second echo, or a shorter bouncy one for the cave
        int delay = Math.Min(effect == 7 ? rate / 9 : rate / 4, _echo.Length - 1);
        for (int i = 0; i < frame.Length; i++)
        {
            float x = frame[i];
            if (effect == 1) // robot: multiply by a steady tone
            {
                _tone = (_tone + 60.0 / rate) % 1.0;
                x *= (float)Math.Sin(2 * Math.PI * _tone) * 1.4f;
            }
            else if (effect == 2) // echo with fading repeats
            {
                if (_echoPos >= delay) _echoPos = 0;
                x += _echo[_echoPos] * 0.45f;
                _echo[_echoPos++] = x;
            }
            else if (effect == 3) // radio: keep the middle of the voice and roughen it
            {
                _low += (x - _low) * 0.35f;
                _lower += (_low - _lower) * 0.05f;
                x = (float)Math.Tanh((_low - _lower) * 3f) * 0.7f;
            }
            else if (effect == 4) // underwater: muffled with bubbling volume
            {
                _tone = (_tone + 9.0 / rate) % 1.0;
                _low += (x - _low) * 0.07f;
                x = _low * (1.2f + 0.6f * (float)Math.Sin(2 * Math.PI * _tone));
            }
            else if (effect == 5) // 8-bit: fewer samples and fewer volume steps
            {
                if (_holdCount++ >= rate / 6000) { _holdCount = 0; _held = (float)Math.Round(x * 16f) / 16f; }
                x = _held;
            }
            else if (effect == 6) // megaphone: thin and gritty, with limited loudness
            {
                _low += (x - _low) * 0.12f;
                x = Math.Clamp((x - _low) * 4f, -0.5f, 0.5f);
            }
            else if (effect == 7) // cave: many repeats that die away
            {
                if (_echoPos >= delay) _echoPos = 0;
                float tail = _echo[_echoPos];
                _echo[_echoPos++] = x + tail * 0.65f;
                x = x * 0.8f + tail * 0.4f;
            }
            else if (effect == 8) // wobble: volume pulses
            {
                _tone = (_tone + 6.0 / rate) % 1.0;
                x *= 0.65f + 0.35f * (float)Math.Sin(2 * Math.PI * _tone);
            }
            else if (effect == 9) // bad mic: grit, crackles and short cut-outs
            {
                x = (float)Math.Round(Math.Clamp(x * 3f, -0.45f, 0.45f) * 20f) / 20f;
                // Crackle only while you are making sound, and keep it quiet.
                if (Math.Abs(x) > 0.02f && _noise.NextDouble() < 0.008) x += (float)(_noise.NextDouble() - 0.5) * 0.5f;
                if (_cutLeft == 0 && _noise.NextDouble() < 2.0 / rate) _cutLeft = rate / 20;
                if (_cutLeft > 0) { _cutLeft--; x = 0f; }
            }
            frame[i] = Math.Clamp(x, -1f, 1f);
        }
    }

    // Runs on Dissonance's audio thread: no Unity API calls in here.
    internal static void Mix(Il2CppStructArray<float> frame, int outputRate)
    {
        HookSeen = true;
        ShiftVoice(frame, outputRate);
        ApplyEffect(frame, outputRate);
        lock (Gate)
        {
            if (_clip == null || outputRate <= 0) return;
            double step = (double)_clipRate / outputRate * ClipPitch;
            for (int i = 0; i < frame.Length; i++)
            {
                int n = (int)_pos;
                if (n >= _clip.Length) { _clip = null; return; }
                float sound = _clip[n] * Volume;
                // Above 1, round off the peaks so the boost doesn't turn into harsh clipping.
                if (Volume > 1f) sound = (float)Math.Tanh(sound);
                frame[i] = Math.Clamp(frame[i] + sound, -1f, 1f);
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

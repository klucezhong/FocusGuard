using System.IO;
using System.Media;

namespace FocusGuard.Services;

public static class AlertSound
{
    private static readonly byte[] AlertWav = BuildToneSequenceWav(
    [
        (880.0, 140, 0.28),
        (0.0,   55,  0.0),
        (660.0, 170, 0.30),
        (0.0,   55,  0.0),
        (880.0, 260, 0.32)
    ]);

    private static readonly byte[] CompleteWav = BuildToneSequenceWav(
    [
        (523.25, 130, 0.20),
        (0.0,    35,  0.0),
        (659.25, 130, 0.20),
        (0.0,    35,  0.0),
        (783.99, 280, 0.24)
    ]);

    public static void PlayAlert(string? customWavPath = null)
    {
        Task.Run(() =>
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(customWavPath) && File.Exists(customWavPath))
                {
                    using var player = new SoundPlayer(customWavPath);
                    player.PlaySync();
                    return;
                }

                PlayWavBytes(AlertWav);
            }
            catch
            {
                try { SystemSounds.Exclamation.Play(); } catch { }
            }
        });
    }

    public static void PlayComplete()
    {
        Task.Run(() =>
        {
            try
            {
                PlayWavBytes(CompleteWav);
            }
            catch
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }
        });
    }

    private static void PlayWavBytes(byte[] wav)
    {
        using var ms = new MemoryStream(wav, writable: false);
        using var player = new SoundPlayer(ms);
        player.PlaySync();
    }

    private static byte[] BuildToneSequenceWav((double freq, int ms, double volume)[] notes)
    {
        const int sampleRate = 44100;
        const short channels = 1;
        const short bitsPerSample = 16;

        var samples = new List<short>();
        foreach (var (freq, ms, volume) in notes)
        {
            int count = (int)(sampleRate * (ms / 1000.0));
            int fadeSamples = Math.Min(count / 5, (int)(sampleRate * 0.012));

            for (int i = 0; i < count; i++)
            {
                if (freq <= 0.0 || volume <= 0.0)
                {
                    samples.Add(0);
                    continue;
                }

                double env = 1.0;
                if (fadeSamples > 0)
                {
                    if (i < fadeSamples)
                        env = (double)i / fadeSamples;
                    else if (i > count - fadeSamples)
                        env = (double)(count - i) / fadeSamples;
                }

                double t = (double)i / sampleRate;
                // Mild second harmonic gives a crisp bell-like chime instead of a harsh sine beep
                double wave = 0.80 * Math.Sin(2.0 * Math.PI * freq * t)
                            + 0.20 * Math.Sin(2.0 * Math.PI * (freq * 2.0) * t);
                double val = Math.Clamp(wave * volume * env, -1.0, 1.0);
                samples.Add((short)(val * short.MaxValue));
            }
        }

        int dataLength = samples.Count * sizeof(short);
        using var stream = new MemoryStream(44 + dataLength);
        using var bw = new BinaryWriter(stream);

        bw.Write("RIFF"u8.ToArray());
        bw.Write(36 + dataLength);
        bw.Write("WAVE"u8.ToArray());
        bw.Write("fmt "u8.ToArray());
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write(channels);
        bw.Write(sampleRate);
        bw.Write(sampleRate * channels * (bitsPerSample / 8));
        bw.Write((short)(channels * (bitsPerSample / 8)));
        bw.Write(bitsPerSample);
        bw.Write("data"u8.ToArray());
        bw.Write(dataLength);

        foreach (var s in samples)
            bw.Write(s);

        return stream.ToArray();
    }
}

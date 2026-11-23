using System;
using System.IO;
using System.Media;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public static class Sound
{
    private static readonly Random Random = new();
    private static bool _enabled = true;

    public static bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    public static void Click() => Play(Tone(520, 70, 0.20, 0.16), 0.16);
    public static void Hover() => Play(Tone(1180, 34, 0.10, 0.05), 0.05);
    public static void Success() => Play(Chord(), 0.26);
    public static void Failure() => Play(Tone(190, 180, 0.24, 0.20), 0.20);

    private static void Play(byte[] wave, double volume)
    {
        if (!_enabled) return;
        try
        {
            using var stream = new MemoryStream(wave);
            using var player = new SoundPlayer(stream);
            player.Load();
            player.Play();
        }
        catch
        {
        }
    }

    private static byte[] Chord()
    {
        var a = Tone(660, 90, 0.18, 0.18);
        var b = Tone(880, 130, 0.18, 0.16);
        return Concat(a, b);
    }

    private static byte[] Tone(int frequency, int milliseconds, double attack, double release)
    {
        const int rate = 44100;
        var samples = (int)(rate * milliseconds / 1000.0);
        var data = new byte[samples * 2];
        var phase = 0.0;
        var step = 2.0 * Math.PI * frequency / rate;

        for (var i = 0; i < samples; i++)
        {
            var t = (double)i / samples;
            var envelope = t < attack
                ? t / attack
                : Math.Max(0.0, 1.0 - (t - attack) / Math.Max(0.0001, 1.0 - attack));
            envelope *= release;
            var value = Math.Sin(phase) * envelope;
            phase += step;
            var s = (short)(value * short.MaxValue);
            data[i * 2] = (byte)(s & 0xFF);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }

        return Wrap(data, rate);
    }

    private static byte[] Concat(byte[] a, byte[] b)
    {
        var result = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, result, 0, a.Length);
        Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
        return result;
    }

    private static byte[] Wrap(byte[] pcm, int rate)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
        writer.Write(0);
        writer.Write(0);
        writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
        writer.Write(0);
        writer.Write(0);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
        writer.Write(pcm.Length);
        writer.Write(pcm);
        writer.Flush();
        return stream.ToArray();
    }

    public static int RandomBetween(int min, int max) => Random.Next(min, max);
}

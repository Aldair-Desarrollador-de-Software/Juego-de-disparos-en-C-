using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Disparos
{
    // Sonidos generados por código (sin archivos). Cada sonido tiene varios canales
    // waveOut para que se puedan superponer (disparos rápidos + explosiones a la vez).
    class Sound : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr hwo, uint uDeviceID, ref WAVEFORMATEX lpFormat,
                                              IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);
        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr hwo);
        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr hwo);

        private const uint WAVE_MAPPER = 0xFFFFFFFF;
        private const uint WHDR_INQUEUE = 0x10;

        private class Channel
        {
            public IntPtr Handle;
            public IntPtr Header;
            public IntPtr Data;
        }

        public static bool Muted;

        private Channel[] channels;
        private int headerSize = Marshal.SizeOf(typeof(WAVEHDR));
        private int flagsOffset = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");

        public Sound(byte[] pcm, int channelCount)
        {
            channels = new Channel[channelCount];
            WAVEFORMATEX fmt = new WAVEFORMATEX();
            fmt.wFormatTag = 1;
            fmt.nChannels = 1;
            fmt.nSamplesPerSec = 22050;
            fmt.wBitsPerSample = 16;
            fmt.nBlockAlign = 2;
            fmt.nAvgBytesPerSec = 22050 * 2;
            fmt.cbSize = 0;

            for (int i = 0; i < channelCount; i++)
            {
                Channel c = new Channel();
                try
                {
                    if (waveOutOpen(out c.Handle, WAVE_MAPPER, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) == 0)
                    {
                        c.Data = Marshal.AllocHGlobal(pcm.Length);
                        Marshal.Copy(pcm, 0, c.Data, pcm.Length);

                        WAVEHDR h = new WAVEHDR();
                        h.lpData = c.Data;
                        h.dwBufferLength = (uint)pcm.Length;
                        c.Header = Marshal.AllocHGlobal(headerSize);
                        Marshal.StructureToPtr(h, c.Header, false);
                        waveOutPrepareHeader(c.Handle, c.Header, headerSize);
                    }
                    else
                    {
                        c.Handle = IntPtr.Zero;
                    }
                }
                catch
                {
                    c.Handle = IntPtr.Zero;
                }
                channels[i] = c;
            }
        }

        public void Play()
        {
            if (Muted) return;
            try
            {
                for (int i = 0; i < channels.Length; i++)
                {
                    Channel c = channels[i];
                    if (c.Handle == IntPtr.Zero || c.Header == IntPtr.Zero) continue;
                    uint flags = (uint)Marshal.ReadInt32(c.Header, flagsOffset);
                    if ((flags & WHDR_INQUEUE) == 0)
                    {
                        waveOutWrite(c.Handle, c.Header, headerSize);
                        return;
                    }
                }
            }
            catch { }
        }

        public void Dispose()
        {
            try
            {
                for (int i = 0; i < channels.Length; i++)
                {
                    Channel c = channels[i];
                    if (c.Handle != IntPtr.Zero)
                    {
                        waveOutReset(c.Handle);
                        if (c.Header != IntPtr.Zero) waveOutUnprepareHeader(c.Handle, c.Header, headerSize);
                        waveOutClose(c.Handle);
                    }
                    if (c.Header != IntPtr.Zero) Marshal.FreeHGlobal(c.Header);
                    if (c.Data != IntPtr.Zero) Marshal.FreeHGlobal(c.Data);
                    c.Handle = IntPtr.Zero;
                    c.Header = IntPtr.Zero;
                    c.Data = IntPtr.Zero;
                }
            }
            catch { }
        }
    }

    static class Sfx
    {
        // Devuelve PCM de 16 bits, mono, 22050 Hz.
        // wave: 0 = cuadrada, 1 = senoidal, 2 = ruido
        public static byte[] Make(double f0, double f1, int ms, int wave, double vol)
        {
            const int sr = 22050;
            int n = sr * ms / 1000;
            MemoryStream stream = new MemoryStream();
            BinaryWriter w = new BinaryWriter(stream);

            Random rnd = new Random(7);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double f = f0 + (f1 - f0) * t;
                phase += 2 * Math.PI * f / sr;
                double s;
                if (wave == 0) s = Math.Sin(phase) >= 0 ? 1 : -1;
                else if (wave == 1) s = Math.Sin(phase);
                else s = rnd.NextDouble() * 2 - 1;
                double env = Math.Pow(1 - t, 1.6);
                if (i < 80) env *= i / 80.0;
                short v = (short)(s * env * vol * 32000);
                w.Write(v);
            }
            w.Flush();
            return stream.ToArray();
        }
    }
}

using System;
using System.Runtime.InteropServices;

namespace Sidecar
{
    public enum AUDCLNT_SHAREMODE { SHARED = 0, EXCLUSIVE = 1 }

    public static class StreamFlags
    {
        public const int CrossProcess = 0x00010000;
        public const int Loopback = 0x00020000;
        public const int EventCallback = 0x00040000;
        public const int NoPersist = 0x00080000;
        public const int AutoConvertPcm = unchecked((int)0x80000000);
    }

    public static class WasapiGuid
    {
        public static Guid IID_IAudioClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
        public static Guid IID_IAudioCaptureClient = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
        public static Guid IID_IAudioRenderClient = new Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
        public static readonly Guid SubtypePcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        public static readonly Guid SubtypeIeeeFloat = new Guid("00000003-0000-0010-8000-00aa00389b71");
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WaveFormatEx
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    public class WaveFormat
    {
        public uint SampleRate;
        public ushort Channels;
        public ushort BitsPerSample;   // container bits (16/24/32)
        public ushort ValidBits;       // 0 => use BitsPerSample
        public bool IsFloat;
        public ushort BlockAlign;

        public int BytesPerFrame { get { return BlockAlign; } }
        public int BytesPerSample { get { return BitsPerSample / 8; } } // per channel

        public static WaveFormat FromPointer(IntPtr p)
        {
            var f = new WaveFormat();
            var b = (WaveFormatEx)Marshal.PtrToStructure(p, typeof(WaveFormatEx));
            f.SampleRate = b.nSamplesPerSec;
            f.Channels = b.nChannels;
            f.BitsPerSample = b.wBitsPerSample;
            f.ValidBits = b.wBitsPerSample;
            f.BlockAlign = b.nBlockAlign;
            f.IsFloat = false;

            if (b.wFormatTag == 0xFFFE) // WAVE_FORMAT_EXTENSIBLE
            {
                ushort valid = (ushort)Marshal.ReadInt16(p, 18);
                Guid sub = (Guid)Marshal.PtrToStructure(IntPtr.Add(p, 24), typeof(Guid));
                if (sub == WasapiGuid.SubtypeIeeeFloat) f.IsFloat = true;
                if (valid > 0) f.ValidBits = valid;
            }
            else if (b.wFormatTag == 0x0003) // WAVE_FORMAT_IEEE_FLOAT
            {
                f.IsFloat = true;
            }
            return f;
        }

        public override string ToString()
        {
            return SampleRate + "Hz " + Channels + "ch " + (IsFloat ? "float" : "int") + BitsPerSample + "/" + ValidBits;
        }
    }

    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, ref Guid audioSessionGuid);
        [PreserveSig] int GetBufferSize(out uint numBufferFrames);
        [PreserveSig] int GetStreamLatency(out long hnsLatency);
        [PreserveSig] int GetCurrentPadding(out uint numPaddingFrames);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr pFormat, out IntPtr closestMatch);
        [PreserveSig] int GetMixFormat(out IntPtr ppDeviceFormat);
        [PreserveSig] int GetDevicePeriod(out long hnsDefaultDevicePeriod, out long hnsMinimumDevicePeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr eventHandle);
        [PreserveSig] int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint numFramesToRead, out int dwFlags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint numFramesRead);
        [PreserveSig] int GetNextPacketSize(out uint numFramesInNextPacket);
    }

    [Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioRenderClient
    {
        [PreserveSig] int GetBuffer(uint numFramesRequested, out IntPtr data);
        [PreserveSig] int ReleaseBuffer(uint numFramesWritten, int dwFlags);
    }
}

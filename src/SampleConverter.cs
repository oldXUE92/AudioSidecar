using System;

namespace Sidecar
{
    public static class SampleConverter
    {
        public static float Clamp(float v) { return v < -1f ? -1f : (v > 1f ? 1f : v); }

        public static int Decode(byte[] src, int srcOffset, int frames, WaveFormat fmt, float[] dst, int dstOffset)
        {
            int ch = fmt.Channels;
            int bps = fmt.BytesPerSample;
            int bpf = fmt.BytesPerFrame;

            for (int i = 0; i < frames; i++)
            {
                int fpos = srcOffset + i * bpf;
                for (int c = 0; c < ch; c++)
                {
                    int spos = fpos + c * bps;
                    float v = 0f;

                    if (fmt.IsFloat)
                    {
                        if (fmt.BitsPerSample == 32) v = BitConverter.ToSingle(src, spos);
                        else if (fmt.BitsPerSample == 64) v = (float)BitConverter.ToDouble(src, spos);
                    }
                    else if (fmt.BitsPerSample == 16)
                    {
                        v = BitConverter.ToInt16(src, spos) / 32768f;
                    }
                    else if (fmt.BitsPerSample == 32)
                    {
                        int s = BitConverter.ToInt32(src, spos);
                        if (fmt.ValidBits == 24) v = (s >> 8) / 8388608f;
                        else v = s / 2147483648f;
                    }
                    else if (fmt.BitsPerSample == 24)
                    {
                        int s = src[spos] | (src[spos + 1] << 8) | (src[spos + 2] << 16);
                        if ((s & 0x800000) != 0) s |= unchecked((int)0xFF000000);
                        v = s / 8388608f;
                    }
                    else if (fmt.BitsPerSample == 8)
                    {
                        v = (src[spos] - 128) / 128f;
                    }

                    dst[dstOffset + i * ch + c] = v;
                }
            }
            return frames * ch;
        }

        public static int Encode(float[] src, int srcOffset, int frames, WaveFormat fmt, byte[] dst, int dstOffset)
        {
            int ch = fmt.Channels;
            int bps = fmt.BytesPerSample;
            int bpf = fmt.BytesPerFrame;

            for (int i = 0; i < frames; i++)
            {
                int fpos = dstOffset + i * bpf;
                for (int c = 0; c < ch; c++)
                {
                    float v = src[srcOffset + i * ch + c];
                    int spos = fpos + c * bps;

                    if (fmt.IsFloat)
                    {
                        if (fmt.BitsPerSample == 32) Buffer.BlockCopy(BitConverter.GetBytes(v), 0, dst, spos, 4);
                        else if (fmt.BitsPerSample == 64) Buffer.BlockCopy(BitConverter.GetBytes((double)v), 0, dst, spos, 8);
                    }
                    else if (fmt.BitsPerSample == 16)
                    {
                        Buffer.BlockCopy(BitConverter.GetBytes((short)(Clamp(v) * 32767f)), 0, dst, spos, 2);
                    }
                    else if (fmt.BitsPerSample == 32 && fmt.ValidBits == 24)
                    {
                        Buffer.BlockCopy(BitConverter.GetBytes((int)(Clamp(v) * 8388607f) << 8), 0, dst, spos, 4);
                    }
                    else if (fmt.BitsPerSample == 32)
                    {
                        Buffer.BlockCopy(BitConverter.GetBytes((int)(Clamp(v) * 2147483647f)), 0, dst, spos, 4);
                    }
                    else if (fmt.BitsPerSample == 24)
                    {
                        int s = (int)(Clamp(v) * 8388607f);
                        dst[spos] = (byte)(s & 0xFF);
                        dst[spos + 1] = (byte)((s >> 8) & 0xFF);
                        dst[spos + 2] = (byte)((s >> 16) & 0xFF);
                    }
                    else if (fmt.BitsPerSample == 8)
                    {
                        dst[spos] = (byte)((int)(Clamp(v) * 127f) + 128);
                    }
                }
            }
            return frames * ch;
        }

        public static float[] ResampleLinear(float[] src, int srcFrames, int ch, uint srcRate, uint dstRate)
        {
            if (srcRate == dstRate) return src;
            int dstFrames = (int)((long)srcFrames * dstRate / srcRate);
            var dst = new float[dstFrames * ch];
            double step = (double)srcRate / dstRate;
            for (int i = 0; i < dstFrames; i++)
            {
                double pos = i * step;
                int i0 = (int)pos;
                int i1 = (i0 + 1 < srcFrames) ? (i0 + 1) : i0;
                float frac = (float)(pos - i0);
                for (int c = 0; c < ch; c++)
                {
                    float a = src[i0 * ch + c];
                    float b = src[i1 * ch + c];
                    dst[i * ch + c] = a + (b - a) * frac;
                }
            }
            return dst;
        }

        public static float[] ConvertChannels(float[] src, int frames, int srcCh, int dstCh)
        {
            if (srcCh == dstCh) return src;
            var dst = new float[frames * dstCh];
            if (srcCh == 1 && dstCh == 2)
            {
                for (int i = 0; i < frames; i++) { dst[i * 2] = src[i]; dst[i * 2 + 1] = src[i]; }
            }
            else if (srcCh == 2 && dstCh == 1)
            {
                for (int i = 0; i < frames; i++) { dst[i] = (src[i * 2] + src[i * 2 + 1]) * 0.5f; }
            }
            else
            {
                int min = srcCh < dstCh ? srcCh : dstCh;
                for (int i = 0; i < frames; i++)
                    for (int c = 0; c < min; c++) dst[i * dstCh + c] = src[i * srcCh + c];
            }
            return dst;
        }
    }
}

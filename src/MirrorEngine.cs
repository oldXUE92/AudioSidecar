using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Sidecar
{
    // Captures the default render device via WASAPI loopback (non-destructive => the
    // headphone path is untouched, 0ms added latency) and re-renders a copy to one or
    // more target devices (e.g. S/PDIF speakers for the person next to you).
    public class MirrorEngine : IDisposable
    {
        public event Action<string> Log;

        private const int CLSCTX_ALL = 0x17;
        private const int AUDCLNT_BUFFERFLAGS_SILENT = 0x1;

        public class TargetSpec
        {
            public string DeviceId;
            public volatile float Volume = 1f; // 0..1
        }

        private class Target
        {
            public TargetSpec Spec;
            public WaveFormat Format;
            public uint BufferFrames;
            public IAudioClient Client;
            public IAudioRenderClient Render;
            public FloatRingBuffer Ring;
            public Thread Thread;
            public readonly AutoResetEvent Event = new AutoResetEvent(false);
        }

        private volatile bool _running;
        private volatile bool _captureOk;
        private int _latencyMs;

        private readonly List<Target> _targets = new List<Target>();
        private readonly object _targetsLock = new object();

        private Thread _capThread;
        private readonly AutoResetEvent _capEvent = new AutoResetEvent(false);
        private readonly ManualResetEvent _captureReady = new ManualResetEvent(false);

        private IAudioClient _captureClient;
        private IAudioCaptureClient _captureService;
        private WaveFormat _srcFmt;

        public bool IsRunning { get { return _running; } }

        public bool Start(List<TargetSpec> specs, int latencyMs)
        {
            if (_running) return true;
            if (specs == null || specs.Count == 0) { Emit(Loc.T("mirror_no_target_sel")); return false; }

            _latencyMs = latencyMs > 0 ? latencyMs : 50;
            _running = true;
            _captureOk = false;
            _captureReady.Reset();

            lock (_targetsLock)
            {
                _targets.Clear();
                foreach (var s in specs) _targets.Add(new Target { Spec = s });
            }

            _capThread = new Thread(CaptureLoop) { IsBackground = true, Name = "mirror-capture" };
            _capThread.Start();

            if (!_captureReady.WaitOne(4000) || !_captureOk)
            {
                _running = false;
                Emit(Loc.T("mirror_start_failed"));
                return false;
            }

            lock (_targetsLock)
            {
                foreach (var t in _targets)
                {
                    var target = t;
                    target.Thread = new Thread(delegate() { TargetThread(target); }) { IsBackground = true, Name = "mirror-render" };
                    target.Thread.Start();
                }
            }
            Emit(Loc.T("mirror_started"));
            return true;
        }

        public void SetVolume(float vol)
        {
            lock (_targetsLock)
            {
                foreach (var t in _targets) t.Spec.Volume = vol;
            }
        }

        public void Stop()
        {
            bool wasRunning = _running;
            _running = false;
            _capEvent.Set();
            lock (_targetsLock) { foreach (var t in _targets) t.Event.Set(); }

            if (_capThread != null && _capThread.IsAlive) _capThread.Join(1500);
            lock (_targetsLock) { foreach (var t in _targets) if (t.Thread != null && t.Thread.IsAlive) t.Thread.Join(2000); }

            Cleanup();
            if (wasRunning) Emit(Loc.T("mirror_stopped"));
        }

        public void Dispose()
        {
            Stop();
            _capEvent.Dispose();
            _captureReady.Dispose();
            lock (_targetsLock) { foreach (var t in _targets) t.Event.Dispose(); }
        }

        private void Emit(string msg) { var h = Log; if (h != null) h(msg); }

        // ===== capture (source = current default device) =====

        private void CaptureLoop()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                IMMDevice dev;
                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, out dev);
                if (hr != 0 || dev == null) { Emit(Loc.T("mirror_no_default") + " 0x" + hr.ToString("X8")); _captureReady.Set(); return; }

                object o;
                Guid iid = WasapiGuid.IID_IAudioClient;
                hr = dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o);
                if (hr != 0 || o == null) { Emit(Loc.T("mirror_act_cap_fail") + " 0x" + hr.ToString("X8")); _captureReady.Set(); return; }
                _captureClient = (IAudioClient)o;

                IntPtr pFmt;
                hr = _captureClient.GetMixFormat(out pFmt);
                if (hr != 0) { Emit(Loc.T("mirror_src_fmt_fail") + " 0x" + hr.ToString("X8")); _captureReady.Set(); return; }
                _srcFmt = WaveFormat.FromPointer(pFmt);

                Guid sessionGuid = Guid.Empty;
                int flags = StreamFlags.Loopback | StreamFlags.EventCallback;
                hr = _captureClient.Initialize((int)AUDCLNT_SHAREMODE.SHARED, flags, 0, 0, pFmt, ref sessionGuid);
                Marshal.FreeCoTaskMem(pFmt);
                if (hr != 0) { Emit(Loc.T("mirror_cap_init_fail") + " 0x" + hr.ToString("X8")); _captureReady.Set(); return; }

                _captureClient.SetEventHandle(_capEvent.SafeWaitHandle.DangerousGetHandle());

                object svc;
                Guid riid = WasapiGuid.IID_IAudioCaptureClient;
                hr = _captureClient.GetService(ref riid, out svc);
                if (hr != 0 || svc == null) { Emit(Loc.T("mirror_cap_svc_fail") + " 0x" + hr.ToString("X8")); _captureReady.Set(); return; }
                _captureService = (IAudioCaptureClient)svc;

                _captureClient.Start();

                int ringSamples = (int)((long)_srcFmt.SampleRate * _srcFmt.Channels * _latencyMs * 8 / 1000);
                if (ringSamples < 4096) ringSamples = 4096;
                lock (_targetsLock) { foreach (var t in _targets) t.Ring = new FloatRingBuffer(ringSamples); }

                _captureOk = true;
                _captureReady.Set();

                while (_running)
                {
                    if (!_capEvent.WaitOne(100)) continue;
                    ReadPackets();
                }
            }
            catch (Exception ex) { Emit(Loc.T("mirror_cap_err") + ": " + ex.Message); _captureReady.Set(); }
            finally { CleanupCapture(); }
        }

        private void ReadPackets()
        {
            while (_running)
            {
                uint nextSize;
                if (_captureService.GetNextPacketSize(out nextSize) != 0) return;
                if (nextSize == 0) return;

                IntPtr data;
                uint frames;
                int flags;
                ulong devPos, qpc;
                if (_captureService.GetBuffer(out data, out frames, out flags, out devPos, out qpc) != 0) return;

                int bytes = (int)(frames * _srcFmt.BytesPerFrame);
                var pkt = new byte[bytes];
                if (data != IntPtr.Zero && (flags & AUDCLNT_BUFFERFLAGS_SILENT) == 0)
                    Marshal.Copy(data, pkt, 0, bytes);
                // silent packets stay zero-filled (keeps timing)

                var floats = new float[frames * _srcFmt.Channels];
                SampleConverter.Decode(pkt, 0, (int)frames, _srcFmt, floats, 0);

                lock (_targetsLock)
                {
                    foreach (var t in _targets)
                        if (t.Ring != null) t.Ring.Write(floats, 0, floats.Length);
                }

                _captureService.ReleaseBuffer(frames);
            }
        }

        private void CleanupCapture()
        {
            try { if (_captureClient != null) _captureClient.Stop(); } catch { }
            ReleaseCom(_captureService); _captureService = null;
            ReleaseCom(_captureClient); _captureClient = null;
        }

        // ===== per-target render (with reconnect on device loss) =====

        private void TargetThread(Target t)
        {
            while (_running)
            {
                bool ok = false;
                try { ok = InitTarget(t); }
                catch (Exception ex) { Emit(Loc.T("mirror_tgt_init_err") + ": " + ex.Message); }

                if (ok)
                {
                    while (_running)
                    {
                        if (!t.Event.WaitOne(100)) continue;
                        bool wrote;
                        try { wrote = TargetRender(t); }
                        catch (Exception ex) { Emit(Loc.T("mirror_ren_err") + ": " + ex.Message); wrote = false; }
                        if (!wrote) break;
                    }
                }

                CleanupTarget(t);
                if (!_running) break;
                Thread.Sleep(1000); // retry after device loss / failure
            }
        }

        private bool InitTarget(Target t)
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            IMMDevice dev;
            int hr = enumerator.GetDevice(t.Spec.DeviceId, out dev);
            if (hr != 0 || dev == null) { Emit(Loc.T("mirror_no_target")); return false; }

            object o;
            Guid iid = WasapiGuid.IID_IAudioClient;
            hr = dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o);
            if (hr != 0 || o == null) { Emit(Loc.T("mirror_act_ren_fail") + " 0x" + hr.ToString("X8")); return false; }
            t.Client = (IAudioClient)o;

            IntPtr pFmt;
            hr = t.Client.GetMixFormat(out pFmt);
            if (hr != 0) { Emit(Loc.T("mirror_dst_fmt_fail") + " 0x" + hr.ToString("X8")); return false; }
            t.Format = WaveFormat.FromPointer(pFmt);

            Guid sessionGuid = Guid.Empty;
            long bufDur = _latencyMs * 10000L;
            hr = t.Client.Initialize((int)AUDCLNT_SHAREMODE.SHARED, StreamFlags.EventCallback, bufDur, 0, pFmt, ref sessionGuid);
            Marshal.FreeCoTaskMem(pFmt);
            if (hr != 0) { Emit(Loc.T("mirror_ren_init_fail") + " 0x" + hr.ToString("X8")); return false; }

            t.Client.SetEventHandle(t.Event.SafeWaitHandle.DangerousGetHandle());

            hr = t.Client.GetBufferSize(out t.BufferFrames);
            if (hr != 0 || t.BufferFrames == 0) { Emit(Loc.T("mirror_buf_fail") + " 0x" + hr.ToString("X8")); return false; }

            object svc;
            Guid riid = WasapiGuid.IID_IAudioRenderClient;
            hr = t.Client.GetService(ref riid, out svc);
            if (hr != 0 || svc == null) { Emit(Loc.T("mirror_ren_svc_fail") + " 0x" + hr.ToString("X8")); return false; }
            t.Render = (IAudioRenderClient)svc;

            hr = t.Client.Start();
            if (hr != 0) { Emit(Loc.T("mirror_ren_start_fail") + " 0x" + hr.ToString("X8")); return false; }
            return true;
        }

        private bool TargetRender(Target t)
        {
            uint padding;
            if (t.Client.GetCurrentPadding(out padding) != 0) return false;
            uint avail = t.BufferFrames - padding;
            if (avail == 0) return true;

            int srcCh = _srcFmt.Channels;
            int srcFramesNeeded = (int)((long)avail * _srcFmt.SampleRate / t.Format.SampleRate);
            if (srcFramesNeeded < 0) srcFramesNeeded = 0;

            var floats = new float[srcFramesNeeded * srcCh];
            int got = t.Ring.Read(floats, 0, floats.Length);
            int gotFrames = got / srcCh;

            var resampled = SampleConverter.ResampleLinear(floats, gotFrames, srcCh, _srcFmt.SampleRate, t.Format.SampleRate);
            resampled = SampleConverter.ConvertChannels(resampled, resampled.Length / srcCh, srcCh, t.Format.Channels);

            float vol = t.Spec.Volume;
            if (vol < 0.999f)
                for (int i = 0; i < resampled.Length; i++) resampled[i] *= vol;

            int dstFrames = resampled.Length / t.Format.Channels;
            int outBytesLen = (int)(avail * t.Format.BytesPerFrame);
            var outBytes = new byte[outBytesLen]; // zero => silence padding
            if (dstFrames > 0)
            {
                int encodeFrames = dstFrames > (int)avail ? (int)avail : dstFrames;
                SampleConverter.Encode(resampled, 0, encodeFrames, t.Format, outBytes, 0);
            }

            IntPtr pData;
            if (t.Render.GetBuffer(avail, out pData) != 0) return false;
            Marshal.Copy(outBytes, 0, pData, outBytesLen);
            if (t.Render.ReleaseBuffer(avail, 0) != 0) return false;
            return true;
        }

        private void CleanupTarget(Target t)
        {
            try { if (t.Client != null) t.Client.Stop(); } catch { }
            ReleaseCom(t.Render); t.Render = null;
            ReleaseCom(t.Client); t.Client = null;
            t.Format = null;
        }

        private void Cleanup()
        {
            CleanupCapture();
            lock (_targetsLock) { foreach (var t in _targets) CleanupTarget(t); }
        }

        private static void ReleaseCom(object o)
        {
            if (o != null && Marshal.IsComObject(o))
            {
                try { Marshal.FinalReleaseComObject(o); } catch { }
            }
        }
    }

    public class FloatRingBuffer
    {
        private readonly float[] _buf;
        private int _head;
        private int _count;
        private readonly object _lock = new object();

        public FloatRingBuffer(int capacity) { _buf = new float[capacity]; }

        public void Write(float[] data, int offset, int count)
        {
            lock (_lock)
            {
                if (count > _buf.Length) { offset += count - _buf.Length; count = _buf.Length; }
                int overflow = (_count + count) - _buf.Length;
                if (overflow > 0)
                {
                    _head = (_head + overflow) % _buf.Length;
                    _count -= overflow;
                }
                int tail = (_head + _count) % _buf.Length;
                int first = Math.Min(count, _buf.Length - tail);
                Array.Copy(data, offset, _buf, tail, first);
                Array.Copy(data, offset + first, _buf, 0, count - first);
                _count += count;
            }
        }

        public int Read(float[] dest, int offset, int count)
        {
            lock (_lock)
            {
                if (count > _count) count = _count;
                if (count == 0) return 0;
                int first = Math.Min(count, _buf.Length - _head);
                Array.Copy(_buf, _head, dest, offset, first);
                Array.Copy(_buf, 0, dest, offset + first, count - first);
                _head = (_head + count) % _buf.Length;
                _count -= count;
                return count;
            }
        }
    }
}

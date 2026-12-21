using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Sidecar
{
    // Captures the default render device via WASAPI loopback (non-destructive, the
    // headphone path is untouched => 0ms added latency) and re-renders a copy to a
    // chosen target device (e.g. S/PDIF speakers for the person next to you).
    public class MirrorEngine : IDisposable
    {
        public event Action<string> Log;

        private const int CLSCTX_ALL = 0x17;
        private const int AUDCLNT_BUFFERFLAGS_SILENT = 0x1;

        private volatile bool _running;
        private volatile bool _renderOk;
        private string _targetId;

        private Thread _capThread;
        private Thread _renThread;
        private readonly AutoResetEvent _capEvent = new AutoResetEvent(false);
        private readonly AutoResetEvent _renEvent = new AutoResetEvent(false);
        private readonly ManualResetEvent _renderReady = new ManualResetEvent(false);

        private IAudioClient _captureClient;
        private IAudioClient _renderClient;
        private IAudioCaptureClient _captureService;
        private IAudioRenderClient _renderService;

        private WaveFormat _srcFmt;
        private WaveFormat _dstFmt;
        private uint _renderBufferFrames;

        private readonly ByteRingBuffer _ring = new ByteRingBuffer(256 * 1024);

        public bool IsRunning { get { return _running; } }

        public bool Start(string targetId)
        {
            if (_running) return true;
            _targetId = targetId;
            _running = true;
            _renderOk = false;
            _renderReady.Reset();

            _renThread = new Thread(RenderLoop) { IsBackground = true, Name = "mirror-render" };
            _renThread.Start();
            if (!_renderReady.WaitOne(4000) || !_renderOk)
            {
                _running = false;
                Emit("镜像启动失败");
                return false;
            }

            _capThread = new Thread(CaptureLoop) { IsBackground = true, Name = "mirror-capture" };
            _capThread.Start();
            Emit("镜像已启动");
            return true;
        }

        public void Stop()
        {
            bool wasRunning = _running;
            _running = false;
            _capEvent.Set();
            _renEvent.Set();
            if (_capThread != null && _capThread.IsAlive) _capThread.Join(1500);
            if (_renThread != null && _renThread.IsAlive) _renThread.Join(1500);
            Cleanup();
            if (wasRunning) Emit("镜像已停止");
        }

        public void Dispose()
        {
            Stop();
            _capEvent.Dispose();
            _renEvent.Dispose();
            _renderReady.Dispose();
        }

        private void Emit(string msg)
        {
            var h = Log;
            if (h != null) h(msg);
        }

        // ===== capture thread (source = current default device) =====

        private void CaptureLoop()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                IMMDevice dev;
                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, out dev);
                if (hr != 0 || dev == null) { Emit("镜像：无法获取默认输出设备 0x" + hr.ToString("X8")); return; }

                object o;
                Guid iid = WasapiGuid.IID_IAudioClient;
                hr = dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o);
                if (hr != 0 || o == null) { Emit("镜像：激活采集客户端失败 0x" + hr.ToString("X8")); return; }
                _captureClient = (IAudioClient)o;

                IntPtr pFmt;
                hr = _captureClient.GetMixFormat(out pFmt);
                if (hr != 0) { Emit("镜像：获取源格式失败 0x" + hr.ToString("X8")); return; }
                _srcFmt = WaveFormat.FromPointer(pFmt);

                Guid sessionGuid = Guid.Empty;
                int flags = StreamFlags.Loopback | StreamFlags.EventCallback;
                hr = _captureClient.Initialize((int)AUDCLNT_SHAREMODE.SHARED, flags, 0, 0, pFmt, ref sessionGuid);
                Marshal.FreeCoTaskMem(pFmt);
                if (hr != 0) { Emit("镜像：采集初始化失败 0x" + hr.ToString("X8")); return; }

                _captureClient.SetEventHandle(_capEvent.SafeWaitHandle.DangerousGetHandle());

                object svc;
                Guid riid = WasapiGuid.IID_IAudioCaptureClient;
                hr = _captureClient.GetService(ref riid, out svc);
                if (hr != 0 || svc == null) { Emit("镜像：获取采集服务失败 0x" + hr.ToString("X8")); return; }
                _captureService = (IAudioCaptureClient)svc;

                _captureClient.Start();

                while (_running)
                {
                    if (!_capEvent.WaitOne(100)) continue;
                    ReadPackets();
                }
            }
            catch (Exception ex) { Emit("镜像采集错误: " + ex.Message); }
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

                Enqueue(pkt, (int)frames);
                _captureService.ReleaseBuffer(frames);
            }
        }

        private void Enqueue(byte[] pkt, int frames)
        {
            WaveFormat dst = _dstFmt;
            if (dst == null) return;

            var floats = new float[frames * _srcFmt.Channels];
            SampleConverter.Decode(pkt, 0, frames, _srcFmt, floats, 0);

            if (_srcFmt.SampleRate != dst.SampleRate)
                floats = SampleConverter.ResampleLinear(floats, frames, _srcFmt.Channels, _srcFmt.SampleRate, dst.SampleRate);

            int outFrames = floats.Length / _srcFmt.Channels;

            if (_srcFmt.Channels != dst.Channels)
                floats = SampleConverter.ConvertChannels(floats, outFrames, _srcFmt.Channels, dst.Channels);

            var outBytes = new byte[outFrames * dst.BytesPerFrame];
            SampleConverter.Encode(floats, 0, outFrames, dst, outBytes, 0);
            _ring.Write(outBytes, 0, outBytes.Length);
        }

        private void CleanupCapture()
        {
            try { if (_captureClient != null) _captureClient.Stop(); } catch { }
            ReleaseCom(_captureService); _captureService = null;
            ReleaseCom(_captureClient); _captureClient = null;
        }

        // ===== render thread (target device) =====

        private void RenderLoop()
        {
            bool ok = false;
            try
            {
                ok = InitRender();
            }
            catch (Exception ex)
            {
                Emit("镜像渲染错误: " + ex.Message);
            }

            _renderOk = ok;
            _renderReady.Set();

            if (!ok) { CleanupRender(); return; }

            while (_running)
            {
                if (!_renEvent.WaitOne(100)) continue;
                WritePending();
            }
            CleanupRender();
        }

        private bool InitRender()
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            IMMDevice dev;
            int hr = enumerator.GetDevice(_targetId, out dev);
            if (hr != 0 || dev == null) { Emit("镜像：找不到目标设备 0x" + hr.ToString("X8")); return false; }

            object o;
            Guid iid = WasapiGuid.IID_IAudioClient;
            hr = dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o);
            if (hr != 0 || o == null) { Emit("镜像：激活渲染客户端失败 0x" + hr.ToString("X8")); return false; }
            _renderClient = (IAudioClient)o;

            IntPtr pFmt;
            hr = _renderClient.GetMixFormat(out pFmt);
            if (hr != 0) { Emit("镜像：获取目标格式失败 0x" + hr.ToString("X8")); return false; }
            _dstFmt = WaveFormat.FromPointer(pFmt);

            Guid sessionGuid = Guid.Empty;
            hr = _renderClient.Initialize((int)AUDCLNT_SHAREMODE.SHARED, StreamFlags.EventCallback, 300000, 0, pFmt, ref sessionGuid);
            Marshal.FreeCoTaskMem(pFmt);
            if (hr != 0) { Emit("镜像：渲染初始化失败 0x" + hr.ToString("X8")); return false; }

            _renderClient.SetEventHandle(_renEvent.SafeWaitHandle.DangerousGetHandle());

            hr = _renderClient.GetBufferSize(out _renderBufferFrames);
            if (hr != 0 || _renderBufferFrames == 0) { Emit("镜像：获取渲染缓冲大小失败 0x" + hr.ToString("X8")); return false; }

            object svc;
            Guid riid = WasapiGuid.IID_IAudioRenderClient;
            hr = _renderClient.GetService(ref riid, out svc);
            if (hr != 0 || svc == null) { Emit("镜像：获取渲染服务失败 0x" + hr.ToString("X8")); return false; }
            _renderService = (IAudioRenderClient)svc;

            hr = _renderClient.Start();
            if (hr != 0) { Emit("镜像：渲染启动失败 0x" + hr.ToString("X8")); return false; }
            return true;
        }

        private void WritePending()
        {
            uint padding;
            _renderClient.GetCurrentPadding(out padding);
            uint avail = _renderBufferFrames - padding;
            if (avail == 0) return;

            int bytesWanted = (int)(avail * _dstFmt.BytesPerFrame);
            var render = new byte[bytesWanted]; // zero-filled => silence on underrun
            _ring.Read(render, 0, bytesWanted);

            IntPtr pData;
            _renderService.GetBuffer(avail, out pData);
            Marshal.Copy(render, 0, pData, bytesWanted);
            _renderService.ReleaseBuffer(avail, 0);
        }

        private void CleanupRender()
        {
            try { if (_renderClient != null) _renderClient.Stop(); } catch { }
            ReleaseCom(_renderService); _renderService = null;
            ReleaseCom(_renderClient); _renderClient = null;
        }

        private void Cleanup()
        {
            CleanupCapture();
            CleanupRender();
        }

        private static void ReleaseCom(object o)
        {
            if (o != null && Marshal.IsComObject(o))
            {
                try { Marshal.FinalReleaseComObject(o); } catch { }
            }
        }
    }

    public class ByteRingBuffer
    {
        private readonly byte[] _buf;
        private int _head;
        private int _count;
        private readonly object _lock = new object();

        public ByteRingBuffer(int capacity) { _buf = new byte[capacity]; }

        public int Count { get { lock (_lock) return _count; } }

        public void Write(byte[] data, int offset, int count)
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
                Buffer.BlockCopy(data, offset, _buf, tail, first);
                Buffer.BlockCopy(data, offset + first, _buf, 0, count - first);
                _count += count;
            }
        }

        public int Read(byte[] dest, int offset, int count)
        {
            lock (_lock)
            {
                if (count > _count) count = _count;
                if (count == 0) return 0;
                int first = Math.Min(count, _buf.Length - _head);
                Buffer.BlockCopy(_buf, _head, dest, offset, first);
                Buffer.BlockCopy(_buf, 0, dest, offset + first, count - first);
                _head = (_head + count) % _buf.Length;
                _count -= count;
                return count;
            }
        }
    }
}

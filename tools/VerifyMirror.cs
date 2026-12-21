using System;
using System.Threading;

namespace Sidecar
{
    internal static class VerifyMirror
    {
        private static int Main(string[] args)
        {
            string targetId = (args.Length > 0) ? args[0] : null;
            if (string.IsNullOrEmpty(targetId))
            {
                Console.WriteLine("用法: verify_mirror <目标设备ID>");
                Console.WriteLine("可用输出设备:");
                foreach (var d in DeviceManager.GetRenderDevices())
                    Console.WriteLine("  " + d.Id + " | " + d.Name);
                return 0;
            }

            var specs = new System.Collections.Generic.List<MirrorEngine.TargetSpec>();
            specs.Add(new MirrorEngine.TargetSpec { DeviceId = targetId, Volume = 1f });

            var engine = new MirrorEngine();
            engine.Log += delegate(string m) { Console.WriteLine("[mirror] " + m); };

            bool ok = engine.Start(specs, 50);
            Console.WriteLine("Start=" + ok);
            if (ok)
            {
                Thread.Sleep(3000);
                engine.Stop();
            }
            return ok ? 0 : 1;
        }
    }
}

using System;

namespace Sidecar
{
    internal static class VerifyDevices
    {
        private static int Main()
        {
            var devices = DeviceManager.GetRenderDevices();
            foreach (var d in devices)
                Console.WriteLine(d.Id + " | " + d.Name);
            var def = DeviceManager.GetDefaultRenderDevice();
            Console.WriteLine("DEFAULT: " + (def != null ? def.Name : "(none)"));
            return 0;
        }
    }
}

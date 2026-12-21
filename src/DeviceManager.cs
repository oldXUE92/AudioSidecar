using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Sidecar
{
    public class AudioDevice
    {
        public string Id;
        public string Name;

        public override string ToString() { return Name; }
    }

    public static class DeviceManager
    {
        private const ushort VT_LPWSTR = 31;

        public static List<AudioDevice> GetRenderDevices()
        {
            var list = new List<AudioDevice>();
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            IMMDeviceCollection coll;
            if (enumerator.EnumAudioEndpoints(EDataFlow.eRender, DeviceState.Active, out coll) != 0 || coll == null)
                return list;

            uint count;
            if (coll.GetCount(out count) != 0) return list;

            for (uint i = 0; i < count; i++)
            {
                IMMDevice dev;
                if (coll.Item(i, out dev) != 0 || dev == null) continue;
                string id;
                if (dev.GetId(out id) == 0)
                {
                    var d = new AudioDevice();
                    d.Id = id;
                    d.Name = GetFriendlyName(dev, id);
                    list.Add(d);
                }
                Marshal.ReleaseComObject(dev);
            }
            Marshal.ReleaseComObject(coll);
            Marshal.ReleaseComObject(enumerator);
            return list;
        }

        public static AudioDevice GetDefaultRenderDevice()
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            IMMDevice dev;
            if (enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, out dev) != 0 || dev == null)
                return null;

            string id = "";
            dev.GetId(out id);
            var d = new AudioDevice();
            d.Id = id;
            d.Name = GetFriendlyName(dev, id);
            Marshal.ReleaseComObject(dev);
            Marshal.ReleaseComObject(enumerator);
            return d;
        }

        public static bool SetDefaultDevice(string id)
        {
            var cfg = (IPolicyConfig)new CPolicyConfigClient();
            int r1 = cfg.SetDefaultEndpoint(id, ERole.eConsole);
            int r2 = cfg.SetDefaultEndpoint(id, ERole.eMultimedia);
            int r3 = cfg.SetDefaultEndpoint(id, ERole.eCommunications);
            Marshal.ReleaseComObject(cfg);
            return r1 == 0 && r2 == 0 && r3 == 0;
        }

        private static string GetFriendlyName(IMMDevice dev, string fallback)
        {
            try
            {
                IPropertyStore store;
                if (dev.OpenPropertyStore(0, out store) != 0 || store == null)
                    return fallback;

                var key = PropertyKey.DeviceFriendlyName;
                PropVariant pv;
                string name = fallback;
                if (store.GetValue(ref key, out pv) == 0 && pv.vt == VT_LPWSTR && pv.pointerValue != IntPtr.Zero)
                {
                    name = Marshal.PtrToStringUni(pv.pointerValue);
                    NativeMethods.PropVariantClear(ref pv);
                }
                Marshal.ReleaseComObject(store);
                return string.IsNullOrEmpty(name) ? fallback : name;
            }
            catch
            {
                return fallback;
            }
        }
    }
}

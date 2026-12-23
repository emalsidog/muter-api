using MuterApi.Native;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace MuterApi.Processes
{
    internal class ProcessInspector
    {
        public static string? GetProcessPath(uint pid)
        {
            IntPtr handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);

            if (handle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var path = new StringBuilder(1024);
                uint size = (uint)path.Capacity;

                return NativeMethods.QueryFullProcessImageName(handle, 0, path, ref size) ? path.ToString() : null;
            }
            finally
            {
                NativeMethods.CloseHandle(handle);
            }
        }

        public static ProcessInfo Inspect(uint pid, float volume, bool muted)
        {
            var process = Process.GetProcessById((int)pid);
            string? processPath = ProcessInspector.GetProcessPath(pid);


            var icon = IconExtractor.FromWindow(process.ProcessName) ?? IconExtractor.FromExecutable(processPath);

            try
            {
                var module = process.MainModule;
                var info = module?.FileVersionInfo;

                return new ProcessInfo
                {
                    Id = process.Id,
                    ProcessName = process.ProcessName,
                    MainWindowTitle = process.MainWindowTitle,
                    Product = info?.ProductName,
                    Muted = muted,
                    Icon = icon,
                    Volume = volume,
                };
            }
            catch
            {
                return new ProcessInfo
                {
                    Id = process.Id,
                    ProcessName = process.ProcessName,
                    MainWindowTitle = process.MainWindowTitle,
                    Muted = muted,
                    Icon = icon,
                    Volume = volume,
                };
            }
        }
    }
}

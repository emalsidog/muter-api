using MuterApi.Native;
using System.Diagnostics;
using System.Text;

namespace MuterApi.Processes
{
    internal static class ProcessInspector
    {
        private static string? GetProcessPath(uint pid)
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

        public static ProcessInfo Inspect(uint pid, float volume, bool muted, string sessionId)
        {
            var process = Process.GetProcessById((int)pid);
            string? processPath = GetProcessPath(pid);

            var icon = IconExtractor.FromWindow(process.ProcessName) ?? IconExtractor.FromExecutable(processPath);

            FileVersionInfo? info = null;

            try
            {
                var module = process.MainModule;
                info = module?.FileVersionInfo;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }

            return new ProcessInfo
            {
                Id = process.Id,
                SessionId = sessionId,
                ProcessName = process.ProcessName,
                MainWindowTitle = process.MainWindowTitle,
                Product = info?.ProductName,
                Muted = muted,
                Icon = icon,
                Volume = volume,
            };
        }

        public static string GetActiveProcessName()
        {
            IntPtr handle = NativeMethods.GetForegroundWindow();
            _ = NativeMethods.GetWindowThreadProcessId(handle, out uint pid);

            Process process = Process.GetProcessById((int)pid);

            return process.ProcessName;
        }
    }
}

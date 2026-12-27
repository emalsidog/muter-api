using System.Diagnostics;
using System.Drawing.Imaging;
using MuterApi.Native;
using System.Collections.Concurrent;

namespace MuterApi.Processes
{
    internal static class IconExtractor
    {
        private static readonly ConcurrentDictionary<string, string?> _iconByExecutablePathCache = new();
        private static readonly ConcurrentDictionary<string, string?> _iconByProcessNameCache = new();

        public static string? FromExecutable(string? path)
        {
            if (path == null)
            {
                return null;
            }

            try
            {
                if (_iconByExecutablePathCache.TryGetValue(path, out string? cachedIcon))
                {
                    return cachedIcon;
                }

                using var icon = System.Drawing.Icon.ExtractIcon(path, 0, 32);

                if (icon == null)
                {
                    return null;
                }

                using var bmp = icon.ToBitmap();
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);

                string base64Icon = Convert.ToBase64String(ms.ToArray());

                _iconByExecutablePathCache.TryAdd(path, base64Icon);

                return base64Icon;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }

            return null;
        }

        public static string? FromWindow(string processName)
        {
            try
            {
                if (_iconByProcessNameCache.TryGetValue(processName, out string? cachedIcon))
                {
                    return cachedIcon;
                }

                Process? process = Process.GetProcessesByName(processName).FirstOrDefault((process) => process.MainWindowHandle != 0);

                if (process == null)
                {
                    return null;
                }

                IntPtr hWnd = process.MainWindowHandle;

                IntPtr hIcon = NativeMethods.SendMessage(hWnd, NativeMethods.WM_GETICON, NativeMethods.ICON_BIG, 0);

                if (hIcon == IntPtr.Zero)
                {
                    hIcon = NativeMethods.GetClassLongPtr64(hWnd, NativeMethods.GCLP_HICON);
                }

                if (hIcon != IntPtr.Zero)
                {
                    using var icon = System.Drawing.Icon.FromHandle(hIcon);
                    using var bmp = icon.ToBitmap();
                    using var ms = new MemoryStream();

                    bmp.Save(ms, ImageFormat.Png);

                    string base64Icon = Convert.ToBase64String(ms.ToArray());

                    _iconByProcessNameCache.TryAdd(processName, base64Icon);

                    return base64Icon;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }

            return null;
        }
    }
}

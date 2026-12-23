using System.Diagnostics;
using System.Drawing.Imaging;
using MuterApi.Native;

namespace MuterApi.Processes
{
    public static class IconExtractor
    {
        public static string? FromExecutable(string? path)
        {
            if (path == null)
            {
                return null;
            }

            try
            {
                using var icon = System.Drawing.Icon.ExtractIcon(path, 0, 32);

                if (icon == null)
                {
                    return null;
                }

                using var bmp = icon.ToBitmap();
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);

                return Convert.ToBase64String(ms.ToArray());
            }
            catch { }

            return null;
        }

        public static string? FromWindow(string processName)
        {
            try
            {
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
                    using (var icon = System.Drawing.Icon.FromHandle(hIcon))
                    using (var bmp = icon.ToBitmap())
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Png);
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
            }
            catch { }

            return null;
        }
    }
}

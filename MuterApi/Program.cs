using MuterApi;
using NAudio.CoreAudioApi;
using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MuterApi
{
    public class ApiResponse
    {
        required public string RequestId { get; set; }
        required public string Action { get; set; }
        required public string Status { get; set; }
        public object? Data { get; set; }
    }

    public class ProcessInfo
    {
        public int Id { get; set; }
        public string? ProcessName { get; set; }
        public string? MainWindowTitle { get; set; }
        public string? Product { get; set; }
        public bool? Muted { get; set; }
        public string? Icon { get; set; }
        public float? Volume { get; set; }
    }

    public class Command
    {
        public required string RequestId { get; set; }
        public required string Action { get; set; }
    }
}

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(ApiResponse))]
[JsonSerializable(typeof(Dictionary<string, List<ProcessInfo>>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal partial class AppJsonContext : JsonSerializerContext { }

class Program
{
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, uint pid);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint flags, StringBuilder path, ref uint size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

    [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
    private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    private static readonly string[] EXCLUDED_PROCESSES = ["TextInputHost", "Muter", "ApplicationFrameHost"];
    private const int WM_GETICON = 0x7F;
    private const int ICON_BIG = 1;
    private const int GCLP_HICON = -14;
    private static readonly object _consoleLock = new object();

    private static readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
    {
        TypeInfoResolver = AppJsonContext.Default,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    static Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        while(true)
        {
            string? input = Console.ReadLine();
            _ = Task.Run(() => HandleCommand(input));
        }
    }

    static void HandleCommand(string? input)
    {
        Command? command = ParseUserInput(input);

        if (command == null)
        {
            return;
        }

        try
        {
            if (command.Action == "GET_ACTIVE_PROCESS")
            {
                GetActiveProcess(command);
            }

            if (command.Action == "GET_PROCESSES_LIST")
            {
                GetProcessesList(command);
            }

            if (command.Action.StartsWith("MUTE_PROCESS"))
            {
                MuteProcess(command);
            }

            if (command.Action == "EXIT")
            {
                Environment.Exit(0);
            }

        }
        catch (Exception ex)
        {
            ApiResponse response = new()
            {
                RequestId = command.RequestId,
                Action = command.Action,
                Status = "FAILURE",
                Data = new Dictionary<string, string>
                {
                    ["error"] = ex.Message
                },
            };

            WriteResponse(response);
        }
    }

    static void GetActiveProcess(Command command)
    {
        IntPtr handle = GetForegroundWindow();
        _ = GetWindowThreadProcessId(handle, out uint pid);

        try
        {
            Process process = Process.GetProcessById((int)pid);

            ApiResponse response = new()
            {
                RequestId = command.RequestId,
                Action = command.Action,
                Status = "SUCCESS",
                Data = new Dictionary<string, string>
                {
                    ["processName"] = process.ProcessName
                }
            };

            WriteResponse(response);
        }
        catch (Exception error)
        {
            ApiResponse response = new()
            {
                RequestId = command.RequestId,
                Action = command.Action,
                Status = "FAILURE",
                Data = new Dictionary<string, string>
                {
                    ["error"] = error.Message
                }
            };

            WriteResponse(response);
        }
    }

    static void MuteProcess(Command command)
    {
        string targetName = command.Action["MUTE_PROCESS".Length..].Trim();
        Process[] targetNameProcesses = Process.GetProcessesByName(targetName);

        var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var sessions = device.AudioSessionManager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];

            try
            {
                uint pid = session.GetProcessID;

                if (targetNameProcesses.Any((process) => process.Id == pid))
                {
                    session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                }
            }
            catch { }
        }
        

        WriteResponse(new ApiResponse
        {
            RequestId = command.RequestId,
            Action = command.Action,
            Status = "SUCCESS",
            Data = new Dictionary<string, string>
            {
                ["message"] = $"Toggled mute for process name {targetName}"
            },
        });
    }

    static void GetProcessesList(Command command)
    {
        var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var sessions = device.AudioSessionManager.Sessions;
        var relatedProcesses = new List<ProcessInfo>();

        for (int i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];
            var sessionPid = session.GetProcessID;

            if (sessionPid == 0)
            {
                continue;
            }

            var process = Process.GetProcessById((int)sessionPid);
            string? processPath = GetProcessPath(sessionPid);


            var icon = GetIconBase64(process.ProcessName) ?? GetExeIconBase64(processPath);
            var isMuted = IsProcessMuted(process.Id);

            try
            {
                var module = process.MainModule;
                var info = module?.FileVersionInfo;

                relatedProcesses.Add(new ProcessInfo
                {
                    Id = process.Id,
                    ProcessName = process.ProcessName,
                    MainWindowTitle = process.MainWindowTitle,
                    Product = info?.ProductName,
                    Muted = isMuted,
                    Icon = icon,
                    Volume = session.SimpleAudioVolume.Volume,
                });
            }
            catch
            {
                relatedProcesses.Add(new ProcessInfo
                {
                    Id = process.Id,
                    ProcessName = process.ProcessName,
                    MainWindowTitle = process.MainWindowTitle,
                    Muted = isMuted,
                    Icon = icon,
                    Volume = session.SimpleAudioVolume.Volume,
                });
            }
        }

        ApiResponse response = new()
        {
            RequestId = command.RequestId,
            Action = command.Action,
            Status = "SUCCESS",
            Data = new Dictionary<string, List<ProcessInfo>>
            {
                ["processes"] = relatedProcesses
            },
        };

        WriteResponse(response);
    }

    private static string? GetIconBase64(string processName)
    {
        try
        {
            Process? process = Process.GetProcessesByName(processName).FirstOrDefault((process) => process.MainWindowHandle != 0);

            if (process == null)
            {
                return null;
            }

            IntPtr hWnd = process.MainWindowHandle;

            IntPtr hIcon = SendMessage(hWnd, WM_GETICON, ICON_BIG, 0);
            if (hIcon == IntPtr.Zero) hIcon = GetClassLongPtr64(hWnd, GCLP_HICON);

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

    private static string? GetExeIconBase64(string? path)
    {
        if (path == null) return null;

        try
        {
            using var icon = System.Drawing.Icon.ExtractIcon(path, 0, 32);
            if (icon == null) return null;

            using var bmp = icon.ToBitmap();
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            return Convert.ToBase64String(ms.ToArray());
        }
        catch
        {
            return null;
        }
    }

    static void WriteResponse(ApiResponse payload)
    {
        string json = JsonSerializer.Serialize(payload, jsonSerializerOptions);

        lock (_consoleLock)
        {
            Console.WriteLine(json);
            Console.Out.Flush();
        }
    }

    static Command? ParseUserInput(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Command>(input);
        }
        catch
        {
            return null;
        }
    }

    private static bool IsProcessMuted(int processId)
    {
        try
        {
            using (var enumerator = new MMDeviceEnumerator())
            using (var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
            {
                var sessions = device.AudioSessionManager.Sessions;
                for (int i = 0; i < sessions.Count; i++)
                {
                    using (var session = sessions[i])
                    {
                        if (session.GetProcessID == (uint)processId)
                        {
                            return session.SimpleAudioVolume.Mute;
                        }
                    }
                }
            }
        }
        catch
        {
            // If we can't access audio sessions, assume false or handle accordingly
        }

        return false;
    }

    private static string? GetProcessPath(uint pid)
    {
        IntPtr handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (handle == IntPtr.Zero) return null;

        try
        {
            var path = new StringBuilder(1024);
            uint size = (uint)path.Capacity;
            return QueryFullProcessImageName(handle, 0, path, ref size) ? path.ToString() : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }
}

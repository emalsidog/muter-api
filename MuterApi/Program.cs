using MuterApi;
using NAudio.CoreAudioApi;
using System;
using System.Data;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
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
                Status = "SUCCESS",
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
        string targetName = command.Action.Split(" ")[1].Trim().ToLower();

        using (var enumerator = new MMDeviceEnumerator())
        using (var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
        {
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                try
                {
                    // 1. Try the EAC-Safe Identifier check first (No process handle needed)
                    string identifier = session.GetSessionIdentifier.ToLower();

                    // We check if the process name is inside the path string
                    if (identifier.Contains("\\" + targetName + ".exe"))
                    {
                        session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                        continue; // Match found, move to next session
                    }

                    // 2. Fallback: Only if the identifier didn't match, check the PID
                    // (Useful for some system sounds or edge cases where the path is weird)
                    uint pid = session.GetProcessID;
                    if (pid != 0)
                    {
                        using (var p = Process.GetProcessById((int)pid))
                        {
                            if (p.ProcessName.Equals(targetName, StringComparison.OrdinalIgnoreCase))
                            {
                                session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                            }
                        }
                    }
                }
                catch { }
            }
        }

        WriteResponse(new ApiResponse
        {
            RequestId = command.RequestId,
            Action = command.Action,
            Status = "SUCCESS",
            Data = new Dictionary<string, string>
            {
                ["message"] = $"Toggled mute for PID {targetName}"
            },
        });
    }

    static void GetProcessesList(Command command)
    {
        var processes = Process.GetProcesses();

        var relatedProcesses = processes
            .Where(process => !string.IsNullOrWhiteSpace(process.MainWindowTitle) && !EXCLUDED_PROCESSES.Contains(process.ProcessName))
            .Select(process =>
            {
                var icon = GetIconBase64(process.MainWindowHandle);
                var isMuted = IsProcessMuted(process.Id);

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
                        Muted = isMuted,
                        Icon = icon,
                    };
                }
                catch
                {
                    return new ProcessInfo
                    {
                        Id = process.Id,
                        ProcessName = process.ProcessName,
                        MainWindowTitle = process.MainWindowTitle,
                        Muted = isMuted,
                        Icon = icon,
                    };
                }
            })
            .ToList();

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

    private static string? GetIconBase64(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return null;

        try
        {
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
}

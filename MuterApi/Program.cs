using System.Diagnostics;
using System.Text.Json;
using MuterApi.Protocol;
using MuterApi.Native;
using MuterApi.Processes;
using MuterApi.Audio;

class Program
{
    private static readonly ResponseWriter responseWriter = new();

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
            responseWriter.Failure(command, ex.Message);
        }
    }

    static void GetActiveProcess(Command command)
    {
        IntPtr handle = NativeMethods.GetForegroundWindow();
        _ = NativeMethods.GetWindowThreadProcessId(handle, out uint pid);

        try
        {
            Process process = Process.GetProcessById((int)pid);

            responseWriter.Success(command, new Dictionary<string, string>
                {
                    ["processName"] = process.ProcessName
                }
            );
        }
        catch (Exception ex)
        {
            responseWriter.Failure(command, ex.Message);
        }
    }

    static void MuteProcess(Command command)
    {
        string processName = command.Action["MUTE_PROCESS".Length..].Trim();

        AudioSessionService.ToggleMute(processName);

        responseWriter.Success(command, new Dictionary<string, string>
            {
                ["message"] = $"Toggled mute for process name {processName}"
            }
        );
    }

    static void GetProcessesList(Command command)
    {
        responseWriter.Success(command, new Dictionary<string, List<ProcessInfo>>
            {
                ["processes"] = AudioSessionService.GetSessions()
        }
        );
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
}

using MuterApi.Audio;
using MuterApi.Processes;
using MuterApi.Protocol;

namespace MuterApi.Commands
{
    internal class CommandDispatcher(ResponseWriter writer)
    {
        public void Handle(Command command)
        {
            try
            {
                object? data = command.Action switch
                {
                    "GET_ACTIVE_PROCESS" => GetActiveProcess(),
                    "GET_PROCESSES_LIST" => GetProcessesList(),
                    "MUTE_PROCESS" => MuteProcess(command),
                    _ => throw new InvalidOperationException($"Unknown action: {command.Action}")
                };

                writer.Success(command, data);
            }
            catch (Exception ex)
            {
                writer.Failure(command, ex.Message);
            }
        }

        private static Dictionary<string, string> MuteProcess(Command command)
        {

            string processName = RequireArg(command, "processName");
            AudioSessionService.ToggleMute(processName);

            return new Dictionary<string, string>
            {
                ["message"] = $"Toggled mute for process name {processName}"
            };
        }

        private static Dictionary<string, string> GetActiveProcess()
        {
            string processName = ProcessInspector.GetActiveProcessName();

            return new Dictionary<string, string>
            {
                ["processName"] = processName
            };
        }

        private static Dictionary<string, List<ProcessInfo>> GetProcessesList()
        {
            return new Dictionary<string, List<ProcessInfo>> { ["processes"] = AudioSessionService.GetSessions() };
        }

        private static string RequireArg(Command command, string key)
        {
            if (command.Args != null && command.Args.TryGetValue(key, out var value))
            {
                return value;
            }

            throw new ArgumentException($"Missing argument '{key}'");
        }
    }
}

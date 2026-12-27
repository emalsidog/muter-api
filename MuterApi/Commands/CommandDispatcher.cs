using MuterApi.Audio;
using MuterApi.Processes;
using MuterApi.Protocol;
using MuterApi.Protocol.Events;

namespace MuterApi.Commands
{
    internal class CommandDispatcher(AudioSessionWatcher watcher, ResponseWriter writer, SessionEventPublisher publisher)
    {
        public void Handle(Command command)
        {
            try
            {
                if (command.Action == "SUBSCRIBE_SESSIONS")
                {
                    publisher.Subscribe(command);
                    return;
                }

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

        private Dictionary<string, string> MuteProcess(Command command)
        {

            string processName = RequireArg(command, "processName");
            int affected = watcher.ToggleMute(processName);

            if (affected == 0)
            {
                throw new InvalidOperationException($"No audio sessions for '{processName}'");
            }

            return new Dictionary<string, string>
            {
                ["message"] = $"Toggled mute for process name {processName} (Affected: {affected})"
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

        private Dictionary<string, List<ProcessInfo>> GetProcessesList()
        {
            List<ProcessInfo> sessions = watcher.GetSessions();

            return new Dictionary<string, List<ProcessInfo>> { ["processes"] = sessions };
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

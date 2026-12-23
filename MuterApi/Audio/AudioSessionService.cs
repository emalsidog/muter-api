using MuterApi.Processes;
using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace MuterApi.Audio
{
    internal static class AudioSessionService
    {
        public static List<ProcessInfo> GetSessions()
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;

            var relatedProcesses = new List<ProcessInfo>();

            for (int i = 0; i < sessions.Count; i++)
            {
                try
                {
                    using var session = sessions[i];
                    var sessionPid = session.GetProcessID;

                    if (sessionPid == 0)
                    {
                        continue;
                    }

                    var process = ProcessInspector.Inspect(
                        sessionPid,
                        session.SimpleAudioVolume.Volume,
                        session.SimpleAudioVolume.Mute
                    );

                    relatedProcesses.Add(process);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                }
            }

            return relatedProcesses;

        }

        public static void ToggleMute(string processName)
        {
            Process[] targetNameProcesses = Process.GetProcessesByName(processName);

            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                try
                {
                    using var session = sessions[i];
                    uint pid = session.GetProcessID;

                    if (targetNameProcesses.Any((process) => process.Id == pid))
                    {
                        session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                }
            }
        }
    }
}

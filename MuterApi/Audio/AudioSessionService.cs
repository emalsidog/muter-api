using MuterApi.Processes;
using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace MuterApi.Audio
{
    internal class AudioSessionService
    {
        public static List<ProcessInfo> GetSessions()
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

                var process = ProcessInspector.Inspect(
                    sessionPid,
                    session.SimpleAudioVolume.Volume,
                    session.SimpleAudioVolume.Mute
                );

                relatedProcesses.Add(process);
            }

            return relatedProcesses;
        }

        public static void ToggleMute(string processName)
        {
            Process[] targetNameProcesses = Process.GetProcessesByName(processName);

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
        }
    }
}

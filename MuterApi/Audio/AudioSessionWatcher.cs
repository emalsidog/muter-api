using MuterApi.Processes;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Collections.Concurrent;

namespace MuterApi.Audio
{
    internal class AudioSessionWatcher
    {
        private readonly object _sync = new();
        private readonly MMDeviceEnumerator _enumerator = new();
        private MMDevice? _device;
        private AudioSessionManager? _manager;
        private readonly ConcurrentDictionary<string, TrackedSession> _store = new();

        public event Action<ProcessInfo>? SessionAdded;
        public event Action<string>? SessionRemoved;
        public event Action<ProcessInfo>? SessionUpdated;

        public void Start()
        {
            MMDevice device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            _device = device;
            _manager = device.AudioSessionManager;

            _manager.OnSessionCreated += OnSessionCreated;

            SessionCollection sessions = _manager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                Track(session);
            }
        }

        private void OnSessionCreated(object sender, IAudioSessionControl newSession)
        {
            try
            {
                AudioSessionControl session = new(newSession);
                Task.Run(() => Track(session));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }

        private void Track(AudioSessionControl session)
        {
            string? sessionId = null;
            bool added = false;

            try
            {
                sessionId = session.GetSessionInstanceIdentifier;
                uint pid = session.GetProcessID;

                if (pid == 0)
                {
                    session.Dispose();
                    return;
                }

                ProcessInfo info = ProcessInspector.Inspect(pid, session.SimpleAudioVolume.Volume, session.SimpleAudioVolume.Mute, sessionId);

                lock (_sync)
                {
                    SessionEventsHandler handler = new(this, sessionId);

                    if (!_store.TryAdd(sessionId, new TrackedSession { Control = session, Info = info, Handler = handler }))
                    {
                        session.Dispose();
                        return;
                    }

                    added = true;
                    session.RegisterEventClient(handler);
                    SessionAdded?.Invoke(info);
                }
            }
            catch (Exception ex)
            {
                if (sessionId != null && added)
                {
                    _store.TryRemove(sessionId, out _);
                }

                session.Dispose();
                Console.Error.WriteLine(ex);
            }
        }

        public void Untrack(string id)
        {
            try
            {
                TrackedSession? tracked;

                lock (_sync)
                {
                    if (!_store.TryRemove(id, out tracked))
                    {
                        return;
                    }

                    SessionRemoved?.Invoke(id);
                }

                try
                {
                    tracked.Control.UnRegisterEventClient(tracked.Handler);
                    tracked.Control.Dispose();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }

        public void UpdateSession(string id, float volume, bool isMuted)
        {
            lock (_sync)
            {
                if (!_store.TryGetValue(id, out var tracked))
                {
                    return;
                }

                if (tracked.Info.Volume == volume && tracked.Info.Muted == isMuted)
                {
                    return;
                }

                tracked.Info.Volume = volume;
                tracked.Info.Muted = isMuted;

                SessionUpdated?.Invoke(tracked.Info);
            }

        }

        public void WithSnapshot(Action<List<ProcessInfo>> action)
        {
            lock (_sync)
            {
                action(BuildSessionsList());
            }
        }

        public int ToggleMute(string processName)
        {
            List<TrackedSession> targetSessions = [];
            bool allMuted = false;

            lock (_sync)
            {
                foreach (TrackedSession tracked in _store.Values)
                {
                    if (processName.Equals(tracked.Info.ProcessName, StringComparison.OrdinalIgnoreCase))
                    {
                        targetSessions.Add(tracked);
                    }
                }

                allMuted = targetSessions.All(t => t.Info.Muted); ;
            }

            foreach (TrackedSession targetSession in targetSessions)
            {
                try
                {
                    targetSession.Control.SimpleAudioVolume.Mute = !allMuted;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                }
            }

            return targetSessions.Count;
        }

        public List<ProcessInfo> GetSessions()
        {
            lock (_sync)
            {
                return BuildSessionsList();
            }
        }

        private List<ProcessInfo> BuildSessionsList()
        {
            List<ProcessInfo> processes = [];

            foreach (TrackedSession tracked in _store.Values)
            {
                processes.Add(tracked.Info);
            }

            return processes;
        }
    }
}

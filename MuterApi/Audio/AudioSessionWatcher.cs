using MuterApi.Processes;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace MuterApi.Audio
{
    internal class AudioSessionWatcher
    {
        private readonly object _sync = new();
        private readonly MMDeviceEnumerator _enumerator = new();
        private MMDevice? _device;
        private AudioSessionManager? _manager;
        private DeviceEventsHandler? _deviceHandler;
        private readonly ConcurrentDictionary<string, TrackedSession> _store = new();
        private Timer? _cleanUpTimer;

        public event Action<ProcessInfo>? SessionAdded;
        public event Action<string>? SessionRemoved;
        public event Action<ProcessInfo>? SessionUpdated;
        public event Action? Reset;

        public void Start()
        {
            _deviceHandler = new(this);
            _enumerator.RegisterEndpointNotificationCallback(_deviceHandler);

            Init();
            StartCleanUpTimer();
        }

        public void SwitchDevice(string newDeviceId)
        {
            lock (_sync)
            {
                try
                {
                    if (newDeviceId == _device?.ID)
                    {
                        return;
                    }

                    if (_manager != null)
                    {
                        _manager.OnSessionCreated -= OnSessionCreated;
                    }

                    List<TrackedSession> oldSessions = [.. _store.Values];
                    _store.Clear();


                    foreach (var oldSession in oldSessions)
                    {
                        try
                        {
                            oldSession.Control.UnRegisterEventClient(oldSession.Handler);
                            oldSession.Control.Dispose();
                        }
                        catch (Exception ex)
                        {
                            Console.Error.WriteLine(ex);
                        }
                    }

                    _manager?.Dispose();
                    _device?.Dispose();

                    _manager = null;
                    _device = null;

                    Init();

                    Reset?.Invoke();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                }
            }
        }

        private void Init()
        {
            MMDevice device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            _device = device;
            _manager = device.AudioSessionManager;

            _manager.OnSessionCreated += OnSessionCreated;

            SessionCollection sessions = _manager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                Track(session, false);
            }
        }

        private void OnSessionCreated(object sender, IAudioSessionControl newSession)
        {
            try
            {
                AudioSessionControl session = new(newSession);
                Task.Run(() => Track(session, true));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }

        private void Track(AudioSessionControl session, bool notify)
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
                    if (_device == null || !sessionId.StartsWith(_device.ID))
                    {
                        session.Dispose();
                        return;
                    }

                    SessionEventsHandler handler = new(this, sessionId);

                    if (!_store.TryAdd(sessionId, new TrackedSession { Control = session, Info = info, Handler = handler }))
                    {
                        session.Dispose();
                        return;
                    }

                    added = true;
                    session.RegisterEventClient(handler);

                    if (notify)
                    {
                        SessionAdded?.Invoke(info);
                    }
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

                allMuted = targetSessions.All(t => t.Info.Muted);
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

        private void StartCleanUpTimer()
        {
            _cleanUpTimer = new Timer(
                callback: OnTickCleanUpTimer,
                state: null,
                dueTime: TimeSpan.FromSeconds(30),
                period: TimeSpan.FromSeconds(30)
            );
        }

        private void OnTickCleanUpTimer(object? state)
        {
            try
            {
                foreach (TrackedSession trackedSession in _store.Values)
                {
                    try
                    {
                        using Process _ = Process.GetProcessById(trackedSession.Info.Id);
                    }
                    catch (ArgumentException)
                    {
                        Untrack(trackedSession.Info.SessionId);
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine(ex);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }
    }
}

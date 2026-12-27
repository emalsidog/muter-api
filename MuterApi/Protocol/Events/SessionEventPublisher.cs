using MuterApi.Audio;
using MuterApi.Processes;

namespace MuterApi.Protocol.Events
{
    internal class SessionEventPublisher
    {
        private readonly AudioSessionWatcher _watcher;
        private readonly ResponseWriter _writer;
        private bool _subscribed = false;

        public SessionEventPublisher(AudioSessionWatcher watcher, ResponseWriter writer)
        {
            _watcher = watcher;
            _writer = writer;

            watcher.SessionAdded += OnSessionAdded;
            watcher.SessionRemoved += OnSessionRemoved;
            watcher.SessionUpdated += OnSessionUpdated;
            watcher.Reset += OnReset;
        }

        public void Subscribe(Command command)
        {
            _watcher.WithSnapshot(snapshot =>
            {
                _writer.Success(command, new Dictionary<string, List<ProcessInfo>> { ["processes"] = snapshot });
                _subscribed = true;
            });
        }

        private void OnSessionAdded(ProcessInfo info)
        {
            if (!_subscribed) return;
            _writer.WriteEvent(EventNames.SessionAdded, info);

        }

        private void OnSessionRemoved(string id)
        {
            if (!_subscribed) return;
            _writer.WriteEvent(EventNames.SessionRemoved, id);
        }

        private void OnSessionUpdated(ProcessInfo info)
        {
            if (!_subscribed) return;
            _writer.WriteEvent(EventNames.SessionUpdated, new SessionUpdate { SessionId = info.SessionId, Volume = info.Volume, Muted = info.Muted });
        }

        private void OnReset()
        {
            if (!_subscribed) return;
            _watcher.WithSnapshot(snapshot =>
            {
                _writer.WriteEvent(EventNames.SessionsReset, new Dictionary<string, List<ProcessInfo>> { ["processes"] = snapshot });
            });
        }
    }
}

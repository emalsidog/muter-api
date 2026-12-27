using NAudio.CoreAudioApi.Interfaces;

namespace MuterApi.Audio
{
    internal class SessionEventsHandler(AudioSessionWatcher watcher, string sessionId) : IAudioSessionEventsHandler
    {
        public void OnVolumeChanged(float volume, bool isMuted)
        {
            try
            {
                watcher.UpdateSession(sessionId, volume, isMuted);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }

        public void OnStateChanged(AudioSessionState state)
        {
            try
            {
                if (state == AudioSessionState.AudioSessionStateExpired)
                {
                    Task.Run(() => watcher.Untrack(sessionId));
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
        }

        public void OnSessionDisconnected(AudioSessionDisconnectReason reason)
        {
            try
            {
                Task.Run(() => watcher.Untrack(sessionId));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }

        }

        public void OnDisplayNameChanged(string displayName) { }

        public void OnIconPathChanged(string iconPath) { }

        public void OnChannelVolumeChanged(uint channelCount, IntPtr newVolumes, uint channelIndex) { }

        public void OnGroupingParamChanged(ref Guid groupingId) { }
    }
}

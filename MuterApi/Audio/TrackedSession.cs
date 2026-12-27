using NAudio.CoreAudioApi;
using MuterApi.Processes;

namespace MuterApi.Audio
{
    internal class TrackedSession
    {
        public required AudioSessionControl Control { get; set; }
        public required ProcessInfo Info { get; set; }
        public required SessionEventsHandler Handler { get; set; }
    }
}

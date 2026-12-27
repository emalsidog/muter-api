namespace MuterApi.Processes
{
    internal class ProcessInfo
    {
        public required int Id { get; set; }
        public required string SessionId { get; set; }
        public string? ProcessName { get; set; }
        public string? MainWindowTitle { get; set; }
        public string? Product { get; set; }
        public bool Muted { get; set; }
        public string? Icon { get; set; }
        public float Volume { get; set; }
    }
}

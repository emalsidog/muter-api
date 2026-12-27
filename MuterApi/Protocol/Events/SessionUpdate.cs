namespace MuterApi.Protocol.Events
{
    internal class SessionUpdate
    {
        required public string SessionId { get; set; }
        required public float Volume { get; set; }
        required public bool Muted { get; set; }
    }
}

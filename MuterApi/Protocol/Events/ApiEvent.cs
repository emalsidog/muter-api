namespace MuterApi.Protocol.Events
{
    internal class ApiEvent
    {
        required public string Event { get; set; }
        public object? Data { get; set; }
    }
}

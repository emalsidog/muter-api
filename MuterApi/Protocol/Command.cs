namespace MuterApi.Protocol
{
    internal class Command
    {
        public required string RequestId { get; set; }
        public required string Action { get; set; }
    }
}

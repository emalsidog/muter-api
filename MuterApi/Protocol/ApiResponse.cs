namespace MuterApi.Protocol
{
    internal class ApiResponse
    {
        required public string RequestId { get; set; }
        required public string Action { get; set; }
        required public string Status { get; set; }
        public object? Data { get; set; }
    }
}

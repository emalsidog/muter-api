using MuterApi.Protocol.Events;
using System.Text.Json;

namespace MuterApi.Protocol
{
    internal class ResponseWriter
    {
        private static readonly object _consoleLock = new();

        private static readonly JsonSerializerOptions jsonSerializerOptions = new()
        {
            TypeInfoResolver = AppJsonContext.Default,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = false
        };

        public void Success(Command command, object? data)
        {
            Write(new ApiResponse
            {
                RequestId = command.RequestId,
                Action = command.Action,
                Status = "SUCCESS",
                Data = data,
            });
        }

        public void Failure(Command command, string error)
        {
            Write(new ApiResponse
            {
                RequestId = command.RequestId,
                Action = command.Action,
                Status = "FAILURE",
                Data = new Dictionary<string, string>
                {
                    ["error"] = error
                },
            });
        }

        public void WriteEvent(string eventName, object? data)
        {
            Write(new ApiEvent
            {
                Event = eventName,
                Data = data,
            });
        }

        private static void Write(object payload)
        {
            string json = JsonSerializer.Serialize(payload, jsonSerializerOptions);

            lock (_consoleLock)
            {
                Console.WriteLine(json);
                Console.Out.Flush();
            }
        }
    }
}

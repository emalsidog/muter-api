using System.Text.Json;
using MuterApi.Protocol;
using MuterApi.Commands;
using MuterApi.Audio;
using MuterApi.Protocol.Events;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var writer = new ResponseWriter();
        var watcher = new AudioSessionWatcher();
        var publisher = new SessionEventPublisher(watcher, writer);
        var dispatcher = new CommandDispatcher(watcher, writer, publisher);

        watcher.Start();

        while (true)
        {
            string? input = Console.ReadLine();
            if (input == null) break;

            Command? command = ParseUserInput(input);
            if (command == null) continue;
            if (command.Action == "EXIT") Environment.Exit(0);

            _ = Task.Run(() => dispatcher.Handle(command));
        }
    }

    static Command? ParseUserInput(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Command>(input);
        }
        catch
        {
            return null;
        }
    }
}

using Microsoft.Data.SqlClient;
using TradingCompany.ConsoleDemo.Commands;

namespace TradingCompany.ConsoleDemo;

public sealed class ConsoleMenu
{
    private readonly IReadOnlyDictionary<string, IMenuCommand> _commands;

    public ConsoleMenu(IEnumerable<IMenuCommand> commands)
    {
        _commands = commands.ToDictionary(command => command.Key);
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("Warehouse manager menu");
            foreach (var command in _commands.Values)
            {
                Console.WriteLine($"{command.Key}. {command.Description}");
            }
            Console.WriteLine("0. Logout");
            Console.Write("Choose: ");
            var choice = Console.ReadLine();
            if (choice is null or "0")
            {
                Console.WriteLine("Logged out.");
                return;
            }
            if (!_commands.TryGetValue(choice, out var selected))
            {
                Console.WriteLine("Unknown menu item.");
                continue;
            }
            try
            {
                selected.Execute();
            }
            catch (EndOfStreamException)
            {
                return;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"Database error: {ex.Message}");
            }
        }
    }
}

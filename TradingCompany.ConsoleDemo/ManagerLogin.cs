using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;

namespace TradingCompany.ConsoleDemo;

public sealed class ManagerLogin(IWarehouseManagerRepository managers)
{
    public WarehouseManager? ReadManager()
    {
        while (true)
        {
            Console.WriteLine();
            Console.Write("Login as warehouse manager, or press Enter to exit: ");
            var username = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(username))
            {
                return null;
            }

            var manager = managers.GetByUsername(username.Trim());
            if (manager is not null)
            {
                Console.WriteLine($"Welcome, {manager.FullName}.");
                return manager;
            }

            Console.WriteLine("Manager was not found. Try manager1, manager2, ..., manager25.");
        }
    }
}

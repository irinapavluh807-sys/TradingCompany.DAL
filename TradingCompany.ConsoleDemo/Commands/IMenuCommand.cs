namespace TradingCompany.ConsoleDemo.Commands;

public interface IMenuCommand
{
    string Key { get; }
    string Description { get; }
    void Execute();
}

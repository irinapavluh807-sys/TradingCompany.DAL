using TradingCompany.DTO.Models;

namespace TradingCompany.DAL.Interfaces;

public interface ISupplyOrderRepository : ICrudRepository<SupplyOrder>
{
    IReadOnlyList<SupplyOrder> GetActiveOrders();
    Task<SupplyOrder?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

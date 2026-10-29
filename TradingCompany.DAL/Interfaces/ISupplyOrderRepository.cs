using TradingCompany.DTO.Models;

namespace TradingCompany.DAL.Interfaces;

public interface ISupplyOrderRepository : ICrudRepository<SupplyOrder>
{
    IReadOnlyList<SupplyOrder> GetActiveOrders();
}

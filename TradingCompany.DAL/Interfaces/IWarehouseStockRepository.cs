using TradingCompany.DTO.Models;

namespace TradingCompany.DAL.Interfaces;

public interface IWarehouseStockRepository : ICrudRepository<WarehouseStock>
{
    WarehouseStock? GetByProductId(int productId);
}

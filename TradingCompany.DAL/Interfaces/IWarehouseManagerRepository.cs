using TradingCompany.DTO.Models;

namespace TradingCompany.DAL.Interfaces;

public interface IWarehouseManagerRepository : ICrudRepository<WarehouseManager>
{
    WarehouseManager? GetByUsername(string username);
}

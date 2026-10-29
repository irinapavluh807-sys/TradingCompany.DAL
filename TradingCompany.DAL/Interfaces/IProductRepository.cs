using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;

namespace TradingCompany.DAL.Interfaces;

public interface IProductRepository : ICrudRepository<Product>
{
    IReadOnlyList<InventoryItem> SearchInventory(
        string? searchTerm,
        InventorySortField sortBy = InventorySortField.Name,
        bool descending = false);
}

using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
namespace TradingCompany.BL;
public interface ICatalogService
{
    IReadOnlyList<Product> Search(string? search);
    Product? GetById(int id);
}
public sealed class CatalogService(IProductRepository products):ICatalogService
{
    public IReadOnlyList<Product> Search(string? search)
    {
        if(search?.Length>150)throw new BusinessRuleException("Пошук: максимум 150 символів.");
        var text=search?.Trim()??"";
        return products.GetAll().Where(p=>p.Name.Contains(text,StringComparison.OrdinalIgnoreCase)||p.Sku.Contains(text,StringComparison.OrdinalIgnoreCase)).OrderBy(p=>p.Name).ToList();
    }
    public Product? GetById(int id)=>products.GetById(id);
}

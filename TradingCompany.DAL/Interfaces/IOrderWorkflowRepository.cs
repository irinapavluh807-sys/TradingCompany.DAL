using TradingCompany.DTO.Models;
namespace TradingCompany.DAL.Interfaces;

public interface IOrderWorkflowRepository
{
    int Save(SupplyOrder order, IReadOnlyList<SupplyOrderItem> lines);
    bool ChangeStatus(int orderId, int managerId, string expectedStatus, string status);
}

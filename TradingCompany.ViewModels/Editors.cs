using System.Globalization;
using TradingCompany.DTO.Models;
namespace TradingCompany.ViewModels;
public sealed class OrderEditorViewModel : ViewModelBase
{
    public int Id { get; }
    public DateTime OrderDate { get; }
    private Supplier? supplier;
    private DateTime? expectedDate = DateTime.Today.AddDays(7);
    private string notes = "", status = "Draft", expectedDateText = "";
    public Supplier? Supplier { get => supplier; set { Set(ref supplier, value); Validate(); } }
    public DateTime? ExpectedDate { get => expectedDate; set {
        Set(ref expectedDate, value);
        Set(ref expectedDateText, value?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? "", nameof(ExpectedDateText));
        Validate();
    } }
    public string ExpectedDateText { get => expectedDateText; set {
        Set(ref expectedDateText, value);
        expectedDate = DateTime.TryParseExact(value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
        Notify(nameof(ExpectedDate)); Validate();
    } }
    public string Notes { get => notes; set { Set(ref notes, value); Validate(); } }
    public string Status { get => status; set { Set(ref status, value); Validate(); } }
    public bool IsNew => Id == 0;
    public bool CanChangeStatus => !IsNew && CanEdit;
    public bool CanEdit { get; }
    public static string[] Statuses { get; } = ["Draft", "Ordered", "Shipped", "Delivered", "Cancelled"];
    public OrderEditorViewModel(SupplyOrder? order = null, Supplier? supplier = null)
    {
        CanEdit = order?.Status is not ("Delivered" or "Cancelled"); Id = order?.Id ?? 0; OrderDate = order?.OrderDate ?? DateTime.Now;
        this.supplier = supplier; expectedDate = order?.ExpectedDeliveryDate ?? DateTime.Today.AddDays(7);
        expectedDateText = expectedDate?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? "";
        notes = order?.Notes ?? ""; status = order?.Status ?? "Draft"; Validate();
    }
    public void Validate()
    {
        Error(nameof(Supplier), Supplier is null ? "Оберіть постачальника." : null);
        Error(nameof(ExpectedDate), ExpectedDate is null || ExpectedDate.Value.Date < (IsNew ? DateTime.Today : OrderDate.Date) ? "Оберіть коректну дату доставки." : null);
        Error(nameof(ExpectedDateText), ExpectedDate is null || ExpectedDate.Value.Date < (IsNew ? DateTime.Today : OrderDate.Date) ? "Введіть дату дд.мм.рррр, не раніше дати замовлення." : null);
        Error(nameof(Notes), Notes.Length > 500 ? "Максимум 500 символів." : null);
        Error(nameof(Status), !Statuses.Contains(Status) ? "Оберіть статус." : null);
        Notify(nameof(CanEdit));
    }
    public SupplyOrder ToOrder() => new() { Id = Id, SupplierId = Supplier!.Id, OrderDate = OrderDate,
        ExpectedDeliveryDate = ExpectedDate, Notes = Notes, Status = Status };
}
public sealed class ItemEditorViewModel : ViewModelBase
{
    private Product? product;
    private string quantity = "1";
    public Product? Product { get => product; set { Set(ref product, value); Validate(); } }
    public string Quantity { get => quantity; set { Set(ref quantity, value); Validate(); } }
    public int ParsedQuantity => int.Parse(Quantity, CultureInfo.CurrentCulture);
    public ItemEditorViewModel() => Validate();
    private void Validate()
    {
        Error(nameof(Product), Product is null ? "Оберіть товар." : null);
        Error(nameof(Quantity), !int.TryParse(Quantity, out var n) || n <= 0 ? "Введіть ціле додатне число." : null);
    }
}

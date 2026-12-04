using System.Collections.ObjectModel;
using System.ComponentModel;
using TradingCompany.BL;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
namespace TradingCompany.ViewModels;

public sealed class OrderCartLineViewModel : ViewModelBase
{
    public int ProductId { get; }
    public string Sku { get; }
    public string Name { get; }
    public decimal UnitPrice { get; }
    private string quantity;
    public string Quantity { get => quantity; set { Set(ref quantity, value); Validate(); Notify(nameof(Total)); } }
    public int ParsedQuantity => int.TryParse(quantity, out var n) ? n : 0;
    public decimal Total => ParsedQuantity > 0 ? UnitPrice * ParsedQuantity : 0;
    public OrderCartLineViewModel(int productId, string sku, string name, int quantity, decimal unitPrice)
    { ProductId = productId; Sku = sku; Name = name; this.quantity = quantity.ToString(); UnitPrice = unitPrice; Validate(); }
    private void Validate() => Error(nameof(Quantity), ParsedQuantity <= 0 ? "Введіть ціле додатне число." : null);
}

public sealed class OrderWorkspaceViewModel : NotificationViewModel
{
    private readonly IOrderWorkflowService service;
    private readonly IDialogService dialogs;
    private int orderId;
    private bool busy, editing, dirty;
    private OrderEditorViewModel editor = new();
    private OrderCartLineViewModel? selectedLine;
    private string managerName = "";
    public OrderEditorViewModel Editor { get => editor; private set { editor.PropertyChanged -= EditorChanged; editor = value; editor.PropertyChanged += EditorChanged; Notify(); } }
    public ItemEditorViewModel ItemEditor { get; } = new();
    public ObservableCollection<Supplier> Suppliers { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<OrderCartLineViewModel> Lines { get; } = [];
    public OrderCartLineViewModel? SelectedLine { get => selectedLine; set { Set(ref selectedLine, value); Refresh(); } }
    public bool IsBusy { get => busy; private set { Set(ref busy, value); Refresh(); } }
    public bool IsEditing { get => editing; private set { Set(ref editing, value); Refresh(); } }
    public bool CanEdit => !IsBusy && IsEditing && Editor.CanEdit;
    public bool IsViewing => !IsEditing;
    public string LinesHint => CanEditLines ? "Товари замовлення — кількість можна змінювати прямо в таблиці" : "Товари замовлення";
    public bool CanEditLines => CanEdit && Editor.Status == "Draft";
    public bool CanSelectSupplier => CanEdit && orderId == 0 && Lines.Count == 0;
    public bool CanStartEditing => !IsBusy && !IsEditing && Editor.CanEdit;
    public bool HasUnsavedChanges => dirty;
    public string Title => orderId == 0 ? "Нове замовлення" : $"Замовлення №{orderId}";
    public string ManagerName { get => managerName; private set => Set(ref managerName, value); }
    public string SupplierContact => Editor.Supplier is { } supplier ? $"{supplier.ContactName} · {supplier.Phone} · {supplier.Email}" : "";
    public string StatusName => OrderStatusOption.NameFor(Editor.Status);
    public decimal Total => Lines.Sum(line => line.Total);
    public int LineCount => Lines.Count;
    public Task ProductsTask { get; private set; } = Task.CompletedTask;
    public AsyncRelayCommand InitializeCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand AddLineCommand { get; }
    public RelayCommand RemoveLineCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand CloseCommand { get; }
    public event Action? RequestClose;
    public event Action<int>? Saved;
    public OrderWorkspaceViewModel(IOrderWorkflowService service, IDialogService dialogs, int orderId = 0, string managerName = "")
    {
        this.service = service; this.dialogs = dialogs; this.orderId = orderId; this.managerName = managerName;
        editing = orderId == 0;
        InitializeCommand = new(() => Run(Initialize), () => !IsBusy);
        SaveCommand = new(async () => {
            Editor.Validate();
            if (Editor.HasErrors || Lines.Any(l => l.HasErrors)) return;
            if (Lines.Count == 0) { ShowError("Додайте хоча б один товар перед збереженням замовлення."); return; }
            var requests = Lines.Select(l => new OrderLineRequest(l.ProductId, l.ParsedQuantity)).ToList();
            var supplierId = Editor.Supplier!.Id; var date = Editor.ExpectedDate!.Value; var notes = Editor.Notes;
            await Run(async () => {
                var id = await Task.Run(() => service.Save(this.orderId, supplierId, date, notes, requests));
                this.orderId = id; dirty = false;
                await Initialize(); IsEditing = false;
                ShowSuccess($"Замовлення №{id} збережено разом з усіма товарами."); Saved?.Invoke(id);
            });
        }, () => CanEdit && !Editor.HasErrors && Lines.Count > 0 && Lines.All(l => !l.HasErrors));
        AddLineCommand = new(() => {
            var product = ItemEditor.Product!; var count = ItemEditor.ParsedQuantity;
            var existing = Lines.FirstOrDefault(l => l.ProductId == product.Id);
            if (existing is not null)
            {
                if (existing.ParsedQuantity > int.MaxValue - count) { ShowError("Завелика кількість товару."); return; }
                existing.Quantity = (existing.ParsedQuantity + count).ToString();
            }
            else AddLine(new(product.Id, product.Sku, product.Name, count, product.UnitPrice));
            dirty = true; Refresh(); ShowSuccess("Товар додано до списку. Збережіть замовлення, коли додасте всі позиції.");
        }, () => CanEditLines && !ItemEditor.HasErrors);
        RemoveLineCommand = new(() => { var line = SelectedLine!; line.PropertyChanged -= LineChanged; Lines.Remove(line); dirty = true; Refresh(); }, () => CanEditLines && SelectedLine != null);
        EditCommand = new(() => { IsEditing = true; ClearMessage(); }, () => CanStartEditing);
        CloseCommand = new(() => RequestClose?.Invoke(), () => !IsBusy);
        editor.PropertyChanged += EditorChanged;
        ItemEditor.PropertyChanged += (_, _) => Refresh();
    }
    public bool CanClose() => !IsBusy && (!dirty || dialogs.Confirm("Закрити вікно без збереження змін?"));
    private async Task Initialize()
    {
        var suppliers = await Task.Run(service.Suppliers);
        Suppliers.Clear(); foreach (var supplier in suppliers.Where(s => orderId != 0 || s.IsActive)) Suppliers.Add(supplier);
        if (orderId != 0)
        {
            var details = await Task.Run(() => service.Details(orderId));
            Editor = new(details.Order, Suppliers.FirstOrDefault(s => s.Id == details.Supplier.Id));
            ManagerName = details.ManagerName;
            foreach (var line in Lines) line.PropertyChanged -= LineChanged;
            Lines.Clear(); foreach (var line in details.Lines) AddLine(new(line.ProductId, line.Sku, line.Name, line.Quantity, line.UnitPrice));
            var products = await Task.Run(() => service.Products(details.Supplier.Id));
            Products.Clear(); foreach (var product in products) Products.Add(product);
        }
        dirty = false; Notify(nameof(Title)); Refresh();
    }
    private void AddLine(OrderCartLineViewModel line) { Lines.Add(line); line.PropertyChanged += LineChanged; }
    private void LineChanged(object? sender, PropertyChangedEventArgs e) { dirty = true; Refresh(); }
    private void EditorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (IsBusy) return;
        if (e.PropertyName is nameof(Editor.Supplier) or nameof(Editor.ExpectedDateText) or nameof(Editor.Notes)) dirty = true;
        if (e.PropertyName == nameof(Editor.Supplier)) ProductsTask = LoadProducts();
        Refresh();
    }
    private Task LoadProducts() => Run(async () => {
        var id = Editor.Supplier?.Id;
        ItemEditor.Product = null; Products.Clear();
        if (id.HasValue) { var products = await Task.Run(() => service.Products(id.Value)); foreach (var product in products) Products.Add(product); }
    });
    private async Task Run(Func<Task> action)
    {
        IsBusy = true; ClearMessage();
        try { await action(); }
        catch (BusinessRuleException ex) { ShowError(ex.Message); }
        catch (Exception) { ShowError("Не вдалося виконати дію. Перевірте з'єднання з базою даних. Введені товари залишилися у формі; спробуйте ще раз."); }
        finally { IsBusy = false; }
    }
    private void Refresh()
    {
        Notify(nameof(CanEdit)); Notify(nameof(CanEditLines)); Notify(nameof(CanSelectSupplier)); Notify(nameof(CanStartEditing));
        Notify(nameof(IsViewing)); Notify(nameof(LinesHint));
        Notify(nameof(Total)); Notify(nameof(LineCount)); Notify(nameof(SupplierContact)); Notify(nameof(StatusName));
        SaveCommand?.Refresh(); AddLineCommand?.Refresh(); RemoveLineCommand?.Refresh(); EditCommand?.Refresh(); CloseCommand?.Refresh();
    }
}

public sealed record OrderStatusOption(string Value, string Name)
{
    public static string NameFor(string status) => status switch { "Draft" => "Чернетка", "Ordered" => "Замовлено", "Shipped" => "Відправлено", "Delivered" => "Доставлено", "Cancelled" => "Скасовано", _ => status };
}
public sealed class OrderStatusViewModel : NotificationViewModel
{
    private bool busy;
    private OrderStatusOption? selected;
    public string Title { get; }
    public string CurrentStatus { get; }
    public IReadOnlyList<OrderStatusOption> Options { get; }
    public OrderStatusOption? Selected { get => selected; set { Set(ref selected, value); SaveCommand.Refresh(); } }
    public bool IsBusy { get => busy; private set { Set(ref busy, value); Notify(nameof(CanEdit)); SaveCommand.Refresh(); CloseCommand.Refresh(); } }
    public bool CanEdit => !IsBusy;
    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand CloseCommand { get; }
    public event Action? RequestClose;
    public OrderStatusViewModel(IOrderWorkflowService service, IDialogService dialogs, SupplyOrder order)
    {
        Title = $"Змінити статус замовлення №{order.Id}"; CurrentStatus = OrderStatusOption.NameFor(order.Status);
        var statuses = order.Status switch { "Draft" => new[] { "Ordered", "Cancelled" }, "Ordered" => new[] { "Shipped", "Delivered", "Cancelled" }, "Shipped" => new[] { "Delivered", "Cancelled" }, _ => Array.Empty<string>() };
        Options = statuses.Select(s => new OrderStatusOption(s, OrderStatusOption.NameFor(s))).ToList();
        SaveCommand = new(async () => {
            var target = Selected!;
            if (target.Value is "Delivered" or "Cancelled" && !dialogs.Confirm($"Позначити замовлення як «{target.Name}»? Після цього його не можна буде редагувати.")) return;
            IsBusy = true; ClearMessage();
            var saved = false;
            try { await Task.Run(() => service.ChangeStatus(order.Id, target.Value)); saved = true; }
            catch (BusinessRuleException ex) { ShowError(ex.Message); }
            catch (Exception) { ShowError("Не вдалося змінити статус. Оновіть список і спробуйте ще раз."); }
            finally { IsBusy = false; }
            if (saved) RequestClose?.Invoke();
        }, () => !IsBusy && Selected != null);
        CloseCommand = new(() => RequestClose?.Invoke(), () => !IsBusy);
    }
}

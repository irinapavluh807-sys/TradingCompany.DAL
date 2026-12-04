using System.Collections.ObjectModel;
using System.ComponentModel;
using TradingCompany.BL;
using TradingCompany.DTO.Models;
using TradingCompany.DTO.Dtos;
namespace TradingCompany.ViewModels;
public sealed class MainViewModel : NotificationViewModel
{
    private readonly IWarehouseService service;
    private readonly IDialogService dialogs;
    private bool busy, activeOnly = true, descending;
    private string search = "";
    private InventorySortField sort = InventorySortField.Name;
    private SupplyOrder? selectedOrder;
    private SupplyOrderItem? selectedItem;
    private OrderEditorViewModel editor = new();
    private ItemEditorViewModel itemEditor = new();
    public string UserName { get; }
    public ObservableCollection<InventoryItem> Inventory { get; } = [];
    public ObservableCollection<SupplyOrder> Orders { get; } = [];
    public ObservableCollection<OrderSummary> OrderSummaries { get; } = [];
    private OrderSummary? selectedSummary;
    public OrderSummary? SelectedSummary { get => selectedSummary; set { Set(ref selectedSummary, value); SelectedOrder = value?.Order; } }
    public ObservableCollection<SupplyOrderItem> Items { get; } = [];
    public ObservableCollection<Supplier> Suppliers { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public InventorySortField[] SortFields { get; } = Enum.GetValues<InventorySortField>();
    public bool IsBusy { get => busy; private set { Set(ref busy, value); Notify(nameof(CanEdit)); RefreshCommands(); } }
    public bool CanEdit => !IsBusy;
    public string Search { get => search; set { Set(ref search, value); Error(nameof(Search), value.Length > 150 ? "Максимум 150 символів." : null); RefreshCommands(); } }
    public InventorySortField Sort { get => sort; set => Set(ref sort, value); }
    public bool Descending { get => descending; set => Set(ref descending, value); }
    public bool ActiveOnly { get => activeOnly; set => Set(ref activeOnly, value); }
    public SupplyOrder? SelectedOrder { get => selectedOrder; set { if (Set(ref selectedOrder, value)) RefreshCommands(); } }
    public SupplyOrderItem? SelectedItem { get => selectedItem; set { Set(ref selectedItem, value); RefreshCommands(); } }
    public OrderEditorViewModel Editor { get => editor; private set { editor.PropertyChanged -= EditorChanged; editor = value; editor.PropertyChanged += EditorChanged; Notify(); RefreshCommands(); } }
    public ItemEditorViewModel ItemEditor { get => itemEditor; private set { itemEditor.PropertyChanged -= ItemChanged; itemEditor = value; itemEditor.PropertyChanged += ItemChanged; Notify(); RefreshCommands(); } }
    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand EditOrderCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand AddItemCommand { get; }
    public AsyncRelayCommand RemoveItemCommand { get; }
    public AsyncRelayCommand DeleteOrderCommand { get; }
    public RelayCommand NewOrderCommand { get; }
    public RelayCommand LogoutCommand { get; }
    public RelayCommand ViewOrderCommand { get; }
    public RelayCommand ChangeStatusCommand { get; }
    public event Action? NewOrderRequested;
    public event Action<int>? OrderDetailsRequested;
    public event Action<SupplyOrder>? StatusChangeRequested;
    public event Action? LoggedOut;
    public MainViewModel(IWarehouseService service, IUserSession session, IAuthService auth, IDialogService dialogs)
    {
        this.service = service; this.dialogs = dialogs;
        UserName = session.Current?.Name ?? "";
        LoadCommand = new(() => Run(Load), () => CanEdit);
        SearchCommand = new(() => Run(() => service.Inventory(Search, Sort, Descending), rows => Replace(Inventory, rows)), () => CanEdit && !HasErrors);
        NewOrderCommand = new(() => { Editor = new(); Items.Clear(); Products.Clear(); ItemEditor = new(); SelectedOrder = null; ClearMessage(); NewOrderRequested?.Invoke(); }, () => CanEdit);
        ViewOrderCommand = new(() => OrderDetailsRequested?.Invoke(SelectedOrder!.Id), () => CanEdit && SelectedOrder != null);
        ChangeStatusCommand = new(() => StatusChangeRequested?.Invoke(SelectedOrder!), () => CanEdit && SelectedOrder?.Status is "Draft" or "Ordered" or "Shipped");
        EditOrderCommand = new(() => Run(() => {
            var order = SelectedOrder!;
            var supplier = Suppliers.FirstOrDefault(s => s.Id == order.SupplierId);
            return (order, supplier, items: service.Items(order.Id), products: service.Products(order.SupplierId));
        }, data => { Editor = new(data.order, data.supplier); Replace(Items, data.items); Replace(Products, data.products); ItemEditor = new(); }), () => CanEdit && SelectedOrder != null);
        SaveCommand = new(async () => {
            Editor.Validate(); if (Editor.HasErrors) return;
            var model = Editor.ToOrder();
            var saved = false;
            await Run(() => {
                var id = model.Id;
                if (id == 0) id = service.CreateOrder(model.SupplierId, model.ExpectedDeliveryDate!.Value, model.Notes);
                else service.SaveOrder(model);
                return id;
            }, id => {
                model.Id = id;
                // A newly created order always starts as a draft.
                if (Editor.IsNew) model.Status = "Draft";
                Editor = new(model, Editor.Supplier); saved = true;
            });
            if (!saved) return;
            await Run(async () => {
                await Load();
                var rows = await Task.Run(() => service.Products(model.SupplierId));
                Replace(Products, rows);
                Message = $"Замовлення №{model.Id} збережено.";
            });
        }, () => CanEdit && !Editor.HasErrors && Editor.CanEdit);
        AddItemCommand = new(async () => {
            var id = Editor.Id; var product = ItemEditor.Product!.Id; var quantity = ItemEditor.ParsedQuantity;
            if (Items.Any(item => item.ProductId == product))
            {
                ShowError("Цей товар уже є в замовленні. Оберіть інший товар або видаліть наявну позицію й додайте її з потрібною кількістю.");
                return;
            }
            await Run(() => { service.AddItem(id, product, quantity); return service.Items(id); }, rows => { Replace(Items, rows); Message = "Позицію додано."; });
        }, () => CanEdit && Editor.Id > 0 && Editor.Status == "Draft" && !ItemEditor.HasErrors);
        RemoveItemCommand = new(async () => { if (!dialogs.Confirm("Видалити обрану позицію?")) return;
            var id = Editor.Id; var itemId = SelectedItem!.Id;
            await Run(() => { service.RemoveItem(id, itemId); return service.Items(id); }, rows => Replace(Items, rows));
        }, () => CanEdit && Editor.Id > 0 && Editor.Status == "Draft" && SelectedItem != null);
        DeleteOrderCommand = new(async () => { if (!dialogs.Confirm("Видалити чернетку з усіма позиціями?")) return;
            var deleted = false; var id = SelectedOrder!.Id;
            await Run(() => { service.DeleteOrder(id); return true; }, success => deleted = success);
            if (deleted) { NewOrderCommand.Execute(null); await LoadCommand.ExecuteAsync(); Message = "Чернетку видалено."; }
        }, () => CanEdit && SelectedOrder?.Status == "Draft");
        LogoutCommand = new(() => { auth.Logout(); LoggedOut?.Invoke(); }, () => CanEdit);
        editor.PropertyChanged += EditorChanged; itemEditor.PropertyChanged += ItemChanged;
    }
    private void EditorChanged(object? sender, PropertyChangedEventArgs e) => RefreshCommands();
    private void ItemChanged(object? sender, PropertyChangedEventArgs e) => RefreshCommands();
    private async Task Load()
    {
        var data = await Task.Run(() => (inventory: service.Inventory(Search.Length <= 150 ? Search : "", Sort, Descending), orders: service.Orders(ActiveOnly), suppliers: service.Suppliers()));
        var supplierId = Editor.Supplier?.Id;
        Replace(Inventory, data.inventory); Replace(Orders, data.orders); Replace(Suppliers, data.suppliers);
        Replace(OrderSummaries, data.orders.Select(o => new OrderSummary(o, data.suppliers.FirstOrDefault(s => s.Id == o.SupplierId)?.Name ?? $"Постачальник №{o.SupplierId}")));
        if (supplierId is not null) Editor.Supplier = Suppliers.FirstOrDefault(s => s.Id == supplierId);
    }
    private async Task Run(Func<Task> action)
    {
        IsBusy = true; ClearMessage();
        try { await action(); } catch (BusinessRuleException ex) { ShowError(ex.Message); }
        catch (Exception) { ShowError("Помилка доступу до даних. Перевірте з'єднання з SQL Server і повторіть операцію. Введені дані збережено."); }
        finally { IsBusy = false; }
    }
    private Task Run(Action action) => Run(async () => await Task.Run(action));
    private Task Run<T>(Func<T> action, Action<T> apply) => Run(async () => apply(await Task.Run(action)));
    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values) { target.Clear(); foreach (var v in values) target.Add(v); }
    private void RefreshCommands()
    {
        LoadCommand?.Refresh(); SearchCommand?.Refresh(); EditOrderCommand?.Refresh(); SaveCommand?.Refresh(); AddItemCommand?.Refresh();
        RemoveItemCommand?.Refresh(); DeleteOrderCommand?.Refresh(); NewOrderCommand?.Refresh(); LogoutCommand?.Refresh();
        ViewOrderCommand?.Refresh(); ChangeStatusCommand?.Refresh();
    }
}

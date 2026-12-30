using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public partial class ProductsViewModel(IProductService products, IDialogService dialogs) : PageViewModel
{
    private List<Product> _all = [];

    public override string Title => "Products";
    public override string Glyph => "\uE7B8";

    public ObservableCollection<Product> Items { get; } = [];

    [ObservableProperty] private string _searchText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private Product? _selected;

    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Enter a SKU.")]
    private string _sku = "";

    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Enter a name.")]
    private string _name = "";

    [ObservableProperty, NotifyDataErrorInfo, DecimalText(10_000_000, ErrorMessage = "Enter a price, such as 249.50.")]
    private string _price = "";

    [ObservableProperty, NotifyDataErrorInfo, WholeText(0, ErrorMessage = "Enter a whole number, 0 or more.")]
    private string _stock = "";

    [ObservableProperty, NotifyDataErrorInfo, WholeText(0, ErrorMessage = "Enter a whole number, 0 or more.")]
    private string _reorderLevel = "";

    public string FormTitle => Selected is null ? "New product" : "Edit product";

    public override async Task LoadAsync()
    {
        _all = await products.GetAllAsync();
        ApplyFilter();
        New();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedChanged(Product? value)
    {
        Sku = value?.Sku ?? "";
        Name = value?.Name ?? "";
        Price = value?.UnitPrice.ToString("0.00") ?? "";
        Stock = value?.QuantityInStock.ToString() ?? "";
        ReorderLevel = value?.ReorderLevel.ToString() ?? "";
        ClearErrors();
    }

    private void ApplyFilter()
    {
        var text = SearchText.Trim();
        Items.Clear();
        foreach (var product in _all.Where(p =>
                     p.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                     p.Sku.Contains(text, StringComparison.CurrentCultureIgnoreCase)))
            Items.Add(product);
    }

    [RelayCommand]
    private void New()
    {
        Selected = null;
        OnSelectedChanged(null); // Also clears a half-filled form when nothing was selected.
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        if (HasErrors) return;
        try
        {
            await products.SaveAsync(new()
            {
                Id = Selected?.Id ?? 0,
                Sku = Sku.Trim(),
                Name = Name.Trim(),
                UnitPrice = NumberInput.ToDecimal(Price),
                QuantityInStock = NumberInput.ToWhole(Stock),
                ReorderLevel = NumberInput.ToWhole(ReorderLevel)
            });
            await LoadAsync();
        }
        catch (BusinessRuleException ex)
        {
            dialogs.ShowError(ex.Message);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (Selected is null || !dialogs.Confirm($"Delete \"{Selected.Name}\"?")) return;
        try
        {
            await products.DeleteAsync(Selected.Id);
            await LoadAsync();
        }
        catch (BusinessRuleException ex)
        {
            dialogs.ShowError(ex.Message);
        }
    }

    private bool CanDelete() => Selected is not null;
}

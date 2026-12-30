using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public record DraftLine(Product Product, int Quantity)
{
    public decimal LineTotal => Product.UnitPrice * Quantity;
}

public partial class NewInvoiceViewModel(IProductService products, ICustomerService customers,
    IInvoiceService invoices, IDialogService dialogs, BusinessProfile business) : PageViewModel
{
    public override string Title => "New invoice";
    public override string Glyph => "\uE710";

    public event Action<int>? InvoiceCreated;

    public ObservableCollection<Customer> Customers { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<DraftLine> Lines { get; } = [];

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private Customer? _selectedCustomer;

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(AddLineCommand))]
    private Product? _selectedProduct;

    [ObservableProperty, NotifyDataErrorInfo, WholeText(1, ErrorMessage = "Enter 1 or more.")]
    [NotifyCanExecuteChangedFor(nameof(AddLineCommand))]
    private string _quantity = "1";

    [ObservableProperty, NotifyDataErrorInfo, DecimalText(100, ErrorMessage = "Enter 0 to 100.")]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyPropertyChangedFor(nameof(Tax), nameof(Total))]
    private string _taxPercent = business.DefaultTaxPercent.ToString("0.##");

    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Tax => Money.Tax(Subtotal, NumberInput.ToDecimal(TaxPercent));
    public decimal Total => Subtotal + Tax;

    /// <summary>Opening the page starts a fresh invoice.</summary>
    public override async Task LoadAsync()
    {
        var allCustomers = await customers.GetAllAsync();
        var inStock = (await products.GetAllAsync()).Where(p => p.QuantityInStock > 0).ToList();

        SelectedCustomer = null;
        SelectedProduct = null;
        Customers.Clear();
        Products.Clear();
        foreach (var customer in allCustomers) Customers.Add(customer);
        foreach (var product in inStock) Products.Add(product);

        Quantity = "1";
        TaxPercent = business.DefaultTaxPercent.ToString("0.##");
        Lines.Clear();
        LinesChanged();
    }

    [RelayCommand(CanExecute = nameof(CanAddLine))]
    private void AddLine()
    {
        var product = SelectedProduct!;
        var existing = Lines.FirstOrDefault(l => l.Product.Id == product.Id);
        var quantity = NumberInput.ToWhole(Quantity) + (existing?.Quantity ?? 0);
        if (quantity > product.QuantityInStock)
        {
            dialogs.ShowError($"Only {product.QuantityInStock} of \"{product.Name}\" in stock.");
            return;
        }

        if (existing is null) Lines.Add(new(product, quantity));
        else Lines[Lines.IndexOf(existing)] = new(product, quantity);
        SelectedProduct = null;
        Quantity = "1";
        LinesChanged();
    }

    private bool CanAddLine() => SelectedProduct is not null && !GetErrors(nameof(Quantity)).Any();

    [RelayCommand]
    private void RemoveLine(DraftLine line)
    {
        Lines.Remove(line);
        LinesChanged();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        try
        {
            var invoice = await invoices.CreateAsync(new(
                SelectedCustomer!.Id,
                DateOnly.FromDateTime(DateTime.Today),
                NumberInput.ToDecimal(TaxPercent),
                Lines.Select(l => new NewInvoiceLine(l.Product.Id, l.Quantity)).ToList()));
            InvoiceCreated?.Invoke(invoice.Id);
        }
        catch (BusinessRuleException ex)
        {
            dialogs.ShowError(ex.Message);
        }
    }

    private bool CanSave() => SelectedCustomer is not null && Lines.Count > 0 && !GetErrors(nameof(TaxPercent)).Any();

    private void LinesChanged()
    {
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Tax));
        OnPropertyChanged(nameof(Total));
        SaveCommand.NotifyCanExecuteChanged();
    }
}

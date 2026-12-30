using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public partial class DashboardViewModel(IProductService products, IInvoiceService invoices) : PageViewModel
{
    public override string Title => "Dashboard";
    public override string Glyph => "\uE80F";

    [ObservableProperty] private decimal _salesThisMonth;
    [ObservableProperty] private int _invoicesThisMonth;
    [ObservableProperty] private decimal _stockValue;
    [ObservableProperty] private bool _hasLowStock;

    public ObservableCollection<Product> LowStock { get; } = [];

    public override async Task LoadAsync()
    {
        var allProducts = await products.GetAllAsync();
        var today = DateTime.Today;
        var recent = (await invoices.GetAllAsync())
            .Where(i => i.Date.Year == today.Year && i.Date.Month == today.Month).ToList();

        SalesThisMonth = recent.Sum(i => i.Total);
        InvoicesThisMonth = recent.Count;
        StockValue = allProducts.Sum(p => p.UnitPrice * p.QuantityInStock);

        LowStock.Clear();
        foreach (var product in allProducts.Where(p => p.IsLowStock).OrderBy(p => p.QuantityInStock)) LowStock.Add(product);
        HasLowStock = LowStock.Count > 0;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;

    public MainViewModel(DashboardViewModel dashboard, ProductsViewModel products, CustomersViewModel customers,
        NewInvoiceViewModel newInvoice, InvoicesViewModel invoices, IDialogService dialogs)
    {
        _dialogs = dialogs;
        Pages = [dashboard, products, customers, newInvoice, invoices];
        newInvoice.InvoiceCreated += id =>
        {
            invoices.SelectAfterLoad(id);
            CurrentPage = invoices;
        };
        CurrentPage = dashboard;
    }

    public IReadOnlyList<PageViewModel> Pages { get; }

    [ObservableProperty]
    private PageViewModel? _currentPage;

    async partial void OnCurrentPageChanged(PageViewModel? value)
    {
        if (value is null) return;
        try
        {
            await value.LoadAsync();
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Couldn't load {value.Title}: {ex.Message}");
        }
    }
}

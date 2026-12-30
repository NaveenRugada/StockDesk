using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public partial class CustomersViewModel(ICustomerService customers, IDialogService dialogs) : PageViewModel
{
    public override string Title => "Customers";
    public override string Glyph => "\uE716";

    public ObservableCollection<Customer> Items { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private Customer? _selected;

    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Enter a name.")]
    private string _name = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [RegularExpression(@"\s*[^@\s]+@[^@\s]+\s*", ErrorMessage = "Enter a valid email, or leave this blank.")]
    private string _email = "";

    [ObservableProperty] private string _address = "";

    public string FormTitle => Selected is null ? "New customer" : "Edit customer";

    public override async Task LoadAsync()
    {
        var all = await customers.GetAllAsync();
        Items.Clear();
        foreach (var customer in all) Items.Add(customer);
        New();
    }

    partial void OnSelectedChanged(Customer? value)
    {
        Name = value?.Name ?? "";
        Email = value?.Email ?? "";
        Address = value?.Address ?? "";
        ClearErrors();
    }

    [RelayCommand]
    private void New()
    {
        Selected = null;
        OnSelectedChanged(null);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        if (HasErrors) return;
        await customers.SaveAsync(new()
        {
            Id = Selected?.Id ?? 0,
            Name = Name.Trim(),
            Email = Email.Trim(),
            Address = Address.Trim()
        });
        await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (Selected is null || !dialogs.Confirm($"Delete \"{Selected.Name}\"?")) return;
        try
        {
            await customers.DeleteAsync(Selected.Id);
            await LoadAsync();
        }
        catch (BusinessRuleException ex)
        {
            dialogs.ShowError(ex.Message);
        }
    }

    private bool CanDelete() => Selected is not null;
}

using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.ViewModels;

public partial class InvoicesViewModel(IInvoiceService invoices, IInvoicePdfExporter pdf, IDialogService dialogs) : PageViewModel
{
    private int? _selectAfterLoad;

    public override string Title => "Invoices";
    public override string Glyph => "\uE8A5";

    public ObservableCollection<Invoice> Items { get; } = [];

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(ExportPdfCommand))]
    private Invoice? _selected;

    public void SelectAfterLoad(int invoiceId) => _selectAfterLoad = invoiceId;

    public override async Task LoadAsync()
    {
        var all = await invoices.GetAllAsync();
        Items.Clear();
        foreach (var invoice in all) Items.Add(invoice);
        Selected = Items.FirstOrDefault(i => i.Id == _selectAfterLoad) ?? Items.FirstOrDefault();
        _selectAfterLoad = null;
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private void ExportPdf()
    {
        if (dialogs.PickPdfPath($"{Selected!.Number}.pdf") is not { } path) return;
        try
        {
            pdf.Export(Selected, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            dialogs.ShowError($"Couldn't save the PDF. If it's open in another program, close it and try again.\n\n{ex.Message}");
            return;
        }
        if (dialogs.Confirm("PDF saved. Open it now?")) dialogs.OpenFile(path);
    }

    private bool CanExport() => Selected is not null;
}

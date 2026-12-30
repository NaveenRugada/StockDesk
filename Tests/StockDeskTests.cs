using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StockDesk.Data;
using StockDesk.Models;
using StockDesk.Services;
using StockDesk.ViewModels;
using Xunit;

namespace StockDesk.Tests;

/// <summary>Each test gets its own in-memory SQLite database, so real constraints and transactions apply.</summary>
public sealed class TestDatabase : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
        db.Products.AddRange(
            new() { Sku = "A", Name = "Apple", UnitPrice = 10.25m, QuantityInStock = 10, ReorderLevel = 2 },
            new() { Sku = "B", Name = "Banana", UnitPrice = 3m, QuantityInStock = 1, ReorderLevel = 2 });
        db.Customers.Add(new() { Name = "Test Customer" });
        db.SaveChanges();
    }

    public AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}

public class FakeDialogs : IDialogService
{
    public List<string> Errors { get; } = [];
    public bool Confirm(string message) => true;
    public void ShowError(string message) => Errors.Add(message);
    public string? PickPdfPath(string suggestedName) => null;
    public void OpenFile(string path) { }
}

public sealed class StockDeskTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 3, 1);
    private readonly TestDatabase _db = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly InvoiceService _invoices;
    private readonly ProductService _products;
    private readonly CustomerService _customers;

    public StockDeskTests()
    {
        _invoices = new(_db);
        _products = new(_db);
        _customers = new(_db);
    }

    public void Dispose() => _db.Dispose();

    private async Task<Product> Product(string sku) => (await _products.GetAllAsync()).Single(p => p.Sku == sku);

    [Fact]
    public async Task Creating_an_invoice_calculates_totals_and_deducts_stock()
    {
        await _invoices.CreateAsync(new(1, Day, 18m, [new(1, 3)]));

        var saved = Assert.Single(await _invoices.GetAllAsync());
        Assert.Equal(30.75m, saved.Subtotal);
        Assert.Equal(5.54m, saved.Tax); // 5.535 rounds up
        Assert.Equal(36.29m, saved.Total);
        Assert.Equal(7, (await Product("A")).QuantityInStock);
    }

    [Fact]
    public async Task Too_little_stock_saves_nothing_at_all()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _invoices.CreateAsync(new(1, Day, 0, [new(1, 3), new(2, 5)])));

        Assert.Empty(await _invoices.GetAllAsync());
        Assert.Equal(10, (await Product("A")).QuantityInStock);
    }

    [Fact]
    public async Task Repeated_lines_are_combined_before_checking_stock() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _invoices.CreateAsync(new(1, Day, 0, [new(1, 6), new(1, 6)])));

    [Fact]
    public async Task Invoice_numbers_restart_each_year()
    {
        NewInvoice Draft(int year) => new(1, new(year, 1, 1), 0, [new(1, 1)]);

        Assert.Equal("INV-2026-0001", (await _invoices.CreateAsync(Draft(2026))).Number);
        Assert.Equal("INV-2026-0002", (await _invoices.CreateAsync(Draft(2026))).Number);
        Assert.Equal("INV-2027-0001", (await _invoices.CreateAsync(Draft(2027))).Number);
    }

    [Fact]
    public async Task Changing_a_price_leaves_old_invoices_alone()
    {
        await _invoices.CreateAsync(new(1, Day, 0, [new(1, 1)]));
        var product = await Product("A");
        product.UnitPrice = 99m;
        await _products.SaveAsync(product);

        Assert.Equal(10.25m, (await _invoices.GetAllAsync()).Single().Total);
    }

    [Fact]
    public async Task Invoiced_products_and_customers_cannot_be_deleted()
    {
        await _invoices.CreateAsync(new(1, Day, 0, [new(1, 1)]));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _products.DeleteAsync(1));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _customers.DeleteAsync(1));
    }

    [Fact]
    public async Task Sku_must_be_unique_ignoring_case() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _products.SaveAsync(new() { Sku = "a", Name = "Copy" }));

    [Fact]
    public async Task Product_form_rejects_bad_numbers_and_keeps_the_saved_price()
    {
        var page = new ProductsViewModel(_products, _dialogs);
        await page.LoadAsync();
        page.Selected = page.Items.Single(p => p.Sku == "A");
        page.Price = "abc";
        await page.SaveCommand.ExecuteAsync(null);

        Assert.True(page.HasErrors);
        Assert.Equal(10.25m, (await Product("A")).UnitPrice);
    }

    [Fact]
    public async Task Product_form_saves_edits()
    {
        var page = new ProductsViewModel(_products, _dialogs);
        await page.LoadAsync();
        page.Selected = page.Items.Single(p => p.Sku == "A");
        page.Stock = "25";
        await page.SaveCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Errors);
        Assert.Equal(25, (await Product("A")).QuantityInStock);
    }

    [Fact]
    public async Task Customer_email_is_optional_but_must_be_valid()
    {
        var page = new CustomersViewModel(_customers, _dialogs);
        await page.LoadAsync();
        page.Name = "New";
        page.Email = "nope";
        await page.SaveCommand.ExecuteAsync(null);
        Assert.Single(await _customers.GetAllAsync());

        page.Email = "";
        await page.SaveCommand.ExecuteAsync(null);
        Assert.Equal(2, (await _customers.GetAllAsync()).Count);
    }

    [Fact]
    public async Task New_invoice_page_merges_lines_checks_stock_and_saves()
    {
        var page = new NewInvoiceViewModel(_products, _customers, _invoices, _dialogs, new("Shop", "", "", 10m));
        await page.LoadAsync();
        int? createdId = null;
        page.InvoiceCreated += id => createdId = id;
        Assert.False(page.SaveCommand.CanExecute(null));

        Add("4");
        Add("5");
        Add("2"); // 11 in total, but only 10 in stock
        Assert.Equal(9, Assert.Single(page.Lines).Quantity);
        Assert.Single(_dialogs.Errors);

        page.SelectedCustomer = page.Customers[0];
        page.TaxPercent = "x";
        Assert.False(page.SaveCommand.CanExecute(null));
        page.TaxPercent = "10";
        Assert.True(page.SaveCommand.CanExecute(null));
        await page.SaveCommand.ExecuteAsync(null);
        Assert.NotNull(createdId);

        void Add(string quantity)
        {
            page.SelectedProduct = page.Products.Single(p => p.Sku == "A");
            page.Quantity = quantity;
            page.AddLineCommand.Execute(null);
        }
    }

    [Fact]
    public async Task Pdf_export_writes_a_pdf_file()
    {
        await _invoices.CreateAsync(new(1, Day, 18m, [new(1, 2)]));
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
        try
        {
            new InvoicePdfExporter(new("Shop", "Street\nCity", "a@example.com", 18m))
                .Export((await _invoices.GetAllAsync()).Single(), path);
            Assert.Equal("%PDF", Encoding.ASCII.GetString(File.ReadAllBytes(path), 0, 4));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using StockDesk.Models;
using StockDesk.Services;

namespace StockDesk.Data;

/// <summary>Creates the database and adds demo data the first time the app runs.</summary>
public class DbInitializer(IDbContextFactory<AppDbContext> factory, IInvoiceService invoices)
{
    public async Task InitializeAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Database.EnsureCreatedAsync()) return;

        Product scanner = new() { Sku = "SCN-100", Name = "Barcode scanner", UnitPrice = 2499m, QuantityInStock = 14, ReorderLevel = 5 };
        Product printer = new() { Sku = "PRN-210", Name = "Label printer", UnitPrice = 8950m, QuantityInStock = 6, ReorderLevel = 3 };
        Product labels = new() { Sku = "LBL-050", Name = "Label roll (500 pcs)", UnitPrice = 320m, QuantityInStock = 60, ReorderLevel = 25 };
        db.Products.AddRange(scanner, printer, labels,
            new() { Sku = "CBL-002", Name = "USB cable, 2 m", UnitPrice = 249.50m, QuantityInStock = 4, ReorderLevel = 10 },
            new() { Sku = "STD-015", Name = "Scanner stand", UnitPrice = 699m, QuantityInStock = 2, ReorderLevel = 4 });

        Customer pharmacy = new() { Name = "Greenleaf Pharmacy", Email = "orders@greenleaf.example", Address = "4 Station Road" };
        Customer books = new() { Name = "Corner Books", Email = "hello@cornerbooks.example", Address = "27 Hill Lane" };
        db.Customers.AddRange(pharmacy, books);
        await db.SaveChangesAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        await invoices.CreateAsync(new(pharmacy.Id, today, 18m, [new(scanner.Id, 2), new(labels.Id, 10)]));
        await invoices.CreateAsync(new(books.Id, today, 18m, [new(printer.Id, 1), new(labels.Id, 5)]));
    }
}

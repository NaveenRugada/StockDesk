using Microsoft.EntityFrameworkCore;
using StockDesk.Data;
using StockDesk.Models;

namespace StockDesk.Services;

public record NewInvoiceLine(int ProductId, int Quantity);
public record NewInvoice(int CustomerId, DateOnly Date, decimal TaxPercent, IReadOnlyList<NewInvoiceLine> Lines);

public interface IInvoiceService
{
    Task<List<Invoice>> GetAllAsync();
    Task<Invoice> CreateAsync(NewInvoice draft);
}

public class InvoiceService(IDbContextFactory<AppDbContext> factory) : IInvoiceService
{
    public async Task<List<Invoice>> GetAllAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Invoices.AsNoTracking()
            .Include(i => i.Customer).Include(i => i.Lines)
            .OrderByDescending(i => i.Date).ThenByDescending(i => i.Id)
            .ToListAsync();
    }

    /// <summary>Saves the invoice and deducts stock together: either both happen or neither does.</summary>
    public async Task<Invoice> CreateAsync(NewInvoice draft)
    {
        if (draft.Lines.Count == 0) throw new BusinessRuleException("Add at least one item to the invoice.");
        if (draft.Lines.Any(l => l.Quantity <= 0)) throw new BusinessRuleException("Quantities must be at least 1.");
        if (draft.TaxPercent is < 0 or > 100) throw new BusinessRuleException("Tax must be between 0 and 100.");

        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var customer = await db.Customers.FindAsync(draft.CustomerId)
            ?? throw new BusinessRuleException("Choose a customer.");

        var invoice = new Invoice
        {
            Number = await NextNumberAsync(db, draft.Date.Year),
            Date = draft.Date,
            TaxPercent = draft.TaxPercent,
            Customer = customer
        };

        foreach (var group in draft.Lines.GroupBy(l => l.ProductId))
        {
            var quantity = group.Sum(l => l.Quantity);
            var product = await db.Products.FindAsync(group.Key)
                ?? throw new BusinessRuleException("A product on this invoice no longer exists.");
            if (product.QuantityInStock < quantity)
                throw new BusinessRuleException($"Only {product.QuantityInStock} of \"{product.Name}\" in stock.");

            product.QuantityInStock -= quantity;
            invoice.Lines.Add(new()
            {
                Product = product,
                Description = product.Name,
                UnitPrice = product.UnitPrice,
                Quantity = quantity
            });
        }

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return invoice;
    }

    private static async Task<string> NextNumberAsync(AppDbContext db, int year)
    {
        var prefix = $"INV-{year}-";
        var numbers = await db.Invoices.Where(i => i.Number.StartsWith(prefix)).Select(i => i.Number).ToListAsync();
        var last = numbers.Select(n => int.Parse(n[prefix.Length..])).DefaultIfEmpty(0).Max();
        return $"{prefix}{last + 1:0000}";
    }
}

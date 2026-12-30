using Microsoft.EntityFrameworkCore;
using StockDesk.Data;
using StockDesk.Models;

namespace StockDesk.Services;

/// <summary>A rule the user can fix. Its message is safe to show on screen.</summary>
public class BusinessRuleException(string message) : Exception(message);

public interface IProductService
{
    Task<List<Product>> GetAllAsync();
    Task SaveAsync(Product product);
    Task DeleteAsync(int id);
}

public interface ICustomerService
{
    Task<List<Customer>> GetAllAsync();
    Task SaveAsync(Customer customer);
    Task DeleteAsync(int id);
}

public class ProductService(IDbContextFactory<AppDbContext> factory) : IProductService
{
    public async Task<List<Product>> GetAllAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
    }

    public async Task SaveAsync(Product product)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Products.AnyAsync(p => p.Sku == product.Sku && p.Id != product.Id))
            throw new BusinessRuleException($"SKU \"{product.Sku}\" is already used by another product.");
        db.Products.Update(product); // Inserts when Id is 0.
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Set<InvoiceLine>().AnyAsync(l => l.ProductId == id))
            throw new BusinessRuleException("This product is on an invoice, so it can't be deleted.");
        await db.Products.Where(p => p.Id == id).ExecuteDeleteAsync();
    }
}

public class CustomerService(IDbContextFactory<AppDbContext> factory) : ICustomerService
{
    public async Task<List<Customer>> GetAllAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }

    public async Task SaveAsync(Customer customer)
    {
        await using var db = await factory.CreateDbContextAsync();
        db.Customers.Update(customer);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Invoices.AnyAsync(i => i.CustomerId == id))
            throw new BusinessRuleException("This customer has invoices, so they can't be deleted.");
        await db.Customers.Where(c => c.Id == id).ExecuteDeleteAsync();
    }
}

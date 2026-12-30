using Microsoft.EntityFrameworkCore;
using StockDesk.Models;

namespace StockDesk.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        model.Entity<Product>().Property(p => p.Sku).UseCollation("NOCASE");
        model.Entity<Invoice>().HasIndex(i => i.Number).IsUnique();

        // Products and customers that appear on an invoice must not disappear.
        model.Entity<Invoice>().HasOne(i => i.Customer).WithMany()
            .HasForeignKey(i => i.CustomerId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<InvoiceLine>().HasOne(l => l.Product).WithMany()
            .HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

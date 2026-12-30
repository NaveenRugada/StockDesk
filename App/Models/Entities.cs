namespace StockDesk.Models;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int QuantityInStock { get; set; }
    public int ReorderLevel { get; set; }

    public bool IsLowStock => QuantityInStock <= ReorderLevel;
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
}

public class Invoice
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public decimal TaxPercent { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public List<InvoiceLine> Lines { get; set; } = [];

    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Tax => Money.Tax(Subtotal, TaxPercent);
    public decimal Total => Subtotal + Tax;
}

/// <summary>Description and price are copied from the product, so later price changes never alter old invoices.</summary>
public class InvoiceLine
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Description { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

public static class Money
{
    public static decimal Tax(decimal subtotal, decimal percent) =>
        Math.Round(subtotal * percent / 100m, 2, MidpointRounding.AwayFromZero);
}

using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using StockDesk.Models;

namespace StockDesk.Services;

public interface IInvoicePdfExporter
{
    void Export(Invoice invoice, string path);
}

public class InvoicePdfExporter(BusinessProfile business) : IInvoicePdfExporter
{
    private static readonly Color Accent = Color.FromRgb(15, 98, 92);
    private static readonly Color Rule = Color.FromRgb(210, 216, 220);

    static InvoicePdfExporter() => GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    public void Export(Invoice invoice, string path)
    {
        var renderer = new PdfDocumentRenderer { Document = Build(invoice) };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(path);
    }

    private Document Build(Invoice invoice)
    {
        var document = new Document();
        document.Info.Title = $"Invoice {invoice.Number}";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial"; // PDFsharp 6.2 only finds common Windows fonts by name.
        normal.Font.Size = 10;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(2);

        var header = AddTable(section, 9, 8);
        var top = header.AddRow();
        var seller = top.Cells[0].AddParagraph(business.Name);
        seller.Format.Font.Size = 15;
        seller.Format.Font.Bold = true;
        AddLines(top.Cells[0], business.Address, business.Email);
        var title = top.Cells[1].AddParagraph("INVOICE");
        title.Format.Font.Size = 20;
        title.Format.Font.Color = Accent;
        AddLines(top.Cells[1], invoice.Number, invoice.Date.ToString("d MMMM yyyy"));
        top.Cells[1].Format.Alignment = ParagraphAlignment.Right;

        var billTo = section.AddParagraph("Bill to");
        billTo.Format.SpaceBefore = Unit.FromCentimeter(1);
        billTo.Format.Font.Color = Accent;
        var customer = section.AddParagraph(invoice.Customer.Name);
        customer.Format.Font.Bold = true;
        foreach (var line in SplitLines(invoice.Customer.Address, invoice.Customer.Email)) section.AddParagraph(line);
        section.AddParagraph().Format.SpaceAfter = Unit.FromCentimeter(0.4);

        var items = AddTable(section, 8, 2, 3.5, 3.5);
        items.TopPadding = items.BottomPadding = Unit.FromMillimeter(1.5);
        var heading = items.AddRow();
        heading.HeadingFormat = true; // Repeats on every page of a long invoice.
        heading.Shading.Color = Accent;
        heading.Format.Font.Color = Colors.White;
        heading.Format.Font.Bold = true;
        Fill(heading, "Item", "Qty", "Unit price", "Amount");
        foreach (var line in invoice.Lines)
        {
            var row = items.AddRow();
            row.Borders.Bottom.Color = Rule;
            row.Borders.Bottom.Width = 0.5;
            Fill(row, line.Description, line.Quantity.ToString("N0"), line.UnitPrice.ToString("C"), line.LineTotal.ToString("C"));
        }

        AddTotal("Subtotal", invoice.Subtotal);
        AddTotal($"Tax ({invoice.TaxPercent:0.##}%)", invoice.Tax);
        var total = AddTotal("Total", invoice.Total);
        total.Format.Font.Bold = true;
        total.Format.Font.Size = 12;

        return document;

        Row AddTotal(string label, decimal amount)
        {
            var row = items.AddRow();
            row.Cells[2].AddParagraph(label);
            row.Cells[3].AddParagraph(amount.ToString("C"));
            row.Cells[2].Format.Alignment = row.Cells[3].Format.Alignment = ParagraphAlignment.Right;
            return row;
        }
    }

    private static Table AddTable(Section section, params double[] widthsInCm)
    {
        var table = section.AddTable();
        foreach (var width in widthsInCm) table.AddColumn(Unit.FromCentimeter(width));
        return table;
    }

    private static void Fill(Row row, params string[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            row.Cells[i].AddParagraph(values[i]);
            if (i > 0) row.Cells[i].Format.Alignment = ParagraphAlignment.Right;
        }
    }

    private static void AddLines(Cell cell, params string[] values)
    {
        foreach (var line in SplitLines(values)) cell.AddParagraph(line);
    }

    private static IEnumerable<string> SplitLines(params string[] values) =>
        values.SelectMany(v => v.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
}

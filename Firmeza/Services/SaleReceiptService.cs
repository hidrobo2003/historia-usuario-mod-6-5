using System.Globalization;
using System.Text;
using Firmeza.Models;
using Microsoft.AspNetCore.Hosting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Firmeza.Services;

public class SaleReceiptService
{
    private const decimal TaxRate = 0.19m;
    private readonly IWebHostEnvironment _environment;

    public SaleReceiptService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> GenerateAsync(Sale sale, CancellationToken cancellationToken = default)
    {
        var receiptsFolder = Path.Combine(_environment.WebRootPath, "recibos");
        Directory.CreateDirectory(receiptsFolder);

        var fileName = BuildFileName(sale.Number);
        var filePath = Path.Combine(receiptsFolder, fileName);
        var bytes = CreateReceiptPdf(sale);

        await File.WriteAllBytesAsync(filePath, bytes, cancellationToken);
        return fileName;
    }

    private static byte[] CreateReceiptPdf(Sale sale)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().Text("Recibo de venta").FontSize(20).Bold();
                    column.Item().Text($"Venta #{sale.Number}").FontSize(11).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingTop(12).Column(column =>
                {
                    column.Spacing(12);

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Cell().Element(CellStyle).Column(stack =>
                        {
                            stack.Item().Text("Cliente").SemiBold();
                            stack.Item().Text(sale.Customer.BusinessName);
                            if (!string.IsNullOrWhiteSpace(sale.Customer.DocumentNumber))
                            {
                                stack.Item().Text($"Documento: {sale.Customer.DocumentNumber}");
                            }
                            if (!string.IsNullOrWhiteSpace(sale.Customer.ContactName))
                            {
                                stack.Item().Text($"Contacto: {sale.Customer.ContactName}");
                            }
                        });

                        table.Cell().Element(CellStyle).Column(stack =>
                        {
                            stack.Item().Text("Datos de venta").SemiBold();
                            stack.Item().Text($"Fecha: {sale.SaleDateUtc:yyyy-MM-dd HH:mm} UTC");
                            stack.Item().Text($"Número: {sale.Number}");
                            stack.Item().Text($"Estado: {sale.Status}");
                        });
                    });

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Producto").SemiBold();
                            header.Cell().Element(CellStyle).AlignRight().Text("Cant.").SemiBold();
                            header.Cell().Element(CellStyle).AlignRight().Text("Precio").SemiBold();
                            header.Cell().Element(CellStyle).AlignRight().Text("Desc.").SemiBold();
                            header.Cell().Element(CellStyle).AlignRight().Text("Total").SemiBold();
                        });

                        foreach (var item in sale.Items)
                        {
                            table.Cell().Element(CellStyle).Text(item.Product.Name);
                            table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString("N2", CultureInfo.InvariantCulture));
                            table.Cell().Element(CellStyle).AlignRight().Text(item.UnitPrice.ToString("N2", CultureInfo.InvariantCulture));
                            table.Cell().Element(CellStyle).AlignRight().Text(item.Discount.ToString("N2", CultureInfo.InvariantCulture));
                            table.Cell().Element(CellStyle).AlignRight().Text(item.LineTotal.ToString("N2", CultureInfo.InvariantCulture));
                        }
                    });

                    column.Item().AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Subtotal: {sale.Subtotal.ToString("N2", CultureInfo.InvariantCulture)}");
                        totals.Item().Text($"IVA ({TaxRate:P0}): {sale.Tax.ToString("N2", CultureInfo.InvariantCulture)}");
                        totals.Item().Text($"Total: {sale.Total.ToString("N2", CultureInfo.InvariantCulture)}").FontSize(14).Bold();
                    });
                });

                page.Footer().AlignCenter().Text("Gracias por su compra").FontColor(Colors.Grey.Darken1);
            });
        });

        using var stream = new MemoryStream();
        document.GeneratePdf(stream);
        return stream.ToArray();
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).PaddingHorizontal(4);
    }

    private static string BuildFileName(string saleNumber)
    {
        var builder = new StringBuilder(saleNumber.Length);

        foreach (var character in saleNumber)
        {
            builder.Append(Path.GetInvalidFileNameChars().Contains(character) ? '-' : character);
        }

        return $"recibo-{builder}.pdf";
    }
}

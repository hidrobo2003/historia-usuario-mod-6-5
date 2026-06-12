using System.Globalization;
using Firmeza.Data;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Firmeza.Services;

public class BusinessDataExportService
{
    private readonly ApplicationDbContext _context;

    public BusinessDataExportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<byte[]> ExportExcelAsync(ExportDataset dataset)
    {
        using var package = new ExcelPackage();

        switch (dataset)
        {
            case ExportDataset.Products:
                await BuildProductsWorksheetAsync(package);
                break;
            case ExportDataset.Customers:
                await BuildCustomersWorksheetAsync(package);
                break;
            case ExportDataset.Sales:
                await BuildSalesWorksheetsAsync(package);
                break;
        }

        return package.GetAsByteArray();
    }

    public async Task<byte[]> ExportPdfAsync(ExportDataset dataset)
    {
        return dataset switch
        {
            ExportDataset.Products => await CreatePdfAsync(
                "Exportación de productos",
                await BuildProductPdfRowsAsync(),
                new[] { "SKU", "Nombre", "Precio", "Stock", "Estado" }),
            ExportDataset.Customers => await CreatePdfAsync(
                "Exportación de clientes",
                await BuildCustomerPdfRowsAsync(),
                new[] { "Documento", "Razón social", "Contacto", "Correo", "Teléfono", "Estado" }),
            ExportDataset.Sales => await CreatePdfAsync(
                "Exportación de ventas",
                await BuildSalePdfRowsAsync(),
                new[] { "Número", "Cliente", "Fecha", "Estado", "Subtotal", "IVA", "Total" }),
            _ => throw new ArgumentOutOfRangeException(nameof(dataset), dataset, null)
        };
    }

    private async Task BuildProductsWorksheetAsync(ExcelPackage package)
    {
        var worksheet = package.Workbook.Worksheets.Add("Productos");
        var rows = await BuildProductPdfRowsAsync();
        WriteWorksheet(worksheet, new[] { "SKU", "Nombre", "Descripción", "Precio", "Stock", "Estado" }, rows);
    }

    private async Task BuildCustomersWorksheetAsync(ExcelPackage package)
    {
        var worksheet = package.Workbook.Worksheets.Add("Clientes");
        var rows = await BuildCustomerPdfRowsAsync();
        WriteWorksheet(worksheet, new[] { "Documento", "Razón social", "Contacto", "Correo", "Teléfono", "Dirección", "Edad", "Estado" }, rows);
    }

    private async Task BuildSalesWorksheetsAsync(ExcelPackage package)
    {
        var salesWorksheet = package.Workbook.Worksheets.Add("Ventas");
        var salesRows = await BuildSalePdfRowsAsync();
        WriteWorksheet(salesWorksheet, new[] { "Número", "Cliente", "Fecha", "Estado", "Subtotal", "IVA", "Total", "Recibo" }, salesRows);

        var itemsWorksheet = package.Workbook.Worksheets.Add("DetalleVentas");
        var itemsRows = await BuildSaleItemRowsAsync();
        WriteWorksheet(itemsWorksheet, new[] { "Venta", "Producto", "SKU", "Cantidad", "Precio unitario", "Descuento", "Total línea" }, itemsRows);
    }

    private async Task<List<string[]>> BuildProductPdfRowsAsync()
    {
        var rows = await _context.Products
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Sku,
                x.Name,
                x.UnitPrice,
                x.Stock,
                x.IsActive
            })
            .ToListAsync();

        return rows.Select(x => new[]
        {
            x.Sku,
            Truncate(x.Name, 36),
            x.UnitPrice.ToString("N2", CultureInfo.InvariantCulture),
            x.Stock.ToString("N2", CultureInfo.InvariantCulture),
            x.IsActive ? "Activo" : "Inactivo"
        }).ToList();
    }

    private async Task<List<string[]>> BuildCustomerPdfRowsAsync()
    {
        var rows = await _context.Customers
            .AsNoTracking()
            .OrderBy(x => x.BusinessName)
            .Select(x => new
            {
                x.DocumentNumber,
                x.BusinessName,
                ContactName = x.ContactName ?? string.Empty,
                Email = x.Email ?? string.Empty,
                Phone = x.Phone ?? string.Empty,
                Address = x.Address ?? string.Empty,
                x.Age,
                x.IsActive
            })
            .ToListAsync();

        return rows.Select(x => new[]
        {
            x.DocumentNumber,
            Truncate(x.BusinessName, 28),
            Truncate(x.ContactName, 22),
            Truncate(x.Email, 28),
            Truncate(x.Phone, 18),
            x.IsActive ? "Activo" : "Inactivo"
        }).ToList();
    }

    private async Task<List<string[]>> BuildSalePdfRowsAsync()
    {
        var rows = await _context.Sales
            .AsNoTracking()
            .Include(x => x.Customer)
            .OrderByDescending(x => x.SaleDateUtc)
            .Select(x => new
            {
                x.Number,
                CustomerName = x.Customer.BusinessName,
                x.SaleDateUtc,
                x.Status,
                x.Subtotal,
                x.Tax,
                x.Total,
                ReceiptFileName = x.ReceiptFileName ?? string.Empty
            })
            .ToListAsync();

        return rows.Select(x => new[]
        {
            x.Number,
            Truncate(x.CustomerName, 28),
            x.SaleDateUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            x.Status.ToString(),
            x.Subtotal.ToString("N2", CultureInfo.InvariantCulture),
            x.Tax.ToString("N2", CultureInfo.InvariantCulture),
            x.Total.ToString("N2", CultureInfo.InvariantCulture)
        }).ToList();
    }

    private async Task<List<string[]>> BuildSaleItemRowsAsync()
    {
        var rows = await _context.SaleItems
            .AsNoTracking()
            .Include(x => x.Sale)
            .Include(x => x.Product)
            .OrderByDescending(x => x.Sale.SaleDateUtc)
            .Select(x => new
            {
                x.Sale.Number,
                ProductName = x.Product.Name,
                x.Product.Sku,
                x.Quantity,
                x.UnitPrice,
                x.Discount,
                x.LineTotal
            })
            .ToListAsync();

        return rows.Select(x => new[]
        {
            x.Number,
            x.ProductName,
            x.Sku,
            x.Quantity.ToString("N2", CultureInfo.InvariantCulture),
            x.UnitPrice.ToString("N2", CultureInfo.InvariantCulture),
            x.Discount.ToString("N2", CultureInfo.InvariantCulture),
            x.LineTotal.ToString("N2", CultureInfo.InvariantCulture)
        }).ToList();
    }

    private static void WriteWorksheet(ExcelWorksheet worksheet, IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
    {
        for (var column = 0; column < headers.Count; column++)
        {
            worksheet.Cells[1, column + 1].Value = headers[column];
            worksheet.Cells[1, column + 1].Style.Font.Bold = true;
        }

        for (var row = 0; row < rows.Count; row++)
        {
            var values = rows[row];
            for (var column = 0; column < values.Length; column++)
            {
                worksheet.Cells[row + 2, column + 1].Value = values[column];
            }
        }

        if (worksheet.Dimension is not null)
        {
            worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
        }
    }

    private static Task<byte[]> CreatePdfAsync(string title, List<string[]> rows, IReadOnlyList<string> headers)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(8));

                page.Header().Column(column =>
                {
                    column.Item().Text(title).FontSize(18).SemiBold();
                    column.Item().Text($"Generado el {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC").FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        for (var index = 0; index < headers.Count; index++)
                        {
                            columns.RelativeColumn(index == 1 ? 2 : 1);
                        }
                    });

                    table.Header(header =>
                    {
                        foreach (var headerText in headers)
                        {
                            header.Cell().Element(CellStyle).Text(headerText).SemiBold();
                        }
                    });

                    foreach (var row in rows)
                    {
                        foreach (var cellText in row)
                        {
                            table.Cell().Element(CellStyle).Text(cellText);
                        }
                    }
                });
            });
        });

        using var stream = new MemoryStream();
        document.GeneratePdf(stream);
        return Task.FromResult(stream.ToArray());
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(3);
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : $"{trimmed[..Math.Max(0, maxLength - 1)]}…";
    }
}

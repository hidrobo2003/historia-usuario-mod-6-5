using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Firmeza.Data;
using Firmeza.Models;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace Firmeza.Services;

public class BusinessDataImportService
{
    private readonly ApplicationDbContext _context;

    public BusinessDataImportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<BusinessImportResult> ImportAsync(Stream stream, string fileName, string createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(createdByUserId))
        {
            throw new InvalidOperationException("Se requiere el identificador del usuario creador para importar ventas.");
        }

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var package = new ExcelPackage(stream);
        var result = new BusinessImportResult();

        var productCandidates = new Dictionary<string, ProductCandidate>(StringComparer.OrdinalIgnoreCase);
        var customerCandidates = new Dictionary<string, CustomerCandidate>(StringComparer.OrdinalIgnoreCase);
        var saleCandidates = new Dictionary<string, SaleCandidate>(StringComparer.OrdinalIgnoreCase);

        foreach (var worksheet in package.Workbook.Worksheets)
        {
            var headerRow = FindHeaderRow(worksheet);
            if (headerRow <= 0)
            {
                result.Messages.Add($"[{worksheet.Name}] No se detectó una fila de encabezados.");
                continue;
            }

            var headers = BuildHeaderMap(worksheet, headerRow);
            for (var row = headerRow + 1; row <= worksheet.Dimension.End.Row; row++)
            {
                var fields = ExtractRowFields(worksheet, headers, row);
                if (fields.Count == 0)
                {
                    continue;
                }

                result.RowsProcessed++;

                if (TryCreateProductCandidate(fields, row, worksheet.Name, out var productCandidate, out var productMessage))
                {
                    MergeProduct(productCandidates, productCandidate);
                    if (!string.IsNullOrWhiteSpace(productMessage))
                    {
                        result.Messages.Add(productMessage);
                    }
                }

                if (TryCreateCustomerCandidate(fields, row, worksheet.Name, out var customerCandidate, out var customerMessage))
                {
                    MergeCustomer(customerCandidates, customerCandidate);
                    if (!string.IsNullOrWhiteSpace(customerMessage))
                    {
                        result.Messages.Add(customerMessage);
                    }
                }

                if (TryCreateSaleCandidate(fields, row, worksheet.Name, out var saleCandidate, out var saleMessage))
                {
                    MergeSale(saleCandidates, saleCandidate);
                    if (!string.IsNullOrWhiteSpace(saleMessage))
                    {
                        result.Messages.Add(saleMessage);
                    }
                }
            }
        }

        await UpsertProductsAsync(productCandidates.Values, result);
        await UpsertCustomersAsync(customerCandidates.Values, result);
        await _context.SaveChangesAsync();

        await UpsertSalesAsync(saleCandidates.Values, createdByUserId, result);
        await _context.SaveChangesAsync();

        result.Messages.Insert(0, $"Importación completada desde {Path.GetFileName(fileName)}.");
        return result;
    }

    private async Task UpsertProductsAsync(IEnumerable<ProductCandidate> candidates, BusinessImportResult result)
    {
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.Sku) || string.IsNullOrWhiteSpace(candidate.Name) || !candidate.UnitPrice.HasValue)
            {
                result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: producto incompleto, se omitió.");
                continue;
            }

            var entity = await _context.Products.SingleOrDefaultAsync(x => x.Sku == candidate.Sku);
            var isNew = entity is null;
            entity ??= new Product { Sku = candidate.Sku };

            entity.Name = candidate.Name ?? entity.Name;
            entity.Description = candidate.Description ?? entity.Description;
            entity.UnitPrice = candidate.UnitPrice ?? entity.UnitPrice;
            entity.Stock = candidate.Stock ?? entity.Stock;
            entity.IsActive = candidate.IsActive ?? entity.IsActive;

            if (isNew)
            {
                _context.Products.Add(entity);
                result.ProductsInserted++;
            }
            else
            {
                result.ProductsUpdated++;
            }
        }
    }

    private async Task UpsertCustomersAsync(IEnumerable<CustomerCandidate> candidates, BusinessImportResult result)
    {
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.DocumentNumber) || string.IsNullOrWhiteSpace(candidate.BusinessName))
            {
                result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: cliente incompleto, se omitió.");
                continue;
            }

            var entity = await _context.Customers.SingleOrDefaultAsync(x => x.DocumentNumber == candidate.DocumentNumber);
            var isNew = entity is null;
            entity ??= new Customer { DocumentNumber = candidate.DocumentNumber };

            entity.BusinessName = candidate.BusinessName ?? entity.BusinessName;
            entity.ContactName = candidate.ContactName ?? entity.ContactName;
            entity.Email = candidate.Email ?? entity.Email;
            entity.Phone = candidate.Phone ?? entity.Phone;
            entity.Address = candidate.Address ?? entity.Address;
            entity.Age = candidate.Age ?? entity.Age;
            entity.IsActive = candidate.IsActive ?? entity.IsActive;

            if (isNew)
            {
                _context.Customers.Add(entity);
                result.CustomersInserted++;
            }
            else
            {
                result.CustomersUpdated++;
            }
        }
    }

    private async Task UpsertSalesAsync(IEnumerable<SaleCandidate> candidates, string createdByUserId, BusinessImportResult result)
    {
        foreach (var candidate in candidates)
        {
            if (candidate.Items.Count == 0)
            {
                result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: venta sin ítems, se omitió.");
                continue;
            }

            var customer = await ResolveCustomerAsync(candidate);
            if (customer is null)
            {
                result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: no se pudo resolver el cliente.");
                continue;
            }

            var saleNumber = !string.IsNullOrWhiteSpace(candidate.Number)
                ? candidate.Number
                : $"IMP-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{candidate.RowNumber}";

            var existingSale = await _context.Sales
                .Include(x => x.Items)
                .SingleOrDefaultAsync(x => x.Number == saleNumber);

            var isNew = existingSale is null;
            var sale = existingSale ?? new Sale
            {
                Number = saleNumber,
                CreatedByUserId = createdByUserId
            };

            if (existingSale is not null)
            {
                _context.SaleItems.RemoveRange(existingSale.Items);
                sale.Items.Clear();
            }

            sale.CustomerId = customer.Id;
            sale.SaleDateUtc = candidate.SaleDateUtc ?? DateTime.UtcNow;
            sale.Status = candidate.Status ?? SaleStatus.Confirmed;

            var itemEntities = new List<SaleItem>();
            decimal subtotal = 0m;

            foreach (var item in candidate.Items)
            {
                var product = await ResolveProductAsync(item);
                if (product is null)
                {
                    result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: producto de venta no encontrado.");
                    continue;
                }

                var unitPrice = item.UnitPrice ?? product.UnitPrice;
                if (unitPrice <= 0)
                {
                    result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: precio inválido para el producto {product.Sku}.");
                    continue;
                }

                var lineTotal = decimal.Round((unitPrice * item.Quantity) - item.Discount, 2, MidpointRounding.AwayFromZero);
                if (lineTotal < 0)
                {
                    result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: descuento mayor al valor de la línea.");
                    continue;
                }

                itemEntities.Add(new SaleItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice,
                    Discount = item.Discount,
                    LineTotal = lineTotal
                });

                subtotal += lineTotal;
            }

            if (itemEntities.Count == 0)
            {
                result.Messages.Add($"[{candidate.Source}] Fila {candidate.RowNumber}: no quedaron ítems válidos para la venta.");
                if (isNew)
                {
                    continue;
                }
            }

            sale.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
            sale.Tax = decimal.Round(sale.Subtotal * 0.19m, 2, MidpointRounding.AwayFromZero);
            sale.Total = sale.Subtotal + sale.Tax;

            if (isNew)
            {
                foreach (var itemEntity in itemEntities)
                {
                    itemEntity.Sale = sale;
                    sale.Items.Add(itemEntity);
                }

                _context.Sales.Add(sale);
                result.SalesInserted++;
            }
            else
            {
                foreach (var itemEntity in itemEntities)
                {
                    itemEntity.Sale = sale;
                    sale.Items.Add(itemEntity);
                }

                result.SalesUpdated++;
            }
        }
    }

    private async Task<Customer?> ResolveCustomerAsync(SaleCandidate candidate)
    {
        Customer? customer = null;

        if (!string.IsNullOrWhiteSpace(candidate.CustomerDocumentNumber))
        {
            customer = await _context.Customers.SingleOrDefaultAsync(x => x.DocumentNumber == candidate.CustomerDocumentNumber);
        }

        if (customer is null && !string.IsNullOrWhiteSpace(candidate.CustomerBusinessName))
        {
            customer = await _context.Customers.FirstOrDefaultAsync(x => x.BusinessName == candidate.CustomerBusinessName);
        }

        if (customer is null)
        {
            if (string.IsNullOrWhiteSpace(candidate.CustomerDocumentNumber) || string.IsNullOrWhiteSpace(candidate.CustomerBusinessName))
            {
                return null;
            }

            customer = new Customer
            {
                DocumentNumber = candidate.CustomerDocumentNumber,
                BusinessName = candidate.CustomerBusinessName,
                ContactName = candidate.CustomerContactName,
                Email = candidate.CustomerEmail,
                Phone = candidate.CustomerPhone,
                Address = candidate.CustomerAddress,
                IsActive = true
            };
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(candidate.CustomerBusinessName))
            {
                customer.BusinessName = candidate.CustomerBusinessName;
            }

            if (!string.IsNullOrWhiteSpace(candidate.CustomerContactName))
            {
                customer.ContactName = candidate.CustomerContactName;
            }

            if (!string.IsNullOrWhiteSpace(candidate.CustomerEmail))
            {
                customer.Email = candidate.CustomerEmail;
            }

            if (!string.IsNullOrWhiteSpace(candidate.CustomerPhone))
            {
                customer.Phone = candidate.CustomerPhone;
            }

            if (!string.IsNullOrWhiteSpace(candidate.CustomerAddress))
            {
                customer.Address = candidate.CustomerAddress;
            }
        }

        return customer;
    }

    private async Task<Product?> ResolveProductAsync(ImportSaleItemCandidate item)
    {
        Product? product = null;

        if (!string.IsNullOrWhiteSpace(item.ProductSku))
        {
            product = await _context.Products.SingleOrDefaultAsync(x => x.Sku == item.ProductSku);
        }

        if (product is null && !string.IsNullOrWhiteSpace(item.ProductName))
        {
            product = await _context.Products.FirstOrDefaultAsync(x => x.Name == item.ProductName);
        }

        if (product is null && !string.IsNullOrWhiteSpace(item.ProductName) && item.UnitPrice.HasValue)
        {
            var sku = !string.IsNullOrWhiteSpace(item.ProductSku)
                ? item.ProductSku
                : $"IMP-{NormalizeKey(item.ProductName).Substring(0, Math.Min(40, NormalizeKey(item.ProductName).Length))}";

            product = new Product
            {
                Sku = sku,
                Name = item.ProductName,
                UnitPrice = item.UnitPrice.Value,
                Stock = 0,
                IsActive = true
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
        }

        return product;
    }

    private static bool TryCreateProductCandidate(
        Dictionary<string, string?> fields,
        int rowNumber,
        string source,
        out ProductCandidate candidate,
        out string? message)
    {
        candidate = new ProductCandidate { RowNumber = rowNumber, Source = source };
        message = null;

        var sku = GetValue(fields, "sku", "codigo", "codigoproducto", "referencia", "codigodeproducto");
        var name = GetValue(fields, "nombreproducto", "producto", "nombre", "descripcionproducto");
        var priceText = GetValue(fields, "precio", "preciounitario", "valor", "unitprice", "price");

        if (string.IsNullOrWhiteSpace(sku) && string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(priceText))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(priceText))
        {
            message = $"[{source}] Fila {rowNumber}: producto incompleto, se omitió.";
            return true;
        }

        var skuValue = string.IsNullOrWhiteSpace(sku)
            ? $"IMP-{NormalizeKey(name).Substring(0, Math.Min(40, NormalizeKey(name).Length))}"
            : sku;

        if (!TryParseDecimal(priceText, out var unitPrice))
        {
            message = $"[{source}] Fila {rowNumber}: precio de producto inválido.";
            return true;
        }

        candidate.Sku = skuValue;
        candidate.Name = name;
        candidate.Description = GetValue(fields, "descripcion", "detalle", "observacion");
        candidate.UnitPrice = unitPrice;
        candidate.Stock = TryParseNullableDecimal(GetValue(fields, "stock", "cantidad", "inventario", "existencia"), out var stock)
            ? stock
            : null;
        candidate.IsActive = TryParseNullableBool(GetValue(fields, "activo", "estado", "isactive"), out var isActive) ? isActive : null;

        return true;
    }

    private static bool TryCreateCustomerCandidate(
        Dictionary<string, string?> fields,
        int rowNumber,
        string source,
        out CustomerCandidate candidate,
        out string? message)
    {
        candidate = new CustomerCandidate { RowNumber = rowNumber, Source = source };
        message = null;

        var document = GetValue(fields, "documento", "numerodocumento", "nrodocumento", "nit", "cedula", "cédula", "identificacion");
        var name = GetValue(fields, "razonsocial", "cliente", "nombrecliente", "empresa", "negocio", "businessname");

        if (string.IsNullOrWhiteSpace(document) && string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(document) || string.IsNullOrWhiteSpace(name))
        {
            message = $"[{source}] Fila {rowNumber}: cliente incompleto, se omitió.";
            return true;
        }

        candidate.DocumentNumber = document;
        candidate.BusinessName = name;
        candidate.ContactName = GetValue(fields, "contacto", "contacto1", "representante", "nombrecontacto");
        candidate.Email = GetValue(fields, "correo", "email", "mail");
        candidate.Phone = GetValue(fields, "telefono", "teléfono", "celular", "movil", "móvil");
        candidate.Address = GetValue(fields, "direccion", "dirección", "ubicacion", "ubicación");
        candidate.Age = TryParseNullableInt(GetValue(fields, "edad"), out var age) ? age : null;
        candidate.IsActive = TryParseNullableBool(GetValue(fields, "activo", "estado"), out var isActive) ? isActive : null;

        return true;
    }

    private static bool TryCreateSaleCandidate(
        Dictionary<string, string?> fields,
        int rowNumber,
        string source,
        out SaleCandidate candidate,
        out string? message)
    {
        candidate = new SaleCandidate { RowNumber = rowNumber, Source = source };
        message = null;

        var saleNumber = GetValue(fields, "numeroventa", "numerofactura", "factura", "comprobante", "consecutivo");
        var customerDocument = GetValue(fields, "documentocliente", "documento", "nitcliente", "cedulacliente", "cédulacliente");
        var customerName = GetValue(fields, "nombrecliente", "razonsocial", "cliente");
        var productSku = GetValue(fields, "skuproducto", "codigoproducto", "codigo", "referencia");
        var productName = GetValue(fields, "nombreproducto", "producto");
        var quantityText = GetValue(fields, "cantidad", "qty", "unidades");
        var unitPriceText = GetValue(fields, "precioventa", "precio", "valor");
        var discountText = GetValue(fields, "descuento", "rebaja");
        var saleDateText = GetValue(fields, "fecha", "fechaventa", "fechafactura");

        var hasAnyData =
            !string.IsNullOrWhiteSpace(saleNumber) ||
            !string.IsNullOrWhiteSpace(customerDocument) ||
            !string.IsNullOrWhiteSpace(customerName) ||
            !string.IsNullOrWhiteSpace(productSku) ||
            !string.IsNullOrWhiteSpace(productName) ||
            !string.IsNullOrWhiteSpace(quantityText) ||
            !string.IsNullOrWhiteSpace(unitPriceText) ||
            !string.IsNullOrWhiteSpace(discountText) ||
            !string.IsNullOrWhiteSpace(saleDateText);

        if (!hasAnyData)
        {
            return false;
        }

        candidate.Number = saleNumber;
        candidate.CustomerDocumentNumber = customerDocument;
        candidate.CustomerBusinessName = customerName;
        candidate.CustomerContactName = GetValue(fields, "contactocliente", "representante", "contacto");
        candidate.CustomerEmail = GetValue(fields, "correocliente", "emailcliente", "email");
        candidate.CustomerPhone = GetValue(fields, "telefonocliente", "celularcliente", "telefono");
        candidate.CustomerAddress = GetValue(fields, "direccioncliente", "direccion", "address");
        candidate.SaleDateUtc = TryParseNullableDateTime(saleDateText, out var saleDate) ? saleDate : null;
        candidate.Status = TryParseSaleStatus(GetValue(fields, "estado", "status"), out var status) ? status : null;

        if (!string.IsNullOrWhiteSpace(productSku) || !string.IsNullOrWhiteSpace(productName) || !string.IsNullOrWhiteSpace(quantityText))
        {
            if (!TryParseDecimal(quantityText, out var quantity) || quantity <= 0)
            {
                message = $"[{source}] Fila {rowNumber}: cantidad de venta inválida.";
                return true;
            }

            var item = new ImportSaleItemCandidate
            {
                ProductSku = productSku,
                ProductName = productName,
                Quantity = quantity,
                UnitPrice = TryParseNullableDecimal(unitPriceText, out var unitPrice) ? unitPrice : null,
                Discount = TryParseNullableDecimal(discountText, out var discount) ? discount ?? 0m : 0m
            };

            candidate.Items.Add(item);
        }

        return true;
    }

    private static void MergeProduct(Dictionary<string, ProductCandidate> candidates, ProductCandidate candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate.Sku))
        {
            return;
        }

        if (!candidates.TryGetValue(candidate.Sku, out var existing))
        {
            candidates[candidate.Sku] = candidate;
            return;
        }

        existing.Name ??= candidate.Name;
        existing.Description ??= candidate.Description;
        existing.UnitPrice ??= candidate.UnitPrice;
        existing.Stock ??= candidate.Stock;
        existing.IsActive ??= candidate.IsActive;
    }

    private static void MergeCustomer(Dictionary<string, CustomerCandidate> candidates, CustomerCandidate candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate.DocumentNumber))
        {
            return;
        }

        if (!candidates.TryGetValue(candidate.DocumentNumber, out var existing))
        {
            candidates[candidate.DocumentNumber] = candidate;
            return;
        }

        existing.BusinessName ??= candidate.BusinessName;
        existing.ContactName ??= candidate.ContactName;
        existing.Email ??= candidate.Email;
        existing.Phone ??= candidate.Phone;
        existing.Address ??= candidate.Address;
        existing.Age ??= candidate.Age;
        existing.IsActive ??= candidate.IsActive;
    }

    private static void MergeSale(Dictionary<string, SaleCandidate> candidates, SaleCandidate candidate)
    {
        var key = !string.IsNullOrWhiteSpace(candidate.Number)
            ? candidate.Number
            : !string.IsNullOrWhiteSpace(candidate.CustomerDocumentNumber)
                ? $"{candidate.CustomerDocumentNumber}:{candidate.SaleDateUtc?.ToString("yyyyMMdd") ?? candidate.RowNumber.ToString(CultureInfo.InvariantCulture)}"
                : $"{candidate.Source}:{candidate.RowNumber}";

        if (!candidates.TryGetValue(key, out var existing))
        {
            candidates[key] = candidate;
            return;
        }

        existing.Number ??= candidate.Number;
        existing.CustomerDocumentNumber ??= candidate.CustomerDocumentNumber;
        existing.CustomerBusinessName ??= candidate.CustomerBusinessName;
        existing.CustomerContactName ??= candidate.CustomerContactName;
        existing.CustomerEmail ??= candidate.CustomerEmail;
        existing.CustomerPhone ??= candidate.CustomerPhone;
        existing.CustomerAddress ??= candidate.CustomerAddress;
        existing.SaleDateUtc ??= candidate.SaleDateUtc;
        existing.Status ??= candidate.Status;
        existing.Items.AddRange(candidate.Items);
    }

    private static int FindHeaderRow(ExcelWorksheet worksheet)
    {
        if (worksheet.Dimension is null)
        {
            return -1;
        }

        var bestRow = -1;
        var bestCount = 0;

        for (var row = worksheet.Dimension.Start.Row; row <= Math.Min(worksheet.Dimension.End.Row, worksheet.Dimension.Start.Row + 10); row++)
        {
            var count = Enumerable.Range(worksheet.Dimension.Start.Column, worksheet.Dimension.End.Column - worksheet.Dimension.Start.Column + 1)
                .Count(column => !string.IsNullOrWhiteSpace(worksheet.Cells[row, column].Text));

            if (count > bestCount)
            {
                bestRow = row;
                bestCount = count;
            }
        }

        return bestCount > 0 ? bestRow : -1;
    }

    private static Dictionary<int, string> BuildHeaderMap(ExcelWorksheet worksheet, int headerRow)
    {
        var headers = new Dictionary<int, string>();

        for (var column = worksheet.Dimension.Start.Column; column <= worksheet.Dimension.End.Column; column++)
        {
            var header = NormalizeKey(worksheet.Cells[headerRow, column].Text);
            if (!string.IsNullOrWhiteSpace(header))
            {
                headers[column] = header;
            }
        }

        return headers;
    }

    private static Dictionary<string, string?> ExtractRowFields(ExcelWorksheet worksheet, Dictionary<int, string> headers, int row)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var (column, header) in headers)
        {
            var value = worksheet.Cells[row, column].Text?.Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                values[header] = value;
            }
        }

        return values;
    }

    private static string? GetValue(Dictionary<string, string?> fields, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            var key = NormalizeKey(alias);
            if (fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    private static string NormalizeKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim().ToLowerInvariant();
        normalized = normalized.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static bool TryParseDecimal(string? value, out decimal number)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            number = default;
            return false;
        }

        return decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)
            || decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out number);
    }

    private static bool TryParseNullableDecimal(string? value, out decimal? number)
    {
        if (TryParseDecimal(value, out var result))
        {
            number = result;
            return true;
        }

        number = null;
        return false;
    }

    private static bool TryParseNullableInt(string? value, out int? number)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            number = null;
            return false;
        }

        if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ||
            int.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out parsed))
        {
            number = parsed;
            return true;
        }

        number = null;
        return false;
    }

    private static bool TryParseNullableBool(string? value, out bool? number)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            number = null;
            return false;
        }

        if (bool.TryParse(value, out var parsed))
        {
            number = parsed;
            return true;
        }

        var normalized = NormalizeKey(value);
        if (normalized is "1" or "si" or "s" or "yes" or "activo" or "true")
        {
            number = true;
            return true;
        }

        if (normalized is "0" or "no" or "false" or "inactivo")
        {
            number = false;
            return true;
        }

        number = null;
        return false;
    }

    private static bool TryParseNullableDateTime(string? value, out DateTime? dateTime)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            dateTime = null;
            return false;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed) ||
            DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal, out parsed))
        {
            dateTime = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            return true;
        }

        dateTime = null;
        return false;
    }

    private static bool TryParseSaleStatus(string? value, out SaleStatus status)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            status = SaleStatus.Confirmed;
            return false;
        }

        var normalized = NormalizeKey(value);
        status = normalized switch
        {
            "borrador" or "draft" => SaleStatus.Draft,
            "cancelada" or "cancelled" or "cancelado" => SaleStatus.Cancelled,
            _ => SaleStatus.Confirmed
        };
        return true;
    }

    private sealed class ProductCandidate
    {
        public int RowNumber { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Description { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? Stock { get; set; }
        public bool? IsActive { get; set; }
    }

    private sealed class CustomerCandidate
    {
        public int RowNumber { get; set; }
        public string Source { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public string? BusinessName { get; set; }
        public string? ContactName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public int? Age { get; set; }
        public bool? IsActive { get; set; }
    }

    private sealed class SaleCandidate
    {
        public int RowNumber { get; set; }
        public string Source { get; set; } = string.Empty;
        public string? Number { get; set; }
        public DateTime? SaleDateUtc { get; set; }
        public SaleStatus? Status { get; set; }
        public string? CustomerDocumentNumber { get; set; }
        public string? CustomerBusinessName { get; set; }
        public string? CustomerContactName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerAddress { get; set; }
        public List<ImportSaleItemCandidate> Items { get; } = [];
    }

    private sealed class ImportSaleItemCandidate
    {
        public string? ProductSku { get; set; }
        public string? ProductName { get; set; }
        public decimal Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal Discount { get; set; }
    }
}

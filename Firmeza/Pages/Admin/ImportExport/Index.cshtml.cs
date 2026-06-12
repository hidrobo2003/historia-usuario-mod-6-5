using System.Security.Claims;
using Firmeza.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Firmeza.Pages.Admin.ImportExport;

public class IndexModel : PageModel
{
    private readonly BusinessDataExportService _exportService;
    private readonly BusinessDataImportService _importService;

    public IndexModel(BusinessDataExportService exportService, BusinessDataImportService importService)
    {
        _exportService = exportService;
        _importService = importService;
    }

    [BindProperty]
    public IFormFile? Upload { get; set; }

    public BusinessImportResult? ImportResult { get; private set; }
    public string? ImportLog { get; private set; }

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostImportAsync()
    {
        if (Upload is null || Upload.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Seleccione un archivo .xlsx para importar.");
            return Page();
        }

        if (!Upload.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "El archivo debe ser .xlsx.");
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            ModelState.AddModelError(string.Empty, "No se pudo identificar al usuario autenticado.");
            return Page();
        }

        try
        {
            ImportResult = await _importService.ImportAsync(Upload.OpenReadStream(), Upload.FileName, userId);
            ImportLog = string.Join(Environment.NewLine, ImportResult.Messages);
            return Page();
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"No se pudo completar la importación: {ex.Message}");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostExportAsync(string dataset, string format)
    {
        if (!Enum.TryParse<ExportDataset>(dataset, true, out var exportDataset))
        {
            ModelState.AddModelError(string.Empty, "Seleccione un conjunto de datos válido.");
            return Page();
        }

        if (!Enum.TryParse<ExportFormat>(format, true, out var exportFormat))
        {
            ModelState.AddModelError(string.Empty, "Seleccione un formato de exportación válido.");
            return Page();
        }

        var fileName = $"{dataset.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        return exportFormat switch
        {
            ExportFormat.Excel => File(
                await _exportService.ExportExcelAsync(exportDataset),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"{fileName}.xlsx"),
            ExportFormat.Pdf => File(
                await _exportService.ExportPdfAsync(exportDataset),
                "application/pdf",
                $"{fileName}.pdf"),
            _ => Page()
        };
    }
}

namespace Firmeza.Services;

public enum ExportDataset
{
    Products = 0,
    Customers = 1,
    Sales = 2
}

public enum ExportFormat
{
    Excel = 0,
    Pdf = 1
}

public class BusinessImportResult
{
    public int ProductsInserted { get; set; }
    public int ProductsUpdated { get; set; }
    public int CustomersInserted { get; set; }
    public int CustomersUpdated { get; set; }
    public int SalesInserted { get; set; }
    public int SalesUpdated { get; set; }
    public int RowsProcessed { get; set; }

    public List<string> Messages { get; } = [];

    public bool HasMessages => Messages.Count > 0;

    public string Summary =>
        $"Productos: {ProductsInserted} creados, {ProductsUpdated} actualizados | " +
        $"Clientes: {CustomersInserted} creados, {CustomersUpdated} actualizados | " +
        $"Ventas: {SalesInserted} creadas, {SalesUpdated} actualizadas | " +
        $"Filas procesadas: {RowsProcessed}";
}

using Firmeza.Services;

namespace Firmeza.Tests;

public class BusinessImportResultTests
{
    [Fact]
    public void Summary_ReflectsCounters()
    {
        var result = new BusinessImportResult
        {
            ProductsInserted = 2,
            ProductsUpdated = 1,
            CustomersInserted = 3,
            CustomersUpdated = 4,
            SalesInserted = 5,
            SalesUpdated = 6,
            RowsProcessed = 7
        };

        Assert.Equal(
            "Productos: 2 creados, 1 actualizados | Clientes: 3 creados, 4 actualizados | Ventas: 5 creadas, 6 actualizadas | Filas procesadas: 7",
            result.Summary);
    }
}

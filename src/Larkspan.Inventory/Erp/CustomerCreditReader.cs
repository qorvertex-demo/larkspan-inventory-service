using Dapper;
using Microsoft.Data.SqlClient;

namespace Larkspan.Inventory.Erp;

public interface ICustomerCreditReader
{
    /// <summary>True when the ERP has the customer on credit hold. Unknown customers are not held.</summary>
    Task<bool> IsOnCreditHoldAsync(string customerNo, CancellationToken ct);
}

/// <summary>
/// Reads the legacy ERP's customer table directly. The ERP still owns customers;
/// this read is why erp.Customer cannot move until inventory has another source.
/// </summary>
public sealed class CustomerCreditReader(IConfiguration config) : ICustomerCreditReader
{
    private readonly string _connectionString = config.GetConnectionString("Erp")
        ?? throw new InvalidOperationException("ConnectionStrings:Erp is not set");

    public async Task<bool> IsOnCreditHoldAsync(string customerNo, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
        var hold = await connection.QuerySingleOrDefaultAsync<bool?>(new CommandDefinition(
            "SELECT c.CreditHold FROM erp.Customer AS c WHERE c.CustomerNo = @CustomerNo",
            new { CustomerNo = customerNo },
            cancellationToken: ct));
        return hold == true;
    }
}

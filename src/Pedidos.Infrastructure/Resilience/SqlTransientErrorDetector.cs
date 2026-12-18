using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Polly.Timeout;

namespace Pedidos.Infrastructure.Resilience;


public static class SqlTransientErrorDetector
{

    private static readonly HashSet<int> TransientErrorNumbers =
    [
        -2, 2, 20, 26, 40, 53, 64, 121, 233, 1205, 4060, 4221,
        10051, 10053, 10054, 10060, 10061, 10065, 10928, 10929, 11001,
        40143, 40197, 40501, 40613, 40540, 49918, 49919, 49920
    ];

    public static bool IsTransient(Exception exception) => exception switch
    {
        SqlException sql => sql.Errors.Cast<SqlError>().Any(e => TransientErrorNumbers.Contains(e.Number)),
        TimeoutException or TimeoutRejectedException => true,
        DbUpdateException { InnerException: { } inner } => IsTransient(inner),
        InvalidOperationException { InnerException: { } inner } => IsTransient(inner),
        _ => false
    };
}

using System.Data.Common;
using BizPilotAI.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BizPilotAI.Infrastructure.Persistence;

/// <summary>
/// Sets PostgreSQL transaction-local RLS session variables (`app.current_tenant_id`, `app.bypass_rls`)
/// as defense-in-depth alongside EF Core global query filters and application-layer authorization.
/// </summary>
public sealed class TenantRlsInterceptor : DbTransactionInterceptor
{
    private readonly ITenantContext _tenantContext;

    public TenantRlsInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public override async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        if (connection.GetType().FullName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
        {
            await using var cmd = connection.CreateCommand();
            cmd.Transaction = result;
            cmd.CommandText = _tenantContext.BypassTenantFilter
                ? "SELECT set_config('app.bypass_rls', 'on', true);"
                : "SELECT set_config('app.bypass_rls', 'off', true), set_config('app.current_tenant_id', @tid, true);";

            if (!_tenantContext.BypassTenantFilter)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = "@tid";
                param.Value = _tenantContext.TenantId.ToString();
                cmd.Parameters.Add(param);
            }

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        return await base.TransactionStartedAsync(connection, eventData, result, cancellationToken);
    }
}

using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Infra.Data.Persistencia;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Finance.Infra.Data.Diagnostico;

/// <inheritdoc cref="IDiagnosticoDoModulo"/>
public sealed class DiagnosticoDoFinance(FinanceDbContext contexto) : IDiagnosticoDoModulo
{
    public string Modulo => FinanceDbContext.Schema;

    public async Task<EstadoDoModulo> ObterEstadoAsync(CancellationToken cancelamento = default)
    {
        var acessivel = await contexto.Database.CanConnectAsync(cancelamento);

        if (!acessivel)
        {
            return new EstadoDoModulo(false, []);
        }

        var pendentes = await contexto.Database.GetPendingMigrationsAsync(cancelamento);

        return new EstadoDoModulo(true, [.. pendentes]);
    }
}

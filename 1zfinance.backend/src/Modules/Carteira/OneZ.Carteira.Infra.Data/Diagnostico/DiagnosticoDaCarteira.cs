using Microsoft.EntityFrameworkCore;
using OneZ.Carteira.Infra.Data.Persistencia;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Carteira.Infra.Data.Diagnostico;

/// <inheritdoc cref="IDiagnosticoDoModulo"/>
public sealed class DiagnosticoDaCarteira(CarteiraDbContext contexto) : IDiagnosticoDoModulo
{
    public string Modulo => CarteiraDbContext.Schema;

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

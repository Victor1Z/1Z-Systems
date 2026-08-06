using Microsoft.EntityFrameworkCore;
using OneZ.Core.Infra.Data.Persistencia;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Core.Infra.Data.Diagnostico;

/// <inheritdoc cref="IDiagnosticoDoModulo"/>
public sealed class DiagnosticoDoCore(CoreDbContext contexto) : IDiagnosticoDoModulo
{
    public string Modulo => CoreDbContext.Schema;

    public async Task<EstadoDoModulo> ObterEstadoAsync(CancellationToken cancelamento = default)
    {
        var acessivel = await contexto.Database.CanConnectAsync(cancelamento);

        // Sem banco acessível a consulta de pendências lança — e a resposta útil aqui é
        // "não deu para saber", não uma exceção subindo até o endpoint.
        if (!acessivel)
        {
            return new EstadoDoModulo(false, []);
        }

        var pendentes = await contexto.Database.GetPendingMigrationsAsync(cancelamento);

        return new EstadoDoModulo(true, [.. pendentes]);
    }
}

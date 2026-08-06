using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.Data.Repositorios;

/// <inheritdoc cref="IUnidadeDeTrabalhoCore"/>
public sealed class UnidadeDeTrabalhoCore(CoreDbContext contexto) : IUnidadeDeTrabalhoCore
{
    public Task SalvarAsync(CancellationToken cancelamento = default) =>
        contexto.SaveChangesAsync(cancelamento);
}

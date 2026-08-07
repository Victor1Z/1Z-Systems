using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.Data.Repositorios;

/// <inheritdoc cref="IRepositorioDeUsuarios"/>
public sealed class RepositorioDeUsuarios(CoreDbContext contexto) : IRepositorioDeUsuarios
{
    public Task<bool> ExisteAsync(Guid sub, CancellationToken cancelamento = default) =>
        contexto.Usuarios.AnyAsync(usuario => usuario.Id == sub, cancelamento);

    public void Adicionar(Usuario usuario) => contexto.Usuarios.Add(usuario);
}

using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.Data.Repositorios;

/// <inheritdoc cref="IRepositorioDeUsuarios"/>
public sealed class RepositorioDeUsuarios(CoreDbContext contexto) : IRepositorioDeUsuarios
{
    public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Id == id, cancelamento);

    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancelamento = default) =>
        contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Email == email, cancelamento);

    public Task<bool> ExisteComEmailAsync(string email, CancellationToken cancelamento = default) =>
        contexto.Usuarios.AnyAsync(usuario => usuario.Email == email, cancelamento);

    public void Adicionar(Usuario usuario) => contexto.Usuarios.Add(usuario);
}

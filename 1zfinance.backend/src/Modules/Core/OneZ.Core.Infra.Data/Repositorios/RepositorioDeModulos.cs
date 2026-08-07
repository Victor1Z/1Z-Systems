using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.Data.Repositorios;

/// <inheritdoc cref="IRepositorioDeModulos"/>
public sealed class RepositorioDeModulos(CoreDbContext contexto) : IRepositorioDeModulos
{
    public async Task<IReadOnlyList<ModuloDoUsuario>> ListarParaUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancelamento = default)
    {
        var catalogo = await contexto.Modulos
            .OrderBy(modulo => modulo.Nome)
            .ToListAsync(cancelamento);

        var vinculos = await VinculosDoUsuario(usuarioId).ToListAsync(cancelamento);

        return
        [
            .. catalogo.Select(modulo => new ModuloDoUsuario(
                modulo,
                vinculos.FirstOrDefault(vinculo => vinculo.ModuloId == modulo.Id)))
        ];
    }

    public async Task<ModuloDoUsuario?> ObterPorCodigoParaUsuarioAsync(
        string codigo,
        Guid usuarioId,
        CancellationToken cancelamento = default)
    {
        var modulo = await contexto.Modulos
            .FirstOrDefaultAsync(modulo => modulo.Codigo == codigo, cancelamento);

        if (modulo is null)
        {
            return null;
        }

        var vinculo = await VinculosDoUsuario(usuarioId)
            .FirstOrDefaultAsync(vinculo => vinculo.ModuloId == modulo.Id, cancelamento);

        return new ModuloDoUsuario(modulo, vinculo);
    }

    public void AdicionarVinculo(UsuarioModulo vinculo) => contexto.UsuariosModulos.Add(vinculo);

    /// <summary>
    /// O <c>Where</c> por usuário é explícito, e não herdado do filtro global: o provisionamento
    /// do primeiro acesso roda no meio do pipeline, antes de o filtro ter serventia. Quem isola
    /// aqui é esta linha; o filtro global é a segunda camada, não a primeira.
    /// </summary>
    private IQueryable<UsuarioModulo> VinculosDoUsuario(Guid usuarioId) =>
        contexto.UsuariosModulos
            .IgnoreQueryFilters()
            .Where(vinculo => vinculo.UsuarioId == usuarioId);
}

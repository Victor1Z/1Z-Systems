using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.Data.Repositorios;

/// <inheritdoc cref="IRepositorioDeSessoes"/>
public sealed class RepositorioDeSessoes(CoreDbContext contexto) : IRepositorioDeSessoes
{
    /// <remarks>
    /// A busca é pelo hash, que tem índice único (<c>ux_sessao_refresh_token</c>). O filtro
    /// global de <c>Sessao</c> continua valendo: na renovação não há usuário autenticado e ele
    /// fica inerte (é justamente o caso de uso que não pode depender do JWT); no logout, com
    /// usuário autenticado, ele impede revogar sessão de terceiro.
    /// </remarks>
    public Task<Sessao?> ObterPorHashAsync(string refreshTokenHash, CancellationToken cancelamento = default) =>
        contexto.Sessoes.FirstOrDefaultAsync(sessao => sessao.RefreshTokenHash == refreshTokenHash, cancelamento);

    public void Adicionar(Sessao sessao) => contexto.Sessoes.Add(sessao);

    public async Task RevogarTodasAsync(Guid usuarioId, DateTimeOffset agora, CancellationToken cancelamento = default)
    {
        var ativas = await contexto.Sessoes
            .IgnoreQueryFilters()
            .Where(sessao => sessao.UsuarioId == usuarioId && sessao.DataRevogacao == null)
            .ToListAsync(cancelamento);

        foreach (var sessao in ativas)
        {
            sessao.Revogar(agora);
        }
    }
}

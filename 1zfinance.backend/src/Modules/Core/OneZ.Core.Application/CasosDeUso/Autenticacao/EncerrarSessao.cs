using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>DELETE /api/v1/core/sessao</c> — logout.
/// </summary>
/// <remarks>
/// Revoga a sessão apresentada, não todas: sair no notebook não deve derrubar o celular.
/// Não lança quando o token não é encontrado — o frontend encerra a sessão local de todo
/// jeito (<c>finally</c> em <c>ProvedorAutenticacao.sair</c>), e um 500 aqui só produziria
/// um erro sem ação possível.
/// </remarks>
public sealed class EncerrarSessao(
    IRepositorioDeSessoes sessoes,
    IEmissorDeTokens tokens,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho,
    IRelogio relogio)
{
    public async Task ExecutarAsync(string? refreshToken, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var sessao = await sessoes.ObterPorHashAsync(tokens.HashDeRefreshToken(refreshToken), cancelamento);

        if (sessao is null)
        {
            return;
        }

        sessao.Revogar(relogio.Agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }
}

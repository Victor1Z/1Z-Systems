using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>POST /api/v1/core/sessao/renovar</c> — reconstrói a sessão a partir do cookie de refresh.
/// </summary>
/// <remarks>
/// É chamado em dois momentos: no carregamento da página (o access token só vive em memória e
/// se perde no F5) e pelo interceptor do axios quando uma requisição toma 401.
///
/// Sempre rotaciona o refresh token — o antigo fica revogado. Um refresh token usado duas
/// vezes é indício de roubo, e a segunda tentativa não encontra sessão válida.
/// </remarks>
public sealed class RenovarSessao(
    IRepositorioDeSessoes sessoes,
    IRepositorioDeUsuarios usuarios,
    IEmissorDeTokens tokens,
    AbridorDeSessao abridorDeSessao,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho,
    IRelogio relogio)
{
    public async Task<ResultadoDeSessao> ExecutarAsync(
        string? refreshToken,
        CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new ExcecaoDeSessaoInvalida();
        }

        var sessao = await sessoes.ObterPorHashAsync(tokens.HashDeRefreshToken(refreshToken), cancelamento);

        if (sessao is null || !sessao.EstaValida(relogio.Agora))
        {
            throw new ExcecaoDeSessaoInvalida();
        }

        var usuario = await usuarios.ObterPorIdAsync(sessao.UsuarioId, cancelamento);

        if (usuario is null || !usuario.PodeAutenticar)
        {
            throw new ExcecaoDeSessaoInvalida();
        }

        var resultado = abridorDeSessao.Rotacionar(sessao, usuario);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return resultado;
    }
}

/// <summary>
/// Refresh ausente, expirado, revogado ou de conta inativa — todos com a mesma resposta 401.
/// É o sinal que faz o frontend cair na tela de login.
/// </summary>
public sealed class ExcecaoDeSessaoInvalida()
    : Exception("Sua sessão expirou. Entre novamente.");

using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// Emite o par access token + refresh token e grava a sessão. Cadastro, login e renovação
/// terminam todos aqui — três implementações do mesmo par divergiriam na primeira mudança
/// de validade ou de claim.
/// </summary>
public sealed class AbridorDeSessao(
    IRepositorioDeSessoes sessoes,
    IEmissorDeTokens tokens,
    IRelogio relogio)
{
    public ResultadoDeSessao Abrir(Usuario usuario, OrigemDaRequisicao origem)
    {
        var refreshToken = tokens.GerarRefreshToken();

        var sessao = Sessao.Abrir(
            usuario.Id,
            tokens.HashDeRefreshToken(refreshToken),
            relogio.Agora,
            tokens.ValidadeDoRefreshToken,
            origem.EnderecoIp,
            origem.Dispositivo);

        sessoes.Adicionar(sessao);

        return Montar(usuario, refreshToken);
    }

    /// <summary>
    /// Rotação: a sessão apresentada é revogada apontando para a nova, e um refresh token
    /// novo é emitido. Reuso de token já rotacionado fica detectável — a sessão antiga já
    /// consta revogada.
    /// </summary>
    public ResultadoDeSessao Rotacionar(Sessao sessaoAtual, Usuario usuario)
    {
        var refreshToken = tokens.GerarRefreshToken();

        var nova = sessaoAtual.Rotacionar(
            tokens.HashDeRefreshToken(refreshToken),
            relogio.Agora,
            tokens.ValidadeDoRefreshToken);

        sessoes.Adicionar(nova);

        return Montar(usuario, refreshToken);
    }

    private ResultadoDeSessao Montar(Usuario usuario, string refreshToken)
    {
        var acesso = tokens.EmitirAcesso(usuario);

        return new ResultadoDeSessao(
            new SessaoResposta(acesso.Token, acesso.ExpiraEmSegundos, UsuarioResposta.De(usuario)),
            refreshToken);
    }
}

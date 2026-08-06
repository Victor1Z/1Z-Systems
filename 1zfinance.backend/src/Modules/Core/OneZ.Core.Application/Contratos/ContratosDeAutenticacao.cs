using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Enums;

namespace OneZ.Core.Application.Contratos;

/// <summary>
/// Espelha <c>UsuarioAutenticado</c> de <c>src/core/auth/tipos.ts</c>. Sem <c>SenhaHash</c>:
/// o hash nunca sai da camada de autenticação.
/// </summary>
public sealed record UsuarioResposta(
    Guid Id,
    string Nome,
    string Email,
    string FusoHorario,
    string Idioma,
    StatusUsuario Status,
    DateTimeOffset DataCriacao)
{
    public static UsuarioResposta De(Usuario usuario) => new(
        usuario.Id,
        usuario.Nome,
        usuario.Email,
        usuario.FusoHorario,
        usuario.Idioma,
        usuario.Status,
        usuario.DataCriacao);
}

/// <summary>
/// Espelha <c>RespostaSessao</c> do frontend. O refresh token <b>não</b> aparece aqui de
/// propósito — ele viaja em cookie <c>HttpOnly</c> e nunca é exposto ao JavaScript.
/// </summary>
public sealed record SessaoResposta(string AccessToken, int ExpiraEm, UsuarioResposta Usuario);

/// <summary>
/// O que o caso de uso devolve ao controller: a resposta serializável mais o refresh token
/// em claro, que sai da aplicação apenas para virar cookie e nunca corpo de resposta.
/// </summary>
public sealed record ResultadoDeSessao(SessaoResposta Resposta, string RefreshToken);

public sealed record DadosDeCadastro(string Nome, string Email, string Senha);

public sealed record Credenciais(string Email, string Senha);

/// <summary>Rastro da requisição gravado em <c>core.sessao</c> para a tela de sessões ativas.</summary>
public sealed record OrigemDaRequisicao(string? EnderecoIp, string? Dispositivo);

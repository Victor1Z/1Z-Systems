using Microsoft.Extensions.Options;
using OneZ.Core.Application.Contratos;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Grava e lê o refresh token em cookie <c>HttpOnly</c>.
/// </summary>
/// <remarks>
/// O refresh token é a única credencial de longa duração do sistema, e por isso <b>nunca</b>
/// aparece no corpo da resposta: com <c>HttpOnly</c>, um XSS não consegue lê-lo. O access token,
/// que o JavaScript precisa mandar no header, vive só em memória do lado do cliente — que é o
/// desenho de <c>armazenamento-token.ts</c>.
///
/// <c>SameSite=Lax</c> e não <c>None</c>: em desenvolvimento o frontend está em
/// <c>localhost:5173</c> e a API em <c>localhost:5000</c> — origens diferentes, mesmo <i>site</i>,
/// então o cookie viaja. <c>None</c> exigiria <c>Secure</c> e não funcionaria em HTTP local, além
/// de abrir o cookie para requisições de terceiros de verdade.
/// </remarks>
public sealed class CookieDeSessao(IOptions<OpcoesDeJwt> opcoes)
{
    public const string Nome = "onez_refresh";

    /// <summary>
    /// Escopo restrito às rotas que precisam dele: login, logout e renovação. O cookie não
    /// acompanha nenhuma requisição de <c>/finance</c>.
    /// </summary>
    private const string Caminho = "/api/v1/core";

    private readonly OpcoesDeJwt _opcoes = opcoes.Value;

    public string? Ler(HttpRequest requisicao) =>
        requisicao.Cookies.TryGetValue(Nome, out var valor) && !string.IsNullOrWhiteSpace(valor)
            ? valor
            : null;

    public void Definir(HttpResponse resposta, string refreshToken) =>
        resposta.Cookies.Append(Nome, refreshToken, Opcoes(resposta.HttpContext, DateTimeOffset.UtcNow.AddDays(_opcoes.DiasDeRefresh)));

    public void Remover(HttpResponse resposta) =>
        // Mesmo caminho e mesmos atributos da gravação: cookie apagado com Path diferente
        // deixaria o original vivo no navegador.
        resposta.Cookies.Append(Nome, string.Empty, Opcoes(resposta.HttpContext, DateTimeOffset.UnixEpoch));

    private static CookieOptions Opcoes(HttpContext contexto, DateTimeOffset expiraEm) => new()
    {
        HttpOnly = true,
        // Secure segue o esquema da requisição: obrigatório em produção (HTTPS) e impossível
        // em HTTP local, onde o navegador descartaria o cookie silenciosamente.
        Secure = contexto.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = Caminho,
        Expires = expiraEm,
        IsEssential = true,
    };

    /// <summary>Grava o cookie e devolve só a parte serializável da sessão.</summary>
    public SessaoResposta Aplicar(HttpResponse resposta, ResultadoDeSessao resultado)
    {
        Definir(resposta, resultado.RefreshToken);

        return resultado.Resposta;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Autenticacao;
using OneZ.Api.Models.Autenticacao;
using OneZ.Api.Models.Comum;
using OneZ.Core.Application.CasosDeUso.Autenticacao;
using OneZ.Core.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// Ciclo de vida da sessão: entrar, renovar e sair.
/// </summary>
/// <remarks>
/// <b>A sessão é um recurso, e os verbos seguem isso:</b> <c>POST</c> cria (login),
/// <c>DELETE</c> destrói (logout). Não existe <c>/login</c> nem <c>/logout</c> — é o desenho que
/// <c>auth-api.ts</c> já consome.
///
/// Em todas as três, o refresh token entra e sai por cookie <c>HttpOnly</c>, nunca pelo corpo.
/// </remarks>
[AllowAnonymous]
[Route("api/v1/core/sessao")]
public sealed class SessaoController(CookieDeSessao cookie) : ControladorDeApi
{
    /// <summary>Login. Um 401 aqui é senha errada, não sessão expirada.</summary>
    [HttpPost]
    public async Task<ActionResult<Envelope<SessaoResposta>>> Entrar(
        [FromBody] LoginRequisicao requisicao,
        [FromServices] AutenticarUsuario autenticar,
        CancellationToken cancelamento)
    {
        var resultado = await autenticar.ExecutarAsync(requisicao.ParaContrato(), Origem(), cancelamento);

        return Envelopar(cookie.Aplicar(Response, resultado));
    }

    /// <summary>
    /// Renova a sessão a partir do cookie. Chamado no carregamento da página — o access token só
    /// existe em memória e se perde no F5 — e pelo interceptor do axios ao tomar 401.
    /// </summary>
    /// <remarks>
    /// O refresh token é <b>rotacionado</b>: o antigo fica revogado apontando para o novo, de modo
    /// que reuso de um token já gasto (indício de roubo) não encontra sessão válida.
    /// </remarks>
    [HttpPost("renovar")]
    public async Task<ActionResult<Envelope<SessaoResposta>>> Renovar(
        [FromServices] RenovarSessao renovar,
        CancellationToken cancelamento)
    {
        var resultado = await renovar.ExecutarAsync(cookie.Ler(Request), cancelamento);

        return Envelopar(cookie.Aplicar(Response, resultado));
    }

    /// <summary>
    /// Logout: revoga <b>esta</b> sessão e apaga o cookie. Sair no notebook não derruba o celular.
    /// </summary>
    [HttpDelete]
    public async Task<IActionResult> Sair(
        [FromServices] EncerrarSessao encerrar,
        CancellationToken cancelamento)
    {
        await encerrar.ExecutarAsync(cookie.Ler(Request), cancelamento);

        cookie.Remover(Response);

        return NoContent();
    }

    /// <summary>
    /// Rastro gravado em <c>core.sessao</c>, que é o que permite a tela de sessões ativas
    /// mostrar "de onde" cada uma foi aberta.
    /// </summary>
    private OrigemDaRequisicao Origem() => new(
        HttpContext.Connection.RemoteIpAddress?.ToString(),
        Request.Headers.UserAgent.ToString() is { Length: > 0 } agente
            ? agente[..Math.Min(agente.Length, 255)]
            : null);
}

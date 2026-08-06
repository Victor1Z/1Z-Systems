using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Autenticacao;
using OneZ.Api.Models.Autenticacao;
using OneZ.Api.Models.Comum;
using OneZ.Core.Application.CasosDeUso.Autenticacao;
using OneZ.Core.Application.Contratos;

namespace OneZ.Api.Controllers;

[Route("api/v1/core/usuarios")]
public sealed class UsuariosController(CookieDeSessao cookie) : ControladorDeApi
{
    /// <summary>
    /// Cadastro. Devolve <b>sessão autenticada</b>, não só o usuário criado: o frontend entra
    /// direto no app depois do cadastro, e um segundo passo de login pediria a senha que o
    /// usuário acabou de digitar.
    /// </summary>
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<Envelope<SessaoResposta>>> Cadastrar(
        [FromBody] CadastroRequisicao requisicao,
        [FromServices] CadastrarUsuario cadastrar,
        CancellationToken cancelamento)
    {
        var origem = new OrigemDaRequisicao(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString());

        var resultado = await cadastrar.ExecutarAsync(requisicao.ParaContrato(), origem, cancelamento);

        return Envelopar(cookie.Aplicar(Response, resultado));
    }

    /// <summary>Perfil de quem está autenticado.</summary>
    [HttpGet("eu")]
    public async Task<ActionResult<Envelope<UsuarioResposta>>> Eu(
        [FromServices] ObterUsuarioAutenticado obter,
        CancellationToken cancelamento) =>
        Envelopar(await obter.ExecutarAsync(cancelamento));
}

/// <summary>Recuperação de senha.</summary>
/// <remarks>
/// Sempre 204, exista ou não o e-mail. A resposta idêntica é a proteção: distinguir os dois casos
/// transformaria a tela em verificador de cadastro. Ver <see cref="SolicitarRecuperacaoDeSenha"/>
/// para o que ainda falta (envio de e-mail).
/// </remarks>
[AllowAnonymous]
[Route("api/v1/core/senha")]
public sealed class SenhaController : ControladorDeApi
{
    [HttpPost("recuperacao")]
    public async Task<IActionResult> Solicitar(
        [FromBody] RecuperacaoDeSenhaRequisicao requisicao,
        [FromServices] SolicitarRecuperacaoDeSenha solicitar,
        CancellationToken cancelamento)
    {
        await solicitar.ExecutarAsync(requisicao.Email, cancelamento);

        return NoContent();
    }
}

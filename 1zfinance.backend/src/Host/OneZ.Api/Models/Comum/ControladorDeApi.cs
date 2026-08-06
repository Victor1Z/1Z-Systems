using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OneZ.Api.Models.Comum;

/// <summary>
/// Base dos controllers de negócio: exige autenticação e envelopa a resposta de sucesso.
/// </summary>
/// <remarks>
/// <c>[Authorize]</c> fica aqui, na base, e não em cada controller. É a diferença entre esquecer
/// um atributo (endpoint aberto) e esquecer <c>[AllowAnonymous]</c> (endpoint fechado que devolve
/// 401 e é notado na primeira chamada) — o erro por omissão precisa ser o seguro.
/// </remarks>
[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ControladorDeApi : ControllerBase
{
    /// <summary>Sucesso vai em <c>data</c>; erro vai em <c>ProblemDetails</c>. Convenção do README raiz.</summary>
    protected ActionResult<Envelope<T>> Envelopar<T>(T conteudo) => Ok(Envelope<T>.De(conteudo));
}

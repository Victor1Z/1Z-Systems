using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Diagnostico;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Api.Controllers;

/// <summary>
/// Diagnóstico de infraestrutura: confirma que os schemas de todos os módulos estão migrados.
/// </summary>
/// <remarks>
/// Fica fora do versionamento <c>/api/v1/&lt;modulo&gt;/&lt;recurso&gt;</c> de propósito — é
/// endpoint de operação, consumido por health check de container e não pelo frontend.
/// </remarks>
[ApiController]
[Route("saude")]
public sealed class SaudeController(IEnumerable<IDiagnosticoDoModulo> diagnosticos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Envelope<SaudeResposta>>> Obter(CancellationToken cancelamento)
    {
        var estados = new List<SaudeDoModulo>();

        foreach (var diagnostico in diagnosticos)
        {
            var estado = await diagnostico.ObterEstadoAsync(cancelamento);

            estados.Add(new SaudeDoModulo(diagnostico.Modulo, estado.BancoAcessivel, estado.MigrationsPendentes));
        }

        var resposta = new SaudeResposta(estados.All(modulo => modulo.BancoAcessivel), estados);

        // 503 quando algum módulo não responde: quem orquestra container precisa distinguir
        // "de pé" de "de pé mas sem banco".
        return resposta.BancoAcessivel
            ? Ok(Envelope<SaudeResposta>.De(resposta))
            : StatusCode(StatusCodes.Status503ServiceUnavailable, Envelope<SaudeResposta>.De(resposta));
    }
}

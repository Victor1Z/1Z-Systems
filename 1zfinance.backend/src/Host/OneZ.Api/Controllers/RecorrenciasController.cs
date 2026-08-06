using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Recorrencias;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// <c>finance.recorrencia</c> — a <b>regra</b> que gera lançamentos, não o lançamento.
/// </summary>
/// <remarks>
/// Recorrência ≠ parcelamento: aqui o número de cobranças pode ser indefinido. É a decisão
/// funcional nº 1 do projeto, e é o que faz a estratégia híbrida do D-003 existir — a regra fica
/// guardada e só 12 meses de ocorrências são materializados.
/// </remarks>
[Route("api/v1/finance/recorrencias")]
public sealed class RecorrenciasController(ServicoDeRecorrencias recorrencias) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<RecorrenciaResposta>>>> Listar(CancellationToken cancelamento) =>
        Envelopar(await recorrencias.ListarAsync(cancelamento));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<RecorrenciaResposta>>> Obter(Guid id, CancellationToken cancelamento) =>
        Envelopar(await recorrencias.ObterAsync(id, cancelamento));

    /// <summary>Cria a série e já materializa a janela de 12 meses — sem isso a tela de transações não mostraria nada.</summary>
    [HttpPost]
    public async Task<ActionResult<Envelope<RecorrenciaResposta>>> Criar(
        [FromBody] RecorrenciaRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var recorrencia = await recorrencias.CriarAsync(requisicao.ParaContrato(), cancelamento);

        return CreatedAtAction(
            nameof(Obter),
            new { id = recorrencia.Id },
            Envelope<RecorrenciaResposta>.De(recorrencia));
    }

    /// <summary>
    /// Altera a série. O <c>escopo</c> vem no corpo e é <b>obrigatório</b> (lacuna L-10): sem ele
    /// não há como saber se a mudança vale para uma ocorrência ou para a série inteira.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<RecorrenciaResposta>>> Atualizar(
        Guid id,
        [FromBody] AtualizacaoDeRecorrenciaRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await recorrencias.AtualizarAsync(
            id,
            requisicao.ParaContrato(),
            requisicao.Escopo!.Value,
            cancelamento));

    /// <summary>Encerra: para de gerar, preserva o que já foi gerado.</summary>
    [HttpPost("{id:guid}/encerrar")]
    public async Task<ActionResult<Envelope<RecorrenciaResposta>>> Encerrar(Guid id, CancellationToken cancelamento) =>
        Envelopar(await recorrencias.EncerrarAsync(id, cancelamento));

    /// <summary>Exclui a série. O <c>escopo</c> vem na query string, porque <c>DELETE</c> não tem corpo.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(
        Guid id,
        [FromQuery] EscopoRecorrencia escopo,
        CancellationToken cancelamento)
    {
        await recorrencias.ExcluirAsync(id, escopo, cancelamento);

        return NoContent();
    }

    /// <summary>
    /// Materializa a janela de 12 meses (D-003). <b>Idempotente</b>: acionar duas vezes não
    /// duplica ocorrência — quem garante isso é o índice único
    /// <c>ux_recorrencia_ocorrencia</c>, não o contador da série.
    /// </summary>
    [HttpPost("{id:guid}/gerar-ocorrencias")]
    public async Task<ActionResult<Envelope<GeracaoDeOcorrenciasResposta>>> GerarOcorrencias(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await recorrencias.GerarOcorrenciasAsync(id, cancelamento));
}

/// <summary>
/// <c>finance.parcelamento</c> — compra dividida em número determinado de parcelas.
/// </summary>
[Route("api/v1/finance/parcelamentos")]
public sealed class ParcelamentosController(ServicoDeParcelamentos parcelamentos) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<ParcelamentoResposta>>>> Listar(CancellationToken cancelamento) =>
        Envelopar(await parcelamentos.ListarAsync(cancelamento));

    /// <summary>
    /// Antecipação de parcelas — <b>não implementado</b>, e de propósito.
    /// </summary>
    /// <remarks>
    /// As lacunas L-03 e L-04 seguem abertas: não está decidido o que acontece com juros embutidos
    /// nem com parcela já lançada em fatura fechada. Um palpite aqui produziria número errado em
    /// dinheiro, que é pior que a ausência do recurso — e o 501 diz isso ao cliente em vez de
    /// deixar a rota respondendo 404 como se o endpoint não existisse.
    /// </remarks>
    [HttpPost("{id:guid}/antecipar")]
    public IActionResult Antecipar(Guid id) => Problem(
        statusCode: StatusCodes.Status501NotImplemented,
        type: "nao_implementado",
        title: "A antecipação de parcelas ainda não está disponível.",
        detail: "Depende das regras de juros e de fatura fechada, que entram junto com o módulo de cartões.");
}

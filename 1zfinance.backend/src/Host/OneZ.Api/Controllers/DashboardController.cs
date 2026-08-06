using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// Números do dashboard financeiro. Todos calculados aqui, nenhum somado na tela (D-018).
/// </summary>
/// <remarks>
/// <c>mesReferencia</c> chega no formato <c>yyyy-MM</c>, o mesmo que <c>mesReferenciaAtual()</c>
/// produz no frontend.
/// </remarks>
[Route("api/v1/finance/dashboard")]
public sealed class DashboardController(ServicoDoDashboard dashboard) : ControladorDeApi
{
    /// <summary>
    /// Resumo do mês. Realizado e projetado vêm <b>separados</b>: o primeiro é o que já aconteceu,
    /// o segundo inclui o que ainda vai acontecer. Somar os dois num número só é o que faz o
    /// usuário achar que tem dinheiro que ainda não entrou.
    /// </summary>
    [HttpGet("resumo")]
    public async Task<ActionResult<Envelope<ResumoMensalResposta>>> Resumo(
        [FromQuery] string mesReferencia,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterResumoAsync(mesReferencia, cancelamento));

    /// <summary>
    /// Um ponto por dia do mês, com saldo acumulado. <c>projetado</c> marca a fronteira entre
    /// extrato e projeção — o gráfico muda de traço a partir dela.
    /// </summary>
    [HttpGet("fluxo-caixa")]
    public async Task<ActionResult<Envelope<IReadOnlyList<PontoFluxoCaixaResposta>>>> FluxoDeCaixa(
        [FromQuery] string mesReferencia,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterFluxoDeCaixaAsync(mesReferencia, cancelamento));

    [HttpGet("gastos-por-categoria")]
    public async Task<ActionResult<Envelope<IReadOnlyList<GastoPorCategoriaResposta>>>> GastosPorCategoria(
        [FromQuery] string mesReferencia,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterGastosPorCategoriaAsync(mesReferencia, cancelamento));
}

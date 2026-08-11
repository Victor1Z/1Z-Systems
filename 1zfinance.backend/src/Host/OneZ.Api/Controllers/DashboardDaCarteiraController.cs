using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Carteiras;
using OneZ.Api.Models.Comum;
using OneZ.Carteira.Application.CasosDeUso;
using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Api.Controllers;

/// <summary>
/// Números da carteira. Todos calculados aqui a partir das movimentações, nenhum somado na tela
/// e nenhum lido de coluna — mesmo princípio de D-018 no Finance.
/// </summary>
[Route("api/v1/carteira/dashboard")]
public sealed class DashboardDaCarteiraController(
    ServicoDoDashboardDaCarteira dashboard,
    ServicoDeAlocacao alocacao,
    ServicoDeCotacoes cotacoes) : ControladorDeApi
{
    /// <summary>
    /// Consolidado: patrimônio, custo, rentabilidade, posição de cada papel e comparação com a
    /// meta de alocação.
    /// </summary>
    /// <remarks>
    /// <c>cotacoesIndisponiveis</c> não é detalhe de log: quando a fonte de preço está fora do ar
    /// ou a classe ainda não tem provedor (C-01), o patrimônio exibido está incompleto, e a tela
    /// precisa dizer isso em vez de mostrar um número menor sem explicação.
    /// </remarks>
    [HttpGet("resumo")]
    public async Task<ActionResult<Envelope<ResumoDaCarteiraResposta>>> Resumo(
        [FromQuery] Guid? carteiraId,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterResumoAsync(carteiraId, cancelamento));

    /// <summary>
    /// Curva de <b>custo investido</b> ao longo do tempo (C-03) — quanto já foi aportado, não
    /// quanto a carteira valia. Marcação a mercado retroativa exigiria preço histórico diário,
    /// que esta entrega não busca.
    /// </summary>
    [HttpGet("evolucao")]
    public async Task<ActionResult<Envelope<IReadOnlyList<PontoDeEvolucaoResposta>>>> Evolucao(
        [FromQuery] Guid? carteiraId,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? ate,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterEvolucaoAsync(carteiraId, new PeriodoDoDashboard(desde, ate), cancelamento));

    /// <summary>Metas de alocação por classe de ativo (C-04).</summary>
    [HttpGet("alocacao")]
    public async Task<ActionResult<Envelope<IReadOnlyList<MetaDaClasse>>>> Alocacao(
        [FromQuery] Guid? carteiraId,
        CancellationToken cancelamento) =>
        Envelopar(await alocacao.ListarAsync(carteiraId, cancelamento));

    /// <summary>
    /// Substitui a alocação inteira da carteira — <c>PUT</c> e não <c>PATCH</c> por classe porque
    /// é assim que a tela funciona: o usuário ajusta os percentuais juntos e salva uma vez.
    /// </summary>
    [HttpPut("alocacao")]
    public async Task<ActionResult<Envelope<IReadOnlyList<MetaDaClasse>>>> DefinirAlocacao(
        [FromQuery] Guid? carteiraId,
        [FromBody] AlocacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await alocacao.DefinirAsync(carteiraId, requisicao.ParaContrato(), cancelamento));

    /// <summary>
    /// Preço sugerido para a tela de nova movimentação. <b>Preço nulo é resposta normal</b>, não
    /// erro: sem token, sem rede ou em classe ainda sem provedor, a tela deixa o campo em branco
    /// e o usuário digita o valor da nota de corretagem.
    /// </summary>
    [HttpGet("cotacao")]
    public async Task<ActionResult<Envelope<CotacaoResposta>>> Cotacao(
        [FromQuery] string codigo,
        [FromQuery] TipoAtivo tipoAtivo,
        CancellationToken cancelamento) =>
        Envelopar(await cotacoes.ObterAsync(codigo, tipoAtivo, cancelamento));
}

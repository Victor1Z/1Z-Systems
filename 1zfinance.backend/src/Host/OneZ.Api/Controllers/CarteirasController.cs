using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Carteiras;
using OneZ.Api.Models.Comum;
using OneZ.Carteira.Application.CasosDeUso;
using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Enums;
using OneZ.Carteira.Domain.Repositorios;

namespace OneZ.Api.Controllers;

/// <summary>
/// <c>carteira.carteira</c> — o seletor de carteira. Um usuário pode ter várias e alterna entre
/// elas; tudo mais no módulo opera no contexto da carteira selecionada.
/// </summary>
/// <remarks>
/// Em todo endpoint do módulo, <c>carteiraId</c> é <b>opcional</b>: omitido, vale a carteira
/// selecionada do usuário (C-06). É o que permite a mesma rota servir a tela normal e uma
/// consulta dirigida a outra carteira, sem duplicar endpoint.
/// </remarks>
[Route("api/v1/carteira/carteiras")]
public sealed class CarteirasController(ServicoDeCarteiras carteiras) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<CarteiraResposta>>>> Listar(
        CancellationToken cancelamento) =>
        Envelopar(await carteiras.ListarAsync(cancelamento));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<CarteiraResposta>>> Obter(Guid id, CancellationToken cancelamento) =>
        Envelopar(await carteiras.ObterAsync(id, cancelamento));

    /// <summary>A carteira criada já passa a ser a selecionada — ver <c>ServicoDeCarteiras.CriarAsync</c>.</summary>
    [HttpPost]
    public async Task<ActionResult<Envelope<CarteiraResposta>>> Criar(
        [FromBody] CarteiraRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var carteira = await carteiras.CriarAsync(requisicao.ParaContrato(), cancelamento);

        return CreatedAtAction(nameof(Obter), new { id = carteira.Id }, Envelope<CarteiraResposta>.De(carteira));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<CarteiraResposta>>> Atualizar(
        Guid id,
        [FromBody] CarteiraRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await carteiras.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>
    /// Carteira com movimentações é <b>inativada</b>, não apagada — apagá-la levaria junto todo o
    /// histórico de custo e rentabilidade. Sem nenhuma movimentação, é removida de fato.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento)
    {
        await carteiras.ExcluirAsync(id, cancelamento);

        return NoContent();
    }

    /// <summary>
    /// Troca a carteira ativa. Ação de negócio com efeito próprio (grava preferência do usuário),
    /// e não edição de campo — por isso endpoint dedicado e não um <c>PATCH selecionada</c>.
    /// </summary>
    [HttpPost("{id:guid}/selecionar")]
    public async Task<ActionResult<Envelope<CarteiraResposta>>> Selecionar(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await carteiras.SelecionarAsync(id, cancelamento));
}

/// <summary>
/// <c>carteira.ativo</c> — os papéis de uma carteira. Sem POST nem DELETE: o ativo nasce da
/// primeira movimentação e morre com a última.
/// </summary>
[Route("api/v1/carteira/ativos")]
public sealed class AtivosController(
    ServicoDeAtivos ativos,
    ServicoDoDashboardDaCarteira dashboard) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<AtivoResposta>>>> Listar(
        [FromQuery] Guid? carteiraId,
        CancellationToken cancelamento) =>
        Envelopar(await ativos.ListarAsync(carteiraId, cancelamento));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<AtivoResposta>>> Obter(Guid id, CancellationToken cancelamento) =>
        Envelopar(await ativos.ObterAsync(id, cancelamento));

    /// <summary>
    /// Posição consolidada do papel: quantidade, preço médio, custo, proventos e — quando a fonte
    /// responde — preço atual, variação e rentabilidade. Tudo calculado a partir das
    /// movimentações, nada lido de coluna.
    /// </summary>
    [HttpGet("{id:guid}/posicao")]
    public async Task<ActionResult<Envelope<PosicaoResposta>>> Posicao(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await dashboard.ObterPosicaoAsync(id, cancelamento));

    /// <summary>Corrige classe e nome. O código é imutável — ver <c>Ativo.Atualizar</c>.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<AtivoResposta>>> Atualizar(
        Guid id,
        [FromBody] AtivoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await ativos.AtualizarAsync(id, requisicao.TipoAtivo, requisicao.Nome, cancelamento));
}

/// <summary>
/// <c>carteira.movimentacao</c> — o fato original de onde todo número do módulo é derivado.
/// </summary>
[Route("api/v1/carteira/movimentacoes")]
public sealed class MovimentacoesController(ServicoDeMovimentacoes movimentacoes) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<PaginaDe<MovimentacaoResposta>>>> Listar(
        [FromQuery] Guid? carteiraId,
        [FromQuery] Guid? ativoId,
        [FromQuery] TipoAtivo? tipoAtivo,
        [FromQuery] TipoMovimentacao? tipo,
        [FromQuery] DateOnly? dataInicio,
        [FromQuery] DateOnly? dataFim,
        [FromQuery] string? texto,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = 25,
        CancellationToken cancelamento = default)
    {
        var filtro = new FiltroDeMovimentacoes
        {
            CarteiraId = carteiraId ?? Guid.Empty,
            AtivoId = ativoId,
            TipoAtivo = tipoAtivo,
            Tipo = tipo,
            DataInicio = dataInicio,
            DataFim = dataFim,
            Texto = texto,
            Pagina = pagina < 1 ? 1 : pagina,
            TamanhoPagina = Math.Clamp(tamanhoPagina, 1, 200),
        };

        return Envelopar(await movimentacoes.ListarAsync(filtro, cancelamento));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<MovimentacaoResposta>>> Obter(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await movimentacoes.ObterAsync(id, cancelamento));

    /// <summary>
    /// Compra ou venda. O ativo é identificado por código e tipo, não por id: quem lança digita
    /// "PETR4", e o papel é criado na carteira se ainda não existir.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Envelope<MovimentacaoResposta>>> Registrar(
        [FromQuery] Guid? carteiraId,
        [FromBody] NegocioRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var movimentacao = await movimentacoes.RegistrarNegocioAsync(
            carteiraId,
            requisicao.ParaContrato(),
            cancelamento);

        return CreatedAtAction(
            nameof(Obter),
            new { id = movimentacao.Id },
            Envelope<MovimentacaoResposta>.De(movimentacao));
    }

    /// <summary>
    /// Dividendo ou JCP. Rota própria porque o payload é outro — um valor recebido não tem
    /// quantidade nem preço unitário, e pedir os dois na mesma tela de compra confundiria o
    /// lançamento mais comum de quem tem FII.
    /// </summary>
    [HttpPost("proventos")]
    public async Task<ActionResult<Envelope<MovimentacaoResposta>>> RegistrarProvento(
        [FromQuery] Guid? carteiraId,
        [FromBody] ProventoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var movimentacao = await movimentacoes.RegistrarProventoAsync(
            carteiraId,
            requisicao.ParaContrato(),
            cancelamento);

        return CreatedAtAction(
            nameof(Obter),
            new { id = movimentacao.Id },
            Envelope<MovimentacaoResposta>.De(movimentacao));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<MovimentacaoResposta>>> Atualizar(
        Guid id,
        [FromBody] CorrecaoDeMovimentacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await movimentacoes.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>
    /// Exclusão <b>física</b>, ao contrário de <c>finance.transacao</c> (D-015) — ver
    /// <c>ServicoDeMovimentacoes.ExcluirAsync</c> para a diferença de significado entre as duas.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento)
    {
        await movimentacoes.ExcluirAsync(id, cancelamento);

        return NoContent();
    }
}

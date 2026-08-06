using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Contas;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// <c>finance.conta</c> — onde o dinheiro está.
/// </summary>
[Route("api/v1/finance/contas")]
public sealed class ContasController(ServicoDeContas contas) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<ContaResposta>>>> Listar(CancellationToken cancelamento) =>
        Envelopar(await contas.ListarAsync(cancelamento));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<ContaResposta>>> Obter(Guid id, CancellationToken cancelamento) =>
        Envelopar(await contas.ObterAsync(id, cancelamento));

    [HttpPost]
    public async Task<ActionResult<Envelope<ContaResposta>>> Criar(
        [FromBody] ContaRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var conta = await contas.CriarAsync(requisicao.ParaContrato(), cancelamento);

        return CreatedAtAction(nameof(Obter), new { id = conta.Id }, Envelope<ContaResposta>.De(conta));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<ContaResposta>>> Atualizar(
        Guid id,
        [FromBody] ContaRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await contas.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>
    /// Conta com histórico é <b>inativada</b>, não apagada — apagá-la invalidaria o saldo de todo
    /// período passado. Sem nenhuma transação, é removida de fato.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento)
    {
        await contas.ExcluirAsync(id, cancelamento);

        return NoContent();
    }

    /// <summary>
    /// Saldo sempre calculado no backend (D-018). Devolve <b>dois</b> números: atual (só o que foi
    /// liquidado) e projetado (com previstos e pendentes do mês) — confundi-los na interface é o
    /// erro clássico de sistema financeiro.
    /// </summary>
    [HttpGet("{id:guid}/saldo")]
    public async Task<ActionResult<Envelope<SaldoContaResposta>>> Saldo(Guid id, CancellationToken cancelamento) =>
        Envelopar(await contas.ObterSaldoAsync(id, cancelamento));
}

/// <summary>
/// <c>finance.categoria</c> — hierarquia de receitas e despesas.
/// </summary>
[Route("api/v1/finance/categorias")]
public sealed class CategoriasController(ServicoDeCategorias categorias) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<CategoriaResposta>>>> Listar(CancellationToken cancelamento) =>
        Envelopar(await categorias.ListarAsync(cancelamento));

    [HttpPost]
    public async Task<ActionResult<Envelope<CategoriaResposta>>> Criar(
        [FromBody] Models.Categorias.CategoriaRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await categorias.CriarAsync(requisicao.ParaContrato(), cancelamento));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<CategoriaResposta>>> Atualizar(
        Guid id,
        [FromBody] Models.Categorias.CategoriaRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await categorias.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>Categoria em uso, ou com subcategorias, é inativada — apagá-la deixaria lançamentos antigos sem classificação.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento)
    {
        await categorias.ExcluirAsync(id, cancelamento);

        return NoContent();
    }
}

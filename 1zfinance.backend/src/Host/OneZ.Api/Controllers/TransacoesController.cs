using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Transacoes;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// <c>finance.transacao</c> — a ocorrência financeira, entidade central do sistema (D-010).
/// </summary>
/// <remarks>
/// As transições de estado são <b>endpoints próprios</b>, e não <c>PATCH status</c>: liquidar
/// define data e valor efetivo e mexe no saldo; estornar limpa os dois; cancelar e reabrir têm
/// pré-condições distintas. Um <c>PATCH</c> genérico esconderia essas diferenças e deixaria o
/// cliente decidir a transição — que é exatamente o que a máquina de estados do D-019 impede.
/// </remarks>
[Route("api/v1/finance/transacoes")]
public sealed class TransacoesController(ServicoDeTransacoes transacoes) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<PaginaDe<TransacaoResposta>>>> Listar(
        [FromQuery] FiltrosDeTransacaoRequisicao filtros,
        CancellationToken cancelamento) =>
        Envelopar(await transacoes.ListarAsync(filtros.ParaContrato(), cancelamento));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Obter(Guid id, CancellationToken cancelamento) =>
        Envelopar(await transacoes.ObterAsync(id, cancelamento));

    [HttpPost]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Criar(
        [FromBody] TransacaoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var transacao = await transacoes.CriarAsync(requisicao.ParaContrato(), cancelamento);

        return CreatedAtAction(nameof(Obter), new { id = transacao.Id }, Envelope<TransacaoResposta>.De(transacao));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Atualizar(
        Guid id,
        [FromBody] TransacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await transacoes.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>Exclusão <b>lógica</b> (D-015): sai das consultas, permanece na tabela com o rastro de quem excluiu e por quê.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(
        Guid id,
        [FromQuery] string? motivo,
        CancellationToken cancelamento)
    {
        await transacoes.ExcluirAsync(id, motivo, cancelamento);

        return NoContent();
    }

    /// <summary>Liquidação: sempre do valor total (D-004). Despesa vira <c>Paga</c>, receita vira <c>Recebida</c>.</summary>
    [HttpPost("{id:guid}/liquidar")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Liquidar(
        Guid id,
        [FromBody] LiquidacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await transacoes.LiquidarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>Estorno de liquidação feita por engano: volta para <c>Pendente</c> sem cancelar nem recriar o lançamento.</summary>
    [HttpPost("{id:guid}/estornar")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Estornar(Guid id, CancellationToken cancelamento) =>
        Envelopar(await transacoes.EstornarAsync(id, cancelamento));

    /// <summary>Cancelamento. É também como se pula uma ocorrência de recorrência sem encerrar a série.</summary>
    [HttpPost("{id:guid}/cancelar")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Cancelar(
        Guid id,
        [FromBody] CancelamentoRequisicao? requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await transacoes.CancelarAsync(id, requisicao?.Motivo, cancelamento));

    /// <summary><c>Cancelada</c> não é estado terminal (D-019): volta para <c>Pendente</c>.</summary>
    [HttpPost("{id:guid}/reabrir")]
    public async Task<ActionResult<Envelope<TransacaoResposta>>> Reabrir(Guid id, CancellationToken cancelamento) =>
        Envelopar(await transacoes.ReabrirAsync(id, cancelamento));
}

/// <summary>
/// Transferência entre contas próprias.
/// </summary>
/// <remarks>
/// Recurso próprio na API, mas <b>não</b> no banco: o que se cria é um par de linhas em
/// <c>transacao</c> ligadas pelo mesmo <c>transferencia_id</c> (D-017). Por isso a resposta é uma
/// <b>lista</b> de duas transações, e não um objeto — é o que o frontend já tipa em
/// <c>transferenciasApi.criar</c>.
/// </remarks>
[Route("api/v1/finance/transferencias")]
public sealed class TransferenciasController(ServicoDeTransacoes transacoes) : ControladorDeApi
{
    [HttpPost]
    public async Task<ActionResult<Envelope<IReadOnlyList<TransacaoResposta>>>> Criar(
        [FromBody] TransferenciaRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await transacoes.CriarTransferenciaAsync(requisicao.ParaContrato(), cancelamento));
}

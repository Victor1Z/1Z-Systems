using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Importacoes;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Application.Contratos;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Api.Controllers;

/// <summary>
/// Importação automática de extratos bancários (OFX).
/// </summary>
/// <remarks>
/// Os cinco passos obrigatórios de [[05 - Modelo de Dados]] viram <b>dois</b> endpoints e um
/// estado intermediário persistido: <c>POST /</c> faz prévia, duplicidade e sugestão de categoria
/// e devolve o lote pendente; <c>POST /{id}/confirmar</c> aplica os ajustes e grava. Entre um e
/// outro nada existe em <c>finance.transacao</c>.
///
/// A confirmação é <c>POST</c> em subrecurso, e não <c>PUT</c> no lote, pelo mesmo motivo de
/// <c>/transacoes/{id}/liquidar</c>: é execução de regra de negócio com efeito colateral no
/// saldo, não edição de campo.
/// </remarks>
[Route("api/v1/finance/importacoes")]
public sealed class ImportacoesController(ServicoDeImportacao importacoes) : ControladorDeApi
{
    /// <summary>Histórico de importações do usuário, mais recente primeiro.</summary>
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<ImportacaoResposta>>>> Listar(
        CancellationToken cancelamento) =>
        Envelopar(await importacoes.ListarAsync(cancelamento));

    /// <summary>O lote com todas as linhas — o que a tela de prévia consome.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Envelope<PreviaDeImportacaoResposta>>> Obter(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await importacoes.ObterAsync(id, cancelamento));

    /// <summary>
    /// Passos 1 a 4: lê o arquivo, classifica por <c>MEMO</c>, marca duplicidades e devolve a
    /// prévia. <b>Não grava lançamento nenhum.</b>
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(PreviaDeImportacaoRequisicao.TamanhoMaximoEmBytes)]
    public async Task<ActionResult<Envelope<PreviaDeImportacaoResposta>>> GerarPrevia(
        [FromForm] PreviaDeImportacaoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var arquivo = requisicao.Arquivo;

        if (arquivo.Length == 0)
        {
            throw new ExcecaoDeValidacao("arquivo", "O arquivo enviado está vazio.");
        }

        // O limite também é declarado em RequestSizeLimit, que devolve 413 antes de o corpo ser
        // lido. Este segundo teste existe porque a checagem do host pode ser afastada por
        // configuração de proxy, e um 422 explicando o motivo é melhor do que um OutOfMemory.
        if (arquivo.Length > PreviaDeImportacaoRequisicao.TamanhoMaximoEmBytes)
        {
            throw new ExcecaoDeValidacao("arquivo", "O arquivo passa do limite de 10 MB.");
        }

        using var memoria = new MemoryStream(capacity: (int)arquivo.Length);

        await arquivo.CopyToAsync(memoria, cancelamento);

        var previa = await importacoes.GerarPreviaAsync(
            new DadosDaPreviaDeImportacao(requisicao.ContaId, arquivo.FileName, memoria.ToArray()),
            cancelamento);

        return CreatedAtAction(
            nameof(Obter),
            new { id = previa.Importacao.Id },
            Envelope<PreviaDeImportacaoResposta>.De(previa));
    }

    /// <summary>
    /// Passo 5: aplica os ajustes da prévia e grava as transações do lote, numa transação de
    /// banco só — o que garante que nenhum par de transferência (D-017) nasça pela metade.
    /// </summary>
    [HttpPost("{id:guid}/confirmar")]
    public async Task<ActionResult<Envelope<ConfirmacaoDeImportacaoResposta>>> Confirmar(
        Guid id,
        [FromBody] ConfirmacaoDeImportacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await importacoes.ConfirmarAsync(id, requisicao.ParaContrato(), cancelamento));

    /// <summary>Descarta o lote sem gravar nada. Permanece no histórico como recusado.</summary>
    [HttpPost("{id:guid}/descartar")]
    public async Task<ActionResult<Envelope<ImportacaoResposta>>> Descartar(
        Guid id,
        CancellationToken cancelamento) =>
        Envelopar(await importacoes.DescartarAsync(id, cancelamento));
}

/// <summary>
/// O de-para <c>MEMO</c> → categoria usado pela importação.
/// </summary>
/// <remarks>
/// A listagem traz o catálogo de fábrica <b>e</b> as regras do usuário, na mesma ordem de
/// precedência que o classificador aplica — é o que permite a tela explicar por que uma linha foi
/// classificada de determinada forma. Escrita alcança só as regras do usuário: tentar alterar uma
/// regra global responde 404, e não 403, porque para efeito de escrita ela de fato não existe.
/// </remarks>
[Route("api/v1/finance/importacoes/regras")]
public sealed class RegrasDeImportacaoController(ServicoDeRegrasDeImportacao regras) : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<RegraDeImportacaoResposta>>>> Listar(
        CancellationToken cancelamento) =>
        Envelopar(await regras.ListarAsync(cancelamento));

    [HttpPost]
    public async Task<ActionResult<Envelope<RegraDeImportacaoResposta>>> Criar(
        [FromBody] RegraDeImportacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await regras.CriarAsync(requisicao.ParaContrato(), cancelamento));

    /// <summary>Padrão e tipo de correspondência não mudam — ver <c>ServicoDeRegrasDeImportacao.AtualizarAsync</c>.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Envelope<RegraDeImportacaoResposta>>> Atualizar(
        Guid id,
        [FromBody] RegraDeImportacaoRequisicao requisicao,
        CancellationToken cancelamento) =>
        Envelopar(await regras.AtualizarAsync(id, requisicao.ParaContrato(), cancelamento));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento)
    {
        await regras.ExcluirAsync(id, cancelamento);

        return NoContent();
    }
}

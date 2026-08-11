using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Application.Contratos;

/// <summary>
/// Contratos da importação de extratos. Espelham os tipos de
/// <c>1zfinance.frontend/src/modules/finance/types/index.ts</c>, como os demais.
/// </summary>

// ── Entradas ────────────────────────────────────────────────────────────────

/// <param name="ContaId">
/// Conta do sistema onde o extrato será lançado, escolhida pelo usuário. O <c>ACCTID</c> do
/// arquivo nunca cria conta sozinho (Campo 7).
/// </param>
/// <param name="Conteudo">Bytes do arquivo. Quem decide a codificação é o leitor do formato.</param>
public sealed record DadosDaPreviaDeImportacao(
    Guid ContaId,
    string NomeDoArquivo,
    byte[] Conteudo);

/// <summary>Ajuste de uma linha na tela de prévia.</summary>
/// <param name="Incluir">
/// <c>false</c> tira a linha do lote. É como o usuário descarta duplicata que quer manter fora e
/// lançamento que não deseja importar.
/// </param>
/// <param name="ContaContrapartidaId">
/// A outra ponta, obrigatória em transferência interna (D-017). Em débito é a conta de destino;
/// em crédito, a de origem.
/// </param>
public sealed record AjusteDeItemDeImportacao(
    Guid ItemId,
    bool Incluir,
    ClassificacaoDeImportacao Classificacao,
    Guid? CategoriaId,
    Guid? ContaContrapartidaId);

/// <param name="LancarComoLiquidada">
/// Padrão <c>true</c>: extrato só traz o que já aconteceu, e importar como pendente deixaria o
/// saldo errado até o usuário liquidar tudo à mão. <c>false</c> importa como <c>Pendente</c>,
/// para quem prefere conferir antes.
/// </param>
public sealed record DadosDaConfirmacaoDeImportacao(
    IReadOnlyList<AjusteDeItemDeImportacao> Ajustes,
    bool LancarComoLiquidada);

/// <summary>Regra de <c>MEMO</c> criada pelo usuário na prévia.</summary>
public sealed record DadosDaRegraDeImportacao(
    string Padrao,
    TipoCorrespondencia TipoCorrespondencia,
    ClassificacaoDeImportacao Classificacao,
    Guid? CategoriaId,
    bool Ativa,
    string? Descricao);

// ── Respostas ───────────────────────────────────────────────────────────────

/// <param name="SaldoInformado"><c>LEDGERBAL</c> do arquivo — é com ele que o saldo calculado deve fechar.</param>
/// <param name="QuantidadeDuplicada">
/// Linhas já presentes na conta, que vêm desmarcadas na prévia. Contada sobre os itens
/// carregados: na <b>listagem</b> do histórico, que não os carrega, vem zero de propósito — ali
/// os números que valem são <c>QuantidadeLida</c> e <c>QuantidadeImportada</c>, ambos persistidos.
/// </param>
/// <param name="QuantidadePendenteDeConta">
/// Transferências à espera da contrapartida — bloqueiam a confirmação. Mesma ressalva de
/// <paramref name="QuantidadeDuplicada"/> quanto à listagem.
/// </param>
public sealed record ImportacaoResposta(
    Guid Id,
    Guid ContaId,
    string? ContaNome,
    string NomeDoArquivo,
    FormatoDeExtrato Formato,
    string? InstituicaoOrigem,
    string? ContaNoBanco,
    DateOnly PeriodoInicio,
    DateOnly PeriodoFim,
    decimal? SaldoInformado,
    StatusImportacao Status,
    int QuantidadeLida,
    int QuantidadeImportada,
    int QuantidadeDuplicada,
    int QuantidadePendenteDeConta,
    DateTimeOffset DataCriacao,
    DateTimeOffset? DataConfirmacao)
{
    public static ImportacaoResposta De(ImportacaoDeExtrato importacao) => new(
        importacao.Id,
        importacao.ContaId,
        importacao.Conta?.Nome,
        importacao.NomeDoArquivo,
        importacao.Formato,
        importacao.InstituicaoOrigem,
        importacao.ContaNoBanco,
        importacao.PeriodoInicio,
        importacao.PeriodoFim,
        importacao.SaldoInformado,
        importacao.Status,
        importacao.QuantidadeLida,
        importacao.QuantidadeImportada,
        importacao.Itens.Count(item => item.Situacao == SituacaoDoItem.Duplicado),
        importacao.Itens.Count(item => item.Situacao == SituacaoDoItem.RequerContaDestino),
        importacao.DataCriacao,
        importacao.DataConfirmacao);
}

/// <param name="Valor">Sempre positivo. A direção está em <paramref name="EhCredito"/>.</param>
/// <param name="TipoTransacao">Classificação e direção já combinadas — é o que será gravado.</param>
/// <param name="RegraAplicada">Rótulo da regra que produziu a sugestão, para a prévia explicar o "por quê".</param>
public sealed record ItemDeImportacaoResposta(
    Guid Id,
    int Ordem,
    string IdentificadorExterno,
    DateOnly DataMovimento,
    decimal Valor,
    bool EhCredito,
    string Memo,
    ClassificacaoDeImportacao Classificacao,
    TipoTransacao TipoTransacao,
    Guid? CategoriaId,
    string? CategoriaNome,
    string? CategoriaCor,
    Guid? ContaContrapartidaId,
    SituacaoDoItem Situacao,
    string? RegraAplicada,
    Guid? TransacaoId)
{
    public static ItemDeImportacaoResposta De(ItemDeImportacao item, string? regraAplicada) => new(
        item.Id,
        item.Ordem,
        item.IdentificadorExterno,
        item.DataMovimento,
        item.Valor,
        item.EhCredito,
        item.Memo,
        item.Classificacao,
        item.TipoTransacao,
        item.CategoriaId,
        item.Categoria?.Nome,
        item.Categoria?.Cor ?? (item.CategoriaId is null ? null : CategoriaResposta.CorPadrao),
        item.ContaContrapartidaId,
        item.Situacao,
        regraAplicada,
        item.TransacaoId);
}

/// <summary>O lote com os itens — o que a tela de prévia consome.</summary>
/// <param name="ArquivoJaEnviado">
/// Este mesmo arquivo já tem um lote pendente nesta conta. É aviso, não bloqueio: quem garante
/// que nada duplica é o índice único de <c>FITID</c>, e recusar o reenvio impediria o caso
/// legítimo de reimportar depois de descartar por engano.
/// </param>
public sealed record PreviaDeImportacaoResposta(
    ImportacaoResposta Importacao,
    IReadOnlyList<ItemDeImportacaoResposta> Itens,
    bool ArquivoJaEnviado);

/// <param name="Global">
/// Regra de fábrica do sistema. Visível para todos, editável por ninguém — o frontend usa isto
/// para mostrar o cadeado em vez de um botão de editar que responderia 404.
/// </param>
public sealed record RegraDeImportacaoResposta(
    Guid Id,
    string Padrao,
    TipoCorrespondencia TipoCorrespondencia,
    ClassificacaoDeImportacao Classificacao,
    Guid? CategoriaId,
    string? CategoriaNome,
    string? NomeCategoria,
    int Prioridade,
    bool Ativa,
    bool Global,
    string? Descricao)
{
    public static RegraDeImportacaoResposta De(RegraDeImportacao regra) => new(
        regra.Id,
        regra.Padrao,
        regra.TipoCorrespondencia,
        regra.Classificacao,
        regra.CategoriaId,
        regra.Categoria?.Nome,
        regra.NomeCategoria,
        regra.Prioridade,
        regra.Ativa,
        regra.UsuarioId is null,
        regra.Descricao);
}

/// <summary>Retorno de <c>POST /finance/importacoes/{id}/confirmar</c>.</summary>
/// <param name="TransacoesCriadas">
/// Inclui as contrapartidas de transferência: uma linha de extrato que vira par do D-017 conta
/// como duas transações, e esconder isso faria o número não bater com a listagem.
/// </param>
public sealed record ConfirmacaoDeImportacaoResposta(
    Guid ImportacaoId,
    int ItensImportados,
    int TransacoesCriadas,
    int ItensIgnorados);

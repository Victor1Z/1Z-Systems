using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Extratos;

/// <summary>
/// Resultado da leitura de um arquivo de extrato, ainda <b>sem</b> nenhuma decisão de negócio.
/// </summary>
/// <remarks>
/// A fronteira é deliberada: o leitor traduz bytes para este contrato e nada além disso — não
/// classifica, não deduplica, não conhece <c>Transacao</c>. É o que permite acrescentar um banco
/// (ou um formato) sem tocar em regra financeira, que é o pedido do Campo 6 da análise.
/// </remarks>
/// <param name="Instituicao"><c>ORG</c> do cabeçalho — o nome da instituição emissora.</param>
/// <param name="IdentificadorDaInstituicao"><c>FID</c> do cabeçalho — o código dela.</param>
/// <param name="ContaNoBanco"><c>ACCTID</c> — a conta no banco. Só para conferência: nunca cria conta no sistema.</param>
/// <param name="Moeda"><c>CURDEF</c>. Sem multimoeda no MVP (D-020), qualquer valor diferente de BRL é recusado.</param>
/// <param name="SaldoInformado"><c>LEDGERBAL</c> — o saldo que o banco afirma ao fim do período.</param>
public sealed record ExtratoLido(
    FormatoDeExtrato Formato,
    string? Instituicao,
    string? IdentificadorDaInstituicao,
    string? ContaNoBanco,
    string? Moeda,
    DateOnly PeriodoInicio,
    DateOnly PeriodoFim,
    decimal? SaldoInformado,
    IReadOnlyList<LinhaDeExtrato> Linhas);

/// <summary>Uma transação do arquivo (<c>STMTTRN</c>), crua.</summary>
/// <param name="IdentificadorExterno"><c>FITID</c> — chave natural de deduplicação.</param>
/// <param name="DataMovimento"><c>DTPOSTED</c> — quando o banco lançou.</param>
/// <param name="ValorComSinal">
/// <c>TRNAMT</c> como veio: negativo em saída, positivo em entrada. O sinal só é desfeito ao
/// virar <see cref="Entidades.ItemDeImportacao"/>, onde a direção passa a ser um campo próprio.
/// </param>
/// <param name="TipoOriginal"><c>TRNTYPE</c> (<c>DEBIT</c>/<c>CREDIT</c>), guardado para diagnóstico.</param>
/// <param name="Memo"><c>MEMO</c> — tipo de operação e contraparte misturados, sem padrão fixo.</param>
public sealed record LinhaDeExtrato(
    string IdentificadorExterno,
    DateOnly DataMovimento,
    decimal ValorComSinal,
    string? TipoOriginal,
    string Memo);

namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Formato do arquivo de extrato. Só <see cref="Ofx"/> nesta entrega — os demais entram quando
/// aparecer banco ou necessidade que os exija (decisão do Victor, 2026-08-07).
/// </summary>
/// <remarks>
/// O enum já existe com um valor só de propósito: é ele que o roteador de parsers consulta, e
/// acrescentar <c>Csv</c> depois vira uma migration trivial em vez de uma mudança de assinatura.
/// </remarks>
public enum FormatoDeExtrato
{
    Ofx,
}

/// <summary>Ciclo de vida de um lote de importação.</summary>
/// <remarks>
/// O lote nasce <see cref="Pendente"/> na prévia e só sai desse estado por ação explícita do
/// usuário — é o passo 5 do fluxo obrigatório de [[05 - Modelo de Dados]] ("solicitar confirmação
/// antes de salvar"). Nada é gravado em <c>transacao</c> enquanto o lote está pendente.
/// </remarks>
public enum StatusImportacao
{
    /// <summary>Arquivo lido e classificado, aguardando revisão e confirmação na tela de prévia.</summary>
    Pendente,

    /// <summary>Confirmado: as transações foram gravadas em lote.</summary>
    Confirmado,

    /// <summary>Descartado pelo usuário antes de confirmar. Fica no histórico, não vira transação.</summary>
    Descartado,
}

/// <summary>
/// Situação de <b>cada linha</b> do extrato dentro do lote. Determina o que a prévia mostra e o
/// que a confirmação pode gravar.
/// </summary>
public enum SituacaoDoItem
{
    /// <summary>Classificado e pronto para virar transação.</summary>
    Pronto,

    /// <summary>
    /// Já existe transação com este <c>FITID</c> nesta conta. Não é erro: é o passo 3 do fluxo
    /// ("identificar possíveis duplicidades"). Entra na prévia desmarcado.
    /// </summary>
    Duplicado,

    /// <summary>
    /// Reconhecido como transferência interna, mas sem conta de destino escolhida. Bloqueia a
    /// gravação de propósito: no D-017 transferência é um <b>par</b> de linhas, e o extrato só
    /// mostra uma ponta. Importar como despesa por omissão distorceria todo relatório (D-011).
    /// </summary>
    RequerContaDestino,

    /// <summary>Já virou transação — o lote que o contém foi confirmado.</summary>
    Importado,

    /// <summary>Excluído da importação por decisão do usuário na prévia.</summary>
    Ignorado,
}

/// <summary>
/// O que uma regra de <c>MEMO</c> afirma sobre a linha do extrato.
/// </summary>
/// <remarks>
/// Existe porque <c>TRNTYPE</c> (<c>DEBIT</c>/<c>CREDIT</c>) dá apenas a <b>direção</b> do valor,
/// nunca a natureza do lançamento: "Aplicação RDB" e "Pagamento de fatura" são <c>DEBIT</c> e
/// mesmo assim são transferência, não despesa (Campo 7 da análise).
/// </remarks>
public enum ClassificacaoDeImportacao
{
    Despesa,

    Receita,

    /// <summary>
    /// Movimentação entre contas do próprio usuário — vira o par do D-017. Nunca é receita nem
    /// despesa; contabilizá-la como tal duplicaria valores em todo relatório.
    /// </summary>
    TransferenciaInterna,
}

/// <summary>Como o <see cref="Entidades.RegraDeImportacao.Padrao"/> é comparado com o <c>MEMO</c>.</summary>
/// <remarks>
/// Comparação sempre sobre o texto <b>normalizado</b> (maiúsculas, sem acento) dos dois lados —
/// ver <c>NormalizadorDeTexto</c>. Sem isso "Alimentação" e "ALIMENTACAO" seriam padrões distintos.
/// </remarks>
public enum TipoCorrespondencia
{
    /// <summary>O padrão aparece em qualquer posição do MEMO. É o caso da maioria dos nomes de estabelecimento.</summary>
    Contem,

    /// <summary>O MEMO começa com o padrão. Usado nos prefixos de operação ("Compra no débito - ").</summary>
    Prefixo,

    /// <summary>O MEMO é exatamente o padrão. Usado em memos curtos e fixos ("Aplicação RDB").</summary>
    Exato,
}

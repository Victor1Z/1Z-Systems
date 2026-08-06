namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Ciclo da fatura do cartão. Valores propostos no §"Enums a definir" de
/// [[08 - Checklist de Modelagem do Banco]].
/// </summary>
public enum StatusFatura
{
    /// <summary>Antes do fechamento — ainda recebe compras.</summary>
    Aberta,
    /// <summary>Fechada, aguardando pagamento.</summary>
    Fechada,
    Paga,
    /// <summary>Venceu sem pagamento.</summary>
    Atrasada,
}

/// <summary>
/// Situação do parcelamento. Os valores seguem o frontend
/// (<c>Parcelamento['status']</c> em <c>src/modules/finance/types/index.ts</c>), não a proposta
/// <c>ativo | quitado | cancelado</c> do checklist — ver README §Divergências resolvidas.
/// </summary>
public enum StatusParcelamento
{
    EmAndamento,
    Concluido,
    Cancelado,
}

/// <summary>Situação da meta financeira.</summary>
public enum StatusMetaFinanceira
{
    EmAndamento,
    Concluida,
    Cancelada,
}

/// <summary>
/// Base de comparação do orçamento. Fechado em <b>D-022</b> (2026-08-03), encerrando a lacuna L-06 —
/// era o último campo do modelo sem valores definidos.
/// </summary>
/// <remarks>
/// Os dois valores são as duas primeiras métricas de [[04 - Orçamentos, Metas e Análises]]
/// §Orçamento mensal; as outras quatro (restante, percentual consumido, projeção) derivam da
/// escolhida. A distinção é o que torna o orçamento útil.
/// </remarks>
public enum TipoCalculoOrcamento
{
    /// <summary>Consumo do limite = despesas já pagas. Visão conservadora, olha só o que saiu do bolso.</summary>
    Realizado,

    /// <summary>
    /// Consumo do limite = despesas pagas + pendentes/previstas do período. É o que "mostra o
    /// buraco antes de ele acontecer" — por isso é o padrão em <c>Orcamento.Criar</c>.
    /// </summary>
    Comprometido,
}

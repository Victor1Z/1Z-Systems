namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Máquina de estados fechada em <b>D-019</b>. Exatamente 6 status.
/// </summary>
/// <remarks>
/// <c>Ignorada</c> não existe (fundido em <see cref="Cancelada"/>) e
/// <c>ParcialmentePaga</c>/<c>ParcialmenteRecebida</c> não existem (D-004: não há pagamento parcial).
///
/// <code>
/// [*]      → Prevista   recorrência gera ocorrência futura
/// [*]      → Pendente   lançamento único criado dentro do prazo
/// Prevista → Pendente   job diário, na data de vencimento
/// Pendente → Atrasada   job diário, vencimento &lt; hoje
/// Pendente/Atrasada → Paga|Recebida   usuário liquida
/// Paga|Recebida → Pendente            estorno
/// qualquer  → Cancelada
/// Cancelada → Pendente                reabertura (Cancelada NÃO é terminal)
/// </code>
/// </remarks>
public enum StatusTransacao
{
    /// <summary>Ocorrência futura gerada pelo motor de recorrência. Não afeta o saldo atual, só o projetado.</summary>
    Prevista,

    /// <summary>Obrigação reconhecida e ainda não liquidada.</summary>
    Pendente,

    /// <summary>Despesa liquidada.</summary>
    Paga,

    /// <summary>Receita liquidada.</summary>
    Recebida,

    /// <summary>Vencida sem liquidação. Persistido por decisão explícita (D-008), atualizado pelo job diário.</summary>
    Atrasada,

    /// <summary>Cancelada pelo usuário. Reabrível — não é estado terminal (D-019).</summary>
    Cancelada,
}

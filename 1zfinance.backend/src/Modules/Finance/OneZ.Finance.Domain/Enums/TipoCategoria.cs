namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// O sistema impede que categoria de receita seja usada em despesa e vice-versa
/// ([[01 - 1Z Finance — Conceitos Financeiros]] §Regra de integridade).
/// </summary>
public enum TipoCategoria
{
    Receita,
    Despesa,
}

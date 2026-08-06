namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Tipos de conta financeira. Cartão de crédito <b>não</b> é tipo de conta — tratá-lo como
/// conta é o erro mais comum em sistema financeiro pessoal e produz saldo errado
/// ([[03 - Cartões e Faturas]]). Cartão tem entidade própria.
/// </summary>
public enum TipoConta
{
    ContaCorrente,
    Poupanca,
    DinheiroFisico,
    CarteiraDigital,
    Investimentos,
    ContaConjunta,
    Outros,
}

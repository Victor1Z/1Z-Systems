namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Valores propostos no §"Enums a definir" de [[08 - Checklist de Modelagem do Banco]] e já
/// tipados no frontend (<c>src/modules/finance/types/index.ts</c>).
/// </summary>
public enum FormaPagamento
{
    Dinheiro,
    Debito,
    Credito,
    Pix,
    Boleto,
    TransferenciaBancaria,
    Outros,
}

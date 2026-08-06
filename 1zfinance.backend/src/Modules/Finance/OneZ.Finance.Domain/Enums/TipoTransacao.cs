namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Os três movimentos de dinheiro, com a transferência partida em duas pontas.
/// </summary>
/// <remarks>
/// Transferência <b>não é</b> receita nem despesa (D-011) e <b>não é</b> entidade própria (D-017):
/// é um par de linhas em <c>finance.transacao</c> ligadas pelo mesmo <c>TransferenciaId</c>.
/// Todo relatório de receita/despesa exclui <see cref="TransferenciaSaida"/> e
/// <see cref="TransferenciaEntrada"/> — contá-las duplicaria valores.
/// </remarks>
public enum TipoTransacao
{
    Receita,
    Despesa,
    TransferenciaSaida,
    TransferenciaEntrada,
}

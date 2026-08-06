using OneZ.Finance.Domain.Consultas;

namespace OneZ.Finance.Domain.Repositorios;

/// <summary>
/// Consultas agregadas do módulo — saldo, resumo, fluxo e gasto por categoria.
/// </summary>
/// <remarks>
/// Separadas dos repositórios de propósito: repositório entrega <b>entidade</b> para ser
/// alterada, isto entrega <b>número</b> para ser exibido. Colocar o cálculo de saldo num
/// repositório de conta empurraria a agregação para dentro da entidade, e
/// <b>D-018</b> é explícito: saldo não é campo, é consulta.
/// </remarks>
public interface IConsultasFinanceiras
{
    /// <summary>Saldo atual e projetado de uma conta, na data de referência informada.</summary>
    Task<SaldoCalculado?> ObterSaldoDaContaAsync(
        Guid contaId,
        DateOnly dataReferencia,
        CancellationToken cancelamento = default);

    /// <summary>
    /// Patrimônio: soma do saldo atual das contas marcadas com
    /// <c>ConsiderarNoPatrimonio</c>. Conta operacional ou de terceiro fica fora.
    /// </summary>
    Task<decimal> ObterPatrimonioAsync(DateOnly dataReferencia, CancellationToken cancelamento = default);

    /// <summary>
    /// Receitas e despesas do mês, realizadas e previstas. Transferências ficam fora: não são
    /// receita nem despesa (D-011) e contá-las duplicaria valores.
    /// </summary>
    Task<IReadOnlyList<TotaisPorTipo>> ObterTotaisDoMesAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default);

    Task<AtrasosDoMes> ObterAtrasosDoMesAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default);

    /// <summary>Um ponto por dia do mês, com o saldo acumulado partindo do saldo real na véspera.</summary>
    Task<IReadOnlyList<PontoDeFluxo>> ObterFluxoDeCaixaAsync(
        DateOnly primeiroDiaDoMes,
        DateOnly hoje,
        CancellationToken cancelamento = default);

    /// <summary>Despesas liquidadas do mês agrupadas por categoria, da maior para a menor.</summary>
    Task<IReadOnlyList<GastoDeCategoria>> ObterGastosPorCategoriaAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default);
}

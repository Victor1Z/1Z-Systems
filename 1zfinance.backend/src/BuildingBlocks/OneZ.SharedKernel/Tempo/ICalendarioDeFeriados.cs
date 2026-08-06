namespace OneZ.SharedKernel.Tempo;

/// <summary>
/// Consulta de dias não úteis, exigida por <b>D-007</b> pelo motor de recorrência.
/// </summary>
/// <remarks>
/// O calendário mora em <c>core.feriado</c>, e o Finance não acessa tabela de outro módulo
/// (princípio arquitetural nº 1). Este é o "contrato publicado" que resolve isso: a interface
/// vive no SharedKernel, a implementação no <c>Core.Infra.Data</c>, e o Finance depende só
/// da interface.
/// </remarks>
public interface ICalendarioDeFeriados
{
    /// <summary>
    /// Feriados nacionais no intervalo. Devolvido como conjunto porque o motor de recorrência
    /// consulta data por data ao ajustar vencimentos — uma ida ao banco por ocorrência seria
    /// N+1 dentro de um laço de 12 meses.
    /// </summary>
    Task<IReadOnlySet<DateOnly>> ObterFeriadosAsync(
        DateOnly inicio,
        DateOnly fim,
        CancellationToken cancelamento = default);
}

/// <summary>Calendário vazio — para testes e contextos sem banco. Todo dia é útil.</summary>
public sealed class SemFeriados : ICalendarioDeFeriados
{
    public Task<IReadOnlySet<DateOnly>> ObterFeriadosAsync(
        DateOnly inicio,
        DateOnly fim,
        CancellationToken cancelamento = default) =>
        Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly>());
}
